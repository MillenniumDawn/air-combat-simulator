using AirCombatSimulator.Models;

namespace AirCombatSimulator.Mod
{
    /// <param name="LeftOut">Names of the designs without speed, agility or defense, which can't be compared.</param>
    public sealed record ModPlaneImport(List<Plane> Planes, List<Plane> Designs, List<string> LeftOut);

    /// <summary>
    /// Reads plane stats from a mod folder (Millennium Dawn layout). Two kinds come out:
    /// <list type="bullet">
    /// <item>Planes with fixed stats, such as <c>AS_Fighter5</c>, exactly as the equipment file writes them.</item>
    /// <item>Plane designer variants from <c>create_equipment_variant</c>, estimated from the airframe,
    /// its modules and its upgrades. Research and other bonuses are left out.</item>
    /// </list>
    /// </summary>
    public static class ModPlaneImporter
    {
        // The stats the simulator uses, by the game's names.
        private static readonly string[] Stats = ["air_attack", "air_defence", "air_agility", "maximum_speed"];
        // Variant stats are read as the plane flies air superiority, the mission air combat is about.
        private const string Mission = "air_superiority";
        private const string VariantBlock = "create_equipment_variant";
        private static readonly byte[] VariantBytes = System.Text.Encoding.UTF8.GetBytes(VariantBlock);
        // The country history comes first, so its designs win over later ones with the same name.
        private static readonly string[] VariantFolders =
            ["history/countries", "common/scripted_effects", "common/national_focus", "events", "common/decisions"];

        public static ModPlaneImport Import(string modRoot)
        {
            var equipmentDir = Path.Combine(modRoot, "common", "units", "equipment");
            if (!Directory.Exists(equipmentDir))
            {
                throw new DirectoryNotFoundException($"No common/units/equipment folder in {modRoot}.");
            }

            var equipment = ReadEquipment(equipmentDir, out var duplicates);
            var modules = ReadDefinitions(Path.Combine(equipmentDir, "modules"), "equipment_modules");
            var upgrades = ReadDefinitions(Path.Combine(equipmentDir, "upgrades"), "upgrades");

            var planes = equipment.Values
                .Where(e => IsAir(e, equipment) && e.ValueOf("is_archetype") != "yes" && e.ValueOf("is_buildable") != "no")
                .Select(e => ToPlane(e.Key, id => Stat(e, id, equipment)))
                .Where(p => p.Speed > 0 && p.Agility > 0 && p.Defense > 0)
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToList();

            var designs = new List<Plane>();
            var leftOut = new List<string>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var variant in ReadVariants(modRoot))
            {
                var name = variant.ValueOf("name");
                var type = variant.ValueOf("type");
                var moduleBlock = variant.First("modules");
                var airframe = type == null ? null : Airframe(type, equipment, duplicates);
                if (string.IsNullOrWhiteSpace(name) || airframe == null || moduleBlock == null ||
                    !IsAir(airframe, equipment) || !names.Add(name))
                {
                    continue;
                }

                var parts = WithInherited(moduleBlock, DefaultModules(airframe, equipment))
                    .Select(slot => slot.Value != null && modules.TryGetValue(slot.Value, out var module) ? module : null)
                    .OfType<ScriptNode>()
                    .ToList();
                var levels = (variant.First("upgrades")?.Children ?? [])
                    .Where(u => u.Value != null && upgrades.ContainsKey(u.Key))
                    .Select(u => (Upgrade: upgrades[u.Key], Level: Number(u.Value)))
                    .ToList();
                var plane = ToPlane(name, id => DesignStat(airframe, id, equipment, parts, levels));
                if (plane.Speed > 0 && plane.Agility > 0 && plane.Defense > 0)
                {
                    designs.Add(plane);
                }
                else
                {
                    leftOut.Add(name);
                }
            }
            designs.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            leftOut.Sort(StringComparer.Ordinal);
            return new ModPlaneImport(planes, designs, leftOut);
        }

        private static Plane ToPlane(string name, Func<string, double> stat) =>
            new(name, Round(stat("air_attack")), Round(stat("air_defence")), Round(stat("air_agility")), Round(stat("maximum_speed")));

