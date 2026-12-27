#!/usr/bin/env python3
"""Build the HTML install guide from docs/install/*.md.

Output: docs/install/html/*.html, sharing docs/install/images and assets.
Suitable for GitHub Pages (serve the repository's /docs folder) or opening the
files locally. Requires python-markdown 3.x (pip install markdown).

--site DIR writes a self-contained copy (pages, images/ and assets/ side by
side) for hosting elsewhere, for example NFLMeta's /gridironarr/install/.
--noindex adds a robots noindex tag."""
import argparse
import html
import json
import re
import shutil
from pathlib import Path

import markdown

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'docs/install'
OUT = SRC / 'html'

DESCRIPTIONS = {
    'index': 'Install Gridironarr for your NFL library. Choose Docker, Unraid Community Applications or Windows and check your NFLMeta, indexer and download client requirements.',
    'folders': 'Map downloads, configuration and NFL library folders for Gridironarr. Compare host paths and container paths before importing your first game.',
    'unraid': 'Install Gridironarr from the Apps tab in Unraid. Configure the Docker image, web port, user permissions and shared paths for your NFL games.',
    'docker': 'Run Gridironarr with Docker Compose on Linux x64. Copy the Compose example and configure your volumes, permissions and web port.',
    'windows': 'Download and verify the Gridironarr Windows x64 build. Extract the portable ZIP, choose your port and start the setup wizard.',
    'download-clients': 'Connect SABnzbd or NZBGet to Gridironarr. Set up a dedicated category and make completed games accessible for import.',
    'setup-wizard': 'Walk through the Gridironarr setup wizard with screenshots. Connect your NFLMeta key, download client, indexer and library.',
    'after-setup': 'Follow teams and pick NFL games in Gridironarr. Learn how to search for a matchup and check that it reaches your library.',
    'plex': 'Set up NFLMeta for Plex with Gridironarr. Check your Plex version, game filenames and library settings for NFL artwork and metadata.',
    'troubleshooting': 'Diagnose Gridironarr connection, search and game import problems. Check download folders and permissions before retrying.',
    'maintenance': 'Maintain Gridironarr after setup. Learn how to back up your configuration, update the application and uninstall it safely.',
}


def hosted_metadata(out, title):
    base = 'https://nflmeta.org'
    guide = base + '/gridironarr/install/'
    image = base + '/brand/gridironarr-social/guide.png'
    description = DESCRIPTIONS[Path(out).stem]
    heading = title + ' · Gridironarr install guide'
    crumbs = [('Home', base), ('Gridironarr', base + '/gridironarr'), ('Install guide', guide + 'index.html')]
    if out != 'index.html':
        crumbs.append((title, guide + out))
    schema = {'@context': 'https://schema.org', '@type': 'BreadcrumbList',
              'itemListElement': [{'@type': 'ListItem', 'position': i, 'name': name, 'item': url}
                                  for i, (name, url) in enumerate(crumbs, 1)]}
    tags = {'description': description, 'og:type': 'article', 'og:site_name': 'NFLMeta',
            'og:url': guide + out, 'og:title': heading, 'og:description': description, 'og:image': image,
            'twitter:card': 'summary_large_image', 'twitter:title': heading,
            'twitter:description': description, 'twitter:image': image}
    lines = [f'<link rel="canonical" href="{guide}{out}">']
    for key, value in tags.items():
        attr = 'property' if key.startswith('og:') else 'name'
        lines.append(f'<meta {attr}="{key}" content="{html.escape(value)}">')
    lines.append(f'<script type="application/ld+json">{json.dumps(schema)}</script>')
    return '\n'.join(lines) + '\n'


PAGES = [
    ('README.md', 'index.html', 'Overview'),
    ('folders.md', 'folders.html', 'How the folders fit together'),
    ('unraid.md', 'unraid.html', 'Unraid'),
    ('docker.md', 'docker.html', 'Install with Docker Compose'),
    ('windows.md', 'windows.html', 'Install on Windows'),
    ('download-clients.md', 'download-clients.html', 'Set up the download client'),
    ('setup-wizard.md', 'setup-wizard.html', 'First run and setup wizard'),
    ('after-setup.md', 'after-setup.html', 'After setup'),
    ('plex.md', 'plex.html', 'Use NFLMeta for Plex'),
    ('troubleshooting.md', 'troubleshooting.html', 'Troubleshooting'),
    ('maintenance.md', 'maintenance.html', 'Update, back up and uninstall'),
]
LINKS = {src: out for src, out, _ in PAGES}

