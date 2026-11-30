---
project: TechieBlog
last_updated: 2026-11-30
current_phase: Phase 1 of 1 (Whole product (kept as one plan by owner de…) · UAT — handoff done, 176 of 176 verified, 11 not applicable
last_verified_build: PASS
last_verified_date: 2026-11-30
---

# TechieBlog — Status

## Where I am

Phase 1 of 1 (Whole product (kept as one plan by owner decision, 2026-10-27)). Every row is Verified (176 of 176, 11 not applicable). Added today: a "Booking link" field on Manage profile and Site Settings, shown as "Book a call" on Home, Résumé and About; TrBlazeUI 2.2.8 (no card moved, measured before and after). Tests now refuse the owner's database by name. Build PASS; nothing is deployed.

## Next command to run

Claude Code:
```
(owner) set current_phase to Released after UAT — no agent command
```
OpenCode:
```
(owner) set current_phase to Released after UAT — no agent command
```
Why: every row in this phase's scope is terminal and handoff has run; waiting on the owner; working docs/TechieBlog-Checklist.md.

## Open requirements

| Status | Count |
|---|---|
| Not Started | 0 |
| In Progress | 0 |
| Implemented | 0 |
| Needs re-verify | 0 |
| Blocked | 0 |

- None

## Known blockers

- Owner-only: deploy (migration 034 runs on the live database at the first start), then type the booking link on Manage profile or Site Settings.
- Owner-only: set up mail on the live Settings screen (Prod-Deploy-Checklist §7 step 6); live mail delivery is unproven until that test mail.
- Owner-only: CI secret `TrBlazeUiPackagesToken` (REQ-NFR-017); revoke the old GitHub token (REQ-NFR-025); drop `fxd_techieblog`, the 34 `fxv*@example.com` accounts, and the leftover `tbtest_20261130044748_6a07e576115f43bfb1`.

## Verification log

Last five passes; older passes live in `docs/metrics/gates.jsonl`.

| Date | Phase | Result | Status table |
|---|---|---|---|
| 2026-11-21 | build-phase | 165/165 Verified, 12 N/A | docs/TechieBlog-Checklist.md#requirements-status |
| 2026-11-26 | triage-and-fix | 169/169 Verified, 11 N/A | docs/TechieBlog-Checklist.md#requirements-status |
| 2026-11-27 | triage-and-fix | 172/172 Verified, 11 N/A | docs/TechieBlog-Checklist.md#requirements-status |
| 2026-11-30 | build-phase | 176/176 Verified, 11 N/A | docs/TechieBlog-Checklist.md#requirements-status |
| 2026-11-30 | handoff-phase | 176/176 Verified, 11 N/A | docs/TechieBlog-Checklist.md#requirements-status |

## Library feedback summary

- TechieFlow: 1 open · 3 fixed upstream, not yet re-checked (TF-004, TF-003, TF-001) · 1 closed — docs/TechieBlog-TechieFlow-Feedback.md
- TrBlazeUI: 0 open · 4 closed (TR-078 closed 2026-11-30 on 2.2.8) — docs/TechieBlog-TrBlazeUI-Feedback.md

## Standards compliance

- Last check 2026-11-30: 0 findings, see the checklist Remarks.

## Deferred / future

- About's GitHub, Twitter and LinkedIn buttons open the bare sites, not the owner's profiles.
- Typing in a form in its first seconds can be lost while the page becomes live (all forms).
- Older verify specs expect the owner's data; `cluster-b.spec.ts` throws on load.
- `PostgresFixture` (opt-in) starts a second database container; not run.
- Speaking banner contrast: checker blind spot. Mail port 465 unsupported.
- WebView2 file-dialog crash avoided, not fixed upstream; SFTP path not exercised.
- BlogApp thumbnails fail on plain-http local sites.
