# TechieBlog — Usage Guide

| | |
|---|---|
| App | TechieBlog |
| Kind | app |
| Size | Large |
| Date | 2026-11-21 |

> The owner's test plan. Agents (self-smoke, verifier) and human UAT use the SAME test users and walkthrough below; nobody invents throwaway accounts (`.tfcore/tasks/_smoke-test-policy.md`).

> **The database is the existing `WinPostgre` Docker container on host port `5550`** (`5550 -> 5432`), shared with `AppMngrDb` and `TkStoriesDb`. Never recreate, reset or `docker rm` it, and never start a second PostgreSQL container. Nothing listens on 5432; a dead port means the container is stopped: `docker start WinPostgre`. psql lives inside it: `docker exec WinPostgre psql -U PgVectorAdmin -d TechieBlog`.

## Test users

Reconciled against the live database and signed in live, 2026-11-02 (`*handoff-phase`).

| # | User | Password source | Role | Exists |
|---|---|---|---|---|
| 1 | `Ravi@techieblog.com` (`ravi`) | `VerifyAdmin#2026` — current dev password; seed `003-SeedData.sql` | Admin, site owner | yes |
| 2 | `editor@techieblog.test` (`maya`) | `TriageYolo2026` — current dev password; seed `019-SampleData.sql` (`Editor#Pass1`) | Editor | yes |
| 3 | `author@techieblog.test` (`arun`) | `TriageYolo2026` — current dev password; seed `019-SampleData.sql` (`Author#Pass1`) | Author | yes |
| 4 | `contributor@techieblog.test` (`priya`) | `Contrib#Pass1` — seed `019-SampleData.sql` | Contributor | yes |
| 5 | ~~`reader@techieblog.test`~~ | — | ~~Reader~~ | retired 2026-08-06 (BRD-1/13/43/44) |
| 6 | anonymous | — | Guest | yes (no account) |

- Landing pages after sign-in: users 1 and 2 `/admin`, user 3 `/BlogsList`, user 4 `/`.
- **A fresh database flags all four accounts `MustChangePassword`** (REQ-NFR-023): first sign-in lands on `/change-password`. On the dev database the flag is `false` for all four (2026-11-02).
- Scripted smoke on a fresh database: clear the flag once, re-arm it after **every** agent has finished:
  `UPDATE bloguser SET mustchangepassword=false WHERE userid IN (1,2,3,4);` … `UPDATE bloguser SET mustchangepassword=true WHERE userid IN (1,2,3,4);`
- The dev database also holds 34 leftover builder accounts (ids 11–44, `fxv…@example.com`). They are not test users.
- Seed passwords are stored as PBKDF2-HMAC-SHA256 hashes, never plaintext (REQ-NFR-023).
- **Dev database content (2026-11-02):** 0 live published posts, 2 drafts, 0 series, 0 comments, 70 subscribers, 38 newsletters. A fresh database gets 10 posts, 2 series, 7 comments, 21 ratings from `019-SampleData.sql`. For public-page checks here, run `TF_BASE=<url> bash tests/verify/seed/_all.sh` first and delete its posts afterwards.

## Execution guide

Prerequisites: .NET 10 SDK on Windows (BlogApp targets `net10.0-windows10.0.19041.0`); Docker with `WinPostgre` (PostgreSQL 18); `read:packages` access to `https://nuget.pkg.github.com/techierathore/index.json` (TrBlazeUI 2.2.1); Node.js + Playwright Chromium for `tests/verify` only.

```
git clone <repo> && cd TechieBlog
docker start WinPostgre
docker exec WinPostgre psql -U PgVectorAdmin -d postgres -c 'CREATE DATABASE "TechieBlog";'
dotnet user-secrets set JwtSigningKey "$(openssl rand -base64 48)" --project source/TechieBlog
dotnet user-secrets set AppEncryptionKey "$(openssl rand -base64 32)" --project source/TechieBlog
dotnet restore TechieBlog.slnx
cmd.exe /c "dotnet build TechieBlog.slnx"
cmd.exe /c "set ASPNETCORE_ENVIRONMENT=Development&&dotnet run --project source/TechieBlog --urls http://0.0.0.0:5399"
```

