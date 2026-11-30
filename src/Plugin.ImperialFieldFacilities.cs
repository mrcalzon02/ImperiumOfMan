using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private sealed class NativeFieldFacility
        {
            internal string Id, Name, ReceiptId, ComponentName;
            internal ImperialFacilityKind Kind;
        }

        // Native obstacle GUIDs, actual interaction components, and exact recipe IDs
        // only. Missing or ambiguous native bindings are logged and omitted.
        private static List<NativeFieldFacility> DiscoverFieldFacilities(NativeRoomDetailSampler sampler)
        {
            var result = new List<NativeFieldFacility>();
            var ids = new HashSet<string>(Data.WorkbenchReceipts.ToArray()
                .Where(r => r != null && r.AllowedWorkbenches != null)
                .SelectMany(r => r.AllowedWorkbenches).Where(s => !string.IsNullOrEmpty(s)), StringComparer.Ordinal);
            var descriptors = CustomResources.Load<DescriptorsCollection>("DescriptorsCollections/mapobjects_descriptors");
            if (ids.Count == 0 || descriptors == null) return result;
            var factory = SingletonMonoBehaviour<MapObstacleFactory>.Instance;
            int unmapped = 0;
            foreach (var prefab in descriptors.Descriptors.OfType<MapObstacle>())
            {
                if (prefab == null || prefab.Renderer == null ||
                    prefab.GetComponent<Door>() != null || prefab.GetComponent<Window>() != null ||
                    prefab.GetComponent<Shuttle>() != null || prefab.GetComponent<InterfloorLadder>() != null ||
                    prefab.GetComponent<InteractElevator>() != null || prefab.GetComponent<ObjectiveObstacle>() != null ||
                    prefab.GetComponent<QuestInteractiveStorage>() != null || prefab.GetComponent<RemoveAfterInit>() != null)
                    continue;
                try
                {
                    foreach (var component in prefab.GetComponents<MapObstacleComponent>())
                    {
                        if (component == null) continue;
                        var type = component.GetType();
                        string name = type.Name.ToLowerInvariant();
                        if (type.Assembly != typeof(MapObstacle).Assembly ||
                            !(name.Contains("workbench") || name.Contains("crafting") || name.Contains("cooking") || name.Contains("kitchen")))
                            continue;
                        var matches = new HashSet<string>(StringComparer.Ordinal);
                        if (ids.Contains(prefab.name)) matches.Add(prefab.name);
                        if (!string.IsNullOrEmpty(prefab.ObjName) && ids.Contains(prefab.ObjName)) matches.Add(prefab.ObjName);
                        // Read literal serialized fields, not arbitrary property getters
                        // or mod callbacks. Require one unambiguous registered recipe venue.
                        for (Type t = type; t != null && t != typeof(MapObstacleComponent); t = t.BaseType)
                            foreach (var field in t.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                                if (field.FieldType == typeof(string) && field.GetValue(component) is string value &&
                                    ids.Contains(value)) matches.Add(value);
                        if (matches.Count != 1)
                        {
                            if (unmapped++ < 32) Debug.Log("[Cvar_ImperiumOfMan] Field facility unmapped: " + prefab.name +
                                " | " + type.Name + " | recipe matches=" + matches.Count);
                            continue;
                        }
                        string receipt = matches.Single(), id = factory.GetObstacleId(prefab.name);
                        if (!Guid.TryParse(id, out _) || sampler.Prefab(id) != prefab || result.Any(x => x.Id == id)) continue;
                        string label = (receipt + " " + prefab.name).ToLowerInvariant();
                        var kind = label.Contains("kitchen") || label.Contains("cook") || label.Contains("galley") ||
                            label.Contains("food") ? ImperialFacilityKind.Galley :
                            label.Contains("furnace") || label.Contains("press") || label.Contains("fabricat") ||
                            label.Contains("chem") || label.Contains("refin") || label.Contains("industrial") ||
                            label.Contains("processor") || label.Contains("lab") ? ImperialFacilityKind.Processing :
                            ImperialFacilityKind.Workshop;
                        result.Add(new NativeFieldFacility { Id = id, Name = prefab.name, ReceiptId = receipt,
                            ComponentName = type.Name, Kind = kind });
                    }
                }
                catch (Exception error)
                {
                    if (unmapped++ < 32) Debug.Log("[Cvar_ImperiumOfMan] Field facility donor skipped: " + error.Message);
                }
            }
            Debug.Log("[Cvar_ImperiumOfMan] Field facility catalog: " + string.Join("; ", result.Select(x =>
                x.Kind + "=" + x.Name + " [" + x.ReceiptId + "/" + x.ComponentName + "]")));
            return result;
        }

        private static readonly ConditionalWeakTable<MapMetadata, HashSet<CellPosition>> FieldFacilityApproaches = new();
        private static void ReserveFieldFacilityApproaches(MapMetadata metadata, HashSet<CellPosition> reserved)
        {
            if (FieldFacilityApproaches.TryGetValue(metadata, out var approaches)) reserved.UnionWith(approaches);
        }

        [HarmonyPatch(typeof(DungeonBuilder), "Populate")]
        private static class ImperialFieldFacilityPlacement
        {
            // GenerateGeometry has completed; native obstacle, loot, and enemy
            // spawning has not yet started. Saved-floor loads bypass Populate.
            private static void Prefix(State ____state)
            {
                if (ImperialSetting("rooms.field_facilities", 1) == 0) return;
                try { PlaceImperialFieldFacilities(____state); }
                catch (Exception error) { Debug.LogWarning("[Cvar_ImperiumOfMan] Field facilities: " + error.Message); }
            }
        }

        private static void PlaceImperialFieldFacilities(State state)
        {
            var raid = state.Get<RaidMetadata>();
            if (raid?.RaidType is not (RaidType.StoryMission or RaidType.ProcMission) || raid.World == null) return;
            var location = state.Get<LocationMetadata>();
            var stages = raid.World.Locations.Where(l => ImperialFieldFacilities.StageNumber(l.ID) > 0)
                .OrderBy(l => ImperialFieldFacilities.StageNumber(l.ID)).Select(l => l.ID).Distinct(StringComparer.Ordinal).ToArray();
            int ordinal = Array.IndexOf(stages, location.LocationId) + 1;
            var requested = ImperialFieldFacilities.ForDeck(ordinal, stages.Length);
            if (requested == ImperialFacilityKind.None) return;
            var palette = GetImperialRaidPalette(state);
            if (palette == null || palette.Warp || location.GeneratedRooms.Count == 0) return;

            var grid = state.Get<MapGrid>();
            var metadata = state.Get<MapMetadata>();
            using var sampler = new NativeRoomDetailSampler();
            var facilities = DiscoverFieldFacilities(sampler);
            if (facilities.Count == 0)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] No verified native crafting donors; facility request omitted.");
                return;
            }
            var protectedCells = metadata.MapLights.Select(x => x.Pos).Concat(metadata.MapTriggers.Select(x => x.Pos))
                .Concat(metadata.LevelEntries.Select(x => x.Position)).Concat(metadata.LevelExits.Select(x => x.Position))
                .Concat(metadata.Items.Select(x => x.Position)).Concat(metadata.Monsters.Select(x => x.Position)).ToHashSet();
            var exits = metadata.LevelEntries.Select(e => e.Position).Concat(metadata.LevelExits.Select(e => e.Position)).ToArray();
            foreach (var pos in exits) Protect(pos, 2);
            void Protect(CellPosition pos, int radius)
            {
                for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++) protectedCells.Add(pos + new CellPosition(dx, dy));
            }

            var approaches = FieldFacilityApproaches.GetValue(metadata, _ => new HashSet<CellPosition>());
            var catalog = BuildImperialRoomThemeCatalog();
            var usedRooms = new HashSet<GeneratedRoomMetadata>();
            var rooms = location.GeneratedRooms.Where(r => r.GroupId is -1 or 2 or 15)
                .Where(r => !IsImperialSupplyClosetPreset(r.PresetBinaryId))
                .Where(r => r.RightUpperCorner.X - r.LeftLowerCorner.X >= 4 && r.RightUpperCorner.Y - r.LeftLowerCorner.Y >= 4)
                .ToArray();
            var present = new HashSet<ImperialFacilityKind>(facilities.Where(f =>
                metadata.MapObstacles.Any(o => o.ObstacleName == f.Id)).Select(f => f.Kind));
            int probes = 0, checks = 0, added = 0;

            foreach (var kind in new[] { ImperialFacilityKind.Workshop, ImperialFacilityKind.Galley, ImperialFacilityKind.Processing })
            {
                if ((requested & kind) == 0 || present.Contains(kind)) continue;
                var donors = facilities.Where(f => f.Kind == kind).OrderBy(f => f.ReceiptId, StringComparer.Ordinal)
                    .ThenBy(f => f.Id, StringComparer.Ordinal).ToArray();
                if (donors.Length == 0) { Debug.Log("[Cvar_ImperiumOfMan] No native donor for " + kind); continue; }
                bool placed = false;
                var candidates = rooms.Select(r => (Room: r, Priority: PriorityFor(r, kind)))
                    .Where(x => x.Priority > 0).OrderBy(x => usedRooms.Contains(x.Room)).ThenByDescending(x => x.Priority)
                    .ThenByDescending(x => (x.Room.RightUpperCorner.X - x.Room.LeftLowerCorner.X) *
                        (x.Room.RightUpperCorner.Y - x.Room.LeftLowerCorner.Y)).Take(32);
                foreach (var entry in candidates)
                {
                    if (checks >= 96 || probes >= 4096) break;
                    var room = entry.Room;
                    if (metadata.MapTriggers.Any(t => room.ContainsPos(t.Pos)) || exits.Any(room.ContainsPos)) continue;
                    var occupied = new HashSet<CellPosition>();
                    var blocked = new HashSet<CellPosition>();
                    bool unknown = false, scripted = false;
                    foreach (var obj in metadata.MapObstacles)
                    {
                        if (obj.Pos.X < room.LeftLowerCorner.X - 4 || obj.Pos.X > room.RightUpperCorner.X + 4 ||
                            obj.Pos.Y < room.LeftLowerCorner.Y - 4 || obj.Pos.Y > room.RightUpperCorner.Y + 4) continue;
                        var prefab = sampler.Prefab(obj.ObstacleName);
                        var footprint = sampler.Footprint(obj.ObstacleName, obj.Offset);
                        if (prefab == null || footprint == null) { unknown = true; break; }
                        if (room.ContainsPos(obj.Pos) && (prefab.GetComponent<ObjectiveObstacle>() != null ||
                            prefab.GetComponent<QuestInteractiveStorage>() != null || prefab.GetComponent<InteractElevator>() != null ||
                            prefab.GetComponent<InterfloorLadder>() != null || prefab.GetComponent<Shuttle>() != null))
                        { scripted = true; break; }
                        bool door = prefab.GetComponent<Door>() != null;
                        foreach (var offset in footprint)
                        {
                            var pos = obj.Pos + offset;
                            if (door) Protect(pos, 2);
                            if (!room.ContainsPos(pos)) continue;
                            occupied.Add(pos);
                            if (!door) blocked.Add(pos);
                        }
                    }
                    if (unknown || scripted) continue;
                    var floor = new HashSet<CellPosition>();
                    var walkable = new HashSet<CellPosition>();
                    for (int y = room.LeftLowerCorner.Y; y <= room.RightUpperCorner.Y; y++)
                    for (int x = room.LeftLowerCorner.X; x <= room.RightUpperCorner.X; x++)
                    {
                        var pos = new CellPosition(x, y);
                        var cell = grid.GetCell(pos);
                        if (NativeDetailFloor(grid, pos)) floor.Add(pos);
                        if (cell != null && cell.LiquidLevel == 0 && IsSpineRoomFloor(cell) &&
                            !blocked.Contains(pos) && (!cell.IsObjBlockPass || cell.IsDoor)) walkable.Add(pos);
                    }
                    if (floor.Count < 20 || floor.Count > 1600 || walkable.Count < 16) continue;
                    var entrances = walkable.Where(pos => ImperialSpineCardinals.Any(side =>
                        !room.ContainsPos(pos + side) && SpineCellWithinBounds(pos + side, grid.MaxWidth, grid.MaxHeight) &&
                        IsSpineRoomFloor(grid.GetCell(pos + side)) && !grid.GetFence(pos, pos + side))).ToArray();
                    if (entrances.Length == 0) continue;
                    checks++;
                    if (WalkSpineCells(entrances[0], walkable.Contains, grid.GetFence).Count != walkable.Count) continue;
                    var anchors = floor.Where(pos => ImperialSpineCardinals.Any(side =>
                        SpineCellWithinBounds(pos + side, grid.MaxWidth, grid.MaxHeight) &&
                        grid.GetCell(pos + side)?.IsWallSurfaceType == true))
                        .OrderByDescending(pos => entrances.Min(e => SpineManhattan(pos, e)))
                        .ThenBy(pos => pos.Y).ThenBy(pos => pos.X).ToArray();
                    foreach (var donor in donors)
                    {
                        var footprint = sampler.Footprint(donor.Id, CellPosition.Zero);
                        if (footprint == null || footprint.Length == 0 || footprint.Length > Math.Min(6, walkable.Count / 6)) continue;
                        foreach (var anchor in anchors)
                        {
                            if (++probes > 4096 || checks >= 96) break;
                            var cells = footprint.Select(pos => anchor + pos).ToHashSet();
                            if (cells.Any(pos => !floor.Contains(pos) || !walkable.Contains(pos) || occupied.Contains(pos) ||
                                protectedCells.Contains(pos) || approaches.Contains(pos) ||
                                grid.GetCell(pos).specialFlag != MapCellSpecialFlag.None ||
                                ImperialSpineCardinals.Any(side => occupied.Contains(pos + side)))) continue;
                            var service = new HashSet<CellPosition>();
                            foreach (var side in ImperialSpineCardinals)
                                if (NativeDetailTouchesWall(grid, cells, side))
                                    foreach (var pos in cells)
                                    {
                                        var front = pos - side;
                                        if (!cells.Contains(front) && floor.Contains(front) && walkable.Contains(front) &&
                                            !protectedCells.Contains(front) && !grid.GetFence(pos, front)) service.Add(front);
                                    }
                            if (service.Count == 0) continue;
                            checks++;
                            var remaining = WalkSpineCells(entrances[0], pos => walkable.Contains(pos) && !cells.Contains(pos), grid.GetFence);
                            if (remaining.Count != walkable.Count - cells.Count || entrances.Any(pos => !remaining.Contains(pos)) ||
                                !service.All(remaining.Contains)) continue;
                            metadata.AddObject(new MapObjectMetadata
                            {
                                UniqueId = metadata.GetNextObjIdAndIncreaseCounter(), ObstacleName = donor.Id,
                                Pos = anchor, Offset = CellPosition.Zero
                            });
                            approaches.UnionWith(service);
                            foreach (var pos in cells)
                                foreach (var side in ImperialSpineCardinals)
                                    if (walkable.Contains(pos + side) && !cells.Contains(pos + side)) approaches.Add(pos + side);
                            usedRooms.Add(room); present.Add(kind); added++; placed = true;
                            Debug.Log("[Cvar_ImperiumOfMan] Field facility placed | " + location.LocationId + " | " + kind +
                                " | " + donor.Name + " | recipes=" + donor.ReceiptId);
                            break;
                        }
                        if (placed || checks >= 96 || probes >= 4096) break;
                    }
                    if (placed) break;
                }
                if (!placed) Debug.Log("[Cvar_ImperiumOfMan] Field facility omitted: no safe placement for " + kind);
            }
            Debug.Log("[Cvar_ImperiumOfMan] Field facilities " + ordinal + "/" + stages.Length +
                " requested=" + requested + " present=" + string.Join(",", present) + " added=" + added +
                " probes=" + probes + " connectivityChecks=" + checks);

            int PriorityFor(GeneratedRoomMetadata room, ImperialFacilityKind kind)
            {
                var themes = metadata.MapObstacles.Where(o => room.ContainsPos(o.Pos))
                    .Select(o => ImperialThemeFromFixture(sampler.Prefab(o.ObstacleName))).Where(t => t != ImperialRoomTheme.General)
                    .GroupBy(t => t).OrderByDescending(g => g.Count()).Select(g => g.Key).ToArray();
                var theme = themes.Length > 0 ? themes[0] :
                    catalog.TryGetValue(room.PresetBinaryId, out var fallback) ? fallback : ImperialRoomTheme.General;
                if (theme is ImperialRoomTheme.Corridor or ImperialRoomTheme.Lift or ImperialRoomTheme.Objective or
                    ImperialRoomTheme.Ceremonial or ImperialRoomTheme.Security) return 0;
                return kind switch
                {
                    ImperialFacilityKind.Galley => theme is ImperialRoomTheme.Galley or ImperialRoomTheme.Quarters ? 5 :
                        theme is ImperialRoomTheme.General or ImperialRoomTheme.Cargo ? 3 : 1,
                    ImperialFacilityKind.Processing => theme is ImperialRoomTheme.Workshop or ImperialRoomTheme.Utility or
                        ImperialRoomTheme.Laboratory ? 5 : theme == ImperialRoomTheme.General ? 3 : 1,
                    _ => theme is ImperialRoomTheme.Workshop or ImperialRoomTheme.Utility ? 5 :
                        theme is ImperialRoomTheme.General or ImperialRoomTheme.Cargo ? 3 : 1
                };
            }
        }
    }
}