        private static double Round(double value) => Math.Round(value, 2);

        // (airframe + added) x (1 + multipliers). Modules add and multiply, and so do the mission blocks
        // that name air superiority. Each upgrade level adds its add_stats and multiplies by its own
        // stats and its multiply_stats.
        private static double DesignStat(ScriptNode airframe, string id, Dictionary<string, ScriptNode> equipment,
            List<ScriptNode> modules, List<(ScriptNode Upgrade, double Level)> upgrades)
        {
            double added = 0, multiplier = 0;
            foreach (var module in modules)
            {
                foreach (var block in StatBlocks(module))
                {
                    added += block.First("add_stats")?.NumberOf(id) ?? 0;
                    multiplier += block.First("multiply_stats")?.NumberOf(id) ?? 0;
                }
            }
            foreach (var (upgrade, level) in upgrades)
            {
                added += level * (upgrade.First("add_stats")?.NumberOf(id) ?? 0);
                multiplier += level * ((upgrade.NumberOf(id) ?? 0) + (upgrade.First("multiply_stats")?.NumberOf(id) ?? 0));
            }
            return (Stat(airframe, id, equipment) + added) * (1 + multiplier);
        }

        // A duplicate archetype D of archetype A gives every A_<n> a copy named D_<n>. The copy is
        // made here from A_<n>, with D's for_each changes to its stats applied.
        private static ScriptNode? Airframe(string type, Dictionary<string, ScriptNode> equipment, Dictionary<string, ScriptNode> duplicates)
        {
            if (equipment.TryGetValue(type, out var found)) return found;
            foreach (var duplicate in duplicates.Values)
            {
                var source = duplicate.ValueOf("archetype");
                if (source == null || !type.StartsWith(duplicate.Key + "_", StringComparison.Ordinal) ||
                    !equipment.TryGetValue(source + type[duplicate.Key.Length..], out var original))
                {
                    continue;
                }
                var children = original.Children.Where(c => c.Key != "archetype").ToList();
                children.Add(new ScriptNode("archetype", duplicate.Key, null));
                foreach (var id in Stats)
                {
                    if (duplicate.First("for_each")?.First(id) is not ScriptNode change) continue;
                    double value = Stat(original, id, equipment);
                    value = change.NumberOf("set") ?? value;
                    value += change.NumberOf("add") ?? 0;
                    value *= change.NumberOf("multiply") ?? 1;
                    children.RemoveAll(c => c.Key == id);
                    children.Add(new ScriptNode(id, value.ToString(System.Globalization.CultureInfo.InvariantCulture), null));
                }
                return new ScriptNode(type, null, children);
            }
            return null;
        }

        private static IEnumerable<ScriptNode> StatBlocks(ScriptNode module)
        {
            yield return module;
            foreach (var mission in module.All("mission_type_stats"))
            {
                if (mission.First("limit")?.Children.Any(c => c.Key == Mission) == true)
                {
                    yield return mission;
                }
            }
        }

        // An equipment's own stat, or its archetype's when it writes none.
        private static double Stat(ScriptNode node, string id, Dictionary<string, ScriptNode> equipment)
        {
            foreach (var current in Ancestors(node, equipment))
            {
                if (current.NumberOf(id) is double value) return value;
            }
            return 0;
        }

        private static bool IsAir(ScriptNode node, Dictionary<string, ScriptNode> equipment)
        {
            foreach (var current in Ancestors(node, equipment))
            {
                if (current.ValueOf("interface_category") == "interface_category_air") return true;
            }
            return false;
        }

        private static IEnumerable<ScriptNode> Ancestors(ScriptNode node, Dictionary<string, ScriptNode> equipment)
        {
            // There can be at most one synthetic airframe plus one visit per definition.
            int remaining = equipment.Count;
            for (var current = node; current != null && remaining-- >= 0; current = Archetype(current, equipment))
            {
                yield return current;
            }
        }

        private static ScriptNode? Archetype(ScriptNode node, Dictionary<string, ScriptNode> equipment)
        {
            var name = node.ValueOf("archetype");
            return name != null && name != node.Key && equipment.TryGetValue(name, out var archetype) ? archetype : null;
        }

