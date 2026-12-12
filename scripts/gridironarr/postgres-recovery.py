#!/usr/bin/env python3
"""Exercise the application against a disposable, loopback-only PostgreSQL cluster."""
import os
from pathlib import Path
import subprocess
import tempfile

from smoke import Lab, ROOT, free_port


def main():
    if not Path('/.dockerenv').exists() or os.environ.get('GRIDIRONARR_DISPOSABLE_LAB') != '1':
        raise RuntimeError('Run with docker-reliability.sh')
    with tempfile.TemporaryDirectory(dir=ROOT / '_temp/gridironarr-lab') as work:
        folder = Path(work)
        cluster = folder / 'pgdata'
        port = free_port()
        env = dict(os.environ, PGHOST='127.0.0.1', PGPORT=str(port), PGUSER='fixture')

        def pg(*args):
            subprocess.run(args, env=env, check=True, stdout=subprocess.DEVNULL)

        pg('initdb', '-D', cluster, '-U', 'fixture', '-A', 'trust', '--no-locale', '-E', 'UTF8')
        pg('pg_ctl', '-D', cluster, '-l', folder / 'pg.log', '-o', f'-k {folder} -h 127.0.0.1 -p {port}', '-w', 'start')
        lab = Lab(folder, free_port())
        try:
            config = lab.appdata / 'config.xml'
            template = config.read_text().replace('</Config>', f'''
                <PostgresHost>127.0.0.1</PostgresHost><PostgresUser>fixture</PostgresUser>
                <PostgresPort>{port}</PostgresPort><PostgresMainDb>main_$suffix</PostgresMainDb>
                <PostgresLogDb>logs_$suffix</PostgresLogDb></Config>''')
            for db in ('main', 'logs'):
                pg('createdb', db + '_original')
            config.write_text(template.replace('$suffix', 'original'))
            lab.start()
            assert not (lab.appdata / 'sonarr.db').exists()
            library = folder / 'library'
            library.mkdir()
            root = lab.api('rootfolder', {'path': str(library)})
            lab.api('nflmeta/seasons/sync', dict(rootFolderId=root['id'], qualityProfileId=lab.api('qualityprofile')[0]['id']))
            series = lab.api('series')[0]['id']
            lab.api(f'nflmeta/series/{series}/follow-team', {'teams': ['Pittsburgh Steelers']})
            lab.stop()
            for db in ('main', 'logs'):
                dump = folder / (db + '.dump')
                pg('pg_dump', '-Fc', '-f', dump, db + '_original')
                pg('createdb', db + '_restored')
                pg('pg_restore', '--exit-on-error', '-d', db + '_restored', dump)
            lab.appdata = folder / 'restored'
            lab.appdata.mkdir()
            (lab.appdata / 'config.xml').write_text(config.read_text().replace('_original<', '_restored<'))
            lab.start()
            assert lab.api('nflmeta/storage')['root'] == str(library)
            assert lab.api('nflmeta/seasons/sync', {})['added'] == []
            assert len(lab.api('series')) == 1
            game = lab.api(f'episode?seriesId={series}')[0]
            assert game['monitored'] and game['nflMetaGameKey'] == 'game-reg-476'
            print('PostgreSQL main and log databases restored into fresh databases. Monitoring and library verified.')
        finally:
            lab.stop()
            lab.log.close()
            pg('pg_ctl', '-D', cluster, '-m', 'fast', '-w', 'stop')


if __name__ == '__main__':
    main()
