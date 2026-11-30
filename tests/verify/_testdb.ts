/**
 * _testdb.ts — the ONLY way a verify test reaches a database (owner rule, 2026-11-30).
 *
 * Tests run on a temporary database of their own: a `tbtest_…` database that
 * tests/TechieBlog.Tests/Integration/TempDatabase.cs makes and drops, through ThrowawaySiteRun.cs,
 * which hands its name to the run in TB_SMOKE_DB. The owner's database is never named here and is
 * refused by name: a value that is not a `tbtest_` name throws before any command is built.
 *
 * The same rule, for the seed scripts (plain Node and bash), lives in tests/verify/seed/_testdb.mjs
 * and tests/verify/seed/_testdb.sh; tests/unit/Ops/TestDatabaseIsolationTests.cs keeps all three in
 * step and fails the build when any file under tests/ names the owner's database.
 */
import { execFileSync } from 'node:child_process';

/** The owner's database name, matched in any letter case. Present only to be refused. */
const OWNER_DATABASE = /^techieblog$/i;

/** What a throwaway database name looks like (TempDatabase.cs: "tbtest_" + time + guid, 40 chars). */
const THROWAWAY_DATABASE = /^tbtest_[a-z0-9_]{1,56}$/;

/**
 * Returns the name when it is a throwaway database name; throws otherwise.
 * @param name the candidate database name
 */
export function assertThrowawayName(name: string): string {
  if (OWNER_DATABASE.test(name.trim())) {
    throw new Error(`REFUSING: "${name}" is the owner's database. Tests run only on a tbtest_ database.`);
  }
  if (!THROWAWAY_DATABASE.test(name)) {
    throw new Error(`REFUSING: TB_SMOKE_DB must name a throwaway tbtest_ database (made by ThrowawaySiteRun.cs); got "${name}".`);
  }
  return name;
}

/** The throwaway database of this run, from TB_SMOKE_DB. Throws when it is missing or not throwaway. */
export function testDbName(): string {
  return assertThrowawayName(process.env.TB_SMOKE_DB ?? '');
}

/**
 * The slug of the marker post ThrowawaySiteRun.cs publishes in the throwaway database. A site that
 * serves it reads that database and no other: the name is new on every run.
 * @param databaseName the throwaway database name
 */
export function markerSlug(databaseName: string): string {
  return assertThrowawayName(databaseName).replace(/_/g, '-');
}

/**
 * Runs one SQL statement on the throwaway database through the shared server container.
 * @param sql the statement
 * @param flags psql output flags placed before -c (default: tuples only, unaligned)
 */
export function testPsql(sql: string, flags: string[] = ['-tA']): string {
  return execFileSync('docker', ['exec', 'WinPostgre', 'psql', '-U', 'PgVectorAdmin', '-d', testDbName(), ...flags, '-c', sql], { encoding: 'utf8' }).trim();
}

/**
 * Throws unless the site at `base` serves this run's marker post, i.e. reads the throwaway database.
 * @param base the site address
 */
export async function assertSiteOnThrowaway(base: string): Promise<void> {
  const name = testDbName();
  const url = `${base.replace(/\/$/, '')}/post/${markerSlug(name)}`;
  let body = '';
  try {
    const response = await fetch(url);
    body = response.ok ? await response.text() : `HTTP ${response.status}`;
  } catch (error) {
    body = String(error);
  }
  if (!body.includes(name)) {
    throw new Error(`REFUSING: the site at ${base} does not serve the marker post of ${name}, so it is not on this run's throwaway database.`);
  }
}
