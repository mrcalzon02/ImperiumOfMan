using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        public const string ItemCategory = "iom_faction";
        private const string HarmonyId = "Cvar_ImperiumOfMan";

        public static AssetBundle ModBundle;
        private static readonly List<Action> Registrations = new();

        [Hook(ModHookType.BeforeBootstrap)]
        public static void BeforeConfig(IModContext context)
        {
            new Harmony(HarmonyId).PatchAll(typeof(Plugin).Assembly);
            Debug.Log("[Cvar_ImperiumOfMan] BeforeBootstrap complete.");
        }

        [Hook(ModHookType.AfterConfigsLoaded)]
        public static void AfterConfigsLoaded(IModContext context)
        {
            if (!LegacyConflictGuard.BeforeImperiumRegistration(context))
            {
                return;
            }

            if (context == null || string.IsNullOrWhiteSpace(context.ModContentPath))
            {
                Debug.LogError("[Cvar_ImperiumOfMan] Missing mod content path; registration aborted.");
                return;
            }

            string bundlePath = Path.Combine(context.ModContentPath, "imperiumofman.bundle");
            ModBundle = AssetBundle.LoadFromFile(bundlePath);
            if (ModBundle == null)
            {
                Debug.LogError("[Cvar_ImperiumOfMan] Failed to load required asset bundle: " + bundlePath);
                return;
            }

            CaptureImperiumConfigBaseline();
            try
            {
                RegisterFaction();
                RegisterEquipment();
                RegisterGuardSupplies();
                RegisterArbitesEquipment();
                RegisterValhallanEquipment();
                RegisterSteelLegionEquipment();
                RegisterElysianEquipment();
                RegisterKriegEquipment();
                RegisterScionEquipment();
                RegisterSkitariiEquipment();
                RegisterSororitasEquipment();
                RegisterOrdoXenosEquipment();
                RegisterGreyKnightsEquipment();
                RegisterGoldenPaladinEquipment();
                RegisterSpecialistSupplies();
                RegisterChaosEquipment();
                RegisterChaosPacts();
                RegisterChaosEnemies();
                RegisterCommsNodeUpgrades();
                RegisterShipSupportUpgrades();
                RegisterGuardProduction();
                RegisterIndustry();
                RegisterMercenaryClasses();
                ConfigureStationArtPreview(context.ModContentPath);
                RegisterStations();
                RegisterFactionCampaigns();
                RegisterTechnologyTier();
                RegisterUnitDrops();
                RegisterArbitesPatrol();
                RegisterValhallanPatrol();
                RegisterSteelLegionPatrol();
                RegisterElysianPatrol();
                RegisterKriegPatrol();
                RegisterScionPatrol();
                RegisterSkitariiPatrol();
                RegisterSororitasPatrol();
                RegisterOrdoXenosPatrol();
                RegisterGreyKnightsPatrols();
                RegisterGoldenPaladinPatrol();
                RegisterHeresyPreview(context.ModContentPath);
                RegisterChaosGarrisons();
                RegisterFactionDrops();
                RegisterChaosRewards();
                foreach (Action register in Registrations)
                {
                    register();
                }
                FinishIndustryRegistration();
                AuditRegionalOccultRegistration();
                FinishCommsTurretUpgrades();
                FinishSupplyPodResearch();
                FinishOccultFacilityIcons();
                LogCraftingCoverage();
                RegisterImperialEquipmentFittings();
                RegisterImperialDamageTiles();
                RegisterImperialMachinery();
                RegisterImperialSupplyClosetProps();
                RegisterCampaignDeckTiles();
            }
            finally
            {
                Registrations.Clear();
            }
            TranslationPatch.ApplyToLoadedLanguages();
            InitializeImperiumSettings();

            Debug.Log("[Cvar_ImperiumOfMan] AfterConfigsLoaded registration complete.");
        }

        private static void StageRecord<T>(ConfigRecordCollection<T> table, string id, T record) where T : class
        {
            if (table.GetRecord(id) != null)
            {
                throw new InvalidDataException("Quasimorph already has a record with Imperium ID " + id);
            }
            Registrations.Add(() => table.AddRecord(id, record));
        }

        private static void StageDescriptor(string tableName, string id, UnityEngine.Object descriptor)
        {
            var table = Data.Descriptors[tableName];
            if (table.TryGetDescriptor(id, out _))
            {
                throw new InvalidDataException("Quasimorph already has a descriptor with Imperium ID " + id);
            }
            Registrations.Add(() => table.AddDescriptor(id, descriptor));
        }

        private static T LoadRequiredAsset<T>(string assetName) where T : UnityEngine.Object
        {
            T asset = ModBundle.LoadAsset<T>(assetName);
            if (asset == null)
            {
                throw new InvalidDataException("Required Imperium asset is missing from imperiumofman.bundle: " + assetName);
            }

            return asset;
        }

        private static List<DmgResist> CreateResists(
            float blunt = 0f,
            float pierce = 0f,
            float lacer = 0f,
            float fire = 0f,
            float cold = 0f,
            float poison = 0f,
            float shock = 0f,
            float beam = 0f)
        {
            return
            [
                new() { damage = "blunt", resistPercent = blunt },
                new() { damage = "pierce", resistPercent = pierce },
                new() { damage = "lacer", resistPercent = lacer },
                new() { damage = "fire", resistPercent = fire },
                new() { damage = "cold", resistPercent = cold },
                new() { damage = "poison", resistPercent = poison },
                new() { damage = "shock", resistPercent = shock },
                new() { damage = "beam", resistPercent = beam }
            ];
        }
    }
}
