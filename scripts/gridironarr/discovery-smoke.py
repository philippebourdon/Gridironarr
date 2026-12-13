#!/usr/bin/env python3
"""Simulate publication using a temporary catalogue and a loopback-only Gridironarr."""
import argparse
import datetime
import json
from pathlib import Path
import tempfile
import time

import smoke


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--reuse-baseline', action='store_true')
    args = parser.parse_args()
    now = datetime.datetime.now(datetime.timezone.utc)
    year = now.year - int(now.month <= 2)
    fixture = smoke.CATALOG.read_text()

    def game(season):
        row = json.loads(fixture.replace('2025', str(season)))['games'][0]
        row['key'] = f'game-reg-{season}'
        return row

    with tempfile.TemporaryDirectory(dir=smoke.ROOT / '_temp') as temp:
        directory = Path(temp)
        library = directory / 'library'
        library.mkdir()
        smoke.CATALOG = directory / 'catalog.json'
        smoke.CATALOG.write_text(json.dumps({'games': [game(year - 1)]}))
        lab = smoke.Lab(directory, smoke.free_port(), args.reuse_baseline)
        try:
            lab.start()
            root = lab.api('rootfolder', {'path': str(library)})
            profile = lab.api('qualityprofile')[0]
            lab.api('nflmeta/seasons/sync', {'rootFolderId': root['id'], 'qualityProfileId': profile['id']})
            tasks = lab.api('system/task')
            assert any(t['taskName'] == 'DiscoverNflSeason' and t['interval'] == 1440 for t in tasks)
            lab.command('DiscoverNflSeason')
            assert [s['year'] for s in lab.api('series')] == [year - 1]
            smoke.CATALOG.write_text(json.dumps({'games': [game(year - 1), game(year), game(year + 1)]}))
            lab.command('DiscoverNflSeason')
            lab.command('DiscoverNflSeason')
            series = lab.api('series')
            assert sorted(s['year'] for s in series) == [year - 1, year]
            new = next(s for s in series if s['year'] == year)
            assert not new['monitored'] and new['qualityProfileId'] == profile['id']
            assert Path(new['path']).parent == library
            for _ in range(60):
                episodes = lab.api(f"episode?seriesId={new['id']}")
                if episodes:
                    break
                time.sleep(0.5)
            assert len(episodes) == 1 and not episodes[0]['monitored']
            assert not episodes[0].get('lastSearchTime')
            print('Discovery passed: missing, published, repeated, correct season, unmonitored game, no search')
        finally:
            lab.stop()


if __name__ == '__main__':
    main()
