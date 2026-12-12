#!/usr/bin/env python3
"""Verify local account rotation and a clean SQLite restore with disposable data."""
import os
import secrets
import tempfile
import zipfile
from pathlib import Path
from urllib.parse import urlencode
from urllib.request import HTTPCookieProcessor, build_opener
from smoke import Lab, ROOT, free_port


def main():
    with tempfile.TemporaryDirectory(dir=ROOT / '_temp/gridironarr-lab') as work:
        folder = Path(work)
        lab = Lab(folder, free_port(), reuse_baseline=(ROOT / '_temp/gridironarr-lab/baseline/sonarr.db').is_file())
        config = lab.appdata / 'config.xml'
        config.write_text(config.read_text().replace('External', 'Forms'))
        password_file = lab.appdata / 'initial-admin-password'
        base = f'http://127.0.0.1:{lab.port}'

        def sign_in(password):
            browser = build_opener(HTTPCookieProcessor())
            with browser.open(base + '/login', urlencode(dict(username='admin', password=password)).encode(), timeout=20) as response:
                return response.url == base + '/'

        try:
            lab.start()
            with build_opener().open(base + '/', timeout=20) as response:
                assert response.url.startswith(base + '/login')
            assert password_file.is_file()
            assert os.name == 'nt' or password_file.stat().st_mode & 0o777 == 0o600
            initial = password_file.read_text()
            assert sign_in(initial)
            password = secrets.token_hex(24)
            host = lab.api('config/host')
            host.update(password=password, passwordConfirmation=password)
            lab.api('config/host/1', host, 'PUT')
            assert not password_file.exists()
            assert sign_in(password) and not sign_in(initial)
            library = folder / 'recordings'
            library.mkdir()
            root = lab.api('rootfolder', {'path': str(library)})
            selection = {'rootFolderId': root['id'], 'qualityProfileId': lab.api('qualityprofile')[0]['id']}
            lab.api('nflmeta/seasons/sync', selection)
            assert len(lab.api('series')) == 1
            lab.command('Backup')
            lab.stop()
            backup = next(lab.appdata.rglob('sonarr_backup_*.zip'))
            restored = folder / 'restore'
            restored.mkdir()
            with zipfile.ZipFile(backup) as archive:
                assert 'nflmeta-api-key' not in archive.namelist()
                for name in ['config.xml', 'sonarr.db']:
                    archive.extract(name, restored)
            lab.appdata = restored
            lab.start()
            assert sign_in(password)
            assert not (restored / 'initial-admin-password').exists()
            assert lab.api('nflmeta/storage')['root'] == str(library)
            assert lab.api('nflmeta/seasons/sync', {})['added'] == []
            assert len(lab.api('series')) == 1
            print('Login, password rotation, SQLite backup, clean restore and repeat season sync passed.')
        finally:
            lab.stop()
            lab.log.close()


if __name__ == '__main__':
    main()
