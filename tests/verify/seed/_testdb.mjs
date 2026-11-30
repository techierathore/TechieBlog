// _testdb.mjs - the database rule for the seed scripts (owner rule, 2026-11-30).
//
// Seeds run on a temporary database of their own: the tbtest_ database that
// tests/TechieBlog.Tests/Integration/TempDatabase.cs makes and drops through ThrowawaySiteRun.cs, which
// passes its name in TB_SMOKE_DB. The owner's database is refused by name. Before a seed changes
// anything, assertSiteOnThrowaway() proves the site it drives serves this run's marker post, so it reads
// that database and no other. Same rule as tests/verify/_testdb.ts (kept in step by
// tests/unit/Ops/TestDatabaseIsolationTests.cs).

import { execFileSync } from 'node:child_process';

const OWNER_DATABASE = /^techieblog$/i;
const THROWAWAY_DATABASE = /^tbtest_[a-z0-9_]{1,56}$/;

export function assertThrowawayName(name) {
  if (OWNER_DATABASE.test(String(name).trim())) {
    throw new Error(`REFUSING: "${name}" is the owner's database. Seeds run only on a tbtest_ database.`);
  }
  if (!THROWAWAY_DATABASE.test(String(name))) {
    throw new Error(`REFUSING: TB_SMOKE_DB must name a throwaway tbtest_ database (made by ThrowawaySiteRun.cs); got "${name}".`);
  }
  return name;
}

export function testDbName() {
  return assertThrowawayName(process.env.TB_SMOKE_DB ?? '');
}

export function markerSlug(databaseName) {
  return assertThrowawayName(databaseName).replace(/_/g, '-');
}

export function testPsql(sql, flags = ['-tA']) {
  return execFileSync('docker', ['exec', 'WinPostgre', 'psql', '-U', 'PgVectorAdmin', '-d', testDbName(), ...flags, '-c', sql], { encoding: 'utf8' }).trim();
}

export async function assertSiteOnThrowaway(base) {
  const name = testDbName();
  const url = `${String(base).replace(/\/$/, '')}/post/${markerSlug(name)}`;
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
