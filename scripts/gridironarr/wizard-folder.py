#!/usr/bin/env python3
"""Browser check: setup flags a download folder Gridironarr cannot see and
fixes it with a remote path mapping. Regression for the RemotePathMappingCheck
error that appeared only after setup. Needs Python Playwright with Chromium."""
import tempfile, threading
from pathlib import Path
from http.server import ThreadingHTTPServer
from playwright.sync_api import sync_playwright, expect
import smoke
from smoke import Lab, ROOT, free_port, configure_provider

with tempfile.TemporaryDirectory(dir=ROOT / '_temp/gridironarr-lab') as work:
    d = Path(work); downloads = d / 'downloads'; downloads.mkdir()
    fx = ThreadingHTTPServer(('127.0.0.1', 0), smoke.Fixture)
    fx.state = dict(downloads=downloads, video=downloads, video_size=0, submitted=0, complete=False, calls=[], queries=[], scans=[], complete_dir='/Complete')
    threading.Thread(target=fx.serve_forever, daemon=True).start()
    lab = Lab(d, free_port(), reuse_baseline=(ROOT / '_temp/gridironarr-lab/baseline/sonarr.db').is_file())
    try:
        lab.start()
        configure_provider(lab, 'downloadclient', 'Sabnzbd', {'host': '127.0.0.1', 'port': fx.server_port, 'apiKey': 'fixture-key', 'tvCategory': 'gridironarr'}, enable=True)
        with sync_playwright() as p:
            b = p.chromium.launch(); page = b.new_page(viewport={'width': 1280, 'height': 1100})
            page.goto(f'http://127.0.0.1:{lab.port}/setup')
            page.get_by_role('button', name='Download client').first.click()
            expect(page.get_by_label('Local finished downloads folder')).to_be_visible(timeout=15000)
            assert page.get_by_role('button', name='Next').count() == 0, 'Step must not be complete with an unseen folder'
            page.screenshot(path=str(ROOT / '_temp/ga-audit/wizard-folder-missing.png'), full_page=True)
            page.get_by_placeholder('/downloads/complete/gridironarr').fill(str(downloads))
            page.get_by_role('button', name='Use this folder').click()
            expect(page.get_by_text('Add your Usenet indexers')).to_be_visible(timeout=15000)
            page.screenshot(path=str(ROOT / '_temp/ga-audit/wizard-folder-ok.png'), full_page=True)
            mappings = lab.api('remotepathmapping')
            assert [(m['remotePath'], m['localPath']) for m in mappings] == [('/Complete/', str(downloads) + '/')], mappings
            # Health checks rerun asynchronously after the mapping is saved.
            for _ in range(40):
                stale = [h for h in lab.api('health') if h['source'] == 'RemotePathMappingCheck']
                if not stale:
                    break
                page.wait_for_timeout(500)
            assert not stale, stale
            # Returning to setup shows the saved client instead of defaults, and
            # saving again keeps the saved API key.
            page.reload(); page.get_by_role('button', name='Download client').first.click()
            expect(page.get_by_placeholder('192.168.1.10').first).to_have_value('127.0.0.1', timeout=15000)
            page.get_by_role('button', name='Test and save').click()
            expect(page.get_by_text('Add your Usenet indexers')).to_be_visible(timeout=15000)
            saved = lab.api('downloadclient')
            assert len(saved) == 1, saved
            fields = {f['name']: f.get('value') for f in saved[0]['fields']}
            assert fields['port'] == fx.server_port and fields['tvCategory'] == 'gridironarr' and fields['apiKey'] == '********', fields
            print('Setup reports an unseen download folder and the mapping fixes it.')
            b.close()
    finally:
        lab.stop(); lab.log.close()
