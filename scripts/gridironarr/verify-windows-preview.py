"""Validate the packaged Windows icons and the numbered portable profile."""
import re
import struct
import sys
import zipfile
from pathlib import Path


def verify(archive):
    number = "6" if re.fullmatch(r"Gridironarr-0[.]1[.][3-9]-win-x64[.]zip", archive.name) else re.search(r"-preview([1-9][0-9]*)[.]zip$", archive.name).group(1)
    with zipfile.ZipFile(archive) as package:
        assert package.testzip() is None
        assert len(package.namelist()) == len(set(package.namelist()))
        launcher = package.read('Gridironarr/Start Gridironarr.cmd').decode()
        assert f'set "GRIDIRONARR_PREVIEW={number}"' in launcher
        assert r'set "GRIDIRONARR_DATA=%LOCALAPPDATA%\GridironarrPreview-%GRIDIRONARR_PREVIEW%"' in launcher
        assert r'set "GRIDIRONARR_API_KEY_FILE=%GRIDIRONARR_DATA%\nflmeta-api-key"' in launcher
        assert '/data="%GRIDIRONARR_DATA%"' in launcher
        assert not any(Path(n).name.lower() in {'config.xml', 'nflmeta-api-key', 'web-port.txt'}
                       or n.lower().endswith('.db') for n in package.namelist())

        ico = package.read('Gridironarr/UI/Content/Images/Icons/favicon.ico')
        assert ico == (Path(__file__).resolve().parents[2] / 'frontend/src/Content/Images/Icons/favicon.ico').read_bytes()
        app = package.read('Gridironarr/Gridironarr.exe')
        dll = package.read('Gridironarr/Gridironarr.dll')
        assert b'get_Gridironarr' in dll and b'NzbDrone.Properties.Resources.resources' in dll
        assert ico in dll, 'Embedded tray icon does not match the Gridironarr icon'
        sizes = set()
        for index in range(struct.unpack_from('<H', ico, 4)[0]):
            width, height, size, offset = struct.unpack_from('<BB6xII', ico, 6 + 16 * index)
            assert width == height and size and ico[offset:offset + size] in app
            sizes.add(width)
        assert {16, 32}.issubset(sizes)
        print('Verified preview', number, 'profile, tray icon, executable sizes', sorted(sizes))


if __name__ == '__main__':
    verify(Path(sys.argv[1]))
