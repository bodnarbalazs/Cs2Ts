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

for fixture in Version124 Closed; do
  (cd -- "$repo/tests/Fixtures/$fixture/Source" && dotnet "$generator" "$work/$fixture")
done
consumers="$repo/tests/Fixtures/Closed/Consumers"
cp -- "$consumers/exhaustive.ts" "$work/Closed/"
"${tsc[@]}" "${flags[@]}" "$work"/{Version124,Closed}/**/*.ts
echo "Exhaustive switch and generated fixtures: PASS (tsc exit 0)"

cp -- "$consumers/non-exhaustive.ts" "$work/Closed/"
if diagnostics=$("${tsc[@]}" "${flags[@]}" "$work"/Closed/**/*.ts 2>&1); then
  echo "Non-exhaustive switch unexpectedly passed" >&2
  exit 1
else
  status=$?
  printf '%s\n' "$diagnostics"
  if [[ $diagnostics != *'non-exhaustive.ts'* || $diagnostics != *"error TS2322: Type 'StartTimerAction' is not assignable to type 'never'."* ]]; then
    exit "$status"
  fi
  echo "Non-exhaustive switch: rejected as expected (tsc exit $status)"
fi
