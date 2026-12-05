#nullable enable
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ZombieGame.Base;
using ZombieGame.Core.Config;
using ZombieGame.Economy;
using ZombieGame.Editor.Scenes;
using ZombieGame.Missions;

namespace ZombieGame.Tests.EditMode
{
    /// <summary>
    /// How long it takes to be able to do anything: the colony's pace, as the shipped assets set it.
    /// </summary>
    /// <remarks>
    /// PROJECT.md §4.6. The base is turn-shaped and a day buys one raid, so the pace of the whole
    /// game is one ratio: what a day pays against what a building costs. Every number in it is
    /// data, and every one of them was once set so that a farm took five full runs to afford — a
    /// game that is not broken in any way a test of behaviour would find, and is no fun.
    /// So these are not tests of code. They open the assets the game ships with, work out what a
    /// day is actually worth, and fail when that drifts away from the pace the design asks for.
    /// They assert relationships rather than values, so tuning a number is free and gutting the
    /// economy is not.
    /// </remarks>
    [TestFixture]
    public sealed class ColonyPaceTests
    {
        private const string BalancePath = "Assets/_Project/Data/BalanceConfig.asset";
        private const string Buildings = "Assets/_Project/Data/Buildings";
        private const string Missions = "Assets/_Project/Data/Missions";

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, $"'{path}' is missing; the game has no content there");
            return asset!;
        }

        private static BuildingDefinition Building(string name) =>
            Load<BuildingDefinition>($"{Buildings}/{name}.asset");

        private static MissionDefinition Mission(string name) =>
            Load<MissionDefinition>($"{Missions}/{name}.asset");

        /// <summary>What one store of a building's cost comes to.</summary>
        private static int Costs(BuildingDefinition building, ResourceKind kind)
        {
            int total = 0;
            foreach (ResourceAmount line in building.Cost)
            {
                if (line.Kind == kind)
                {
                    total += line.Amount;
                }
            }

            return total;
        }

        /// <summary>The character a container is drawn as.</summary>
        private const char Container = 'L';

        /// <summary>How many containers a drawn map puts in a zone.</summary>
        private static int ContainersIn(ZoneLayout layout)
        {
            int many = 0;
            foreach (string[] floor in layout.Floors)
            {
                foreach (string line in floor)
                {
                    foreach (char cell in line)
                    {
                        if (cell == Container)
                        {
                            many++;
                        }
                    }
                }
            }

            return many;
        }

        /// <summary>
        /// What a zone stripped to the walls is worth, by store.
        /// </summary>
        /// <remarks>
        /// The tables dealt round the containers the map draws, which is exactly what the zone
        /// builder does with them — so this is the haul, not an estimate of it. A container in a
        /// room with a table of its own draws from that table, the way the filling station's
        /// drums hold fuel and nothing else; every other one draws from the mission.
        /// </remarks>
        private static Stockpile HaulFrom(MissionDefinition mission, ZoneLayout layout)
        {
            var haul = new Stockpile();
            var dealt = new Dictionary<string, int>();
            int container = 0;

            // The order the zone builder walks the map in: floor by floor, row by row, left to
            // right. Which roll a container gets depends on how many came before it, so the
            // order is part of the answer rather than a detail.
            for (int level = 0; level < layout.Floors.Count; level++)
            {
                string[] rows = layout.Floors[level];
                for (int row = 0; row < rows.Length; row++)
                {
                    for (int column = 0; column < rows[row].Length; column++)
                    {
                        if (rows[row][column] != Container)
                        {
                            continue;
                        }

                        ZoneRoom? room = layout.RoomAt(level, column, row);
                        foreach (ResourceAmount line in Inside(mission, room, container, dealt))
                        {
                            haul.Add(line.Kind, line.Amount);
                        }

                        container++;
                    }
                }
            }

            return haul;
        }

        /// <summary>What one container holds, from its room's table or from the mission's.</summary>
        private static IEnumerable<ResourceAmount> Inside(
            MissionDefinition mission, ZoneRoom? room, int container, Dictionary<string, int> dealt)
        {
            if (room?.LootTable is not string id)
            {
                return mission.LootFor(container);
            }

            dealt.TryGetValue(room.Name, out int already);
            dealt[room.Name] = already + 1;

            return LootTables.RollOf(id, already).Contents;
        }

        [Test]
        public void TheColonyCanAffordTheObjectivesItIsGivenOnTheFirstDay()
        {
            BalanceConfig balance = Load<BalanceConfig>(BalancePath);

            int opening = Costs(Building("Barracks"), ResourceKind.Materials)
                + Costs(Building("Farm"), ResourceKind.Materials)
                + Costs(Building("Well"), ResourceKind.Materials);

            Assert.That(
                balance.StartingMaterials,
                Is.GreaterThan(opening),
                "the colony cannot put up the buildings its own opening list asks for without "
                + "raiding first");

            Assert.That(
                Costs(Building("Farm"), ResourceKind.Water),
                Is.LessThanOrEqualTo(balance.StartingWater),
                "the farm's water cost is more than a colony owns on day one");
        }

        [Test]
        public void StrippingAZoneIsWorthAtLeastOneBuilding()
        {
            int cheapest = Costs(Building("Barracks"), ResourceKind.Materials);

            foreach ((string mission, ZoneLayout zone) run in new[]
            {
                ("TownRun", ZoneMaps.TownZone),
                ("DepotRun", ZoneMaps.DepotZone),
                ("FarmRun", ZoneMaps.FarmZone),
            })
            {
                Stockpile haul = HaulFrom(Mission(run.mission), run.zone);
                int worth = haul.AmountOf(ResourceKind.Materials)
                    + haul.AmountOf(ResourceKind.Food)
                    + haul.AmountOf(ResourceKind.Water)
                    + haul.AmountOf(ResourceKind.Fuel);

                Assert.That(
                    worth,
                    Is.GreaterThanOrEqualTo(cheapest),
                    $"{run.mission} pays {worth} for a whole day out, and the cheapest building "
                    + $"on the plot costs {cheapest}");
            }
        }

        [Test]
        public void WhatAZoneAsksForMeansWalkingIntoIt()
        {
            foreach ((string mission, ZoneLayout zone) run in new[]
            {
                ("TownRun", ZoneMaps.TownZone),
                ("DepotRun", ZoneMaps.DepotZone),
                ("FarmRun", ZoneMaps.FarmZone),
            })
            {
                MissionDefinition mission = Mission(run.mission);
                Stockpile haul = HaulFrom(mission, run.zone);
                int inside = haul.AmountOf(ResourceKind.Materials)
                    + haul.AmountOf(ResourceKind.Food)
                    + haul.AmountOf(ResourceKind.Water)
                    + haul.AmountOf(ResourceKind.Fuel);

                Assert.That(
                    mission.SuppliesWanted,
                    Is.LessThan(inside),
                    $"{run.mission} asks for more than the zone holds, so it cannot be finished");

                // The first container's worth. An objective that one box answers is a zone whose
                // every other room the player is right to walk past.
                int first = 0;
                foreach (ResourceAmount line in mission.LootFor(0))
                {
                    first += line.Amount;
                }

                Assert.That(
                    mission.SuppliesWanted,
                    Is.GreaterThan(first * 2),
                    $"{run.mission} is over after a container or two");

                Assert.That(
                    mission.SuppliesWanted,
                    Is.LessThanOrEqualTo(inside * 2 / 3),
                    $"{run.mission} asks for so much of the zone that leaving early is not a "
                    + "real choice");
            }
        }

        [Test]
        public void EachZoneIsWorthGoingToForSomethingDifferent()
        {
            Stockpile town = HaulFrom(Mission("TownRun"), ZoneMaps.TownZone);
            Stockpile depot = HaulFrom(Mission("DepotRun"), ZoneMaps.DepotZone);
            Stockpile farm = HaulFrom(Mission("FarmRun"), ZoneMaps.FarmZone);

            Assert.That(
                depot.AmountOf(ResourceKind.Fuel),
                Is.GreaterThan(town.AmountOf(ResourceKind.Fuel)),
                "the depot is not the place to go for fuel");

            Assert.That(
                farm.AmountOf(ResourceKind.Food),
                Is.GreaterThan(town.AmountOf(ResourceKind.Food)),
                "the farm is not the place to go for food");

            Assert.That(
                depot.AmountOf(ResourceKind.Materials),
                Is.GreaterThan(farm.AmountOf(ResourceKind.Materials)),
                "the depot is not the place to go for salvage");
        }

        [Test]
        public void TheWorkshopMakesTheThingEveryBuildingCosts()
        {
            BuildingDefinition factory = Building("Factory");

            int previous = 0;
            for (int level = 1; level <= factory.LevelCount; level++)
            {
                BuildingLevel rung = factory.Level(level)!;
                Assert.That(rung, Is.Not.Null, $"the workshop has no level {level}");

                int salvage = 0;
                foreach (ResourceAmount line in rung.YieldPerWorker)
                {
                    if (line.Kind == ResourceKind.Materials)
                    {
                        salvage += line.Amount;
                    }
                }

                Assert.That(
                    salvage,
                    Is.GreaterThan(0),
                    $"a level {level} workshop makes no salvage, so the only way the colony "
                    + "has of making materials rather than finding them is nothing at all");

                Assert.That(
                    rung.WorkPosts,
                    Is.GreaterThan(0),
                    $"a level {level} workshop has nobody to make it");

                Assert.That(
                    salvage,
                    Is.GreaterThanOrEqualTo(previous),
                    "a workshop level makes less per worker than the one below it");
                previous = salvage;
            }
        }

        [Test]
        public void AFullyCrewedWorkshopPaysForItselfInsideAWeek()
        {
            BuildingDefinition factory = Building("Factory");
            BuildingLevel first = factory.Level(1)!;

            int perDay = 0;
            foreach (ResourceAmount line in first.YieldPerWorker)
            {
                if (line.Kind == ResourceKind.Materials)
                {
                    perDay += line.Amount * first.WorkPosts;
                }
            }

            int cost = Costs(factory, ResourceKind.Materials);

            Assert.That(
                perDay,
                Is.GreaterThan(0),
                "a crewed workshop makes nothing");

            Assert.That(
                cost / perDay,
                Is.LessThanOrEqualTo(14),
                $"a workshop costs {cost} salvage and makes {perDay} a day, so it is a fortnight "
                + "before it has paid for itself and nobody will ever build one");
        }

        /// <summary>
        /// Fuel is the one store the colony cannot work for, so every zone has to sell it.
        /// </summary>
        /// <remarks>
        /// Driving to a zone costs fuel. If a zone can be stripped without bringing any back,
        /// the colony can spend its way into a state where the world map cannot be used at all,
        /// which is not a hard spot but a dead end. So the station is checked per zone, and
        /// checked for being worth the detour rather than for merely existing.
        /// </remarks>
        [Test]
        public void EveryZoneHasSomewhereFuelComesFrom()
        {
            foreach ((string mission, ZoneLayout zone) run in new[]
            {
                ("TownRun", ZoneMaps.TownZone),
                ("DepotRun", ZoneMaps.DepotZone),
                ("FarmRun", ZoneMaps.FarmZone),
                ("CastleRun", ZoneMaps.Castle),
            })
            {
                ZoneRoom? station = null;
                foreach (ZoneRoom room in run.zone.Rooms)
                {
                    if (room.LootTable == "Pumps")
                    {
                        station = room;
                        break;
                    }
                }

                Assert.That(station, Is.Not.Null, $"{run.mission} has no filling station");

                int drums = 0;

                string[] rows = run.zone.Floors[station!.Floor];
                for (int row = station.Top; row <= station.Bottom; row++)
                {
                    for (int column = station.Left; column <= station.Right; column++)
                    {
                        if (row < rows.Length && column < rows[row].Length
                            && rows[row][column] == Container)
                        {
                            drums++;
                        }
                    }
                }

                Assert.That(
                    drums,
                    Is.GreaterThanOrEqualTo(2),
                    $"{run.mission}'s station has {drums} drums, which is not worth the walk");

                Stockpile haul = HaulFrom(Mission(run.mission), run.zone);
                Assert.That(
                    haul.AmountOf(ResourceKind.Fuel),
                    Is.GreaterThan(0),
                    $"{run.mission} can be stripped without bringing a drop of fuel home");

                Assert.That(
                    ContainersIn(run.zone),
                    Is.GreaterThan(drums),
                    $"{run.mission} is a filling station and nothing else");
            }
        }
    }
}
