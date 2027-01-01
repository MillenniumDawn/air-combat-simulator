# Air Combat Simulator

Compare two air wings using Hearts of Iron IV stats and defaults based on
Millennium Dawn. You don't need to install the game or the mod.

## Download

Get the latest build from
[Releases](https://github.com/MillenniumDawn/air-combat-simulator/releases/latest).
Pick `win-x64` for most PCs or `win-arm64` for Windows on Arm. Extract the zip
into its own folder and run `AirCombatUI.exe`. You don't need to install .NET.
To upgrade, extract the new zip into the same folder. It only contains the
exe, so your saved designs and settings stay.

The app is not signed, so Windows SmartScreen may warn you the first time.
To check the download, compare its hash with `SHA256SUMS.txt` from the same
release:

```powershell
Get-FileHash AirCombatSimulator-*-win-x64.zip
```

## Run from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
From the repository root, run:

```sh
dotnet run --project src/AirCombatUI/AirCombatUI.csproj
```

The Windows Forms app requires Windows. You can [build the solution and run the
tests](CONTRIBUTING.md#build-and-test) on Linux and macOS too.

## Try a comparison

1. Press **Enter** or click **Run comparison**. The two wings start with the
   same stats. With the built-in settings and one sortie, both show `0.75`
   under **Damage taken**. Hold the pointer over a result to see more digits.
2. Change a value in either wing. Both results clear until you run again.
   **Occupation** and **Radar** take fractions from `0` to `1`, not percentages.
3. Change **Sorties** and run again. The results show total damage taken by
   each wing, not the number of planes lost. Each sortie starts with the same
   plane counts. A small wing may detect no enemy plane and then deals no
   damage. The line at the bottom says so.

Names are optional. Plane and sortie counts must be positive whole numbers.
Defense, speed and agility must be positive. Attack can be zero. Type decimals
the way your Windows region writes them, such as `0.5` or `0,5`.

## Saved planes and settings

The app stores two JSON files next to the executable. For a release, that's
the folder you extracted. With `dotnet run`, it's
`src/AirCombatUI/bin/Debug/net10.0-windows/`. Builds before 0.2.0 used
`AirCombatUI/bin/Debug/net10.0-windows/`, so copy your files from there once.

- `planes.txt` stores named plane designs. **Save designs** adds or updates
  both designs. Use different names or leave one blank to save just the other.
  A save keeps what another open window of the app has saved in the meantime.
  The app keeps an empty `planes.txt.lock` file to coordinate writes. Leave it
  in place while the app is open; you don't need to back it up.
  Load a design from either dropdown without changing plane count or support.
  **Delete designs** removes matching names from the list. Click **Save designs**
  to keep deletions after you close the app. **Import from mod** adds the
  planes and designs of a mod folder, as described in
  [Import planes from a mod](docs/mod-support.md#import-planes-from-a-mod).
- `defines.txt` stores simulation settings. The app creates it on first launch
  and reads it on startup. It doesn't import settings from your mod folder or
  overwrite an existing file. If it can't create the file, it uses the built-in
  settings and says so.

Back up these files before clearing the build directory or switching versions.
To keep your designs, copy `planes.txt` to the new folder. To try new
defaults, close the app, rename your old `defines.txt` and restart.

## More

- [Use it with other mods](docs/mod-support.md): match `defines.txt` to vanilla
  or any mod, and read plane stats from the game.
- [Release a new version](docs/releasing.md).
- [Contribute](CONTRIBUTING.md).
