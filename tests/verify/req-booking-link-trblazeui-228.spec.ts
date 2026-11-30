/**
 * Booking link (REQ-FN-064, REQ-UI-076, REQ-UI-077) and TrBlazeUI 2.2.8 card spacing (REQ-UI-078).
 * Build-phase 2026-11-30. Runs only on a throwaway tbtest_ database (playwright.config.ts globalSetup);
 * database reads go through tests/verify/_testdb.ts. Signs in as test user 1 (UsageGuide).
 * Serial: the tests set the profile and site values in turn and read the public pages after each.
 */
import { test, expect, Page } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';
import { testPsql } from './_testdb';

test.describe.configure({ mode: 'serial', timeout: 600000 });

const BASE = (process.env.TB_BASE || process.env.BASE_URL || '').replace(/\/$/, '');
const ADMIN = { email: 'Ravi@techieblog.com', password: process.env.TB_ADMIN_PASSWORD || 'VerifyAdmin#2026' };
const PROFILE_LINK = 'https://cal.com/verify-profile';
const SITE_LINK = 'https://cal.com/verify-site';
const SPOTS: Record<string, string[]> = { '/resume': ['social-booking', 'contact-booking'], '/': ['social-booking', 'contact-booking'], '/about': ['about-booking'] };

let page: Page;

async function open(route: string, ready?: string): Promise<void> {
  await page.goto(`${BASE}${route}`, { waitUntil: 'domcontentloaded', timeout: 180000 });
  if (ready) await page.waitForSelector(ready, { timeout: 90000 });
  await page.waitForTimeout(3000);
}

/**
 * Types into a field and keeps typing until the value survives two seconds: a value typed while the
 * page is still its first (not yet interactive) render is replaced when the live page takes over.
 */
async function fillWhenLive(selector: string, value: string): Promise<void> {
  for (let i = 0; i < 8; i++) {
    await page.locator(selector).fill(value);
    await page.waitForTimeout(2000);
    if ((await page.locator(selector).inputValue()) === value) return;
  }
  throw new Error(`${selector} never kept the typed value`);
}

async function seoTab(): Promise<void> {
  for (let i = 0; i < 20; i++) {
    await page.click('[data-testid="tab-seo"]').catch(() => {});
    if (await page.locator('[data-testid="booking-url"]').isVisible().catch(() => false)) return;
    await page.waitForTimeout(2000);
  }
  throw new Error('the SEO & Social tab never showed the Booking link field');
}

async function setProfile(value: string): Promise<void> {
  const stored = () => testPsql("SELECT COALESCE(BookingUrl,'') FROM BlogUser WHERE lower(EmailId)=lower('Ravi@techieblog.com')");
  for (let attempt = 0; attempt < 3 && stored() !== value; attempt++) {
    await open('/admin/profile', '[data-testid="booking-input"]');
    await fillWhenLive('[data-testid="booking-input"]', value);
    await page.click('[data-testid="save-profile"]');
    await expect.poll(stored, { timeout: 20000 }).toBe(value).catch(() => {});
  }
  expect(stored(), 'profile Booking link stored').toBe(value);
}

async function setSite(value: string): Promise<void> {
  const stored = () => testPsql("SELECT COALESCE(SettingValue,'') FROM SiteSetting WHERE SettingKey='Social.BookingUrl'");
  for (let attempt = 0; attempt < 3 && stored() !== value; attempt++) {
    await open('/settings', '[data-testid="tab-seo"]');
    await seoTab();
    await fillWhenLive('[data-testid="booking-url"]', value);
    await page.click('[data-testid="save-settings"]');
    await expect.poll(stored, { timeout: 20000 }).toBe(value).catch(() => {});
  }
  expect(stored(), 'site Booking link stored').toBe(value);
}

async function expectPublic(expected: string | null): Promise<void> {
  for (const [route, ids] of Object.entries(SPOTS)) {
    await open(route, '[data-testid="resume-hero"], [data-testid="about-links"]');
    for (const id of ids) {
      const link = page.locator(`[data-testid="${id}"]`);
      if (expected === null) {
        await expect(link, `${route} ${id} absent`).toHaveCount(0);
        continue;
      }
      await expect(link, `${route} ${id} shown`).toHaveCount(1, { timeout: 30000 });
      await expect(link).toHaveAttribute('href', expected);
      await expect(link).toHaveAttribute('target', '_blank');
      await expect(link).toHaveAttribute('rel', /noopener/);
      await expect(link).toContainText('Book a call');
      expect(await link.locator('svg').count(), `${route} ${id} calendar icon`).toBeGreaterThanOrEqual(1);
    }
  }
}

test.beforeAll(async ({ browser }) => {
  page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
  page.setDefaultTimeout(120000);
  await page.goto(`${BASE}/login`, { waitUntil: 'domcontentloaded', timeout: 180000 });
  await page.waitForFunction(() => { const f = document.querySelector('form'); return !!f && !f.hasAttribute('action'); }, null, { timeout: 180000 });
  await page.waitForTimeout(3000);
  await page.fill('[data-testid="login-email"]', ADMIN.email);
  await page.fill('[data-testid="login-password"]', ADMIN.password);
  await page.click('[data-testid="login-submit"]');
  await page.waitForURL((u) => !u.pathname.toLowerCase().includes('login'), { timeout: 90000 });
});

