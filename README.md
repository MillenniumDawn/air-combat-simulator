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

1. Enter the same stats on both sides: `10` attack, `4` defense, `500` speed,
   `100` agility and `100` planes. You can leave the names blank.
2. Set both **Occupation factor** and **Radar factor** to `0` on each side.
   These fields take fractions from `0` to `1`, not percentages.
3. Set **Sorties count** to `1` and click **Start**. Both sides should take
   the same damage.

The results show damage taken by each wing, not the number of planes lost.
Plane counts stay fixed between sorties, so doubling the number of sorties
doubles both totals.

## Saved planes and settings

The app stores two JSON files next to the executable. With the command above,
that's `AirCombatUI/bin/Debug/net10.0-windows/`.

- `planes.txt` stores named plane designs. **Save** writes both named designs
  and updates any matching names. Select a saved design from either dropdown.
  **Delete** removes the named designs from the list. Click **Save** to keep
  the deletion after you close the app.
- `defines.txt` stores simulation settings. The app creates it on first launch
  and reads it on startup. It doesn't import settings from your mod folder or
  overwrite an existing file.

Back up these files before clearing the build directory or switching versions.
To keep your designs, copy `planes.txt` to the new output directory. To try
new defaults, close the app, rename your old `defines.txt` and restart.
