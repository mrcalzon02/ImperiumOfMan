using System;
using System.Collections;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using MGSC;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Native FogOfWar.RefreshMinimap reads the world art's tile index
        // against a different, compact minimap tileset. Our directional
        // floors and conveyors have more variants than that native atlas.
        // Do not change the actual map cell, exploration, or world artwork.
        private static bool _minimapFallbackReported;

        private static Sprite ResolveNativeMinimapSprite(BaseTileset tileset, int index)
        {
            if (tileset == null || tileset.Tiles == null) return null;
            var tile = tileset.GetTile(index) as Tile;
            if (tile != null && tile.sprite != null) return tile.sprite;

            // Preserve the normal minimap material category, using the
            // first valid native icon when an art variant has no map icon.
            if (!_minimapFallbackReported)
            {
                _minimapFallbackReported = true;
                Debug.Log("[Cvar_ImperiumOfMan] Minimap native icon fallback for tile variant " + index);
            }
            for (int i = 0; i < tileset.Tiles.Length; i++)
            {
                var fallback = tileset.GetTile(i) as Tile;
                if (fallback != null && fallback.sprite != null) return fallback.sprite;
            }
            // Native RefreshMinimap already checks a null sprite. The
            // remaining fog, door, objective and exit rendering can proceed.
            return null;
        }

        [HarmonyPatch(typeof(FogOfWar), nameof(FogOfWar.RefreshMinimap))]
        private static class SafeMinimapTileLookup
        {
            // Harmony's Label type is supplied by Mono's mscorlib, which
            // is not part of the netstandard2.1 reference surface. Inspect
            // the native collection through its non-generic interface rather
            // than introduce an incompatible framework dependency.
            private static readonly FieldInfo LabelsField = AccessTools.Field(typeof(CodeInstruction), "labels");
            private static readonly FieldInfo BlocksField = AccessTools.Field(typeof(CodeInstruction), "blocks");

            private static bool IsUnbranched(CodeInstruction instruction)
            {
                // Unknown metadata means the instruction is not safe to remove.
                // Never drop a branch destination or an exception boundary.
                if (LabelsField == null || BlocksField == null) return false;
                try
                {
                    return LabelsField.GetValue(instruction) is ICollection labels && labels.Count == 0 &&
                        BlocksField.GetValue(instruction) is ICollection blocks && blocks.Count == 0;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var getTile = AccessTools.Method(typeof(BaseTileset), nameof(BaseTileset.GetTile), new[] { typeof(int) });
                var getSprite = AccessTools.PropertyGetter(typeof(Tile), nameof(Tile.sprite));
                var resolve = AccessTools.Method(typeof(Plugin), nameof(ResolveNativeMinimapSprite));
                var sites = new List<int>();

                // The inspected 1.0.4 game method has five instances of
                // (tileset.GetTile(index) as Tile).sprite: floor, deep,
                // low ground, facade and corner wall. Replace only that
                // exact lookup, not the visibility tests or marker logic.
                for (int i = 0; i + 2 < code.Count; i++)
                {
                    if ((code[i].opcode != OpCodes.Callvirt && code[i].opcode != OpCodes.Call) ||
                        !Equals(code[i].operand, getTile) ||
                        code[i + 1].opcode != OpCodes.Isinst ||
                        !Equals(code[i + 1].operand, typeof(Tile)) ||
                        (code[i + 2].opcode != OpCodes.Callvirt && code[i + 2].opcode != OpCodes.Call) ||
                        !Equals(code[i + 2].operand, getSprite)) continue;
                    if (!IsUnbranched(code[i + 1]) || !IsUnbranched(code[i + 2]))
                    {
                        Debug.LogError("[Cvar_ImperiumOfMan] Minimap compatibility: unexpected branch in tile lookup; native method retained.");
                        return code;
                    }
                    sites.Add(i);
                }

                if (getTile == null || getSprite == null || resolve == null || sites.Count != 5)
                {
                    Debug.LogError("[Cvar_ImperiumOfMan] Minimap compatibility: unexpected native lookup count " + sites.Count + "; native method retained.");
                    return code;
                }

                foreach (int i in sites)
                {
                    code[i].opcode = OpCodes.Call;
                    code[i].operand = resolve;
                    code[i + 1].opcode = OpCodes.Nop;
                    code[i + 1].operand = null;
                    code[i + 2].opcode = OpCodes.Nop;
                    code[i + 2].operand = null;
                }
                Debug.Log("[Cvar_ImperiumOfMan] Minimap compatibility installed: " + sites.Count + " native icon lookups guarded.");
                return code;
            }
        }
    }
}
