"""One-time, offline transition for the template's local PostgreSQL 18 volume."""
import argparse
import difflib
import json
import os
from pathlib import Path
import re
import secrets
import subprocess
import tempfile
from contextlib import ExitStack

TARGET = 'postgres-db'
LAST = '20261218005232_AddSiteSettingsAssistantEnabled'
INITIAL = '20261223154415_Initial'
HISTORY = 'SELECT "MigrationId" FROM public."__EFMigrationsHistory" ORDER BY 1;'


def pg(*args, **options):
    return subprocess.run(
        ['docker', 'exec', '-i', container, 'sh', '-ec',
         'export PGUSER="${POSTGRES_USER:-postgres}" PGHOST=/var/run/postgresql '
         'PGPASSWORD="$POSTGRES_PASSWORD"; exec "$@"',
         'pg', *args], check=True, **options)


def sql(db, query):
    return pg('psql', '-XqAtw', '-v', 'ON_ERROR_STOP=1', '-d', db,
              input=query.encode(), stdout=subprocess.PIPE).stdout.decode().splitlines()


def scratch(stack):
    name = 'baseline_' + secrets.token_hex(8)
    pg('createdb', '-T', 'template0', name)
    stack.callback(pg, 'dropdb', name)
    return name


def schema(db):
    dump = pg('pg_dump', '-s', '-d', db, stdout=subprocess.PIPE).stdout.decode()
    dump = re.sub(r'^\\(?:un)?restrict \w+$', '', dump, flags=re.M)

    def order_columns(match):
        # The template emits a single line per column. Preserve every definition.
        return ',\n'.join(sorted(match[0].split(',\n')))

    return re.sub(r'(?<= \(\n)(?:    [^\n]+\n)*(?:    [^\n]+)(?=\n\);)',
                  order_columns, dump).splitlines()


def compare(expected, actual):
    if expected != actual:
        # Report the objects, never literals from a default or function body.
        matcher = difflib.SequenceMatcher(None, expected, actual, autojunk=False)
        for tag, i, end, j, stop in matcher.get_opcodes():
            if tag == 'equal':
                continue
            for label, lines, start, limit in [('reference', expected, i, end),
                                               ('database', actual, j, stop)]:
                if start < limit:
                    objects = [line for line in lines[start:limit] if line.startswith('-- Name:')]
                    if not objects:
                        objects = [next((line for line in reversed(lines[:start])
                                         if line.startswith('-- Name:')), 'database settings')]
                    print(label, start + 1, 'to', limit, *objects)
        raise SystemExit('Schema mismatch. Investigate before proceeding.')


def counts(db):
    return sql(db, r"""
SELECT format('SELECT %L, count(*) FROM %I.%I', schemaname || '.' || tablename,
              schemaname, tablename)
FROM pg_tables WHERE schemaname NOT IN ('pg_catalog','information_schema')
AND tablename <> '__EFMigrationsHistory' ORDER BY 1
\gexec
""")


def verify_seeds(old, initial, restored):
    for table, key in [('roles', '"Id"'), ('role_permissions', '"RoleId", "PermissionId"'),
                       ('role_agent_scopes', '"RoleId", "Scope"')]:
        query = f'SELECT json_build_array({key}, to_jsonb(t)) FROM identity.{table} t;'

        def rows(db):
            return {tuple(parts[:-1]): parts[-1] for parts in map(json.loads, sql(db, query))}

        seeds = rows(initial)
        if rows(old) != seeds:
            raise SystemExit(f'Reference seed mismatch in identity.{table}')
        if table == 'roles':
            seeded_roles = {key[0] for key in seeds}
        actual = rows(restored)
        for row_key in sorted(seeds.keys() | actual.keys()):
            if row_key[0] in seeded_roles and seeds.get(row_key) != actual.get(row_key):
                print(f'Keeping customization in identity.{table}:', json.dumps(row_key))


def check_history(ids, expected):
    if INITIAL in ids:
        raise SystemExit('Initial is already recorded. No transition is needed.')
    if len(expected) != 39 or expected[-1] != LAST:
        raise SystemExit('Wrong old migration script')
    if ids == expected:
        return
    last = f'Last migration: {ids[-1] if ids else "none"}. '
    if ids == expected[:len(ids)]:
        raise SystemExit(last + f'Run missing migrations through {LAST} at 62d53eeed^ first.')
    raise SystemExit(last + 'Investigate gaps or unexpected migration IDs before proceeding.')


def run(args):
    os.umask(0o077)
    backup = Path(tempfile.mkdtemp(prefix='postgres-', dir='/var/tmp')) / 'before.dump'
    print('Backup path:', backup, flush=True)
    with backup.open('xb') as out:
        pg('pg_dump', '-Fc', '-d', TARGET, stdout=out)
    with backup.open('rb') as source:
        pg('pg_restore', '--list', stdin=source, stdout=subprocess.DEVNULL)

    if int(sql(TARGET, 'SHOW server_version_num;')[0]) // 10000 != 18:
        raise SystemExit('This transition requires PostgreSQL 18')
    with ExitStack() as stack:
        old, initial, rehearsal = (scratch(stack) for _ in range(3))
        sql(old, (args.scripts / 'old.sql').read_text())
        sql(initial, (args.scripts / 'initial.sql').read_text())
        ids = sql(TARGET, HISTORY)
        check_history(ids, sql(old, HISTORY))
        if sql(initial, HISTORY) != [INITIAL]:
            raise SystemExit('Wrong Initial script')
        compare(schema(old), schema(TARGET))
        before = counts(TARGET)
        with backup.open('rb') as source:
            pg('pg_restore', '--single-transaction', '-d', rehearsal, stdin=source)
        if counts(rehearsal) != before or sql(rehearsal, HISTORY) != ids:
            raise SystemExit('Full restore verification failed')
        changes = Path(__file__).with_name('postgres-baseline.sql').read_text()
        sql(rehearsal, 'BEGIN;\n' + changes + '\nCOMMIT;')
        compare(schema(initial), schema(rehearsal))
        verify_seeds(old, initial, rehearsal)
        print('Full restore and rehearsal passed.', len(before), 'application tables.')
        if args.apply:
            compare(schema(old), schema(TARGET))
            if sql(TARGET, HISTORY) != ids or counts(TARGET) != before:
                raise SystemExit('Database changed during rehearsal')
            expected = sql(old, '''SELECT quote_literal(array_agg("MigrationId" ORDER BY "MigrationId"))
                                   FROM public."__EFMigrationsHistory";''')[0]
            sql(TARGET, f"""BEGIN;
LOCK TABLE public."__EFMigrationsHistory" IN ACCESS EXCLUSIVE MODE;
DO $check$
BEGIN
    IF (SELECT array_agg("MigrationId"::text ORDER BY "MigrationId")
        FROM public."__EFMigrationsHistory") IS DISTINCT FROM {expected}::text[] THEN
        RAISE EXCEPTION 'Migration history changed';
    END IF;
END $check$;
{changes}
INSERT INTO public."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('{INITIAL}', '11.0.1');
COMMIT;""")
            compare(schema(initial), schema(TARGET))
            if sql(TARGET, HISTORY) != ids + [INITIAL] or counts(TARGET) != before:
                raise SystemExit('Post-commit verification failed. Restore the backup.')
            print('Committed. All 40 migrations present and application counts unchanged.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('container')
    parser.add_argument('scripts', type=Path)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    container = args.container
    run(args)