CSS = """
:root{--bg:#f5f7fa;--panel:#fff;--text:#1f2933;--muted:#52606d;--border:#dde3ea;--accent:#0a7d4f;--accent-soft:#e6f4ee;--side:#14231c;--code:#f0f3f6}
*{box-sizing:border-box}
html{scroll-padding-top:16px}
body{margin:0;font:16px/1.65 -apple-system,BlinkMacSystemFont,"Segoe UI",Roboto,Helvetica,Arial,sans-serif;color:var(--text);background:var(--bg)}
a{color:var(--accent)}
.layout{display:flex;min-height:100vh}
nav.side{width:280px;flex:none;background:var(--side);color:#e4ebe7;padding:24px 18px;position:sticky;top:0;height:100vh;overflow:auto}
nav.side img{width:190px;display:block;margin:0 0 6px 6px}
nav.side .tag{font-size:13px;color:#9fb5aa;margin:0 0 22px 8px}
blockquote{margin:20px 0;padding:14px 18px;background:var(--accent-soft);border-left:4px solid var(--accent);border-radius:6px}blockquote p{margin:0}
nav.side ol{list-style:none;margin:0;padding:0;counter-reset:p}
nav.side li a{display:block;padding:8px 10px;border-radius:6px;color:#e4ebe7;text-decoration:none;font-size:15px}
nav.side li a:hover{background:rgba(255,255,255,.08)}
nav.side li a.on{background:var(--accent);color:#fff}
nav.side .toc{margin:4px 0 8px 14px;border-left:1px solid rgba(255,255,255,.15)}
nav.side .home{margin:22px 0 0 8px;font-size:14px}nav.side .home a{color:#9fe0bf;text-decoration:none}
nav.side .toc a{font-size:13.5px;padding:4px 10px;color:#b9cbc2}
main{flex:1;min-width:0;padding:40px 48px 80px}
article{max-width:920px;margin:0 auto;background:var(--panel);border:1px solid var(--border);border-radius:12px;padding:36px 44px}
h1{font-size:32px;line-height:1.25;margin:0 0 18px}
h2{font-size:24px;margin:40px 0 12px;padding-top:12px;border-top:1px solid var(--border)}
h3{font-size:19px;margin:28px 0 8px}
p,ul,ol{margin:0 0 14px}
li{margin:4px 0}
code{font:14px/1.5 ui-monospace,SFMono-Regular,Consolas,"Liberation Mono",monospace;background:var(--code);padding:1px 5px;border-radius:4px}
pre{background:#14231c;color:#e4ebe7;padding:14px 16px;border-radius:8px;overflow:auto}
pre code{background:none;padding:0;color:inherit}
table{border-collapse:collapse;width:100%;margin:0 0 18px;font-size:15px;display:block;overflow-x:auto}
th,td{border:1px solid var(--border);padding:8px 10px;text-align:left;vertical-align:top}
th{background:var(--accent-soft)}
figure{margin:18px 0 24px}
figure img{max-width:100%;height:auto;border:1px solid var(--border);border-radius:8px;box-shadow:0 2px 10px rgba(16,42,30,.08);cursor:zoom-in;display:block}
figcaption{font-size:14px;color:var(--muted);margin-top:8px}
.pager{display:flex;justify-content:space-between;gap:16px;margin-top:40px;padding-top:20px;border-top:1px solid var(--border)}
.pager a{text-decoration:none;font-weight:600}
.edit{font-size:13px;color:var(--muted);margin-top:24px}
.zoom{position:fixed;inset:0;background:rgba(10,20,15,.85);display:none;align-items:center;justify-content:center;z-index:9;cursor:zoom-out;padding:24px}
.zoom img{max-width:100%;max-height:100%;border-radius:6px}
.zoom.on{display:flex}
input[type=checkbox]{margin-right:6px}
@media (max-width:900px){.layout{display:block}nav.side{position:static;width:auto;height:auto}main{padding:16px}article{padding:22px 18px}}
"""

ZOOM_JS = """
<div class="zoom" id="zoom"><img alt=""></div>
<script>
const z=document.getElementById('zoom');
document.querySelectorAll('figure img').forEach(i=>i.addEventListener('click',()=>{z.querySelector('img').src=i.src;z.querySelector('img').alt=i.alt;z.classList.add('on');}));
z.addEventListener('click',()=>z.classList.remove('on'));
document.addEventListener('keydown',e=>{if(e.key==='Escape')z.classList.remove('on');});
</script>
"""


PREFIX = '../'
SOURCE_LINKS = True
ROBOTS = ''
HOME = ''


def rewrite_links(text):
    def repl(match):
        target = match.group(2)
        page, _, anchor = target.partition('#')
        if page in LINKS:
            return f'{match.group(1)}({LINKS[page]}{"#" + anchor if anchor else ""})'
        if page.startswith('images/'):
            return f'{match.group(1)}({PREFIX}{target})'
        if page.startswith('../'):
            # Other repository docs: link to GitHub.
            return f'{match.group(1)}(https://github.com/philippebourdon/Gridironarr/blob/gridironarr/docs/install/{target})'
        return match.group(0)
    return re.sub(r'(!?\[[^\]]*\])\(([^)\s]+)\)', repl, text)