Open `http://localhost:5399/login` and sign in as user 1. The `CREATE DATABASE` line is for a machine where the database does not exist yet. DbUp applies `source/BlogDb/PostgresScripts/001…` at startup; `AppDbConString` comes from `appsettings.Development.json`.

### Set up mail

The blog mails three things: the confirmation link a reader must open after rating, commenting or
subscribing; password-reset links; and newsletters. **The mail server is set on the Settings screen,
and nowhere else is needed** — no deploy secret, no environment value. When a change takes effect
depends on where you save it, and neither needs a restart:

- **Saved in the website's admin:** the next mail uses it.
- **Saved in BlogApp:** the live site picks it up within ten minutes.

For the step-by-step Brevo set-up (account, sender, SMTP key, the values to type here), see
[Brevo mail set-up](Brevo-Mail-Setup.md). Until a mail server is set, the admin dashboard shows a yellow
**"No mail server is set"** warning, and the rating, comment and subscribe forms tell readers that
email confirmation is not available right now (nothing they submit is kept waiting).

**Clicks** (website admin or BlogApp — the screen is the same):

1. Sign in as the administrator. Open **Settings** in the left menu, then the **Email** tab.
2. Fill in **Host**, **Port**, **Username**, **Password**, **From address**, **From name**, and tick
   **Use SSL/TLS** (values below).
3. In **Send test mail**, type your own address in **Send the test mail to** and click **Send test mail**.
4. Read the answer under the button. Green **"The mail server accepted the test mail"** means it
   worked — check that mailbox. Red **"The test mail was not sent"** shows the mail server's own reply
   (for example a refused password, or "No answer from … within 30 seconds"); fix the value it points
   to and send again.
5. Click **Save Settings** at the bottom. The test uses the values on the screen even before you save;
   only a save puts them to use for readers.
6. Open **Dashboard**: the "No mail server is set" warning is gone.

**Example 1 — a Gmail address with an app password**

| Field | Value |
|---|---|
| Host | `smtp.gmail.com` |
| Port | `587` |
| Username | your full Gmail address, e.g. `yourname@gmail.com` |
| Password | a 16-letter **app password**, not your Gmail password: Google Account → Security → 2-Step Verification (must be on) → App passwords → create one named "TechieBlog", paste the 16 letters without spaces |
| From address | the same Gmail address (Gmail replaces any other) |
| From name | the blog's name, e.g. `TechieRathore` |
| Use SSL/TLS | ticked |

**Example 2 — a mailbox on your own domain** (e.g. `blog@techierathore.com`)

| Field | Value |
|---|---|
| Host | the outgoing (SMTP) server your mail host gives for that mailbox, e.g. `mail.techierathore.com`, `smtp.zoho.in` or `smtp.hostinger.com` — it is in the mail host's "mail client settings" page |
| Port | `587` |
| Username | the full mailbox address, `blog@techierathore.com` |
| Password | that mailbox's password (or the app password, if your mail host offers them) |
| From address | `blog@techierathore.com` |
| From name | `TechieRathore` |
| Use SSL/TLS | ticked |

**Port 465 is not supported** by this sender (it speaks SSL from the first byte, which the .NET mail
client cannot); the test answer says so. Every common mail host also offers 587 — use that.
**"No answer from … within 30 seconds"** on the live server usually means the hosting provider blocks
outgoing mail ports; ask them to open port 587, or use another mail host.
The stored password is encrypted with `APP_ENCRYPTION_KEY`; if that key is ever changed, enter the
mail password again here and send a test mail.

## How to test, screen by screen

