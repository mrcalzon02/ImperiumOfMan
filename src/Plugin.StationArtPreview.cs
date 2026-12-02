using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using MGSC;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Actual textured space-map models, enabled by default. Never mutate donor
        // descriptors, celestial-body IDs, orbit data, colliders or station ownership.
        private static bool _stationWorldArt = true;
        private static readonly Dictionary<string, string> FringeWorldModels = new()
        {
            ["iomFringeAshmouthRock"] = "iom_station_asteroid_imperial_tankfarm",
            ["iomFringeWakescarRock"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeBlackglassRock"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeCopperJawRock"] = "iom_station_asteroid_imperial_mine",
            ["iomFringeSlagVigilRock"] = "iom_station_asteroid_chaos_forge",
            ["iomFringeSaltCairnRock"] = "iom_station_asteroid_imperial_habitat",
            ["iomFringeSumpChoirRock"] = "iom_station_asteroid_chaos_shrine",
            ["iomFringeStoneDebtRock"] = "iom_station_asteroid_imperial_tankfarm",
            ["iomFringeBleachedMastRock"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeBloodTollRock"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeKedgeRock"] = "iom_station_asteroid_imperial_tankfarm",
            ["iomFringeCinderLockRock"] = "iom_station_asteroid_chaos_forge",
            ["iomFringeBlueRuinRock"] = "iom_station_asteroid_imperial_habitat",
            ["iomFringeSableMileRock"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeHoundsRestRock"] = "iom_station_asteroid_imperial_habitat",
            ["iomFringeEbonCrownRock"] = "iom_station_asteroid_imperial_relay",
        };

        private sealed class StationWorldAsset
        {
            internal Vector3[] Points;
            internal Vector2[] UV;
            internal int[] Triangles;
            internal Bounds Bounds;
            internal Texture2D Texture;
        }

        private static readonly Dictionary<string, StationWorldAsset> StationWorldAssets = new();

        private static void ConfigureStationWorldArt(string contentPath)
        {
            _stationWorldArt = true;
            try
            {
                // Emergency rollback without uninstalling the mod or altering campaign saves.
                _stationWorldArt = !File.Exists(Path.Combine(contentPath, "disable-station-world-art.txt"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IOM station art] Could not read rollback marker: " + e.Message);
            }
        }

        private static StationWorldAsset LoadStationWorldAsset(string id)
        {
            if (StationWorldAssets.TryGetValue(id, out var existing) && existing.Texture != null)
                return existing;

            var (points, uv, triangles) = ReadEmbeddedMesh(id);
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            if (MaxSpan(bounds) <= 0.0001f)
                throw new InvalidDataException("Empty station model " + id);
            var resource = "ImperiumOfMan.Art." + id + "_model.png";
            using var stream = ModAssembly.GetManifestResourceStream(resource)
                ?? throw new InvalidDataException("Missing " + resource);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = id + "_atlas" };
            try
            {
                if (!ImageConversion.LoadImage(texture, memory.ToArray(), false) ||
                    texture.width != 512 || texture.height != 256)
                    throw new InvalidDataException("Invalid station atlas " + id);
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Trilinear;
                texture.anisoLevel = 2;
                texture.Apply(true, true);
                // LoadImage may change the native texture name. The applied atlas
                // must retain a stable identity for the runtime material audit.
                texture.name = id + "_atlas";
                var asset = new StationWorldAsset
                {
                    Points = points, UV = uv, Triangles = triangles, Bounds = bounds, Texture = texture
                };
                StationWorldAssets[id] = asset;
                return asset;
            }
            catch
            {
                Object.Destroy(texture);
                throw;
            }
        }

        private static float MaxSpan(Bounds bounds) =>
            Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));

        private static MeshFilter FindStationWorldRenderer(SpaceObject body)
        {
            // Use the principal native body mesh rather than its labels, orbit lines or
            // selection effects. Decorations added by this adapter are not candidates.
            return body.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null &&
                    f.GetComponent<MeshRenderer>().sharedMaterial != null &&
                    f.GetComponentInParent<StationWorldArtPart>() == null &&
                    MaxSpan(f.sharedMesh.bounds) > 0.0001f)
                .OrderByDescending(f => f.gameObject.activeInHierarchy && f.GetComponent<MeshRenderer>().enabled)
                .ThenByDescending(f => MaxSpan(f.sharedMesh.bounds) *
                    Mathf.Max(Mathf.Abs(f.transform.lossyScale.x),
                        Mathf.Max(Mathf.Abs(f.transform.lossyScale.y), Mathf.Abs(f.transform.lossyScale.z))))
                .FirstOrDefault();
        }

        private static Material MakeStationWorldMaterial(Material donor, StationWorldAsset asset, string id)
        {
            // Planet shaders can ignore a generic texture assignment or interpret
            // the atlas as a spherical surface. Use an opaque, UV-mapped shader
            // from the running game's render pipeline, not a cloned planet shader.
            foreach (string shaderName in new[]
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Unlit",
                "Unlit/Texture"
            })
            {
                var shader = Shader.Find(shaderName);
                if (shader == null || !shader.isSupported) continue;
                var result = new Material(shader) { name = id + "_world_material" };
                try
                {
                    string property = result.HasProperty("_BaseMap") ? "_BaseMap" :
                        result.HasProperty("_MainTex") ? "_MainTex" : null;
                    if (property == null) continue;
                    result.SetTexture(property, asset.Texture);
                    result.SetTextureScale(property, Vector2.one);
                    result.SetTextureOffset(property, Vector2.zero);
                    result.mainTexture = asset.Texture;
                    Color tint = ActualStationTint(id);
                    if (result.HasProperty("_BaseColor")) result.SetColor("_BaseColor", tint);
                    if (result.HasProperty("_Color")) result.SetColor("_Color", tint);
                    if (result.HasProperty("_Metallic")) result.SetFloat("_Metallic", 0.12f);
                    if (result.HasProperty("_Smoothness")) result.SetFloat("_Smoothness", 0.18f);
                    if (result.GetTexture(property) != asset.Texture || result.mainTexture != asset.Texture)
                        continue;
                    Debug.Log("[IOM station art] Bound UV atlas: " + id + " / " + shader.name +
                        " / " + property + " / " + asset.Texture.name);
                    var accepted = result;
                    result = null;
                    return accepted;
                }
                finally
                {
                    if (result != null) Object.Destroy(result);
                }
            }
            throw new InvalidOperationException("No supported UV-mapped station shader; donor " + donor.shader.name);
        }

        private static Mesh CreateStationWorldMesh(StationWorldAsset asset, float size, Vector3 center, string id)
        {
            float scale = size / MaxSpan(asset.Bounds);
            var points = asset.Points.Select(p => center + (p - asset.Bounds.center) * scale).ToArray();
            var mesh = new Mesh { name = id + "_world", vertices = points, uv = asset.UV, triangles = asset.Triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void ReplaceFringeWorldMesh(SpaceObject body, string id)
        {
            if (body.GetComponent<StationWorldArtPart>() != null) return;
            Mesh mesh = null;
            Material material = null;
            MeshFilter filter = null;
            MeshRenderer renderer = null;
            Mesh original = null;
            Material[] originalMaterials = null;
            try
            {
                filter = FindStationWorldRenderer(body);
                if (filter == null) throw new InvalidOperationException("No native body mesh");
                renderer = filter.GetComponent<MeshRenderer>();
                original = filter.sharedMesh;
                originalMaterials = renderer.sharedMaterials;
                if (originalMaterials.Length != 1) throw new InvalidOperationException("Ambiguous multi-material body");
                var asset = LoadStationWorldAsset(id);
                // Fit the actual replacement geometry to the body origin rather
                // than an inherited planet mesh's possibly elevated pivot.
                // A negative WORLD-Y offset keeps the station below the Magnum's
                // local orbit plane; the travel body and orbit remain unchanged.
                float span = MaxSpan(original.bounds);
                var tr = filter.transform;
                float worldSpan = Mathf.Max(tr.TransformVector(Vector3.right * span).magnitude,
                    Mathf.Max(tr.TransformVector(Vector3.up * span).magnitude,
                        tr.TransformVector(Vector3.forward * span).magnitude));
                var center = worldSpan > .0001f
                    ? tr.InverseTransformPoint(body.transform.position + Vector3.down * (worldSpan * .28f))
                    : original.bounds.center;
                mesh = CreateStationWorldMesh(asset, span, center, id);
                material = MakeStationWorldMaterial(originalMaterials[0], asset, id);
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                body.gameObject.AddComponent<StationWorldArtPart>().Own(mesh, material, renderer);
                Debug.Log("[IOM station art] Replaced body mesh: " + body.ID + " / " + id +
                    " / " + mesh.vertexCount + " vertices / " + material.shader.name +
                    " / visual centre offset " + (renderer.bounds.center - body.transform.position));
            }
            catch (Exception e)
            {
                if (filter != null && original != null) filter.sharedMesh = original;
                if (renderer != null && originalMaterials != null) renderer.sharedMaterials = originalMaterials;
                if (mesh != null) Object.Destroy(mesh);
                if (material != null) Object.Destroy(material);
                Debug.LogWarning("[IOM station art] Retained native body " + body.ID + ": " + e.Message);
            }
        }

        private static void AttachOrbitalWorldMesh(SpaceObject body, string stationId, string id, Vector3 direction,
            float relativeSize)
        {
            // Several stations share a single native travel body (e.g. Titan). Each
            // gets a separate visible mesh, but the native travel selection, celestial
            // mesh, station list, and orbit remain authoritative. No new collider.
            string name = "IOM Station " + stationId;
            if (body.GetComponentsInChildren<StationWorldArtPart>(true).Any(p => p.gameObject.name == name))
                return;
            GameObject part = null;
            Mesh mesh = null;
            Material material = null;
            try
            {
                var filter = FindStationWorldRenderer(body);
                if (filter == null) throw new InvalidOperationException("No native body mesh");
                var donor = filter.GetComponent<MeshRenderer>();
                var bounds = filter.sharedMesh.bounds;
                var asset = LoadStationWorldAsset(id);
                float size = MaxSpan(bounds);
                mesh = CreateStationWorldMesh(asset, size * relativeSize, Vector3.zero, id);
                material = MakeStationWorldMaterial(donor.sharedMaterial, asset, id);
                part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(StationWorldArtPart))
                {
                    layer = donor.gameObject.layer
                };
                part.transform.SetParent(filter.transform, false);
                part.transform.localPosition = bounds.center + direction.normalized * size * (0.64f + relativeSize * 0.5f);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingLayerID = donor.sortingLayerID;
                renderer.sortingOrder = donor.sortingOrder;
                renderer.receiveShadows = donor.receiveShadows;
                renderer.shadowCastingMode = donor.shadowCastingMode;
                part.GetComponent<StationWorldArtPart>().Own(mesh, material, renderer);
                Debug.Log("[IOM station art] Orbital mesh: " + stationId + " at " + body.ID + " / " + id);
            }
            catch (Exception e)
            {
                if (part != null) Object.Destroy(part);
                if (mesh != null) Object.Destroy(mesh);
                if (material != null) Object.Destroy(material);
                Debug.LogWarning("[IOM station art] Native orbital presentation retained for " + stationId + ": " + e.Message);
            }
        }

        [HarmonyPatch(typeof(SpaceObjects), nameof(SpaceObjects.FillWithContent))]
        private static class InstallStationWorldArt
        {
            // Run after the native fill and the existing custom orbit/body prefixes.
            private static void Postfix(SpaceObject[] spaceObjects)
            {
                if (!_stationWorldArt || spaceObjects == null) return;
                foreach (var body in spaceObjects)
                {
                    if (body == null) continue;
                    if (FringeWorldModels.TryGetValue(body.ID, out string art) ||
                        TryGetRegionalStationModel(body.ID, out art))
                    {
                        ReplaceFringeWorldMesh(body, art);
                        continue;
                    }
                    switch (body.ID)
                    {
                        case "titan":
                            // Broadsword and Black Meridian now have their own
                            // regional approach bodies. Never attach duplicate art
                            // to Titan's native planet renderer.
                            break;
                        case "havoc":
                            // The IOM Havoc facility has its own approach body;
                            // leave the original native Havoc installation intact.
                            break;
                    }
                }
            }
        }
    }

    public sealed class StationWorldArtPart : MonoBehaviour
    {
        private Mesh _mesh;
        private Material _material;
        internal MeshRenderer WorldRenderer { get; private set; }
        internal void Own(Mesh mesh, Material material, MeshRenderer renderer)
        { _mesh = mesh; _material = material; WorldRenderer = renderer; }
        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