def indent_lists(text):
    # GitHub accepts 2-3 space list nesting; python-markdown needs 4.
    out, fenced = [], False
    for line in text.split('\n'):
        if line.lstrip().startswith('```'):
            fenced = not fenced
            out.append(line)
            continue
        if not fenced and re.match(r'^ {2,3}\S', line):
            line = '    ' + line.lstrip()
        out.append(line)
    return '\n'.join(out)


def task_lists(body):
    body = body.replace('<li>[ ] ', '<li><input type="checkbox" disabled> ')
    return body.replace('<li>[x] ', '<li><input type="checkbox" checked disabled> ')


def figures(body):
    # A paragraph that only holds an image becomes a figure with its alt text as caption.
    def repl(match):
        img = match.group(1)
        alt = re.search(r'alt="([^"]*)"', img)
        caption = f'<figcaption>{alt.group(1)}</figcaption>' if alt else ''
        img = img.replace('<img ', '<img loading="lazy" ')
        return f'<figure>{img}{caption}</figure>'
    return re.sub(r'<p>(<img [^>]+>)</p>', repl, body)


def main():
    global OUT, PREFIX, SOURCE_LINKS, ROBOTS, HOME
    parser = argparse.ArgumentParser()
    parser.add_argument('--site', type=Path, help='write a self-contained copy to this folder')
    parser.add_argument('--noindex', action='store_true')
    parser.add_argument('--home-url', help='link back to the hosting site, for example /gridironarr')
    parser.add_argument('--home-label', default='Back to the site')
    args = parser.parse_args()
    if args.site:
        OUT, PREFIX, SOURCE_LINKS = args.site.resolve(), '', False
        OUT.mkdir(parents=True, exist_ok=True)
        for sub in ('images', 'assets'):
            shutil.rmtree(OUT / sub, ignore_errors=True)
            shutil.copytree(SRC / sub, OUT / sub)
    icons = f'<link rel="icon" href="{PREFIX}assets/favicon.png">'
    # The NFLMeta-hosted guide lives outside the Next.js layout.
    if args.site and args.home_url == '/gridironarr':
        icons = ('<link rel="icon" type="image/png" href="/icon.png">\n'
                 '<link rel="apple-touch-icon" href="/apple-icon.png">\n'
                 '<script defer src="/gridironarr/guide-metrics.js"></script>')
        (OUT / 'assets' / 'favicon.png').unlink(missing_ok=True)
    if args.noindex:
        ROBOTS = '<meta name="robots" content="noindex">\n'
    if args.home_url:
        HOME = f'<p class="home"><a href="{html.escape(args.home_url)}">← {html.escape(args.home_label)}</a></p>'
    OUT.mkdir(exist_ok=True)
    for index, (src, out, title) in enumerate(PAGES):
        md = markdown.Markdown(extensions=['tables', 'fenced_code', 'toc', 'attr_list', 'sane_lists'],
                               extension_configs={'toc': {'toc_depth': '2'}})
        body = md.convert(indent_lists(rewrite_links((SRC / src).read_text())))
        body = figures(task_lists(body))
        nav = []
        for s, o, t in PAGES:
            on = ' class="on"' if o == out else ''
            nav.append(f'<li><a href="{o}"{on}>{html.escape(t)}</a>')
            if o == out:
                heads = [(tok['id'], tok['name']) for tok in md.toc_tokens[0]['children']] if md.toc_tokens else []
                if heads:
                    nav.append('<div class="toc">' + ''.join(f'<a href="#{i}">{html.escape(n)}</a>' for i, n in heads) + '</div>')
            nav.append('</li>')
        prev = PAGES[index - 1] if index > 0 else None
        nxt = PAGES[index + 1] if index + 1 < len(PAGES) else None
        pager = '<div class="pager">'
        pager += f'<a href="{prev[1]}">← {html.escape(prev[2])}</a>' if prev else '<span></span>'
        pager += f'<a href="{nxt[1]}">{html.escape(nxt[2])} →</a>' if nxt else '<span></span>'
        pager += '</div>'
        source = (f'<p class="edit">Source: <a href="https://github.com/philippebourdon/Gridironarr/blob/gridironarr/docs/install/{src}">'
                  f'docs/install/{src}</a></p>') if SOURCE_LINKS else ''
        page = f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(title)} · Gridironarr install guide</title>
{hosted_metadata(out, title) if args.site and args.home_url == '/gridironarr' else ''}{ROBOTS}{icons}
<style>{CSS}</style>
</head>
<body>
<div class="layout">
<nav class="side">
<a href="index.html"><img src="{PREFIX}assets/logo-white.png" alt="Gridironarr"></a>
<p class="tag">Install guide</p>
<ol>{''.join(nav)}</ol>
{HOME}
</nav>
<main><article>
{body}
{pager}
{source}
</article></main>
</div>
{ZOOM_JS}
</body>
</html>
"""
        (OUT / out).write_text(page)
        print('wrote', OUT / out)


if __name__ == '__main__':
    main()
