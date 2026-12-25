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
    mode = ['valid']
    api_key = 'private-api-test-secret'

    class Handler(http.server.BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def do_GET(self):
            requests.append(self.path)
            if self.path == '/api/catalog' and mode[0] == 'valid' and self.headers.get('X-NFLMeta-Key') == api_key:
                self.send_response(200)
                body = json.dumps(catalog).encode()
            elif mode[0] == 'redirect':
                self.send_response(302)
                self.send_header('Location', '/must-not-follow')
                body = b''
            elif mode[0] == 'limited':
                self.send_response(429)
                body = b'private-response-rate-limit'
            elif mode[0] == 'invalid':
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
    lab = Lab(directory, free_port(), reuse_baseline=(ROOT / '_temp/gridironarr-lab/baseline/sonarr.db').is_file())
    provider_file = lab.appdata / 'nflmeta-api-key'
    os.environ['GRIDIRONARR_API_KEY_FILE'] = str(provider_file)
    os.environ['SSL_CERT_FILE'] = str(cert)
    os.environ['GRIDIRONARR_TEST_CATALOG_ENDPOINT'] = f'https://localhost:{server.server_port}/api/catalog'
    try:
        lab.start(offline=False)
        assert not lab.api('nflmeta/status')['connected'], 'Must not fall back to the bundled fixture'
        lab.api('nflmeta/connection', {'apiKey': api_key})
        assert provider_file.read_text() == api_key
        assert provider_file.stat().st_mode & 0o777 == 0o600
        assert not lab.api('series') and not lab.api('rootfolder')
        status = lab.api('nflmeta/status')
        assert status['connected'] and status['gameCount'] == 2 and status['seasonCount'] == 2
        assert api_key not in json.dumps(status)
        assert status['hasApiKey']
        count = len(requests)
        for _ in range(3):
            assert lab.api('nflmeta/status')['gameCount'] == 2
        assert len(requests) == count, 'Status did not reuse the short-lived validated cache'
        try:
            lab.api('series/lookup?term=Steelers')
            raise AssertionError('Series lookup is still available')
        except RuntimeError as exc:
            assert 'HTTP 404' in str(exc) or 'HTTP 405' in str(exc), str(exc)
        for suffix, expected in [('redirect', 'HTTP 302'), ('invalid', 'invalid catalogue'),
                                 ('denied', 'denied access'), ('limited', 'limiting requests')]:
            mode[0] = suffix
            try:
                lab.api('nflmeta/connection', {'apiKey': 'invalid-api-key'})
                raise AssertionError('Invalid provider was saved')
            except RuntimeError as exc:
                assert 'HTTP 400' in str(exc)
                assert expected in str(exc), str(exc)
                assert 'private-response' not in str(exc) and 'invalid-api-key' not in str(exc)
            assert provider_file.read_text() == api_key
        mode[0] = 'valid'
        lab.api('nflmeta/connection', {'apiKey': ''})
        assert '/must-not-follow' not in requests
        lab.stop()
        lab.start(offline=False)
        assert lab.api('nflmeta/status')['gameCount'] == 2
        assert api_key not in directory.joinpath('application.log').read_text()
        print('HTTPS fixture passed: connection, cache, no series lookup, redirect refusal, invalid response, authentication and rate-limit diagnostics, restart, secret-free logs.')
        print('This verifies transport against a local fixture, not access to the real NFLMeta service.')
    finally:
        lab.stop()
        server.shutdown()


if __name__ == '__main__':
    main()
