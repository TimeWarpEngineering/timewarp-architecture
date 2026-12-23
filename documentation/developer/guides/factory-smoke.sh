#!/usr/bin/env bash
# Run from the Architecture checkout. Only the public repository metadata is simulated.
# Bash keeps the disposable Git environment and gh shim outside the CLI under test.
# We must observe self-install failing, replace that CLI and retry in the same checkout.
# TemplateSmokeRunner still owns packing and validation of the generated app.
set -euo pipefail
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_COMMON_DIR GIT_PREFIX
root=$(git rev-parse --show-toplevel)
cd "$root"
./bin/dev template-smoke --variant SmokeDefault
hive="$root/artifacts/template-smoke/cli-home"
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT
export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 GIT_ALLOW_PROTOCOL=file
export GANDA_HOME="$scratch/ganda"
mkdir -p "$scratch/bin" "$scratch/github.com/Example"
cat > "$scratch/bin/gh" <<'GH'
#!/bin/sh
case "$*" in
  'repo view Example/smokedefault --json isPrivate') echo '{"isPrivate":false}' ;;
  *) echo "Unexpected GitHub operation: $*" >&2; exit 1 ;;
esac
GH
chmod +x "$scratch/bin/gh"
export PATH="$scratch/bin:$PATH"
cd "$scratch"
git init -q --bare -b master github.com/Example/smokedefault.git
git clone -q github.com/Example/smokedefault.git smokedefault
cd smokedefault
git config user.name Smoke
git config user.email smoke@example.invalid
git commit -qm initial --allow-empty
git push -qu origin master
ganda repo init
echo "Existing board notes" > kanban/notes.md
git add .
git commit -qm scaffold
git push -q
ganda repo audit

# The template is staged separately so the factory's board and local Git state never get overlaid.
cp -a kanban "$scratch/board"
cp .git/config "$scratch/config"
DOTNET_CLI_HOME="$hive" dotnet new timewarp-architecture -n SmokeDefault -o "$scratch/app" \
  --api true --grpc true --web true --yarp true --postgres true
# Reuse the validated platform pins and mapped local feed, including before publication.
smoke="$root/artifacts/template-smoke/work/SmokeDefault"
cp "$smoke/Directory.Packages.props" "$scratch/app/"
# Scope the file feed to MSBuild restore. Ganda queries HTTP package sources for currency.
export RestoreConfigFile="$smoke/NuGet.config"
export NUGET_FALLBACK_PACKAGES="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
export NUGET_PACKAGES="$scratch/packages"
rsync -a --exclude=/.git --exclude=/kanban/ "$scratch/app/" ./

# beta.44: a simple overlay leaves the factory's sample stub in the CLI compile glob.
install=(dotnet run --file tools/dev-cli/dev.cs -- self-install)
if "${install[@]}" > "$scratch/overlay.log" 2>&1; then
  echo "Expected the unmodified factory stub to fail compilation" >&2
  exit 1
fi
cat "$scratch/overlay.log"
grep -Eq 'verify-samples-command.cs.*error (CA1515|TWA0053)' "$scratch/overlay.log"
# Replace the entire disposable scaffold CLI, including its nested props and stale build output.
rsync -a --delete "$scratch/app/tools/dev-cli/" tools/dev-cli/
rm -f bin/dev bin/dev.dbg

# Check the stock template before the audit fixer can change it.
if grep -E '^[[:space:]]*dev-cli-capabilities\.' "$root/.editorconfig"; then
  echo "Architecture must keep the default CLI checks" >&2
  exit 1
fi
diff -u <(grep -E '^[[:space:]]*dev-cli-capabilities\.' .editorconfig) - <<'EXPECTED'
dev-cli-capabilities.require-check-version = false
dev-cli-capabilities.require-verify-samples = false
EXPECTED

# Import only reviewed counts for paths actually supplied by this template revision.
baseline=.tools/timewarp/ganda/audit/suppression-baseline.json
revision=$(git -C "$root" rev-parse HEAD)
echo "Architecture suppression policy $revision:$baseline"
git -C "$root" show "$revision:$baseline" > "$scratch/approved.json"
(cd "$scratch/app" && find . -type f -printf '%P\n') > "$scratch/files"
jq --rawfile paths "$scratch/files" '
  ($paths | split("\n") | INDEX(.)) as $imported |
  .files |= with_entries(select($imported[.key] != null))
' "$scratch/approved.json" > "$baseline"
jq -e '.files["Directory.Build.targets"]["1591"] == 1' "$baseline"
grep -Fq '<GenerateDocumentationFile>true</GenerateDocumentationFile>' Directory.Build.props
grep -Fxq 'dotnet_diagnostic.IDE0005.severity = warning' .editorconfig
git add .
ganda repo audit --fix
"${install[@]}"
./bin/dev build
./bin/dev test source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs
ganda repo audit
# Negative controls run only after the unmodified app passes.
expect_missing() {
  local command=$1
  if ganda repo audit > "$scratch/control.log" 2>&1; then
    echo "Audit accepted a missing $command command" >&2
    exit 1
  fi
  cat "$scratch/control.log"
  grep -Fq ' 1 failed,' "$scratch/control.log"
  grep -Fq "dev-cli-capabilities Error Missing required commands: $command" "$scratch/control.log"
}
cp .editorconfig "$scratch/config.original"
sed -i '/^dev-cli-capabilities\.require-check-version = false$/d' .editorconfig
expect_missing check-version
mv "$scratch/config.original" .editorconfig

mv bin/dev bin/dev-original
cat > bin/dev <<'CONTROL'
#!/usr/bin/env bash
set -euo pipefail
original="$(dirname "$0")/dev-original"
if [[ "$*" != --capabilities ]]; then
  exec "$original" "$@"
fi
"$original" "$@" | jq 'del(.endpoints[] | select(.pattern == "clean"))'
CONTROL
chmod +x bin/dev
expect_missing clean
mv bin/dev-original bin/dev
diff -r "$scratch/board" kanban
cmp "$scratch/config" .git/config
echo "Factory import smoke passed"
