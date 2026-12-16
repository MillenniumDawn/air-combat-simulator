# Air Combat Simulator

Compare two air wings using Hearts of Iron IV stats and defaults based on
Millennium Dawn. You don't need to install the game or the mod.

## Run on Windows

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
From the repository root, run:

```sh
dotnet run --project AirCombatUI/AirCombatUI.csproj
```

The Windows Forms app requires Windows. You can [build the solution and run the
tests](CONTRIBUTING.md#build-and-test) on Linux and macOS too.

## Try a comparison

1. Press **Enter** or click **Run comparison**. The two wings start with the
   same stats. With the built-in settings and one sortie, both show `0.5`
   under **Damage taken**.
2. Change a value in either wing. Both results clear until you run again.
   **Occupation** and **Radar** take fractions from `0` to `1`, not percentages.
3. Change **Sorties** and run again. The results show total damage taken by
   each wing, not the number of planes lost. Each sortie starts with the same
   plane counts.

Names are optional. Plane and sortie counts must be positive whole numbers.
Defense, speed and agility must be positive. Attack can be zero.

## Saved planes and settings

The app stores two JSON files next to the executable. With the command above,
that's `AirCombatUI/bin/Debug/net10.0-windows/`.

- `planes.txt` stores named plane designs. **Save designs** adds or updates
  both designs. Use different names or leave one blank to save just the other.
  Load a design from either dropdown without changing plane count or support.
  **Delete designs** removes matching names from the list. Click **Save designs**
  to keep deletions after you close the app.
- `defines.txt` stores simulation settings. The app creates it on first launch
  and reads it on startup. It doesn't import settings from your mod folder or
  overwrite an existing file.

Back up these files before clearing the build directory or switching versions.
To keep your designs, copy `planes.txt` to the new output directory. To try
new defaults, close the app, rename your old `defines.txt` and restart.
