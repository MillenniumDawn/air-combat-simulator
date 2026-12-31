# Use with other mods

The simulator isn't tied to Millennium Dawn. It follows the Hearts of Iron IV
air combat rules, and every number you can tune lives in `defines.txt`. To
model vanilla or another mod, copy that mod's air defines into `defines.txt`
and enter plane stats from that mod.

## Keep one folder per mod

The app reads `defines.txt` and `planes.txt` from its own folder. Extract a
separate copy of the [release](../README.md#download) for each mod, such as
`AirCombat-Vanilla` and `AirCombat-MD`. Each folder keeps its own settings and
designs.

Start the app once in a new folder so it writes the default `defines.txt`.
Close it, edit the file, then start it again. The app reads the file only on
startup.

## Find a mod's air defines

The game loads vanilla `common/defines/00_defines.lua` first. Vanilla lists
the air values inside an `NAir = { ... }` block. Mods override single values
in their own `common/defines/*.lua` files with lines like this:

```lua
NDefines.NAir.DETECT_CHANCE_FROM_RADARS = 0.85
```

For each define in the table below, use the mod's override if it has one.
Otherwise use the vanilla value. To list a mod's overrides on Windows, run
this in PowerShell from the mod folder:

```powershell
Select-String -Path common\defines\*.lua -Pattern 'NDefines\.NAir\.'
```

On Linux or macOS:

```sh
grep -n 'NDefines\.NAir\.' common/defines/*.lua
```

## Match `defines.txt` to the game

`defines.txt` is JSON. Use `.` for decimals. A key you leave out takes the
built-in Millennium Dawn value, so for another mod keep every key.

When the app starts, it names keys it doesn't know and values it can't use. No
value can be negative. `AirWingMaxSpeed`, `BiggestAgilityFactorDiff`,
`SpeedFactorDiff` and `DetectChanceFromAircraftsEffectiveCount` must be at
least `1`. `BaseDamageMultuplier` is misspelled in saved files, so the app
accepts `BaseDamageMultiplier` too.

| `defines.txt` key | Game define in `NAir` | Notes |
| --- | --- | --- |
| `AirWingMaxSpeed` | `AIR_WING_MAX_STATS_SPEED` | Divides the top speed bonus. |
| `CombatDamageStatMultiplier` | `COMBAT_DAMAGE_STATS_MULTILPIER` | The game spells it this way. |
| `BiggestAgilityFactorDiff` | `BIGGEST_AGILITY_FACTOR_DIFF` | Caps the agility penalty. Damage never goes below zero. |
| `AgilityDamageReduction` | `COMBAT_BETTER_AGILITY_DAMAGE_REDUCTION` | |
| `SpeedFactorDiff` | `BIGGEST_SPEED_FACTOR_DIFF` | Caps the relative speed bonus. |
| `BetterSpeedDamageIncrease` | `COMBAT_BETTER_SPEED_DAMAGE_INCREASE` | |
| `SpeedDamageBonusFactor` | `TOP_SPEED_DAMAGE_BONUS_FACTOR` | |
| `DetectChanceFromOccupation` | `DETECT_CHANCE_FROM_OCCUPATION` | |
| `DetectChanceFromRadars` | `DETECT_CHANCE_FROM_RADARS` | |
| `DetectChanceFromAircrafts` | `DETECT_CHANCE_FROM_AIRCRAFTS` | |
| `DetectChanceFromAircraftsEffectiveCount` | `DETECT_CHANCE_FROM_AIRCRAFTS_EFFECTIVE_COUNT` | Planes beyond this number add no detection. Must be a positive whole number. |
| `BaseDamageMultuplier` | None | Scales all damage before dividing by the target's defense. Keep `0.01` unless you calibrate against in-game losses. |
| `AirWingMaxStatsAgility` | `AIR_WING_MAX_STATS_AGILITY` | Saved, but not used yet. |
| `DefaultCarrierFactor` | None | Saved, but not used yet. |

The simulator doesn't read these, so changing them in a mod won't change
results here:

- `COMBAT_MULTIPLANE_CAP`. Each side can use up to 3 attackers per detected
  enemy plane, the vanilla value.
- `COMBAT_DAMAGE_SCALE` and the night, weather, carrier and detection
  efficiency defines.

### Example: vanilla

These values come from `00_defines.lua` in game version 1.20.2.1. Check your
own install, since patches change them.

```json
{
  "AirWingMaxSpeed": 800,
  "AirWingMaxStatsAgility": 100,
  "CombatDamageStatMultiplier": 0.2,
  "DefaultCarrierFactor": 0.1,
  "BiggestAgilityFactorDiff": 4.0,
  "BaseDamageMultuplier": 0.01,
  "DetectChanceFromOccupation": 0.1,
  "DetectChanceFromRadars": 0.5,
  "DetectChanceFromAircrafts": 0.8,
  "DetectChanceFromAircraftsEffectiveCount": 3000,
  "AgilityDamageReduction": 0.45,
  "BetterSpeedDamageIncrease": 0.65,
  "SpeedFactorDiff": 3.5,
  "SpeedDamageBonusFactor": 0.025
}
```

### Built-in defaults and Millennium Dawn

The built-in defaults match the [Millennium Dawn revision][md-defines] linked
in CONTRIBUTING. Millennium Dawn doesn't override `BIGGEST_SPEED_FACTOR_DIFF`
or `TOP_SPEED_DAMAGE_BONUS_FACTOR`, so `SpeedFactorDiff` and
`SpeedDamageBonusFactor` use the vanilla values from game version 1.20.2.1.

Before 0.2.1, `CombatDamageStatMultiplier` defaulted to `0.2` and
`SpeedFactorDiff` to `2.5`. The app never overwrites `defines.txt`, so an
older file keeps those values. Rename it and restart the app to get the
current defaults.

## Import planes from a mod

Click **Import from mod** and choose the mod's folder, the one that holds
`common` and `history`. The app adds the planes it finds to `planes.txt` and
keeps any design you already saved under the same name. Importing also saves
any deletions you haven't saved yet.

It reads two kinds of plane:

- **Planes with fixed stats**, such as Millennium Dawn's `AS_Fighter5`. They
  come from `common/units/equipment/` exactly as the file writes them, and are
  named by their equipment id.
- **Plane designer variants** from `create_equipment_variant` in country
  histories, scripted effects, focuses, events and decisions, such as
  `F-15C Eagle`.
  These are estimates. Each stat is the airframe's value plus what the modules
  and upgrades add, times one plus their multipliers. Module stats that only
  apply to some missions count when the mission list includes
  `air_superiority`. When several countries define a variant with the same
  name, the first one found is kept. A variant takes over the modules and
  upgrades it doesn't list from its `parent_version`, which is looked up among
  the variants of the same file.

The estimate leaves out research bonuses, MIO and design company bonuses, the
weight and thrust penalty to speed, and doctrines. Compare an imported design
with its stats in the game's plane designer before relying on it, and correct
the saved values if they differ. The app can't compare a design whose estimated
speed, agility or defense is zero or less. It leaves those out and names them.

## Enter plane stats

Use the final stats the game shows for a design, after modules and upgrades.
Don't copy the base values from the airframe files in
`common/units/equipment/`, since modules and upgrades change them.

| App field | In game | Equipment stat |
| --- | --- | --- |
| Attack | Air attack | `air_attack` |
| Defense | Air defense | `air_defence` |
| Agility | Agility | `air_agility` |
| Speed | Maximum speed | `maximum_speed` |

The simulator doesn't apply doctrines, aces or other combat modifiers. If one
matters, add its effect to the stats yourself.

**Occupation** is the share of the air region you control, and **Radar** is
its radar coverage. Both take fractions from `0` to `1`.

## Share a preset

A preset is a folder with `defines.txt` and `planes.txt`. To share one for
your mod, send both files. Players copy them next to `AirCombatUI.exe` before
starting the app.

`planes.txt` is a JSON list. Each design needs a name:

```json
[
  { "Name": "Example fighter", "Attack": 10, "Defense": 4, "Agility": 100, "Speed": 500 }
]
```

[md-defines]: https://github.com/MillenniumDawn/Millennium-Dawn/blob/ce5ba1e2c6eae9bfe7b5e50f79cf5399ac2f7cd3/common/defines/MD_defines.lua#L465-L488
