#!/usr/bin/env python3
"""Fetch an NFLMeta provider catalogue without logging the token-bearing URL."""
import json
import os
from pathlib import Path
import sys
import urllib.error
import urllib.parse
import urllib.request


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def main():
    if len(sys.argv) != 2:
        raise SystemExit('Usage: GRIDIRONARR_PROVIDER_URL=<private provider base URL> fetch-catalog.py <new output.json>')
    base = os.environ.get('GRIDIRONARR_PROVIDER_URL', '')
    parsed = urllib.parse.urlsplit(base)
    if parsed.scheme != 'https' or not parsed.hostname or parsed.query or parsed.fragment or parsed.username:
        raise SystemExit('Set GRIDIRONARR_PROVIDER_URL to the HTTPS provider base URL from NFLMeta setup.')
    try:
        request = urllib.request.Request(base.rstrip('/') + '/catalog', headers={'Accept': 'application/json', 'User-Agent': 'Gridironarr/0.1'})
        with urllib.request.build_opener(NoRedirect).open(request, timeout=30) as response:
            catalog = json.load(response)
    except urllib.error.HTTPError as exc:
        raise SystemExit(f'Provider catalogue request failed (HTTP {exc.code}); existing snapshots were not changed.') from None
    except Exception:
        raise SystemExit('Provider catalogue request failed; existing snapshots were not changed.') from None
    if not isinstance(catalog, dict) or not isinstance(catalog.get('games'), list) or not catalog['games']:
        raise SystemExit('Provider returned an invalid or empty catalogue.')
    # Exclusive creation protects previous known-good snapshots. The application
    # performs the full identity, slot, date, and filename validation when reading.
    output = Path(sys.argv[1])
    with output.open('x') as target:
        json.dump(catalog, target, indent=2)
        target.write('\n')
    print(f'Saved {len(catalog["games"])} provider catalogue entries.')


if __name__ == '__main__':
    main()