Smoke checklist (quick capability pass):
- [ ] Home loads with the owner hero and published posts (user 6)
- [ ] A post renders Markdown with author, date, category, tags, reading time (user 6)
- [ ] Comment and rate a post with the double opt-in (user 6)
- [ ] Create, preview and publish a post with category and tags (user 3)
- [ ] Search the posts list and delete a post (user 1)
- [ ] Approve a pending comment (user 2)
- [ ] Dashboard counts are live; change the site theme in Settings (user 1)
- [ ] Deactivate and reactivate a subscriber; export the list (user 1)
- [ ] Upload an image and pick it through the image picker (user 1)
- [ ] `/resume` renders and the CV downloads (user 6)
- [ ] Dark mode on public and admin pages: no unreadable text
- [ ] Dashboard Quick Actions has Analytics; it opens `/admin/analytics` (user 2) *(added 2026-11-21)*
- [ ] A Rating cell on Analytics and on the posts list opens that post's ratings, raters masked (user 2, user 1)
- [ ] Copy numbers on Analytics, then paste into Notepad: plain text matching the page (user 2)
- [ ] Open a post from a link on another site; Analytics lists that site under Where readers came from (user 6, then 2)

Screen-to-code map and screenshots: `docs/TechieBlog-DevGuide.md`.

### Home (`/`)
- **Sign in as:** 6
- **Steps:** 1) open `/` 2) check owner hero, stats, featured post, latest articles 3) click a post card.
- **Expected:** real post data; the card opens `/post/{slug}`.
- **Covers:** REQ-UI-005, REQ-UI-006, REQ-UI-049, REQ-FN-020

### Post view (`/post/{slug}`)
- **Sign in as:** 6
- **Steps:** 1) open a published post 2) check Markdown, author, date, category, tags, reading time 3) related posts and series navigation 4) comment with name + email; complete the opt-in 5) rate with the same email, then change the rating.
- **Expected:** no sign-in prompt; unapproved comments never render; no email address is displayed.
- **Covers:** REQ-UI-007, REQ-UI-027, REQ-UI-028, REQ-UI-029

### Category and tag archives (`/category/{slug}`, `/tag/{slug}`)
- **Sign in as:** 6
- **Steps:** 1) open a category from the header 2) open a tag from a post page 3) compare the count with the posts listed.
- **Expected:** each archive lists only its own published posts; counts match.
- **Covers:** REQ-UI-008, REQ-UI-009, REQ-FN-017, REQ-FN-018

### Series (`/series`, `/series/{slug}`)
- **Sign in as:** 6
- **Steps:** 1) open `/series` 2) open a series 3) open part 1 4) use next/previous.
- **Expected:** parts in reading order; navigation stays within the series.
- **Covers:** REQ-UI-010, REQ-UI-024, REQ-FN-019

### Search (`/search`)
- **Sign in as:** 6
- **Steps:** 1) search a word from a post body 2) apply a category filter 3) page through results.
- **Expected:** database results, term highlighted; the filter changes the results.
- **Covers:** REQ-UI-011, REQ-FN-021

### Resume and speaking (`/resume`, `/speaker-profile`)
- **Sign in as:** 6
- **Steps:** 1) open `/resume` 2) use the anchor navigation 3) click **Download CV** 4) open `/speaker-profile`.
- **Expected:** the site owner's hero, experience, skills, awards, stats, contact; the CV downloads.
- **Covers:** REQ-UI-036, REQ-UI-041, REQ-UI-042, REQ-FN-028, REQ-FN-029

### Subscribe and newsletters (`/newsletters`, `/newsletter/{slug}`, `/verify/{token}`, `/unsubscribe/{token}`)
- **Sign in as:** 6
- **Steps:** 1) subscribe from the sidebar form 2) open the confirmation link from the log 3) open `/newsletters` and one issue 4) open an unsubscribe link.
- **Expected:** the subscription confirms; issues list and open; an invalid or used link shows a clear message.
- **Covers:** REQ-UI-030, REQ-FN-030, REQ-FN-032

### Feeds (`/rss`, `/feed.xml`, `/sitemap.xml`, `/robots.txt`)
- **Sign in as:** 6
- **Steps:** 1) open each URL 2) validate the sitemap XML 3) confirm `robots.txt` names the sitemap.
- **Expected:** the feed lists recent posts; the sitemap has posts, categories and tags.
- **Covers:** REQ-UI-046, REQ-FN-037, REQ-FN-038

