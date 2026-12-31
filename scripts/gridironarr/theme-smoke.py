"""Verify pack switching on an isolated, configured Gridironarr dev server."""
import sys
from playwright.sync_api import expect, sync_playwright

CONTRAST = '''el => {
  const css = getComputedStyle(el);
  const rgb = (value) => {
    const probe = document.createElement('i');
    probe.style.color = value;
    document.body.append(probe);
    const parts = getComputedStyle(probe).color.match(/[\\d.]+/g).slice(0, 3).map(Number);
    probe.remove();
    return parts;
  };
  const lum = (value) => {
    const [r, g, b] = rgb(value).map((v) => v / 255).map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
    return 0.2126 * r + 0.7152 * g + 0.0722 * b;
  };
  const ratio = (a, b) => {
    const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m);
    return (x + 0.05) / (y + 0.05);
  };
  const v = (name) => css.getPropertyValue('--' + name).trim();
  return {
    text: ratio(v('textColor'), v('cardBackgroundColor')),
    link: ratio(v('linkColor'), v('cardBackgroundColor')),
    button: ratio('#fff', v('primaryBackgroundColor'))
  };
}'''

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(args=['--disable-gpu'])
    for width in (375, 1300):
        page = browser.new_page(viewport={'width': width, 'height': 860})
        writes = []
        page.on('request', lambda request: writes.append(request.method)
                if request.method != 'GET' and '/api/v3/config/ui' in request.url else None)
        page.goto(sys.argv[1].rstrip('/') + '/?themes')
        covers = page.locator('dialog button[aria-pressed]')
        expect(covers).to_have_count(44)
        expect(covers.first).to_be_visible()
        root = page.locator('html')
        initial = root.get_attribute('data-pack')
        names = [cover.get_attribute('data-theme') for cover in covers.all()]
        assert len(set(names)) == len(names)
        covers.first.click()
        artworks = set()
        for name in names:
            expect(root).to_have_attribute('data-pack', name)
            artworks.add(root.evaluate("el => el.style.getPropertyValue('--packArt')"))
            ratios = root.evaluate(CONTRAST)
            assert ratios['text'] >= 7 and ratios['link'] >= 4.5 and ratios['button'] >= 4.5, (name, ratios)
            page.get_by_label('Next theme').click()
        assert len(artworks) == 44 and all('svg' in art for art in artworks)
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
        print(f'{width}px, all 44 packs passed')
    browser.close()
