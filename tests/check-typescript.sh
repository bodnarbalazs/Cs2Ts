#!/usr/bin/env bash
set -euo pipefail
shopt -s globstar nullglob

repo=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
generator="$repo/bin/Debug/net11.0/Cs2Ts.dll"
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
tsc=(pnpm --package=typescript@5.9.3 dlx tsc)
if (( $# > 0 )); then
  tsc=("$@")
fi
flags=(--noEmit --strict --module esnext --moduleResolution bundler --verbatimModuleSyntax --pretty false)

for fixture in Version124 Closed ClosedPositional ClosedImportCollision ClosedMissingLeaf; do
  (cd -- "$repo/tests/Fixtures/$fixture/Source" && dotnet "$generator" "$work/$fixture")
done
consumers="$repo/tests/Fixtures/Closed/Consumers"
cp -- "$consumers/exhaustive.ts" "$work/Closed/"
"${tsc[@]}" "${flags[@]}" "$work"/**/*.ts
echo "Exhaustive switch and generated fixtures: PASS (tsc exit 0)"

is_only_missing_case_error() {
  local expected="(^|/)non-exhaustive\.ts\([0-9]+,[0-9]+\): error TS2322: Type 'StartTimerAction' is not assignable to type 'never'\.$"
  [[ $1 != *$'\n'* && $1 =~ $expected ]]
}

cp -- "$consumers/non-exhaustive.ts" "$work/Closed/"
if diagnostics=$("${tsc[@]}" "${flags[@]}" "$work"/Closed/**/*.ts 2>&1); then
  echo "Non-exhaustive switch unexpectedly passed" >&2
  exit 1
else
  status=$?
  printf '%s\n' "$diagnostics"
  if ! is_only_missing_case_error "$diagnostics"; then
    echo "Expected exactly one missing-case TS2322 diagnostic" >&2
    exit "$status"
  fi
  echo "Non-exhaustive switch: rejected as expected (tsc exit $status)"
fi

if diagnostics=$("${tsc[@]}" "${flags[@]}" "$work"/Closed/**/*.ts "$consumers/additional-error.ts" 2>&1); then
  echo "Mixed-error fixture unexpectedly passed" >&2
  exit 1
fi
if [[ $diagnostics != *'non-exhaustive.ts'* ||
  $diagnostics != *"error TS2322: Type 'string' is not assignable to type 'number'."* ||
  $diagnostics != *"error TS2304: Cannot find name 'unknownName'."* ]] ||
  is_only_missing_case_error "$diagnostics"; then
  printf 'Mixed-error fixture did not produce and reject the expected diagnostics:\n%s\n' "$diagnostics" >&2
  exit 1
fi
echo "Mixed-error fixture: rejected by the single-diagnostic check"