### Sign in and password reset (`/login`, `/forgot-password`, `/reset-password/{token}`, `/change-password`)
- **Sign in as:** 4
- **Steps:** 1) sign in, sign out 2) forgot-password for that email 3) open the reset mail (with a mail server set, see "Set up mail"; with none, the link is only in the application log) 4) reset, sign in with the new password 5) reuse the link.
- **Expected:** the reused, expired or invalid link shows a clear error. Restore the password afterwards.
- **Covers:** REQ-UI-001, REQ-UI-002, REQ-UI-003, REQ-FN-005, REQ-FN-006, REQ-FN-007, REQ-FN-008

### Role gates (`/access-denied`)
- **Sign in as:** anonymous, then 4, 3, 2, 1
- **Steps:** 1) for each, open `/admin`, `/users`, `/settings`, `/ManagePost`, `/admin/skills`.
- **Expected:** each reaches exactly what its policy allows, else `/access-denied`; unusable menu items are hidden.
- **Covers:** REQ-UI-004, REQ-UI-047, REQ-FN-009

### Post editor and lifecycle (`/ManagePost`, `/BlogsList`, `/admin/preview/{id}`)
- **Sign in as:** 3, then 1
- **Steps:** 1) new post: Markdown with live preview; slug auto-generates and is editable 2) category, tags (one new), series, image 3) save draft: absent from `/` 4) preview 5) publish: on `/` 6) schedule one two minutes out: it publishes itself 7) as user 1, search the posts list, edit and delete a post.
- **Expected:** every field persists; drafts stay private.
- **Covers:** REQ-UI-016, REQ-UI-017, REQ-UI-018, REQ-FN-012…016

### Media library (`/admin/images`)
- **Sign in as:** 1
- **Steps:** 1) upload one image per category tab 2) try an over-size file and a wrong format 3) open a copied image URL 4) delete an image 5) pick an avatar on `/admin/profile` through the picker.
- **Expected:** limits enforced server-side; files served under `/uploads/{category}/…`; the picker binds the path.
- **Covers:** REQ-UI-034, REQ-UI-035, REQ-FN-025, REQ-FN-026

### Profile and resume data (`/admin/profile`, `/admin/experience`, `/admin/skills`, `/admin/awards`, `/admin/stats`, `/admin/speaking`)
- **Sign in as:** 3, then 1
- **Steps:** 1) as the author, set profile fields, upload a CV, save, reload 2) two experience entries, one current 3) skills in two categories, reorder 4) an award with a badge 5) a stat 6) as Admin, switch user on Experience, Skills, Awards, Stats 7) add a speaking engagement.
- **Expected:** values persist; authors see only their own data.
- **Covers:** REQ-UI-013, REQ-UI-037…040, REQ-FN-011, REQ-FN-027

### Comment moderation (`/CommentsList`)
- **Sign in as:** 2
- **Steps:** 1) anonymously comment and complete the opt-in 2) approve it 3) post another, reject it 4) edit a comment 5) bulk-process several.
- **Expected:** approved comments appear on the post; rejected ones do not.
- **Covers:** REQ-UI-021, REQ-UI-029, REQ-FN-022

### Admin dashboard, users, taxonomy (`/admin`, `/users`, `/adduser`, `/admin/categories`, `/admin/tags`)
- **Sign in as:** 1
- **Steps:** 1) dashboard tiles show live counts 2) users: search, change a role, disable an account, add a user 3) categories and tags: add, rename, delete.
- **Expected:** every change persists and shows on the public site.
- **Covers:** REQ-UI-019, REQ-UI-020, REQ-UI-022, REQ-UI-023, REQ-FN-036

