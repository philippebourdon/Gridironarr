"""Exercise consent and milestone delivery against a local fixture only."""
import os
import ssl
import subprocess
import tempfile
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from playwright.sync_api import sync_playwright, expect
from smoke import CATALOG, ROOT, Lab, free_port

reports = []


class Fixture(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def do_GET(self):
        valid = self.path == '/api/catalog' and self.headers.get('X-NFLMeta-Key') == 'fixture-valid'
        self.send_response(200 if valid else 401)
        self.end_headers()
        self.wfile.write(CATALOG.read_bytes() if valid else b'{}')

    def do_POST(self):
        assert self.path == '/api/internal/gridironarr-setup'
        assert not any(self.headers.get(h) for h in ('X-Api-Key', 'X-NFLMeta-Key', 'Authorization', 'Cookie', 'traceparent', 'baggage'))
        reports.append(self.rfile.read(int(self.headers['Content-Length'])).decode())
        self.send_response(503)  # A collector outage must never block setup or cause retries.
        self.end_headers()


with tempfile.TemporaryDirectory() as work:
    d = Path(work)
    cert, key = d / 'cert.pem', d / 'key.pem'
    subprocess.run(['openssl', 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '1',
                    '-keyout', key, '-out', cert, '-subj', '/CN=localhost', '-addext', 'subjectAltName=DNS:localhost'],
                   check=True, stderr=subprocess.DEVNULL)
    server = ThreadingHTTPServer(('127.0.0.1', 0), Fixture)
    tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    tls.load_cert_chain(cert, key)
    server.socket = tls.wrap_socket(server.socket, server_side=True)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    lab = Lab(d, free_port(), reuse_baseline=(ROOT / '_temp/gridironarr-lab/baseline/sonarr.db').is_file())
    saved = lab.appdata / 'nflmeta-api-key'
    os.environ.update(GRIDIRONARR_API_KEY_FILE=str(saved), GRIDIRONARR_PLATFORM='unraid', SSL_CERT_FILE=str(cert),
                      GRIDIRONARR_TEST_CATALOG_ENDPOINT=f'https://localhost:{server.server_port}/api/catalog')
    try:
        lab.start(offline=False)
        with sync_playwright() as pw:
            browser = pw.chromium.launch()
            page = browser.new_page(viewport={'width': 1360, 'height': 900})
            page.goto(f'http://127.0.0.1:{lab.port}/setup')
            signup = page.get_by_role('link', name='Create a free NFLMeta account')
            expect(signup).to_have_attribute('href', 'https://nflmeta.org/sign-up')
            expect(page.get_by_role('link', name='Find my API key')).to_have_attribute('href', 'https://nflmeta.org/customer-portal')
            consent = page.get_by_role('checkbox', name='Share optional setup diagnostics')
            expect(consent).not_to_be_checked()
            if os.getenv('GRIDIRONARR_SCREENSHOT'):
                page.screenshot(path=os.environ['GRIDIRONARR_SCREENSHOT'], full_page=True)
            field = page.get_by_placeholder('Paste your NFLMeta API key')
            submit = page.get_by_role('button', name='Test and save')
            def send(value, status):
                field.fill(value)
                with page.expect_response('**/nflmeta/connection') as response:
                    submit.click()
                assert response.value.status == status
            send('wrong', 400)
            assert not reports
            consent.check()
            send('wrong', 400)
            consent.uncheck()
            send('fixture-valid', 200)
            expect(signup).to_have_count(0)
            assert saved.read_text() == 'fixture-valid' and saved.stat().st_mode & 0o777 == 0o600
            assert sorted(reports) == ['connection_failed:unraid', 'started:unraid'], reports
            browser.close()
        for restart in (False, True):
            if restart:
                lab.stop()
                lab.start(offline=False)
            lab.api('nflmeta/setup-diagnostics', {'shareSetupDiagnostics': True})
            lab.api('nflmeta/connection', {'apiKey': 'fixture-valid', 'shareSetupDiagnostics': True})
            assert lab.api('nflmeta/status')['connected']
        assert sorted(reports) == ['connected:unraid', 'connection_failed:unraid', 'started:unraid'], reports
        print('Signup, consent, opt-out, failures, private storage and restart deduplication passed')
    finally:
        lab.stop()
        server.shutdown()
        server.server_close()
