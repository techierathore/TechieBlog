// _booking.mjs - puts the running app in the state the 01-home, 08-about and 10-resume mockups draw:
// a booking link set (REQ-UI-077). Done THROUGH THE APP: signs in as test user 1 and saves the link on
// Manage profile. Refuses unless the site reads this run's throwaway database (./_testdb.mjs).
// Usage: TF_BASE=<url> TB_SMOKE_DB=<tbtest_...> node _booking.mjs [link]
import { chromium } from '@playwright/test';
import { assertSiteOnThrowaway, testPsql } from './_testdb.mjs';

const BASE = (process.env.TF_BASE || process.env.TB_BASE || '').replace(/\/$/, '');
const LINK = process.argv[2] || 'https://cal.com/verify-profile';
if (!BASE) throw new Error('REFUSING: TF_BASE is not set.');
await assertSiteOnThrowaway(BASE);

const current = testPsql("SELECT COALESCE(BookingUrl,'') FROM BlogUser WHERE lower(EmailId)=lower('Ravi@techieblog.com')");
if (current === LINK) { console.log('TF_ROUTE /resume'); process.exit(0); }

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
page.setDefaultTimeout(120000);
await page.goto(`${BASE}/login`, { waitUntil: 'domcontentloaded', timeout: 180000 });
await page.waitForFunction(() => { const f = document.querySelector('form'); return !!f && !f.hasAttribute('action'); }, null, { timeout: 180000 });
await page.waitForTimeout(3000);
await page.fill('[data-testid="login-email"]', 'Ravi@techieblog.com');
await page.fill('[data-testid="login-password"]', process.env.TB_ADMIN_PASSWORD || 'VerifyAdmin#2026');
await page.click('[data-testid="login-submit"]');
await page.waitForURL((u) => !u.pathname.toLowerCase().includes('login'), { timeout: 90000 });
await page.goto(`${BASE}/admin/profile`, { waitUntil: 'domcontentloaded', timeout: 180000 });
await page.waitForSelector('[data-testid="booking-input"]', { timeout: 90000 });
await page.waitForTimeout(6000);
await page.locator('[data-testid="booking-input"]').fill(LINK);
await page.click('[data-testid="save-profile"]');
for (let i = 0; i < 30; i++) {
  if (testPsql("SELECT COALESCE(BookingUrl,'') FROM BlogUser WHERE lower(EmailId)=lower('Ravi@techieblog.com')") === LINK) break;
  await page.waitForTimeout(1000);
}
await browser.close();
console.log('TF_ROUTE /resume');
