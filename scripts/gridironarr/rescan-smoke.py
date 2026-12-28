"""Exercise both rescan buttons with an isolated library and a generated recording."""
import json
import subprocess
import tempfile
import time
from pathlib import Path

from playwright.sync_api import expect, sync_playwright
from smoke import CATALOG, Lab, ROOT, free_port


def main():
    scratch = ROOT / '_temp/gridironarr-lab'
    with tempfile.TemporaryDirectory() as work:
        folder = Path(work)
        lab = Lab(folder, free_port(), reuse_baseline=(scratch / 'baseline/sonarr.db').is_file())
        try:
            lab.start()
            library = folder / 'recordings'
            library.mkdir()
            root = lab.api('rootfolder', {'path': str(library)})
            lab.api('nflmeta/seasons/sync', {'rootFolderId': root['id'], 'qualityProfileId': lab.api('qualityprofile')[0]['id']})
            deadline = time.monotonic() + 60
            while True:
                seasons = lab.api('nflmeta/browse')
                if seasons and seasons[0]['totalGames']:
                    break
                assert time.monotonic() < deadline
                time.sleep(0.5)
            season = seasons[0]
            base = f'http://127.0.0.1:{lab.port}'
            with sync_playwright() as p:
                browser = p.chromium.launch()
                page = browser.new_page()
                page.goto(f"{base}/nflmeta/season/{season['year']}")
                button = page.get_by_role('button', name='Rescan season')
                expect(button).to_be_visible()
                expect(page.get_by_text('0 downloaded', exact=False).first).to_be_visible()
                video = library / json.loads(CATALOG.read_text())['games'][0]['filename']
                video.parent.mkdir(parents=True, exist_ok=True)
                subprocess.run(['ffmpeg', '-v', 'error', '-f', 'lavfi', '-i', 'color=size=1280x720:rate=1',
                                '-f', 'lavfi', '-i', 'anullsrc', '-t', '3', '-c:a', 'aac', '-c:v', 'libx264', '-threads', '2', str(video)], check=True)

                def scan(control, expected):
                    with page.expect_request(lambda r: r.method == 'POST' and r.url.endswith('/command')) as sent:
                        control.click()
                    assert sent.value.post_data_json == {'name': 'RescanSeries', **expected}
                    expect(page.get_by_text('Rescan finished.', exact=True)).to_be_visible(timeout=30000)

                # A rejected command must leave the scan available for retry.
                page.route('**/api/v3/command', lambda route: route.fulfill(status=503, json={}), times=1)
                button.click()
                expect(page.get_by_text('Could not start the rescan.', exact=False)).to_be_visible()
                expect(button).to_be_enabled()
                scan(button, {'seriesId': season['seriesId']})
                expect(page.get_by_text('1 downloaded', exact=False).first).to_be_visible()
                page.goto(base)
                expect(page.get_by_text('1 downloaded', exact=False).first).to_be_visible()
                video.unlink()
                scan(page.get_by_role('button', name='Rescan library'), {})
                expect(page.get_by_text('0 downloaded', exact=False).first).to_be_visible()
                assert lab.api('nflmeta/browse')[0]['monitoredGames'] == 0
                browser.close()
                print('Season and library rescans passed.')
        finally:
            lab.stop()


if __name__ == '__main__':
    main()