### Analytics: ratings, Copy numbers, where readers came from (`/admin`, `/admin/analytics`, `/BlogsList`) — added 2026-11-21
- **Sign in as:** 2, then 1
- **Steps:** 1) on `/admin`, Quick Actions → **Analytics** 2) click a post's Rating cell: dialog with stars, date, Confirmed / Not yet confirmed, rater as `r•••@domain` 3) **Copy numbers**, paste 4) as user 6, open a post from a link on another site; back on Analytics, find that site 5) as user 1, on `/BlogsList` click a Rating cell.
- **Expected:** the cell, the dialog and the post page agree; only confirmed ratings count; the pasted text holds views today / 7 / 30 days, the ten most read posts with views and rating, and the referring sites; no full email anywhere.
- **Covers:** REQ-UI-044, REQ-UI-066, REQ-UI-067, REQ-UI-068, REQ-UI-070, REQ-UI-071, REQ-FN-063

### Subscribers, newsletter, analytics, settings (`/admin/subscribers`, `/admin/newsletter`, `/admin/analytics`, `/settings`)
- **Sign in as:** 1
- **Steps:** 1) subscribers: search, filter, **deactivate**, reactivate, export CSV 2) compose and save a newsletter draft 3) change the analytics date range 4) settings: site title, posts per page, theme.
- **Expected:** a deactivated subscriber stays listed as Inactive (none is ever deleted, BRD-57); settings show on the public site.
- **Covers:** REQ-UI-025, REQ-UI-026, REQ-UI-043, REQ-UI-044, REQ-FN-031, REQ-FN-040

### Mail: test mail, dashboard warning, reader confirmations (`/settings` Email tab, `/admin`, `/post/{slug}`, `/verify/{token}`) — added 2026-11-26
- **Sign in as:** 1, then none
- **Steps:** 1) with no mail server saved, open `/admin`, then a post 2) follow "Set up mail": test a wrong port, then the right one; save 3) `/admin` again 4) as a reader, rate a post with an address you can read; open the mail's link 5) reload the post.
- **Expected:** 1) dashboard warning; the forms say confirmation is not available 2) red answer with the server's reply, then green 3) no warning 4) "We sent a link to y•••@domain"; the link shows "Email confirmed" 5) the count went up by one. BlogApp's Settings behaves the same.
- **Covers:** REQ-FN-033, REQ-FN-048, REQ-UI-027, REQ-UI-029, REQ-UI-030, REQ-UI-072, REQ-UI-073, REQ-NFR-045

### Theming
- **Sign in as:** 6, then 1
- **Steps:** 1) toggle light/dark on home, a post, an archive, search, about, an admin page 2) reload: the choice persists 3) as Admin, switch the theme to Developer Dark, then Minimal Clean 4) re-walk public pages in each.
- **Expected:** no unreadable text, invisible control or broken contrast in any of the six combinations.
- **Covers:** REQ-UI-031, REQ-UI-032, REQ-UI-033, REQ-FN-039

### BlogApp desktop (`source/BlogApp`)
- **Sign in as:** 1
- **Steps:** 1) start BlogApp 2) Connection settings: database, the two secrets, media storage; press **Test** 3) save, sign in 4) upload an image on `/admin/images` 5) open `/resume` 6) repeat the Analytics walkthrough above in BlogApp.
- **Expected:** the probe passes; with SFTP media storage the image appears on the website; Analytics, the ratings dialog and Copy numbers behave as on the website.
- **Covers:** REQ-UI-051, REQ-UI-063, REQ-UI-064, REQ-FN-062

### Booking link (`/admin/profile`, `/settings` SEO & Social tab, `/`, `/resume`, `/about`) — added 2026-11-30
- **Sign in as:** 1, then none
- **Steps:** 1) Manage profile → Social links → **Booking link**: type your booking page; save 2) as a reader open Home, Résumé and About 3) blank the profile's link; put one in Settings → SEO & Social → **Booking link**; save 4) reload the three pages 5) blank both.
- **Expected:** 2) "Book a call" with a calendar icon in the résumé hero, the Contact box (Home and Résumé) and About, opening your page in a new tab 4) the same, with the Settings link 5) no "Book a call" anywhere.
- **Covers:** REQ-FN-064, REQ-UI-076, REQ-UI-077

