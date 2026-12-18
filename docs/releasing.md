# Release a new version

CI builds each release from a tag. A release has one zip per Windows target,
`win-x64` and `win-arm64`, plus `SHA256SUMS.txt`. Each zip holds a single
self-contained `AirCombatUI.exe`, so players don't need to install .NET.
There are no Linux or macOS builds because the UI uses Windows Forms.

Every pull request runs the same packaging step and attaches the zips to the
workflow run. If the pull request passes, the release build works.

## Steps

1. On a branch, set `<Version>` in `Directory.Build.props` to the new version.
   The About box shows it. Open a pull request and merge it once CI passes.
2. Tag the merge commit and push the tag:

   ```sh
   git switch main
   git pull --ff-only
   git tag -a v0.3.0 -m "Air Combat Simulator v0.3.0"
   git push origin v0.3.0
   ```

3. The [Build workflow](../.github/workflows/build.yml) tests the tag again,
   packages both zips and creates the GitHub release with generated notes. It
   stops if the tag doesn't match `<Version>`.
4. Edit the release notes on GitHub if they need more than the pull request
   titles.

If a run fails before it creates the release, fix the cause on `main`. Then
delete the tag on GitHub and locally, and tag the fixed commit.

## Build a zip yourself

This works on Windows, Linux or macOS:

```sh
dotnet publish src/AirCombatUI/AirCombatUI.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/win-x64
```

Players only need `publish/win-x64/AirCombatUI.exe`. The `.pdb` files are for
debugging. Use `-r win-arm64` for Windows on Arm.
