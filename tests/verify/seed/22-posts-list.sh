#!/usr/bin/env bash
# Seed for the "22-posts-list" mockup (verify-phase step 4, group W0). Idempotent; drives the app through its own UI.
# Contract: TF_BASE = app address; exit 0 when the app is in the drawn state. Prints TF_ROUTE lines for parameter values.
set -euo pipefail
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
export TF_BASE="${TF_BASE:?TF_BASE must name the site booted on the throwaway database}"
# Owner rule 2026-11-30: refuse unless TB_SMOKE_DB is a throwaway tbtest_ database the site reads.
source "$HERE/_testdb.sh"
exec node "$HERE/_content.mjs" seed post:markdown post:programming post:draft --print-route