## Automated tests

```
cmd.exe /c "dotnet test tests\TechieBlog.Tests\TechieBlog.Tests.csproj"
```
Unit, integration and source-convention tests (1 627 passing, 8 skipped on 2026-11-30). Browser specs in `tests/verify` run only on a throwaway `tbtest_` database: `ThrowawaySiteRun` makes it, boots nothing itself, runs the command in `TechieBlogSiteCheckCommand` with `TB_SMOKE_DB` set, and drops it; Playwright refuses to start unless the site serves that database's marker post, and every test helper refuses the name `TechieBlog` (gate `TestDatabaseIsolationTests`). Example run: `tests/.artifacts/build-phase-20261130/throwaway.sh`.

## Known limitations

- **Text typed in a form's first seconds can be lost** while the page becomes live; wait for the page to settle (all forms, found 2026-11-30).
- **About's GitHub, Twitter and LinkedIn buttons open the bare sites**, not your profiles; only "Book a call" uses your link.
- **Found by reading the code on 2026-11-02, not reproduced** (DevGuide Known issues): an Author could open and edit any post (REQ-UI-016, fixed 2026-11-05: the editor and the preview now refuse another author's post); search filters are not applied (REQ-UI-011); tag links can miss the archive (REQ-UI-007); scheduled publish drops series membership (REQ-FN-016); "Pending Comments" counts rejected and spam (REQ-FN-036).
- **TF-002:** the boot script's NAT-mode WSL fix is untested here; this machine now runs mirrored networking.
- **Mail is set on the Settings screen** (REQ-FN-033, 2026-11-26): real delivery is proven against a local mail catcher, not yet against Gmail or the live mail host — the owner's first "Send test mail" after deploy is that check. Port 465 is not supported; use 587.
- **CI cannot restore TrBlazeUI** until the `TrBlazeUiPackagesToken` repository secret exists (owner, REQ-NFR-017).
- **The deploy pipeline has never run against the VPS** (REQ-NFR-038); `docs/Prod-Deploy-Checklist.md`.
- **Where readers came from starts empty:** referring sites are recorded only from the deploy that adds migration 033; older views show as "Direct or unknown" (REQ-UI-071).
- **Analytics ratings changed meaning on 2026-11-21:** unconfirmed ratings no longer count there, so a post rated only by an unconfirmed address shows "No ratings" (REQ-UI-044, REQ-FN-063).
- **Test database:** post 522 (`fxv0-markdown-showcase-3`) holds one confirmed and one unconfirmed test rating (`@example.test`) that the automated tests use.
- **No screen-reader pass has been run**; axe reports 0 violations (REQ-NFR-006, REQ-NFR-007).

## Platform notes

- **BlogApp media storage:** uploads stay on the local machine unless **Change connection → Media storage** is SFTP to `/srv/data/techieblog/uploads`; press **Test** first (it writes, reads back and deletes a file). The SFTP path has not been exercised with the real server's credentials (REQ-FN-062).
- **BlogApp before 2026-08-22** saved uploads under `%LOCALAPPDATA%\TechieBlog\BlogApp\wwwroot\uploads` and `C:\srv\data\techieblog\uploads`; **Send to server** on the same panel pushes them up with the same file names.
- **BlogApp test runs:** `BlogApp.exe --profile <absolute folder>` keeps the connection, logs, uploads and WebView2 data in that folder and never reads the saved connection; without it BlogApp behaves as before.
- **Deploy order for the 2026-11-21 changes:** deploy the website first (it applies migration 033), then rebuild BlogApp; until then BlogApp's Where readers came from card stays empty.
- **BlogApp thumbnails** do not load against a plain-http local site (mixed content); production uses https.
- **WSL:** WSL `dotnet` cannot build the whole solution; use `cmd.exe /c "dotnet …"`. Bind `0.0.0.0` when a WSL-side browser must reach a Windows-side host.
