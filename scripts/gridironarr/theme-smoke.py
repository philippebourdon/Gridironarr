"""Verify pack switching on an isolated, configured Gridironarr dev server."""
import sys
from playwright.sync_api import expect, sync_playwright

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(args=['--disable-gpu'])
    for width in (375, 1300):
        page = browser.new_page(viewport={'width': width, 'height': 860})
        writes = []
        page.on('request', lambda request: writes.append(request.method)
                if request.method != 'GET' and '/api/v3/config/ui' in request.url else None)
        page.goto(sys.argv[1].rstrip('/') + '/?themes')
        covers = page.locator('dialog button[aria-pressed]')
        expect(covers).to_have_count(12)
        expect(covers.first).to_be_visible()
        root = page.locator('html')
        initial = root.get_attribute('data-pack')
        names = [name.lower().replace(' ', '') for name in covers.all_text_contents()]
        assert len(set(names)) == len(names)
        covers.first.click()
        artworks = set()
        for name in names:
            expect(root).to_have_attribute('data-pack', name)
            artworks.add(root.evaluate("el => el.style.getPropertyValue('--packArt')"))
            page.get_by_label('Next theme').click()
        assert len(artworks) == 12 and all('svg' in art for art in artworks)
        expect(root).to_have_attribute('data-pack', names[0])
        page.get_by_label('Previous theme').click()
        expect(root).to_have_attribute('data-pack', names[-1])
        page.get_by_title('Browse theme packs').click()
        page.get_by_text('End preview').click()
        assert root.get_attribute('data-pack') == initial and not writes
        page.get_by_title('Browse theme packs').click()
        target = 1 if initial == names[0] else 0
        covers.nth(target).click()
        page.get_by_title('Browse theme packs').click()
        page.get_by_text('Open theme settings').click()
        expect(page).to_have_url(sys.argv[1].rstrip('/') + '/settings/themes')
        expect(page.get_by_role('heading', name='Themes', exact=True)).to_be_visible()
        expect(root).to_have_attribute('data-pack', names[target])
        save = page.get_by_role('button', name='Save theme')
        expect(save).to_be_enabled()
        page.get_by_role('button', name='Cancel').click()
        expect(save).to_be_disabled()
        assert root.get_attribute('data-pack') == initial and not writes
        page.close()
        print(f'{width}px, all 12 packs passed')
    browser.close()
