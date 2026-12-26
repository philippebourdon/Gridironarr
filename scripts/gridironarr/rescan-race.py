#!/usr/bin/env python3
"""Existing-library check: misnamed recordings are matched, renamed once, never duplicated.

Regression for overlapping scans (season sync refresh plus an immediate
rescan) that each inserted the same new file, leaving a duplicate EpisodeFile.
Needs ffmpeg.
"""
import sqlite3
import subprocess
import tempfile
import time
from pathlib import Path
from playwright.sync_api import sync_playwright
from smoke import Lab, ROOT, free_port

NAME = 'NFL 2025/Season 14/Steelers vs Ravens 2025-12-07.mkv'
CANONICAL = 'Season 14/NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv'


def video(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-f', 'lavfi', '-i', 'testsrc=size=1280x720:rate=30',
                    '-f', 'lavfi', '-i', 'sine=frequency=440', '-t', '60', '-c:v', 'libx264', '-preset', 'ultrafast',
                    '-c:a', 'aac', str(path)], check=True)


def main():
    (ROOT / '_temp/gridironarr-lab').mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=ROOT / '_temp/gridironarr-lab') as work:
        folder = Path(work)
        lab = Lab(folder, free_port(), reuse_baseline=(ROOT / '_temp/gridironarr-lab/baseline/sonarr.db').is_file())
        lab.start()
        library = folder / 'recordings'
        library.mkdir()
        video(library / NAME)
        root = lab.api('rootfolder', {'path': str(library)})
        lab.api('nflmeta/seasons/sync', {'rootFolderId': root['id'], 'qualityProfileId': lab.api('qualityprofile')[0]['id']})
        for _ in range(120):
            seasons = lab.api('nflmeta/browse')
            if seasons and seasons[0]['totalGames'] > 0:
                break
            time.sleep(0.5)
        series = lab.api('series')[0]
        # Start a rescan while the sync's own refresh may still be scanning.
        lab.command('RescanSeries', seriesId=series['id'])
        time.sleep(3)
        with sqlite3.connect(lab.appdata / 'sonarr.db') as db:
            rows = db.execute('SELECT RelativePath FROM EpisodeFiles').fetchall()
        assert rows == [('Season 14/Steelers vs Ravens 2025-12-07.mkv',)], rows

        # A fresh install leaves Sonarr's RenameEpisodes off; NFL renames must still be offered.
        with sync_playwright() as p:
            browser = p.chromium.launch()
            page = browser.new_page()
            page.goto(f"http://127.0.0.1:{lab.port}/series/{series['titleSlug']}")
            page.get_by_text('Preview Rename').first.click()
            page.get_by_text('PIT at BAL', exact=False).first.wait_for(timeout=15000)
            body = page.inner_text('body')
            assert 'Renaming is disabled' not in body, body
            browser.close()

        preview = lab.api(f"rename?seriesId={series['id']}")
        assert [(r['existingPath'], r['newPath']) for r in preview] == [(rows[0][0], CANONICAL)], preview
        lab.command('RenameFiles', seriesId=series['id'], files=[r['episodeFileId'] for r in preview])
        assert (library / 'NFL 2025' / CANONICAL).is_file()
        assert not (library / NAME).exists()

        # With every file named, the dialog must say so rather than "Renaming is disabled".
        with sync_playwright() as p:
            browser = p.chromium.launch()
            page = browser.new_page()
            page.goto(f"http://127.0.0.1:{lab.port}/series/{series['titleSlug']}")
            page.get_by_text('Preview Rename').first.click()
            page.get_by_text('already has its Gridironarr name', exact=False).first.wait_for(timeout=15000)
            browser.close()
        print('Misnamed recording matched once and renamed to the Gridironarr name.')


if __name__ == '__main__':
    main()