        private static Dictionary<string, ScriptNode> ReadEquipment(string dir, out Dictionary<string, ScriptNode> duplicates)
        {
            var result = new Dictionary<string, ScriptNode>(StringComparer.Ordinal);
            duplicates = new Dictionary<string, ScriptNode>(StringComparer.Ordinal);
            foreach (var text in ReadFiles(dir))
            {
                var root = ScriptNode.Parse(text);
                AddBlocks(root.All("equipments").Concat(root.All("duplicate_archetypes")), result);
                AddBlocks(root.All("duplicate_archetypes"), duplicates);
            }
            return result;
        }

        private static Dictionary<string, ScriptNode> ReadDefinitions(string dir, string blockName)
        {
            var result = new Dictionary<string, ScriptNode>(StringComparer.Ordinal);
            foreach (var text in ReadFiles(dir))
            {
                AddBlocks(ScriptNode.Parse(text).All(blockName), result);
            }
            return result;
        }

        // The first definition of a name is the one kept.
        private static void AddBlocks(IEnumerable<ScriptNode> blocks, Dictionary<string, ScriptNode> result)
        {
            foreach (var entry in blocks.SelectMany(block => block.Children).Where(c => c.Value == null && c.Key.Length > 0))
            {
                result.TryAdd(entry.Key, entry);
            }
        }

        // Every create_equipment_variant in these folders, in file order.
        private static IEnumerable<ScriptNode> ReadVariants(string modRoot) =>
            VariantFolders
                .SelectMany(folder => FilesIn(Path.Combine(modRoot, folder)))
                // Most of these files hold no variant, and turning them all into text is slow.
                .Where(path => File.ReadAllBytes(path).AsSpan().IndexOf(VariantBytes) >= 0)
                .Select(File.ReadAllText)
                .SelectMany(text => VariantsIn(ScriptNode.ParseBlocks(text, VariantBlock)));

        // A variant takes over the modules and upgrades it doesn't list from its parent_version. The game
        // counts a country's variants of a type from 1, and here a file stands for a country.
        private static IEnumerable<ScriptNode> VariantsIn(ScriptNode file)
        {
            var versions = new Dictionary<string, List<ScriptNode>>(StringComparer.Ordinal);
            foreach (var variant in FindVariants(file))
            {
                var type = variant.ValueOf("type") ?? "";
                if (!versions.TryGetValue(type, out var known)) versions[type] = known = [];
                var parent = known.ElementAtOrDefault((int)(variant.NumberOf("parent_version") ?? 0) - 1);
                var complete = new ScriptNode(variant.Key, null,
                [
                    new("modules", null, WithInherited(variant.First("modules"), parent?.First("modules"))),
                    new("upgrades", null, WithInherited(variant.First("upgrades"), parent?.First("upgrades"))),
                    .. variant.Children
                ]);
                known.Add(complete);
                // A variant that lists no modules is of a plane with fixed stats.
                if (variant.First("modules") != null) yield return complete;
            }
        }

        private static IEnumerable<ScriptNode> FindVariants(ScriptNode node) =>
            node.Key == VariantBlock ? [node] : node.Children.SelectMany(FindVariants);

        // The entries of a block, and those of its parent's block that it doesn't list.
        private static List<ScriptNode> WithInherited(ScriptNode? own, ScriptNode? parent) =>
            [.. own?.Children ?? [], .. parent?.Children.Where(entry => own?.First(entry.Key) == null) ?? []];

        // What the first version of an airframe starts with, from the airframe or its archetype.
        private static ScriptNode? DefaultModules(ScriptNode airframe, Dictionary<string, ScriptNode> equipment)
        {
            foreach (var current in Ancestors(airframe, equipment))
            {
                if (current.First("default_modules") is ScriptNode modules) return modules;
            }
            return null;
        }

        private static IEnumerable<string> ReadFiles(string dir) => FilesIn(dir).Select(File.ReadAllText);

        // The .txt files of a folder, in the order the game loads them. None if there is no such folder.
        private static IEnumerable<string> FilesIn(string dir) => Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*.txt").Order(StringComparer.Ordinal)
            : [];

        private static double Number(string? text) =>
            double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 0;
    }
}
