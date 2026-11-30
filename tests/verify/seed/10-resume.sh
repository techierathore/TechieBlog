#!/usr/bin/env bash
# Seed for the "10-resume" mockup (and 01-home / 08-about's "Book a call", REQ-UI-077): sets the site
# owner's booking link through Manage profile. Contract: TF_BASE = app address; exit 0 in the drawn state.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
export TF_BASE="${TF_BASE:?TF_BASE must name the site booted on the throwaway database}"
# Owner rule 2026-11-30: refuse unless TB_SMOKE_DB is a throwaway tbtest_ database the site reads.
source "$HERE/_testdb.sh"
exec node "$HERE/_booking.mjs"
