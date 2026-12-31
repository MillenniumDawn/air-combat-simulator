using AirCombatSimulator.Mod;

namespace AirCombatSimulator.Tests
{
    public class ModPlaneImporterTests : IDisposable
    {
        private readonly DirectoryInfo mod = Directory.CreateTempSubdirectory();

        private void Write(string relative, string text)
        {
            var path = Path.Combine(mod.FullName, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        private const string Airframes = """
            equipments = {
                plane_airframe = {
                    is_archetype = yes
                    interface_category = interface_category_air
                    air_attack = 1
                    default_modules = { engine_type_slot = engine_1 fixed_main_weapon_slot = empty }
                }
                plane_airframe_1 = {
                    archetype = plane_airframe
                    maximum_speed = 0
                    air_agility = 50
                    air_defence = 40
                }
                # A fixed-stat plane: what the file writes is what the game shows.
                jet_fighter_1 = {
                    archetype = plane_airframe
                    maximum_speed = 1500
                    air_agility = 60.5
                    air_attack = 45
                    air_defence = 90
                }
                hidden_fighter = {
                    archetype = plane_airframe
                    is_buildable = no
                    maximum_speed = 1000
                    air_agility = 10
                    air_defence = 10
                }
                missile_1 = {
                    maximum_speed = 3000
                    air_agility = 10
                    air_defence = 10
                }
            }
            duplicate_archetypes = {
                fighter_airframe = {
                    archetype = plane_airframe
                    for_each = { air_defence = { multiply = 2 } }
                }
            }
            """;

        private const string Modules = """
            equipment_modules = {
                engine_1 = {
                    add_stats = { maximum_speed = 1000 }
                    multiply_stats = { air_agility = -0.1 }
                }
                missiles_1 = {
                    add_stats = { air_defence = 5 }
                    mission_type_stats = {
                        limit = { air_superiority interception }
                        add_stats = { air_attack = 30 air_agility = 5 }
                    }
                    mission_type_stats = {
                        limit = { cas }
                        add_stats = { air_attack = 1000 }
                    }
                }
            }
            """;

        private const string Upgrades = """
            upgrades = {
                engine_upgrade = {
                    max_level = 10
                    maximum_speed = 0.02
                    add_stats = { air_defence = 1 }
                    multiply_stats = { air_attack = 0.1 }
                }
            }
            """;

        private void WriteMod()
        {
            Write("common/units/equipment/airframes.txt", Airframes);
            Write("common/units/equipment/modules/modules.txt", Modules);
            Write("common/units/equipment/upgrades/upgrades.txt", Upgrades);
        }

        [Fact]
        public void ReadsFixedStatPlanesAsWritten()
        {
            WriteMod();

            var import = ModPlaneImporter.Import(mod.FullName);

            var plane = Assert.Single(import.Planes);
            Assert.Equal("jet_fighter_1", plane.Name);
            Assert.Equal((45, 90, 60.5, 1500), (plane.Attack, plane.Defense, plane.Agility, plane.Speed));
        }

        [Fact]
        public void EstimatesADesignFromItsAirframeModulesAndUpgrades()
        {
            WriteMod();
            Write("history/countries/TST - Test.txt", """
                if = {
                    limit = { has_dlc = "By Blood Alone" }
                    create_equipment_variant = {
                        name = "Test Jet"
                        type = plane_airframe_1
                        modules = {
                            engine_type_slot = engine_1
                            fixed_main_weapon_slot = missiles_1
                            special_slot_type_1 = empty
                        }
                        upgrades = { engine_upgrade = 2 }
                    }
                }
                """);

            var design = Assert.Single(ModPlaneImporter.Import(mod.FullName).Designs);

            Assert.Equal("Test Jet", design.Name);
            // Attack: (archetype 1 + 30 from the air superiority block) x (1 + 2 levels x 0.1); the CAS
            // block does not count.
            Assert.Equal(37.2, design.Attack);
            // Defense: 40 + 5 from the missiles + 2 levels x 1.
            Assert.Equal(47, design.Defense);
            // Agility: (50 + 5) x (1 - 0.1).
            Assert.Equal(49.5, design.Agility);
            // Speed: (0 + 1000) x (1 + 2 levels x 0.02).
            Assert.Equal(1040, design.Speed);
        }

        [Fact]
        public void CyclicArchetypesDoNotBlockTheRestOfTheImport()
        {
            WriteMod();
            Write("common/units/equipment/cycle.txt", """
                equipments = { a = { archetype = b } b = { archetype = a } }
                """);

            Assert.Equal("jet_fighter_1", Assert.Single(ModPlaneImporter.Import(mod.FullName).Planes).Name);
        }

        [Fact]
        public void TakesOverThePartsOfTheParentVersion()
        {
            WriteMod();
            Write("history/countries/AAA.txt", """
                create_equipment_variant = {
                    name = "A1"
                    type = plane_airframe_1
                    modules = { engine_type_slot = engine_1 fixed_main_weapon_slot = missiles_1 }
                    upgrades = { engine_upgrade = 2 }
                }
                create_equipment_variant = {
                    name = "A2"
                    type = plane_airframe_1
                    parent_version = 1
                    modules = { fixed_main_weapon_slot = empty }
                }
                """);
            // This file has no version 1, so the design starts from the default modules.
            Write("history/countries/BBB.txt", """
                create_equipment_variant = { name = "B1" type = plane_airframe_1 parent_version = 1 modules = { } }
                """);

            var designs = ModPlaneImporter.Import(mod.FullName).Designs;

            Assert.Equal(["A1", "A2", "B1"], designs.Select(design => design.Name));
            // The engine and both upgrade levels of A1 without its missiles: attack 1 x 1.2, defense 40 + 2 levels.
            var second = designs[1];
            Assert.Equal((1.2, 42, 45, 1040), (second.Attack, second.Defense, second.Agility, second.Speed));
            var other = designs[2];
            Assert.Equal((1, 40, 45, 1000), (other.Attack, other.Defense, other.Agility, other.Speed));
        }

        [Fact]
        public void BuildsTheAirframeADuplicateArchetypeNames()
        {
            WriteMod();
            Write("common/scripted_effects/effects.txt", """
                give_jets = {
                    create_equipment_variant = {
                        name = "Dup Jet"
                        type = fighter_airframe_1
                        modules = { engine_type_slot = engine_1 }
                    }
                    create_equipment_variant = {
                        name = "Dup Jet"
                        type = plane_airframe_1
                        modules = { engine_type_slot = engine_1 }
                    }
                    create_equipment_variant = {
                        name = "No Such Frame"
                        type = bomber_airframe_1
                        modules = { engine_type_slot = engine_1 }
                    }
                }
                """);

            var design = Assert.Single(ModPlaneImporter.Import(mod.FullName).Designs);

            Assert.Equal("Dup Jet", design.Name);
            // fighter_airframe_1 is plane_airframe_1 with its defense doubled; the second "Dup Jet" is ignored.
            Assert.Equal(80, design.Defense);
            Assert.Equal(1000, design.Speed);
        }

        [Fact]
        public void RejectsAFolderThatIsNotAMod()
        {
            Assert.Throws<DirectoryNotFoundException>(() => ModPlaneImporter.Import(mod.FullName));
        }

        [Fact]
        public void ParsesQuotesCommentsOperatorsAndBareLists()
        {
            var root = ScriptNode.Parse("\uFEFFa = \"x y\" # comment\nb > 2\nc = { d e f = { g = 1 } }");

            Assert.Equal("x y", root.ValueOf("a"));
            Assert.Equal(2, root.NumberOf("b"));
            var c = root.First("c")!;
            Assert.Equal(["d", "e", "f"], c.Children.Select(n => n.Key));
            Assert.Equal(1, c.First("f")!.NumberOf("g"));
        }

        public void Dispose()
        {
            mod.Delete(recursive: true);
            GC.SuppressFinalize(this);
        }
    }
}
