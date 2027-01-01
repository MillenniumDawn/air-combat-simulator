# Contributing

Work on a branch from `main`. Keep each pull request focused on one change.

## Build and test

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0),
not just the runtime. From the repository root, check that `dotnet --version`
prints `10.0.x`, then run:

```sh
dotnet build AirCombatSimulator.slnx -c Release
dotnet test AirCombatSimulator.slnx -c Release --no-build
dotnet format AirCombatSimulator.slnx
```

[CI](.github/workflows/build.yml) runs these commands on Linux and Windows,
and fails on any compiler warning or on code `dotnet format` would change.
The build restores NuGet packages and compiles all three projects. Linux and
macOS cross-compile the UI and run the library tests. Windows also runs the
form tests with an invisible window and temporary data files. The Linux run
also packages the Windows release zips. See [releasing](docs/releasing.md).

For layout changes, [run the app on Windows](README.md#run-from-source) and
check the affected controls at different window sizes. If you couldn't run
it, say so in the pull request.

The build also runs the recommended .NET analyzers. When one asks for a culture,
pass `CurrentCulture` for what the form shows and reads, and `InvariantCulture`
for files.

## Where to make changes

The app lives in `src/` and the tests in `tests/`. Settings shared by every
project, including the version, are in `Directory.Build.props`.

- `src/AirCombatSimulator/Services/CombatService.cs` runs the simulation. For
  a calculation change, add a case to
  `tests/AirCombatSimulator.Tests/CombatServiceTests.cs`. Use explicit
  settings and show how you got the expected result.
- `src/AirCombatSimulator/Data/DataService.cs` loads saved designs and
  settings. Keep existing `defines.txt` and `planes.txt` files readable.
- `src/AirCombatSimulator/Configuration/Defines.cs` holds the settings and
  their defaults. When changing a default, update `DataServiceTests.cs` and
  link to the exact revision of [Millennium Dawn's air defines][defines] you
  used. Don't rename a property, since it's a key in saved files. Give a new
  one an initial value, because older files won't have it, and a lowest value
  in `DescribeInvalidValues`.
- `src/AirCombatSimulator/Mod/` reads planes from a mod folder.
  `ScriptNode.cs` parses the script files and `ModPlaneImporter.cs` turns them
  into planes. Add cases to `ModPlaneImporterTests.cs`.
- `src/AirCombatUI/Form1.cs` handles actions, `Form1.Layout.cs` lays out the
  form and `WingEditor.cs` defines both editors. Keep calculations in the
  library.

## Open a pull request

Target `main`. Explain what changed, why, and which checks you ran. For a
result that changed, include the inputs and the old and new totals. Note any
custom settings needed to reproduce it.

[defines]: https://github.com/MillenniumDawn/Millennium-Dawn/blob/ce5ba1e2c6eae9bfe7b5e50f79cf5399ac2f7cd3/common/defines/MD_defines.lua#L474-L487
