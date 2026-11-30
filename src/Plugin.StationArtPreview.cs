using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MGSC;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Prototype only. The existing station/planet data is authoritative.
        private static bool _stationArtPreview;
        private static readonly Dictionary<string, string> FringeArtModels = new()
        {
            ["iomFringeAshmouth"] = "iom_station_asteroid_imperial_tankfarm",
            ["iomFringeWakescar"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeBlackglass"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeCopperJaw"] = "iom_station_asteroid_imperial_mine",
            ["iomFringeSlagVigil"] = "iom_station_asteroid_chaos_forge",
            ["iomFringeSaltCairn"] = "iom_station_asteroid_imperial_habitat",
            ["iomFringeSumpChoir"] = "iom_station_asteroid_chaos_shrine",
            ["iomFringeStoneDebt"] = "iom_station_asteroid_imperial_tankfarm",
            ["iomFringeBleachedMast"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeBloodToll"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeKedge"] = "iom_station_asteroid_imperial_tankfarm",
            ["iomFringeCinderLock"] = "iom_station_asteroid_chaos_forge",
            ["iomFringeBlueRuin"] = "iom_station_asteroid_imperial_habitat",
            ["iomFringeSableMile"] = "iom_station_asteroid_imperial_relay",
            ["iomFringeHoundsRest"] = "iom_station_asteroid_imperial_habitat",
            ["iomFringeEbonCrown"] = "iom_station_asteroid_imperial_relay",
        };

        private static void ConfigureStationArtPreview(string contentPath)
        {
            _stationArtPreview = false;
            try
            {
                string marker = Path.Combine(contentPath, "enable-station-art-preview.txt");
                _stationArtPreview = File.Exists(marker) && File.ReadAllText(marker).Trim().Length == 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IOM station art] Preview disabled: " + e.Message);
            }
        }

        private static PortraitDescriptor TryCreateFringePortrait(string stationId)
        {
            if (!_stationArtPreview || !FringeArtModels.TryGetValue(stationId, out string resource))
                return null;
            try
            {
                string id = resource + "_portrait";
                if (!SpriteResources.ContainsKey("ImperiumOfMan.Art." + id + ".png"))
                    return null;
                Sprite sprite = ReadItemSprite(id, null);
                if (sprite == null) return null;
                var portrait = ScriptableObject.CreateInstance<PortraitDescriptor>();
                portrait.name = stationId + " exterior";
                portrait._normalSprite = sprite;
                return portrait;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IOM station art] Keeping native portrait for " + stationId + ": " + e.Message);
                return null;
            }
        }

        private static void TryApplyFringeModelPreview(string stationId, SpaceObject body)
        {
            if (!_stationArtPreview || !FringeArtModels.TryGetValue(stationId, out string resource))
                return;
            Mesh mesh = null;
            Material material = null;
            MeshFilter target = null;
            MeshRenderer renderer = null;
            Mesh originalMesh = null;
            Material originalMaterial = null;
            try
            {
                // Fail closed if the native donor has an ambiguous render hierarchy.
                // Never alter colliders, orbit roots, shared meshes, or donor materials.
                var filters = body.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null)
                    .ToArray();
                if (filters.Length != 1)
                {
                    Debug.LogWarning("[IOM station art] Ambiguous native renderer for " + stationId + ": " + filters.Length);
                    return;
                }
                target = filters[0];
                renderer = target.GetComponent<MeshRenderer>();
                originalMesh = target.sharedMesh;
                originalMaterial = renderer.sharedMaterial;
                if (originalMaterial == null || renderer.sharedMaterials.Length != 1 ||
                    originalMaterial.mainTexture == null ||
                    !SpriteResources.ContainsKey("ImperiumOfMan.Art." + resource + "_model.png") ||
                    !ModAssembly.GetManifestResourceNames().Contains("ImperiumOfMan.Art." + resource + ".meshbytes"))
                    return;

                var (points, uv, triangles) = ReadEmbeddedMesh(resource);
                var bounds = new Bounds(points[0], Vector3.zero);
                foreach (Vector3 p in points) bounds.Encapsulate(p);
                Bounds donor = originalMesh.bounds;
                float sourceSpan = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                float donorSpan = Mathf.Max(donor.size.x, Mathf.Max(donor.size.y, donor.size.z));
                if (sourceSpan <= 0f || donorSpan <= 0f) return;
                float scale = donorSpan / sourceSpan;
                var fitted = points.Select(p => donor.center + (p - bounds.center) * scale).ToArray();

                Sprite skin = ReadItemSprite(resource + "_model", null, keepReadable: true);
                if (skin == null || skin.texture == null) return;
                mesh = new Mesh { name = resource, vertices = fitted, uv = uv, triangles = triangles };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                material = new Material(originalMaterial) { name = resource + "_preview_material" };
                material.mainTexture = skin.texture;

                // Only the isolated cloned body's render references change.
                target.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                var lifetime = body.gameObject.AddComponent<StationArtPreviewLifetime>();
                lifetime.Own(mesh, material);
                Debug.Log("[IOM station art] Preview mesh assigned: " + stationId + " / " + resource +
                    " / donor " + originalMesh.name + " / shader " + originalMaterial.shader.name);
            }
            catch (Exception e)
            {
                if (target != null && originalMesh != null) target.sharedMesh = originalMesh;
                if (renderer != null && originalMaterial != null) renderer.sharedMaterial = originalMaterial;
                if (mesh != null) Object.Destroy(mesh);
                if (material != null) Object.Destroy(material);
                Debug.LogWarning("[IOM station art] Keeping native mesh for " + stationId + ": " + e.Message);
            }
        }
    }

    public sealed class StationArtPreviewLifetime : MonoBehaviour
    {
        private Mesh _mesh;
        private Material _material;

        internal void Own(Mesh mesh, Material material)
        {
            _mesh = mesh;
            _material = material;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
