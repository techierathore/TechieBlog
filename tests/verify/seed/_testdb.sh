# _testdb.sh - sourced by every seed script and shell helper under tests/verify (owner rule, 2026-11-30).
#
# Refuses to go on unless TB_SMOKE_DB names a throwaway tbtest_ database (made and dropped by
# tests/TechieBlog.Tests/Integration/ThrowawaySiteRun.cs) and the site at TF_BASE serves that database's
# marker post. The owner's database is refused by name. Same rule as tests/verify/_testdb.ts and
# tests/verify/seed/_testdb.mjs (kept in step by tests/unit/Ops/TestDatabaseIsolationTests.cs).
# Provides: test_db_name, test_psql "<sql>".

test_db_name() {
  local name="${TB_SMOKE_DB:-}"
  if printf '%s' "$name" | command grep -qiE '^techieblog$'; then
    echo "REFUSING: \"$name\" is the owner's database. Tests run only on a tbtest_ database." >&2; return 2
  fi
  if ! printf '%s' "$name" | command grep -qE '^tbtest_[a-z0-9_]{1,56}$'; then
    echo "REFUSING: TB_SMOKE_DB must name a throwaway tbtest_ database (made by ThrowawaySiteRun.cs); got \"$name\"." >&2; return 2
  fi
  printf '%s' "$name"
}

test_psql() {
  local name; name="$(test_db_name)" || return 2
  docker exec WinPostgre psql -U PgVectorAdmin -d "$name" -tA -c "$1"
}

test_assert_site_on_throwaway() {
  local name base slug
  name="$(test_db_name)" || return 2
  base="${1:-${TF_BASE:-}}"
  [ -n "$base" ] || { echo "REFUSING: TF_BASE is not set." >&2; return 2; }
  slug="${name//_/-}"
  local body
  body="$(curl -fsS "${base%/}/post/$slug" 2>/dev/null || true)"   # read whole: grep -q on a pipe trips pipefail
  if [[ "$body" != *"$name"* ]]; then
    echo "REFUSING: the site at $base does not serve the marker post of $name, so it is not on this run's throwaway database." >&2
    return 2
  fi
}

TEST_DB_NAME="$(test_db_name)" || exit 2
test_assert_site_on_throwaway || exit 2
