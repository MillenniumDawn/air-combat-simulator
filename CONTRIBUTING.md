# Contributing

Work on a branch from `main`. Keep each pull request focused on one change.

## Build and test

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0),
not just the runtime. From the repository root, check that `dotnet --version`
prints `10.0.x`, then run:

```sh
dotnet build AirCombatSimulator.sln -c Release
dotnet test AirCombatSimulator.sln -c Release --no-build
```

These are the [CI commands](.github/workflows/build.yml). The build restores
NuGet packages and compiles all three projects. Running `dotnet test` alone
won't compile the Windows Forms app because the tests only reference the library.

Linux and macOS can cross-compile the UI. For UI changes, [run the app on
Windows](README.md#run-on-windows) and check the affected controls. If you
couldn't run it, say so in the pull request.

## Where to make changes

- `AirCombatSimulator/Services/CombatService.cs` runs the simulation. For a
  calculation change, add a case to `AirCombatSimulator.Tests/CombatServiceTests.cs`.
  Use explicit settings and show how you got the expected result.
- `AirCombatSimulator/Data/DataService.cs` loads saved designs and settings.
  Keep existing `defines.txt` and `planes.txt` files readable. When changing
  defaults, update `DataServiceTests.cs` and link to the exact revision of
  [Millennium Dawn's air defines][defines] you used.
- `AirCombatUI/Form1.cs` handles the form. Keep calculations in the library
  so they can be tested without Windows.

## Open a pull request

Target `main`. Explain what changed, why, and which checks you ran. For a
result that changed, include the inputs and the old and new totals. Note any
custom settings needed to reproduce it.

[defines]: https://github.com/MillenniumDawn/Millennium-Dawn/blob/ce5ba1e2c6eae9bfe7b5e50f79cf5399ac2f7cd3/common/defines/MD_defines.lua#L474-L487
