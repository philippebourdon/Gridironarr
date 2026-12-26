#!/usr/bin/env python3
"""Browser check: ticking a single game and a week on the season page sticks.

Regression for an empty JSON response that made every save look like a failure,
so checkboxes never stayed ticked. Needs Python Playwright with Chromium.
"""
import tempfile
import time
from pathlib import Path
from playwright.sync_api import expect, sync_playwright
from smoke import Lab, ROOT, free_port


def main():
    (ROOT / '_temp/gridironarr-lab').mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=ROOT / '_temp/gridironarr-lab') as work:
        folder = Path(work)
        lab = Lab(folder, free_port(), reuse_baseline=(ROOT / '_temp/gridironarr-lab/baseline/sonarr.db').is_file())
        try:
            lab.start()
            library = folder / 'recordings'
            library.mkdir()
            root = lab.api('rootfolder', {'path': str(library)})
            lab.api('nflmeta/seasons/sync', {'rootFolderId': root['id'], 'qualityProfileId': lab.api('qualityprofile')[0]['id']})
            # Season sync queues a background refresh; wait until its games exist.
            deadline = time.time() + 60
            while True:
                seasons = lab.api('nflmeta/browse')
                if seasons and seasons[0]['totalGames'] > 0:
                    break
                assert time.time() < deadline, f'season refresh did not finish: {seasons}'
                time.sleep(0.5)
            year = seasons[0]['year']
            season = lab.api(f'nflmeta/browse/{year}')
            week = season['weeks'][0]
            game = week['games'][0]
            assert not game['monitored']

            # Every write must return a JSON body.
            assert lab.api('nflmeta/games', {'episodeIds': [game['episodeId']], 'monitored': False}) is not None

            base = f'http://127.0.0.1:{lab.port}'
            with sync_playwright() as p:
                browser = p.chromium.launch()
                page = browser.new_page()
                page.goto(f'{base}/nflmeta/season/{year}')
                page.get_by_role('button', name=week['name']).first.click()
                box = page.locator(f'input[type=checkbox]').nth(2)
                box.click()
                page.wait_for_timeout(1500)
                expect(box).to_be_checked(timeout=10000)
                assert page.locator('text=could not be saved').count() == 0
                assert lab.api(f'nflmeta/browse/{year}')['weeks'][0]['games'][0]['monitored']

                page.reload()
                page.get_by_role('button', name=week['name']).first.click()
                expect(page.locator('input[type=checkbox]').nth(2)).to_be_checked(timeout=10000)

                week_box = page.locator('input[type=checkbox]').nth(1)
                week_box.click()
                page.wait_for_timeout(1500)
                expect(week_box).not_to_be_checked(timeout=10000)
                assert not any(g['monitored'] for g in lab.api(f'nflmeta/browse/{year}')['weeks'][0]['games'])
                browser.close()
            print('Season page single-game and week ticks persist.')
        finally:
            lab.stop()
            lab.log.close()


if __name__ == '__main__':
    main()
