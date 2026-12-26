"""Exercise an isolated first-run instance on a disposable internal Docker network."""
import ipaddress
import secrets
import sys
from playwright.sync_api import sync_playwright, expect

ip = ipaddress.ip_address(sys.argv[1])
if ip not in ipaddress.ip_network('172.16.0.0/12') or sys.argv[2:] != ['--disposable']:
    raise SystemExit('Use an isolated disposable Docker test instance.')

base = f'http://{ip}:9191'
with sync_playwright() as pw:
    browser = pw.chromium.launch(args=['--no-proxy-server'])
    page = browser.new_page()
    assert page.request.get(base + '/login/owner').json()['needsOwner'] is True
    for status, body in [(503, 'unavailable'), (200, '{}'), (200, 'bad json')]:
        page.route('**/login/owner', lambda route: route.fulfill(status=status, body=body), times=1)
        page.goto(base)
        expect(page.locator('#retry-owner')).to_be_visible()
        expect(page.locator('form:visible')).to_have_count(0)
    page.locator('#retry-owner').click()
    expect(page.locator('#create-owner-form')).to_be_visible()
    expect(page.locator('#sign-in-form')).to_be_hidden()
    form = page.locator('#create-owner-form')
    password = secrets.token_hex(16)
    form.get_by_placeholder('Choose a username').fill('local-test')
    form.get_by_placeholder('Create a password').fill(password)
    form.get_by_placeholder('Repeat your new password').fill(password)
    form.get_by_role('button').click()
    page.wait_for_url(base + '/setup', timeout=12000)
    assert page.request.get(base + '/login/owner').json()['needsOwner'] is False
    new = browser.new_page()
    new.goto(base)
    expect(new.locator('#sign-in-form')).to_be_visible()
    expect(new.locator('#create-owner-form')).to_be_hidden()
    new.locator('#sign-in-form input[name=username]').fill('local-test')
    new.locator('#sign-in-form input[name=password]').fill(password)
    new.locator('#sign-in-form button').click()
    new.wait_for_url(lambda url: '/login' not in url, timeout=12000)
    response = new.goto(base + '/setup')
    assert response.ok and new.url == base + '/setup'
    expect(new.get_by_role('button', name='Download client').first).to_be_visible(timeout=12000)
    browser.close()
    print('PASS failed status, malformed responses, retry, first owner, setup and existing login')
