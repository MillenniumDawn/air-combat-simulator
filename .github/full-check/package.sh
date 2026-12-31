#!/bin/bash
# Packages the app from main and the app with all fixes like a release does, and the program that drives them.
set -euo pipefail
publish() {
  local source=$1 name=$2 rid
  for rid in win-x64 win-arm64; do
    dotnet publish "$source/src/AirCombatUI/AirCombatUI.csproj" -c Release -r "$rid" --self-contained \
      -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
      -p:IncludeNativeLibrariesForSelfExtract=true -o "$RUNNER_TEMP/$name-$rid"
    mkdir -p "dist/$rid/$name"
    cp "$RUNNER_TEMP/$name-$rid/AirCombatUI.exe" "dist/$rid/$name/"
  done
}
git worktree add -q "$RUNNER_TEMP/main" origin/main
publish "$RUNNER_TEMP/main" main
publish . fixed
for rid in win-x64 win-arm64; do
  dotnet publish .github/full-check/drive.csproj -c Release -r "$rid" -o "dist/$rid/driver"
  gh release download v0.2.1 --repo "$GITHUB_REPOSITORY" --pattern "*$rid.zip" --dir "$RUNNER_TEMP/release"
  unzip -q "$RUNNER_TEMP/release/AirCombatSimulator-0.2.1-$rid.zip" -d "dist/$rid/release"
done
ls -l dist/*/*/AirCombatUI.exe
