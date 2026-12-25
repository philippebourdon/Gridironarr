#!/usr/bin/env python3
"""Check the real scheduled task against loopback-only Newznab and SAB simulators."""
import argparse
import datetime
import sqlite3
import tempfile
import time
import threading
import urllib.parse
from pathlib import Path

import smoke


class Provider(smoke.Fixture):
    def do_GET(self):
        query = urllib.parse.parse_qs(urllib.parse.urlparse(self.path).query)
        if self.path.startswith('/download'):
            self.server.state.setdefault('downloads_requested', []).append(query['id'])
        if 't' in query:
            self.server.state['requests'].append(query)
        if query.get('t') == ['search'] and self.server.state['limited']:
            self.send_response(429)
            self.send_header('Retry-After', '129600')
            self.end_headers()
            return
        super().do_GET()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--reuse-baseline', action='store_true')
    parser.add_argument('--rss', action='store_true')
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(dir=smoke.ROOT / '_temp') as temp:
        root = Path(temp)
        for folder in ['library', 'downloads']:
            (root / folder).mkdir()
        provider = smoke.ThreadingHTTPServer(('127.0.0.1', 0), Provider)
        state = dict(downloads=root / 'downloads', submitted=0, complete=False, calls=[], queries=[], requests=[], limited=False)
        provider.state = state
        threading.Thread(target=provider.serve_forever, daemon=True).start()
        lab = smoke.Lab(root, smoke.free_port(), args.reuse_baseline)
        try:
            lab.start()
            for _ in range(50):
                if any(t['taskName'] == 'SearchNflBacklog' for t in lab.api('system/task')):
                    break
                time.sleep(0.2)
            assert any(t['taskName'] == 'SearchNflBacklog' and t['interval'] == 15 for t in lab.api('system/task'))
            lab.api('rootfolder', {'path': str(root / 'library')})
            indexer = smoke.configure_provider(lab, 'indexer', 'Newznab',
                                               {'baseUrl': f'http://127.0.0.1:{provider.server_port}', 'apiKey': 'fixture-key', 'categories': [5040]},
                                               enableRss=args.rss, enableAutomaticSearch=not args.rss, enableInteractiveSearch=False)
            smoke.configure_provider(lab, 'downloadclient', 'Sabnzbd',
                                     {'host': '127.0.0.1', 'port': provider.server_port, 'apiKey': 'fixture-key', 'tvCategory': 'gridironarr'},
                                     enable=True, removeCompletedDownloads=False, removeFailedDownloads=False)
            root_id = lab.api('rootfolder')[0]['id']
            lab.api('nflmeta/seasons/sync', {'rootFolderId': root_id, 'qualityProfileId': lab.api('qualityprofile')[0]['id']})
            series = next(s for s in lab.api('series') if s['tvdbId'] == -2025)
            lab.command('RefreshSeries', seriesId=series['id'])
            lab.api('nflmeta/rules', {'years': [2025], 'teams': ['PIT']})
            # Saving a rule starts the bounded missing-game search. Let it finish
            # while the game is still unconfirmed, so it cannot submit anything.
            for _ in range(120):
                if not [c for c in lab.api('command') if c['status'] in ('queued', 'started')]:
                    break
                time.sleep(0.25)
            with sqlite3.connect(lab.appdata / 'sonarr.db') as db:
                db.execute("UPDATE Episodes SET NflGameStatus='final'")
            state['requests'].clear()
            if args.rss:
                lab.command('RssSync')
                assert state['submitted'] == 1 and state.get('downloads_requested') == [['0']], state
                assert len(state['requests']) == 1 and 'q' not in state['requests'][0], state['requests']
                print('One RSS feed, one exact game grab, no targeted search.', flush=True)
                return
            lab.command('SearchNflBacklog')
            assert not state['requests'] and not state['submitted']
            print('Opted out by default. No backlog requests.', flush=True)
            next(field for field in indexer['fields'] if field['name'] == 'nflBacklog')['value'] = True
            lab.api('indexer/' + str(indexer['id']), indexer, 'PUT')
            state['requests'].clear()
            state['limited'] = True
            lab.command('SearchNflBacklog')
            assert [q.get('q') for q in state['requests']] == [['NFL 2025.12.07']]
            lab.stop()
            with sqlite3.connect(lab.appdata / 'sonarr.db') as db:
                until = db.execute('SELECT DisabledTill FROM IndexerStatus WHERE ProviderId=?', (indexer['id'],)).fetchone()[0]
                assert datetime.datetime.fromisoformat(until[:19]) > datetime.datetime.now(datetime.timezone.utc).replace(tzinfo=None) + datetime.timedelta(hours=35)
                assert db.execute('SELECT LastSearchTime FROM Episodes').fetchone()[0] is None
                db.execute("DELETE FROM Config WHERE Key='nflbackloglastattempt'")
            state['limited'] = False
            lab.start()
            lab.command('SearchNflBacklog')
            assert len(state['requests']) == 1 and not state['submitted']
            print('One 429, no retry. 36-hour block persisted after restart.', flush=True)
            with sqlite3.connect(lab.appdata / 'sonarr.db') as db:
                db.execute('UPDATE IndexerStatus SET DisabledTill=NULL,EscalationLevel=0')
                # Keep the fixture's published date for release matching, but simulate a recent kickoff
                # and an early search that found nothing before this release was posted.
                db.execute("""UPDATE Episodes SET AirDateUtc=strftime('%Y-%m-%d %H:%M:%SZ','now','-22 hours'),
                           LastSearchTime=strftime('%Y-%m-%d %H:%M:%SZ','now','-4 hours')""")
            lab.command('SearchNflBacklog')
            lab.command('SearchNflBacklog')
            assert len(state['requests']) == 2 and state['submitted'] == 1, (len(state['requests']), state['submitted'])
            print('Successful search used one query and one grab. Immediate repeat sent nothing.', flush=True)
        finally:
            lab.stop()
            provider.shutdown()


if __name__ == '__main__':
    main()