test.afterAll(async () => { await page?.close(); });

test('REQ-UI-076 Manage profile and Settings each have a Booking link field in the Social links box', async () => {
  await open('/admin/profile', '[data-testid="booking-input"]');
  const card = page.locator('[data-testid="social-links-card"]');
  for (const id of ['linkedin-input', 'github-input', 'twitter-input', 'booking-input']) await expect(card.locator(`[data-testid="${id}"]`)).toHaveCount(1);
  await expect(card).toContainText('Booking link');

  await open('/settings', '[data-testid="tab-seo"]');
  await seoTab();
  const social = page.locator('[data-testid="booking-url"]').locator('xpath=ancestor::*[.//*[@data-testid="linkedin-url"]][1]');
  for (const id of ['twitter-url', 'linkedin-url', 'github-url', 'booking-url']) await expect(social.locator(`[data-testid="${id}"]`)).toHaveCount(1);
  await expect(social).toContainText('Booking link');
});

test('REQ-FN-064 a saved Booking link reloads on both screens and a blank save stores blank', async () => {
  await setProfile(PROFILE_LINK);
  await open('/admin/profile', '[data-testid="booking-input"]');
  await expect(page.locator('[data-testid="booking-input"]')).toHaveValue(PROFILE_LINK, { timeout: 30000 });

  await setSite(SITE_LINK);
  await open('/settings', '[data-testid="tab-seo"]');
  await seoTab();
  await expect(page.locator('[data-testid="booking-url"]')).toHaveValue(SITE_LINK, { timeout: 30000 });

  await setProfile('');
  await setSite('');
  await open('/admin/profile', '[data-testid="booking-input"]');
  await expect(page.locator('[data-testid="booking-input"]')).toHaveValue('', { timeout: 30000 });
});

test('REQ-UI-077 Book a call shows the profile link, else the Settings link, and nothing when both are blank', async () => {
  await expectPublic(null);
  await setSite(SITE_LINK);
  await expectPublic(SITE_LINK);
  await setProfile(PROFILE_LINK);
  await expectPublic(PROFILE_LINK);
  await setProfile('');
  await expectPublic(SITE_LINK);
  await setSite('');
  await expectPublic(null);
});

test('REQ-UI-078 the site runs TrBlazeUI 2.2.8 and every card body keeps the top space its mockup draws', async () => {
  const root = path.resolve(__dirname, '..', '..');
  for (const project of ['source/BlogUI/BlogUI.csproj', 'source/TechieBlog/TechieBlog.csproj', 'source/BlogApp/BlogApp.csproj']) {
    const text = fs.readFileSync(path.join(root, project), 'utf8');
    expect(text, `${project} TrBlazeUI.Components`).toMatch(/TrBlazeUI\.Components" Version="2\.2\.8"/);
    expect(text, `${project} TrBlazeUI.Icons.Lucide`).toMatch(/TrBlazeUI\.Icons\.Lucide" Version="2\.2\.8"/);
  }

  const routes = ['/', '/blog', '/post/sample-post-02', '/about', '/resume', '/admin', '/admin/profile', '/settings', '/admin/analytics'];
  for (const width of [1280, 390]) {
    await page.setViewportSize({ width, height: 900 });
    for (const route of routes) {
      await open(route);
      const findings: string[] = await page.evaluate(() => {
        const out: string[] = [];
        const isCard = (e: Element) => { const c = e.getAttribute('class') || ''; return /\bbg-card\b/.test(c) && /\brounded/.test(c) && /\bborder\b/.test(c); };
        for (const card of Array.from(document.querySelectorAll('*')).filter(isCard)) {
          const kids = Array.from(card.children).filter((k) => (k as HTMLElement).offsetHeight > 0);
          kids.forEach((kid, i) => {
            const cls = kid.getAttribute('class') || '';
            if (!/(^|\s)p-\d/.test(cls)) return;                       // only padded card parts
            const prev = i > 0 ? (kids[i - 1].getAttribute('class') || '') : '';
            const underHeader = /space-y-1\.5/.test(prev) && /flex-col/.test(prev);
            const cs = getComputedStyle(kid);
            const top = parseFloat(cs.paddingTop), bottom = parseFloat(cs.paddingBottom);
            const label = (kid.getAttribute('data-testid') || card.getAttribute('data-testid') || cls.slice(0, 50));
            if (i === 0 && top === 0 && bottom > 0) out.push(`${label}: first part has no top space (bottom ${bottom}px)`);
            if (underHeader && top > 0 && /\bpt-0\b/.test(cls) === false && top !== 0) out.push(`${label}: part under a heading gained ${top}px top space`);
          });
        }
        return out;
      });
      expect(findings, `${width} ${route}`).toEqual([]);
    }
  }
});
