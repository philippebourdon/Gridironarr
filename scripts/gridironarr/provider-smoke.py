#!/usr/bin/env python3
"""Exercise the provider HTTP client against a private HTTPS test server, not NFLMeta."""
import http.server
import json
import os
from pathlib import Path
import ssl
import subprocess
import tempfile
import threading
import urllib.parse
from smoke import CATALOG, ROOT, Lab, free_port


def main():
    directory = Path(tempfile.mkdtemp(prefix='provider-', dir=ROOT / '_temp/gridironarr-lab'))
    cert, key = directory / 'cert.pem', directory / 'key.pem'
    subprocess.run(['openssl', 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '1',
                    '-keyout', str(key), '-out', str(cert), '-subj', '/CN=localhost',
                    '-addext', 'subjectAltName=DNS:localhost'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    catalog = json.loads(CATALOG.read_text())
    other = dict(catalog['games'][0])
    other.update(key='game-reg-477', year=2024, date='2024-12-07', filename=other['filename'].replace('2025', '2024'))
    catalog['games'].append(other)
    requests = []

    class Handler(http.server.BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def do_GET(self):
            requests.append(self.path)
            if self.path == '/p/test-secret/catalog':
                self.send_response(200)
                body = json.dumps(catalog).encode()
            elif self.path == '/p/redirect/catalog':
                self.send_response(302)
                self.send_header('Location', '/must-not-follow')
                body = b''
            elif self.path == '/p/invalid/catalog':
                self.send_response(200)
                body = b'private-response-not-json'
            else:
                self.send_response(401)
                body = b'private-response-denied'
            self.send_header('Content-Type', 'application/json')
            self.end_headers()
            self.wfile.write(body)

    server = http.server.ThreadingHTTPServer(('127.0.0.1', 0), Handler)
    tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    tls.load_cert_chain(cert, key)
    server.socket = tls.wrap_socket(server.socket, server_side=True)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    lab = Lab(directory, free_port(), reuse_baseline=True)
    provider_file = lab.appdata / 'nflmeta-provider-url'
    os.environ['GRIDIRONARR_PROVIDER_URL_FILE'] = str(provider_file)
    os.environ['SSL_CERT_FILE'] = str(cert)
    provider = f'https://localhost:{server.server_port}/p/test-secret'
    try:
        lab.start()
        assert not lab.api('nflmeta/status')['connected'], 'Must not fall back to the bundled fixture'
        lab.api('nflmeta/connection', {'providerUrl': provider})
        assert provider_file.read_text() == provider
        status = lab.api('nflmeta/status')
        assert status['connected'] and status['gameCount'] == 2 and status['seasonCount'] == 2
        count = len(requests)
        for term, expected in [('2025', [-2025]), ('Steelers', [-2025, -2024]), ('PIT 2024', [-2024]), ('Breaking Bad', []), ('tvdb:75978', [])]:
            result = lab.api('series/lookup?term=' + urllib.parse.quote(term))
            assert [s['tvdbId'] for s in result] == expected, term
        assert len(requests) == count, 'Search did not reuse the short-lived validated cache'
        for suffix in ['redirect', 'invalid', 'denied']:
            try:
                lab.api('nflmeta/connection', {'providerUrl': f'https://localhost:{server.server_port}/p/{suffix}'})
                raise AssertionError('Invalid provider was saved')
            except RuntimeError as exc:
                assert 'HTTP 400' in str(exc)
                assert 'private-response' not in str(exc)
            assert provider_file.read_text() == provider
        assert '/must-not-follow' not in requests
        lab.stop()
        lab.start()
        assert lab.api('nflmeta/status')['gameCount'] == 2
        assert 'test-secret' not in directory.joinpath('application.log').read_text()
        print('HTTPS fixture passed: connection, season/team search, cache, redirect refusal, invalid/auth failure preservation, restart, secret-free logs.')
        print('This verifies transport against a local fixture, not access to the real NFLMeta service.')
    finally:
        lab.stop()
        server.shutdown()


if __name__ == '__main__':
    main()
