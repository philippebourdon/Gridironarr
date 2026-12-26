#!/usr/bin/env python3
"""Exercise the actual Sonarr fork against loopback-only download fixtures."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import secrets
import shutil
import signal
import socket
import sqlite3
import subprocess
import tempfile
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import zipfile
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
TITLE = 'NFL.2025.12.07.Pittsburgh.Steelers.at.Baltimore.Ravens.720p.HDTV-LAB'
CATALOG = ROOT / 'scripts/gridironarr/fixtures/catalog.json'


def free_port():
    with socket.socket() as sock:
        sock.bind(('127.0.0.1', 0))
        return sock.getsockname()[1]


class Fixture(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def send(self, data, content_type='application/json'):
        payload = json.dumps(data).encode() if content_type == 'application/json' else data.encode()
        self.send_response(200)
        self.send_header('Content-Type', content_type)
        self.send_header('Content-Length', str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)

    def do_POST(self):
        self.rfile.read(int(self.headers.get('Content-Length', 0)))
        self.do_GET()

    def do_GET(self):
        args = urllib.parse.parse_qs(urllib.parse.urlparse(self.path).query)
        mode = args.get('mode', [''])[0]
        state = self.server.state
        path = urllib.parse.urlparse(self.path).path
        if path == '/identity':
            return self.send({'MediaContainer': {'version': '1.41.0.1234-test'}})
        if path == '/library/sections':
            return self.send({'MediaContainer': {'Directory': [
                {'key': '4', 'type': 'show', 'title': 'TV Shows', 'agent': 'tv.plex.agents.series', 'Location': [{'path': '/tv/Main'}]},
                {'key': '56', 'type': 'show', 'title': 'NFL Games', 'agent': 'tv.plex.agents.custom.clearoak.nflmeta', 'Location': [{'path': '/tv/NFL'}]}
            ]}})
        if path.startswith('/library/sections/'):
            state['scans'].append((path, args.get('path')))
            return self.send({})
        if mode:
            state['calls'].append(mode)
            if mode == 'version':
                return self.send({'version': '4.4.1'})
            if mode == 'get_config':
                return self.send({'config': {'misc': {'complete_dir': state.get('complete_dir') or str(state['downloads']), 'tv_categories': [], 'movie_categories': [], 'date_categories': [], 'history_retention': '0'}, 'categories': [{'name': 'gridironarr', 'dir': '', 'pp': '3'}], 'sorters': []}})
            if mode == 'fullstatus':
                return self.send({'status': {'completedir': str(state['downloads'])}})
            download_id = state.get('download_id', 'GRIDIRONARR_FIXTURE_1')
            title = state.get('download_title', TITLE)
            if mode == 'addfile':
                state['submitted'] += 1
                return self.send({'status': True, 'nzo_ids': [download_id]})
            if mode == 'queue':
                slots = []
                if state['submitted'] and not state['complete']:
                    slots = [{'nzo_id': download_id, 'filename': title, 'cat': 'gridironarr', 'status': 'Downloading', 'mb': '10', 'mbleft': '5', 'timeleft': '0:00:01'}]
                return self.send({'queue': {'slots': slots, 'paused': False}})
            if mode == 'history':
                slots = []
                if state['submitted'] and state['complete']:
                    slots = [{'nzo_id': download_id, 'name': title, 'nzb_name': title + '.nzb', 'category': 'gridironarr', 'status': 'Completed', 'storage': str(state['downloads']), 'bytes': state['video_size'], 'download_time': 1, 'fail_message': ''}]
                return self.send({'history': {'slots': slots, 'paused': False}})
            raise AssertionError('Unexpected fixture SAB mode: ' + mode)
        action = args.get('t', [''])[0]
        if action == 'caps':
            return self.send('<caps><server version="1"/><limits max="100" default="100"/><retention days="9999"/><searching><search available="yes" supportedParams="q"/><tv-search available="yes" supportedParams="q,season,ep"/></searching><categories><category id="5000" name="TV"><subcat id="5030" name="TV/SD"/><subcat id="5040" name="TV/HD"/></category></categories></caps>', 'application/xml')
        if self.path.startswith('/download'):
            state.setdefault('nzbs', []).append(args.get('id', [''])[0])
            return self.send('<?xml version="1.0"?><nzb xmlns="http://www.newzbin.com/DTD/2003/nzb"><file poster="fixture" date="1765126800" subject="fixture"><groups><group>alt.binaries.fixture</group></groups><segments><segment bytes="1" number="1">disposable-fixture</segment></segments></file></nzb>', 'application/x-nzb')
        state['queries'].append(args)
        items = []
        titles = [TITLE, TITLE.replace('Baltimore.Ravens', 'Cleveland.Browns'), TITLE + '.Highlights',
                  TITLE.replace('12.07', '12.08'), TITLE.replace('12.07', '12.06')]
        if state.get('offer_upgrade'):
            titles.append(TITLE.replace('720p', '1080p'))
        for index, title in enumerate(titles):
            size = 4200000000 if '1080p' in title else 620000000
            link = f'http://127.0.0.1:{self.server.server_port}/download?id={index}'
            items.append(f'<item><title>{escape(title)}</title><guid isPermaLink="false">fixture-{index}</guid><link>{escape(link)}</link><pubDate>Mon, 08 Dec 2025 12:00:00 +0000</pubDate><category>TV &gt; HD</category><enclosure url="{escape(link)}" length="{size}" type="application/x-nzb"/><newznab:attr name="size" value="{size}"/><newznab:attr name="category" value="5040"/></item>')
        self.send('<rss version="2.0" xmlns:newznab="http://www.newznab.com/DTD/2010/feeds/attributes/"><channel><title>Gridironarr fixtures</title><description>Disposable fixtures</description><link>http://127.0.0.1</link><newznab:response offset="0" total="' + str(len(items)) + '"/>' + ''.join(items) + '</channel></rss>', 'application/xml')


class Lab:
    def __init__(self, directory, port, reuse_baseline=False):
        self.directory = directory
        self.port = port
        self.process = None
        self.key = secrets.token_hex(16)
        self.appdata = directory / 'appdata'
        self.appdata.mkdir(parents=True)
        if reuse_baseline:
            baseline = ROOT / '_temp/gridironarr-lab/baseline'
            with sqlite3.connect('file:' + str(baseline / 'sonarr.db') + '?mode=ro', uri=True) as source:
                for table in ['Series', 'Indexers', 'DownloadClients', 'RootFolders']:
                    assert source.execute('SELECT COUNT(*) FROM ' + table).fetchone()[0] == 0, 'Baseline is not empty'
                with sqlite3.connect(self.appdata / 'sonarr.db') as target:
                    source.backup(target)
            with sqlite3.connect('file:' + str(baseline / 'logs.db') + '?mode=ro', uri=True) as source:
                with sqlite3.connect(self.appdata / 'logs.db') as target:
                    source.backup(target)

        self.appdata.joinpath('config.xml').write_text(f'<Config><BindAddress>127.0.0.1</BindAddress><Port>{port}</Port><EnableSsl>False</EnableSsl><LaunchBrowser>False</LaunchBrowser><AuthenticationMethod>External</AuthenticationMethod><ApiKey>{self.key}</ApiKey><AnalyticsEnabled>False</AnalyticsEnabled><UpdateAutomatically>False</UpdateAutomatically><InstanceName>Gridironarr fixture lab</InstanceName>{'<LogLevel>debug</LogLevel>' if os.environ.get('GRIDIRONARR_LAB_DEBUG') else ''}</Config>')
        # Fresh database migration takes several minutes on some filesystems.
        self.log = directory.joinpath('application.log').open('a')

    def api(self, path, data=None, method=None):
        request = urllib.request.Request(f'http://127.0.0.1:{self.port}/api/v3/{path}', data=json.dumps(data).encode() if data is not None else None, headers={'X-Api-Key': self.key, 'Content-Type': 'application/json'}, method=method)
        try:
            with urllib.request.urlopen(request, timeout=60) as response:
                raw = response.read()
                return json.loads(raw) if raw else None
        except urllib.error.HTTPError as exc:
            # Requests carry only generated lab credentials; do not print response config.
            raise RuntimeError(f'{method or ("POST" if data is not None else "GET")} {path}: HTTP {exc.code}: {exc.read().decode()[:1500]}') from None

    def start(self, offline=True):
        env = dict(os.environ, DOTNET_ROOT=str(ROOT / '_temp/gridironarr-tools/dotnet-10.0.401'))
        if offline:
            env['GRIDIRONARR_CATALOG_FILE'] = str(CATALOG)
        else:
            env.pop('GRIDIRONARR_CATALOG_FILE', None)
        self.process = subprocess.Popen([str(ROOT / '_output/net10.0/linux-x64/Sonarr'), '-nobrowser', '-data=' + str(self.appdata)], cwd=ROOT, env=env, stdout=self.log, stderr=subprocess.STDOUT)
        for _ in range(240):
            if self.process.poll() is not None:
                raise RuntimeError('Application exited; inspect ' + str(self.directory / 'application.log'))
            try:
                self.api('system/status')
                return
            except (OSError, RuntimeError):
                time.sleep(1)
        raise RuntimeError('Application startup timed out')

    def stop(self):
        if self.process and self.process.poll() is None:
            self.process.terminate()
            self.process.wait(timeout=60)

    def command(self, name, **kwargs):
        command = self.api('command', dict(name=name, **kwargs))
        for _ in range(120):
            result = self.api('command/' + str(command['id']))
            if result['status'] in ['completed', 'failed']:
                if result['status'] == 'failed':
                    raise RuntimeError(name + ' failed: ' + str(result.get('exception', result.get('message'))))
                return result
            time.sleep(0.5)
        raise RuntimeError(name + ' timed out')


def configure_provider(lab, kind, implementation, values, **properties):
    provider = next(p for p in lab.api(kind + '/schema') if p['implementation'] == implementation)
    provider.update(properties, name='Gridironarr fixture ' + implementation)
    for field in provider['fields']:
        if field['name'] in values:
            field['value'] = values[field['name']]
    return lab.api(kind, provider)


def check_diagnostics(lab, library, expected_storage):
    report = lab.api('nflmeta/diagnostics')
    allowed = {'schemaVersion', 'version', 'revision', 'platform', 'database', 'storage',
               'lastCatalogRefresh', 'interactiveIndexers', 'automaticIndexers', 'rssIndexers',
               'downloadClients', 'completedHandling', 'warnings', 'errors'}
    assert set(report) <= allowed
    assert report['schemaVersion'] == 1 and report['storage'] == expected_storage
    assert report['downloadClients'] == 1 and report['interactiveIndexers'] == 1
    assert report['automaticIndexers'] == 1 and report['completedHandling'] is False
    for secret in (lab.key, str(library), 'fixture-key', TITLE, '127.0.0.1', 'Gridironarr fixture'):
        assert secret not in json.dumps(report), 'Private data leaked into support summary'


def exercise_failures(lab, library, video, destination, game, config, source_hash):
    def check_source():
        assert hashlib.sha256(video.read_bytes()).hexdigest() == source_hash
        assert not lab.api('episode/' + str(game['id']))['hasFile']

    def process():
        lab.command('RefreshMonitoredDownloads')
        lab.command('ProcessMonitoredDownloads')

    def warning(expected):
        queue = lab.api('queue?page=1&pageSize=100')['records']
        row = next(q for q in queue if q.get('downloadId') == 'GRIDIRONARR_FIXTURE_1')
        messages = json.dumps(row.get('statusMessages'))
        assert expected in messages, messages

    # Only fill the size-limited private /dev/shm provided by the lab runner.
    space = shutil.disk_usage(library)
    assert library.parent == Path('/dev/shm') and space.total <= 768 * 1024**2
    with tempfile.TemporaryFile(dir=library) as filler:
        os.posix_fallocate(filler.fileno(), 0, space.free - 4096)
        config['enableCompletedDownloadHandling'] = True
        lab.api('config/downloadclient', config, 'PUT')
        process()
        warning('including the reserve')
        check_source()
        assert not destination.exists()
    print('Full library blocked import with a free-space diagnostic and preserved source.', flush=True)

    # Stop the disposable app after the native cross-mount copy has started.
    destination.parent.mkdir(parents=True, exist_ok=True)
    stop = threading.Event()
    def interrupt():
        while not stop.is_set():
            if destination.exists() and destination.stat().st_size > 0:
                lab.process.send_signal(signal.SIGSTOP)
                lab.process.kill()
                return
            time.sleep(0.001)

    watcher = threading.Thread(target=interrupt)
    watcher.start()
    try:
        process()
    except (OSError, RuntimeError):
        pass
    finally:
        stop.set()
        watcher.join()
    assert lab.process.wait(timeout=10) == -signal.SIGKILL
    partial = destination.read_bytes()
    assert 0 < len(partial) < video.stat().st_size
    lab.start()
    process()
    check_source()
    warning('NFL recording already exists')
    assert destination.read_bytes() == partial
    # Simulate operator review. Never let an unattended retry overwrite an unknown file.
    destination.rename(library / 'quarantined.partial')
    print('Killed during copy. The conflict stayed unregistered and both files survived restart.', flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--keep-running', action='store_true', help='Keep the loopback lab open after validation, until interrupted')
    parser.add_argument('--reuse-baseline', action='store_true', help='Seed from the verified empty local baseline for faster reruns')
    parser.add_argument('--automatic-import', action='store_true', help='Verify completed handling renames/moves the fixture without manual import')
    parser.add_argument('--cross-mount', action='store_true', help='Use a disposable Linux tmpfs library on /dev/shm')
    parser.add_argument('--reliability', action='store_true', help='Docker lab only: monitored search, full disk, interrupted move, retry and restore')
    options = parser.parse_args()
    if options.reliability:
        if not Path('/.dockerenv').exists() or os.environ.get('GRIDIRONARR_DISPOSABLE_LAB') != '1':
            parser.error('Run --reliability with docker-reliability.sh')
        options.cross_mount = options.automatic_import = True
    directory = ROOT / '_temp/gridironarr-lab' / ('smoke-' + time.strftime('%Y%m%d-%H%M%S'))
    directory.mkdir(parents=True)
    downloads = directory / 'downloads'
    downloads.mkdir()
    initial_extension = '.mp4' if options.automatic_import and not options.reliability else '.mkv'
    video = downloads / (TITLE + initial_extension)
    duration = 610 if options.automatic_import else 5
    video_input = 'color=c=blue:size=1280x720:rate=1' if options.automatic_import else 'testsrc2=size=1280x720:rate=30'
    subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-f', 'lavfi', '-i', video_input, '-f', 'lavfi', '-i', 'sine=frequency=440:sample_rate=48000', '-t', str(duration), '-c:v', 'libx264', '-preset', 'ultrafast', '-c:a', 'pcm_s16le' if options.reliability else 'aac', str(video)], check=True)
    fixture = ThreadingHTTPServer(('127.0.0.1', 0), Fixture)
    fixture.state = dict(downloads=downloads, video=video, video_size=video.stat().st_size, submitted=0, complete=False, calls=[], queries=[], scans=[])
    threading.Thread(target=fixture.serve_forever, daemon=True).start()
    lab = Lab(directory, free_port(), options.reuse_baseline)
    print('Lab artifacts:', directory, flush=True)
    other_volume = None
    try:
        lab.start()
        print('Application and API ready', flush=True)
        with urllib.request.urlopen(f'http://127.0.0.1:{lab.port}/') as response:
            assert response.status == 200
        if options.cross_mount:
            other_volume = tempfile.TemporaryDirectory(prefix='gridironarr-', dir='/dev/shm')
            library = Path(other_volume.name)
            assert library.stat().st_dev != downloads.stat().st_dev, 'Expected two separate filesystems'
        else:
            library = directory / 'library'
            library.mkdir()
        lab.api('rootfolder', {'path': str(library)})
        config = lab.api('config/downloadclient')
        config['enableCompletedDownloadHandling'] = False
        config['removeCompletedDownloads'] = False
        config['autoRedownloadFailed'] = False
        lab.api('config/downloadclient', config, 'PUT')
        indexer = configure_provider(lab, 'indexer', 'Newznab', {'baseUrl': f'http://127.0.0.1:{fixture.server_port}', 'apiPath': '/api', 'apiKey': 'fixture-key', 'categories': [5040], 'nflBacklog': True}, enableRss=False, enableAutomaticSearch=True, enableInteractiveSearch=True)
        configure_provider(lab, 'downloadclient', 'Sabnzbd', {'host': '127.0.0.1', 'port': fixture.server_port, 'apiKey': 'fixture-key', 'tvCategory': 'gridironarr'}, enable=True, removeCompletedDownloads=False, removeFailedDownloads=False)
        # Setup's folder check: a client path Gridironarr cannot see is reported,
        # and a remote path mapping to a mounted folder fixes it.
        client = lab.api('downloadclient')[0]
        check = lab.api(f"nflmeta/downloadclient/{client['id']}/check")
        assert check['visible'] and check['writable'] and not check['mapped'], check
        fixture.state['complete_dir'] = str(downloads / 'not-created-yet')
        check = lab.api(f"nflmeta/downloadclient/{client['id']}/check")
        assert not check['visible'] and check['pending'] and check['writable'], check
        # Only the category folder itself may be missing. A missing completed folder
        # above it means the wrong host folder is mounted, so it must not pass.
        fixture.state['complete_dir'] = str(downloads / 'complete' / 'not-created-yet')
        check = lab.api(f"nflmeta/downloadclient/{client['id']}/check")
        assert not check['visible'] and not check['pending'] and not check['writable'], check
        fixture.state['complete_dir'] = '/Complete'
        check = lab.api(f"nflmeta/downloadclient/{client['id']}/check")
        assert check['categoryFound'] and not check['visible'] and not check['pending'] and check['remotePath'].startswith('/Complete'), check
        mapping = lab.api('remotepathmapping', {'host': '127.0.0.1', 'remotePath': '/Complete/', 'localPath': str(downloads) + '/'})
        check = lab.api(f"nflmeta/downloadclient/{client['id']}/check")
        assert check['visible'] and check['mapped'] and check['localPath'].startswith(str(downloads)), check
        lab.api(f"remotepathmapping/{mapping['id']}", method='DELETE')
        fixture.state['complete_dir'] = None
        print('Setup folder check reports an unmapped download folder and accepts a mapping', flush=True)
        if options.automatic_import:
            configure_provider(lab, 'notification', 'PlexServer',
                               {'host': '127.0.0.1', 'port': fixture.server_port, 'updateLibrary': True,
                                'mapFrom': str(library), 'mapTo': '/tv/NFL'}, onDownload=True, onUpgrade=True)
        profiles = lab.api('qualityprofile')
        selection = {'rootFolderId': lab.api('rootfolder')[0]['id'], 'qualityProfileId': profiles[0]['id']}
        # Seasons come only from the NFLMeta catalogue. There is no series lookup or add.
        lab.api('nflmeta/seasons/sync', selection)
        assert lab.api('nflmeta/storage')['root'] == str(library)
        # Plex check: without a mapping no Plex library matches, saving warns and
        # the NFLMeta-agent library is suggested; with the mapping it matches.
        plex = {'host': '127.0.0.1', 'port': fixture.server_port, 'updateLibrary': True}
        schema = next(p for p in lab.api('notification/schema') if p['implementation'] == 'PlexServer')
        schema.update(name='Plex check', onDownload=True)
        for field in schema['fields']:
            field['value'] = plex.get(field['name'], field.get('value'))
        try:
            lab.api('notification', schema)
            raise AssertionError('Unmapped Plex library saved without a warning')
        except RuntimeError as error:
            assert 'No Plex TV library uses' in str(error) and '/tv/NFL' in str(error), error
        unmapped = lab.api('notification?forceSave=true', schema)
        check = lab.api(f"nflmeta/plex/{unmapped['id']}/check")['result']
        assert check.get('matchedTitle') is None and check['suggestion']['path'] == '/tv/NFL', check
        for field in schema['fields']:
            field['value'] = {'mapFrom': str(library), 'mapTo': '/tv/NFL'}.get(field['name'], field['value'])
        lab.api(f"notification/{unmapped['id']}", dict(schema, id=unmapped['id']), 'PUT')
        assert lab.api(f"nflmeta/plex/{unmapped['id']}/check")['result'].get('matchedTitle') == 'NFL Games'
        lab.api(f"notification/{unmapped['id']}", method='DELETE')
        print('Plex check flags an unmapped NFL library, suggests it, and matches once mapped', flush=True)
        assert (library / '.gridironarr-root').is_file()
        series = next(s for s in lab.api('series') if s['tvdbId'] == -2025)
        lab.command('RefreshSeries', seriesId=series['id'])
        episodes = lab.api('episode?seriesId=' + str(series['id']))
        assert len(episodes) == 1 and episodes[0]['nflMetaGameKey'] == 'game-reg-476'
        assert not episodes[0]['monitored'], 'Season sync must not monitor games'
        feed_request = urllib.request.Request(f'http://127.0.0.1:{lab.port}/feed/v3/calendar/Sonarr.ics?pastDays=3650&futureDays=3650&unmonitored=true', headers={'X-Api-Key': lab.key})
        with urllib.request.urlopen(feed_request) as response:
            feed = response.read().decode()
        assert 'DTSTART;VALUE=DATE:20251207' in feed, feed
        assert 'DTEND;VALUE=DATE:20251208' in feed, feed
        print('NFL calendar feed preserves the published date as an all-day event', flush=True)
        game = episodes[0]
        check_diagnostics(lab, library, 'verified')
        for removed in ['series/lookup?term=nfl%3A2025']:
            try:
                lab.api(removed)
                raise AssertionError('Manual search endpoint still available: ' + removed)
            except RuntimeError as error:
                assert 'HTTP 404' in str(error) or 'HTTP 405' in str(error), error
        for name in ['EpisodeSearch', 'SeasonSearch', 'SeriesSearch', 'MissingEpisodeSearch', 'CutoffUnmetEpisodeSearch']:
            try:
                lab.api('command', {'name': name, 'episodeIds': [game['id']], 'seriesId': series['id']})
                raise AssertionError('Manual search command accepted: ' + name)
            except RuntimeError as error:
                assert 'HTTP 400' in str(error), error
        print('Game-name lookup and bulk search commands are unavailable', flush=True)
        # Interactive release search for one game lists the fixture release without grabbing it.
        releases = lab.api('release?episodeId=' + str(game['id']))
        assert any('Steelers' in r['title'] and 'Ravens' in r['title'] for r in releases), releases
        assert fixture.state['submitted'] == 0, 'Interactive search must not grab by itself'
        try:
            lab.api('release')
            raise AssertionError('Unscoped release request should be refused')
        except RuntimeError as error:
            assert 'HTTP 400' in str(error), error
        print('Interactive search lists releases for one game; unscoped requests are refused', flush=True)
        fixture.state['queries'].clear()  # Exclude the indexer's connection-test RSS request.
        # The disposable catalogue has no live feed. Simulate a confirmed final.
        with sqlite3.connect(lab.appdata / 'sonarr.db') as db:
            db.execute("UPDATE Episodes SET NflGameStatus='final' WHERE Id=?", (game['id'],))
        # Following both teams saves rules and starts the bounded automatic search.
        lab.api('nflmeta/rules', {'years': [2025], 'teams': ['PIT', 'BAL']})
        rules = lab.api('nflmeta/rules')
        assert sorted(r['team'] for r in rules) == ['BAL', 'PIT'], rules
        assert lab.api('episode/' + str(game['id']))['monitored']
        browse = lab.api('nflmeta/browse/2025')
        listed = browse['weeks'][0]['games'][0]
        assert listed['monitored'] and set(listed['sources']) == {'Baltimore Ravens 2025', 'Pittsburgh Steelers 2025'}, listed
        for _ in range(120):
            if fixture.state['submitted']:
                break
            time.sleep(0.5)
        assert fixture.state['submitted'] == 1, 'Automatic search did not submit the monitored game'
        queries = [q.get('q', [''])[0] for q in fixture.state['queries']]
        assert all(q.get('t') == ['search'] for q in fixture.state['queries']), 'NFL search used TV-season parameters'
        assert 'NFL 2025 Steelers Ravens' in queries or 'NFL 2025 Ravens Steelers' in queries or 'NFL 2025.12.07' in queries, queries
        assert not {'NFL 2025.12.06', 'NFL 2025.12.08'}.intersection(queries)
        lab.command('RefreshMonitoredDownloads')
        queued = next(q for q in lab.api('queue?page=1&pageSize=100')['records'] if q.get('downloadId') == 'GRIDIRONARR_FIXTURE_1')
        assert queued['title'] == TITLE, queued
        selected = {'quality': queued['quality']}
        print('Saved team rules monitored the game and automatic search submitted the exact release once', flush=True)
        # Turning the game off records an exclusion; turning it back on removes it.
        lab.api('nflmeta/games', {'episodeIds': [game['id']], 'monitored': False})
        assert not lab.api('episode/' + str(game['id']))['monitored']
        lab.command('RefreshSeries', seriesId=series['id'])
        assert not lab.api('episode/' + str(game['id']))['monitored'], 'Catalogue refresh overrode an exclusion'
        lab.api('nflmeta/games', {'episodeIds': [game['id']], 'monitored': True})
        assert lab.api('episode/' + str(game['id']))['monitored']
        print('Game exclusions persist across catalogue refresh and can be reversed', flush=True)
        fixture.state['complete'] = True
        lab.command('RefreshMonitoredDownloads')
        assert 'history' in fixture.state['calls'] and 'queue' in fixture.state['calls']
        assert not list(library.rglob('*' + initial_extension)), 'Imported before manual approval'
        queue = lab.api('queue?page=1&pageSize=100')['records']
        review = next(q for q in queue if q.get('downloadId') == 'GRIDIRONARR_FIXTURE_1')
        assert review['status'] == 'completed' and review['trackedDownloadStatus'] == 'warning', review
        assert review['trackedDownloadState'] == 'importBlocked', review
        assert lab.api('config/downloadclient')['enableCompletedDownloadHandling'] is False
        print('Completed NFL fixture remains visible for manual review with automatic handling OFF', flush=True)
        request = dict(path=str(video), folderName=TITLE, seriesId=series['id'], episodeIds=[game['id']], quality=selected['quality'], languages=[{'id': 1, 'name': 'English'}], releaseGroup='LAB', downloadId='GRIDIRONARR_FIXTURE_1')
        digest = lambda path: hashlib.sha256(path.read_bytes()).hexdigest()
        source_hash = digest(video)
        destination = (library / json.loads(CATALOG.read_text())['games'][0]['filename']).with_suffix(initial_extension)
        if options.reliability:
            exercise_failures(lab, library, video, destination, game, config, source_hash)
        assert not fixture.state['scans']
        if options.automatic_import:
            config['enableCompletedDownloadHandling'] = True
            lab.api('config/downloadclient', config, 'PUT')
            lab.command('RefreshMonitoredDownloads')
            lab.command('ProcessMonitoredDownloads')
        else:
            marker = library / '.gridironarr-root'
            offline_marker = library / '.offline-marker'
            marker.rename(offline_marker)
            try:
                check_diagnostics(lab, library, 'unavailable')
                lab.command('ManualImport', files=[request], importMode='move')
                assert video.exists() and digest(video) == source_hash
                assert not list(library.rglob('*.mkv'))
                assert not lab.api('episode/' + str(game['id']))['hasFile']
                print('Missing volume marker blocked Move and retained the full source', flush=True)
            finally:
                offline_marker.rename(marker)
            lab.command('ManualImport', files=[request], importMode='copy')
        assert destination.exists(), 'Import did not create canonical destination: ' + str([{k: q.get(k) for k in ['trackedDownloadState', 'statusMessages']} for q in lab.api('queue?page=1&pageSize=100')['records']])
        assert digest(destination) == source_hash
        assert video.exists() is not options.automatic_import
        if video.exists():
            assert digest(video) == source_hash
        imported = lab.api('episode/' + str(game['id']))
        assert imported['hasFile']
        if options.automatic_import:
            for _ in range(50):
                if fixture.state['scans']:
                    break
                time.sleep(0.2)
            assert fixture.state['scans'] == [('/library/sections/56/refresh', ['/tv/NFL/NFL 2025'])], fixture.state['scans']
            print('Successful import requested one scoped Plex scan', flush=True)
        media = lab.api('episodefile/' + str(imported['episodeFileId']))
        assert media['mediaInfo']['resolution'] == '1280x720'
        subprocess.run(['ffmpeg', '-hide_banner', '-v', 'error', '-i', str(destination), '-f', 'null', '-'], check=True)
        # Grabbing a same-resolution release of a game you have is refused with the reason.
        cached = next(r for r in lab.api('release?episodeId=' + str(game['id'])) if r['title'] == TITLE)
        submitted = fixture.state['submitted']
        try:
            lab.api('release', {'guid': cached['guid'], 'indexerId': cached['indexerId']})
            raise AssertionError('Same-resolution grab of an existing recording was accepted')
        except RuntimeError as error:
            assert 'HTTP 409' in str(error) and 'Getting release from indexer failed' not in str(error), str(error)[:1500]
        assert fixture.state['submitted'] == submitted
        print('Manual grab of a game you already have is refused with the reason shown', flush=True)
        # Rename all: a misnamed recording is listed, then fixed on request.
        assert lab.api('nflmeta/rename')['files'] == 0
        misnamed = destination.with_name('steelers ravens 2025-12-07' + destination.suffix)
        destination.rename(misnamed)
        lab.command('RescanSeries', seriesId=series['id'])
        preview = lab.api('nflmeta/rename')
        assert preview['files'] == 1 and preview['seasons'][0]['year'] == 2025, preview
        assert misnamed.exists() and not destination.exists(), 'Preview must not rename anything'
        lab.command('RenameSeries', seriesIds=[s['seriesId'] for s in preview['seasons']])
        assert destination.exists() and not misnamed.exists(), 'Rename all did not restore the canonical name'
        assert digest(destination) == source_hash
        assert lab.api('nflmeta/rename')['files'] == 0
        imported = lab.api('episode/' + str(game['id']))  # The rescan recorded the misnamed file afresh.
        assert imported['hasFile']
        print('Rename all listed the misnamed recording and renamed it only when asked', flush=True)
        before = digest(destination)
        if options.automatic_import and not options.reliability:
            fixture.state['offer_upgrade'] = True
            profile = lab.api('qualityprofile/' + str(series['qualityProfileId']))
            profile.update(upgradeAllowed=True, cutoff=7)
            lab.api('qualityprofile/' + str(profile['id']), profile, 'PUT')
            higher = {'title': TITLE.replace('720p', '1080p')}
            downloads.mkdir(exist_ok=True)
            upgrade = downloads / (higher['title'] + '.mkv')
            seed = directory / 'seed.mkv'
            ffmpeg = ['ffmpeg', '-hide_banner', '-v', 'error']
            subprocess.run(ffmpeg + ['-f', 'lavfi', '-i', 'color=size=1920x1080:rate=24', '-f', 'lavfi', '-i',
                                     'anullsrc', '-t', '1', '-c:v', 'libx264', '-preset', 'ultrafast', '-c:a', 'aac', str(seed)], check=True)
            duration = 5700
            subprocess.run(ffmpeg + ['-stream_loop', '-1', '-i', str(seed), '-t', str(duration), '-c', 'copy', str(upgrade)], check=True)
            upgraded_hash = digest(upgrade)
            fixture.state.update(download_id='GRIDIRONARR_FIXTURE_2', download_title=higher['title'], complete=False,
                                 video_size=upgrade.stat().st_size)
            # The upgrade arrives through RSS like any new release. Only the
            # higher resolution for the same matchup and date may be grabbed.
            indexer['enableRss'] = True
            lab.api('indexer/' + str(indexer['id']), indexer, 'PUT')
            fixture.state['nzbs'] = []
            lab.command('RssSync')
            assert fixture.state['submitted'] == 2, 'RSS did not grab the higher resolution'
            assert fixture.state['nzbs'] == ['5'], fixture.state['nzbs']
            print('RSS grabbed only the 1080p upgrade. Same resolution, wrong dates and wrong teams were skipped.', flush=True)
            lab.command('RefreshMonitoredDownloads')
            fixture.state['complete'] = True
            lab.command('RefreshMonitoredDownloads')
            lab.command('ProcessMonitoredDownloads')
            assert not upgrade.exists(), [q.get('statusMessages') for q in lab.api('queue?page=1&pageSize=100')['records']]
            assert not list(library.rglob('*.bak')) and not list(library.rglob('*.pending'))
            assert not destination.exists(), 'Original MP4 still present'
            destination = destination.with_suffix(upgrade.suffix)
            assert digest(destination) == upgraded_hash
            before = upgraded_hash
            media = lab.api('episodefile/' + str(imported['episodeFileId']))
            assert media['mediaInfo']['resolution'] == '1920x1080'
            assert lab.api('episode/' + str(game['id']))['episodeFileId'] == imported['episodeFileId']
            print('Automatic upgrade removed the temporary backup and updated the same library record.', flush=True)


        if options.reliability:
            lab.command('Backup')
            history = lab.api('history?page=1&pageSize=100')['records']
            assert sum(row['eventType'] == 'grabbed' for row in history) == 1
            assert sum(row['eventType'] == 'downloadFolderImported' for row in history) == 1
        lab.stop()
        if options.reliability:
            restored = directory / 'clean-restore'
            restored.mkdir()
            with zipfile.ZipFile(next(lab.appdata.rglob('sonarr_backup_*.zip'))) as backup:
                for name in ['config.xml', 'sonarr.db']:
                    backup.extract(name, restored)
            lab.appdata = restored
        lab.start()
        assert lab.api('nflmeta/storage')['root'] == str(library)
        lab.command('RefreshMonitoredDownloads')
        if not options.automatic_import:
            lab.command('ManualImport', files=[request], importMode='copy')
        assert len(list(library.rglob('*.mkv'))) == 1 and digest(destination) == before
        assert video.exists() is not options.automatic_import
        assert len(lab.api('episodefile?seriesId=' + str(series['id']))) == 1
        if options.reliability:
            lab.command('SearchNflBacklog')
            assert lab.api('episode/' + str(game['id']))['monitored']
            restored_history = lab.api('history?page=1&pageSize=100')['records']
            assert {row['id'] for row in history} == {row['id'] for row in restored_history}
            assert fixture.state['submitted'] == 1, selected.get('rejections')
            print('Clean SQLite restore preserved monitoring, history and one recording without resubmission.')
        report = {'result': 'passed', 'gameKey': game['nflMetaGameKey'], 'canonicalFilename': str(destination.relative_to(library)), 'sha256': before, 'sourcePreserved': video.exists(), 'automaticMove': options.automatic_import, 'restartRepeatPreservedSingleFile': True, 'sabSubmissions': fixture.state['submitted'], 'resolution': media['mediaInfo']['resolution'], 'videoCodec': media['mediaInfo']['videoCodec'], 'videoFps': media['mediaInfo']['videoFps'], 'audioCodec': media['mediaInfo']['audioCodec'], 'durationSeconds': duration, 'note': 'Generated test video; automatic fixture exceeds sample threshold without bypassing validation', 'appUrl': f'http://127.0.0.1:{lab.port}'}
        directory.joinpath('report.json').write_text(json.dumps(report, indent=2) + '\n')
        print(json.dumps(report, indent=2), flush=True)
        if options.keep_running:
            print('Loopback fixture lab remains open; Ctrl+C stops it.', flush=True)
            while True:
                time.sleep(1)
    finally:
        lab.stop()
        fixture.shutdown()
        lab.log.close()
        if other_volume:
            other_volume.cleanup()


if __name__ == '__main__':
    main()
