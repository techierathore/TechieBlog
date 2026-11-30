/**
 * _global-setup.ts — runs once before any Playwright test (owner rule, 2026-11-30).
 *
 * Refuses the whole run unless TB_SMOKE_DB names a throwaway tbtest_ database and the site under test
 * (TB_BASE, else BASE_URL) serves that database's marker post. A site on the owner's database, or on
 * any database this run did not make, therefore never receives a single test request.
 * The BlogApp desktop specs set no site address of their own and are covered by _blogapp.ts, whose
 * LOCAL_DB names the same throwaway database.
 */
import { assertSiteOnThrowaway, testDbName } from './_testdb';

export default async function globalSetup(): Promise<void> {
  const name = testDbName();
  const base = process.env.TB_BASE || process.env.BASE_URL || '';
  if (!base) {
    throw new Error('REFUSING: set TB_BASE (or BASE_URL) to the site booted on the throwaway database.');
  }
  await assertSiteOnThrowaway(base);
  console.log(`global-setup: site ${base} reads the throwaway database ${name}`);
}
