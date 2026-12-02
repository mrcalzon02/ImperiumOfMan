using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // v1 remains readable for migration and non-multiplier settings. The
        // v2 file stores stable item IDs, actual decimal numbers and RGBA.
        // Do not persist dropdown indices or apply v1 multipliers over v2.
        private static string ActualSettingsPath => Path.Combine(Application.persistentDataPath,
            "ImperiumReforged", "settings-actual-v2.ini");
        private static readonly List<ActualField> ActualFields = new();
        private static readonly Dictionary<string, ActualField> ActualFieldIndex = new(StringComparer.Ordinal);
        private static readonly List<ActualRecipe> ActualRecipes = new();
        private static readonly List<(string Low, string High)> ActualPairs = new();
        private static Dictionary<string,string> _actualSaved = new(StringComparer.Ordinal);
        private static Dictionary<string,string> _actualActive = new(StringComparer.Ordinal);
        private static bool _actualReady;

        private sealed class ActualChoice(string id, string label)
        {
            internal readonly string Id = id, Label = label;
            public override string ToString() => Label;
        }

        private sealed class ActualField
        {
            internal string Page, Section, Key, Label, Tip, Default;
            internal double Min, Max;
            internal bool Whole, IsColor, Live;
            internal ActualChoice[] Choices;
            internal Func<string> Read;
            internal Action<string> Write;

            internal bool IsNumber => Choices == null && !IsColor;
            internal string Validate(string value)
            {
                if (Choices != null)
                {
                    if (!Choices.Any(c => c.Id == value)) throw new ArgumentException(Label + ": unknown selection.");
                    return value;
                }
                if (IsColor)
                {
                    if (!ColorUtility.TryParseHtmlString(value, out Color color))
                        throw new ArgumentException(Label + ": invalid color.");
                    return "#" + ColorUtility.ToHtmlStringRGBA(color);
                }
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ||
                    double.IsNaN(n) || double.IsInfinity(n) || n < Min || n > Max ||
                    (Whole && Math.Truncate(n) != n))
                    throw new ArgumentException(Label + ": enter a number from " + Number(Min) + " to " + Number(Max) + ".");
                return Number(n);
            }

            internal object UiValue(string raw)
            {
                if (Choices != null) return Choices.First(c => c.Id == raw);
                if (IsColor) { ColorUtility.TryParseHtmlString(raw, out Color c); return c; }
                double n = ParseNumber(raw);
                return Whole ? (object)(int)n : (object)(float)n;
            }

            internal string FromUi(object value)
            {
                if (Choices != null)
                {
                    var choice = value as ActualChoice;
                    if (choice == null) throw new ArgumentException(Label + ": invalid selection.");
                    return Validate(choice.Id);
                }
                if (IsColor)
                {
                    if (value is not Color color) throw new ArgumentException(Label + ": invalid color.");
                    return Validate("#" + ColorUtility.ToHtmlStringRGBA(color));
                }
                if (value is not int && value is not float && value is not double && value is not string)
                    throw new ArgumentException(Label + ": invalid number.");
                return Validate(NumberText(value));
            }
        }

        private static string Number(double n) => n.ToString("G17", CultureInfo.InvariantCulture);
        private static double ParseNumber(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        private static string NumberText(object value) => value is float f ?
            f.ToString("R", CultureInfo.InvariantCulture) : value is string text ?
            text : Number(Convert.ToDouble(value, CultureInfo.InvariantCulture));

        private static string ActualValue(Dictionary<string,string> values, string key) =>
            values.TryGetValue(key, out string value) ? value : ActualFieldIndex[key].Default;
        private static int ActualInt(Dictionary<string,string> values, string key) => (int)ParseNumber(ActualValue(values, key));

        private static bool IsLegacyMultiplier(ImperialOption o) =>
            o.Page.EndsWith(" detail", StringComparison.Ordinal) ||
            o.Page == "Weapons" || o.Page == "Armor" || o.Page == "Items" || o.Page == "Recipes" ||
            o.Key == "drops.ration_quantity" || o.Key.StartsWith("drops.reward_", StringComparison.Ordinal);

        private static ActualField AddActual(ActualField f)
        {
            f.Default = f.Validate(f.Read());
            ActualFieldIndex.Add(f.Key, f);
            ActualFields.Add(f);
            return f;
        }

        private static ActualField ActualNumber(string page, string section, string key, string label,
            Func<object> read, Action<double> write, double min, double max, bool whole, bool live = false)
        {
            double baseline = ParseNumber(NumberText(read()));
            return AddActual(new ActualField {
                Page = page, Section = section, Key = "actual." + key, Label = label,
                Tip = "Actual game value. Original: " + NumberText(read()) + ". " +
                    (live ? "Applies to new orders on Save." : "Save and restart to apply."),
                Min = Math.Min(min, baseline), Max = Math.Max(max, baseline), Whole = whole,
                Live = live, Read = () => NumberText(read()),
                Write = write == null ? null : value => write(ParseNumber(value))
            });
        }

        private static ActualField ActualPicker(string page, string section, string key, string label,
            Func<string> read, Action<string> write, ActualChoice[] choices, bool live = false) =>
            AddActual(new ActualField {
                Page = page, Section = section, Key = "actual." + key, Label = label,
                Tip = live ? "Choose an actual registered item. Save applies to new orders." :
                    "Choose an actual registered damage type. Restart required.",
                Choices = choices, Read = read, Write = write, Live = live
            });

        private static void ActualMember(string page, string section, string prefix, string label,
            object record, string member, double min, double max)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            var property = record.GetType().GetProperty(member, flags);
            var field = record.GetType().GetField(member, flags);
            if ((property == null || !property.CanRead || !property.CanWrite) &&
                (field == null || field.IsInitOnly)) return;
            Type type = property != null ? property.PropertyType : field.FieldType;
            bool whole = type == typeof(int) || type == typeof(short) || type == typeof(byte) || type == typeof(uint);
            if (!whole && type != typeof(float) && type != typeof(double)) return;
            object Get() => property != null ? property.GetValue(record) : field.GetValue(record);
            void Set(double n)
            {
                object converted = Convert.ChangeType(n, type, CultureInfo.InvariantCulture);
                if (property != null) property.SetValue(record, converted); else field.SetValue(record, converted);
            }
            if (type == typeof(byte)) max = Math.Min(max, byte.MaxValue);
            if (type == typeof(short)) max = Math.Min(max, short.MaxValue);
            ActualNumber(page, section, prefix + "." + member, label, Get, Set, min, max, whole);
        }

        private static DmgInfo CopyActualDamage(DmgInfo original) =>
            (DmgInfo)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(original, null);

        private static void DefineActualSettings(ItemRecord[] items, ItemProduceReceipt[] ship, BarterReceipt[] stations)
        {
            var registered = Data.Items.Ids.OrderBy(id => id, StringComparer.Ordinal)
                .Select(id => Data.Items.GetSimpleRecord<ItemRecord>(id)).Where(r => r != null).ToArray();
            var itemChoices = new[] { new ActualChoice("", "(None)") }.Concat(registered
                .Select(r => new ActualChoice(r.Id, CraftingItemName(r.Id) + " [" + r.Id + "]"))
                .OrderBy(c => c.Label, StringComparer.OrdinalIgnoreCase)).ToArray();
            var damageChoices = new[] { new ActualChoice("", "Native / ammunition") }.Concat(registered
                .OfType<ResistRecord>().Where(r => r.ResistSheet != null).SelectMany(r => r.ResistSheet)
                .Select(r => r.damage).Concat(registered.OfType<WeaponRecord>().Where(r => r.Damage != null)
                .Select(r => r.Damage.damage)).Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal)
                .Select(id => new ActualChoice(id, id))).ToArray();

            foreach (var item in items)
            {
                string section = "item." + item.Id + ".name", key = "item." + item.Id;
                ActualMember("Items", section, key, "Weight", item, "Weight", 0, 1000);
                ActualMember("Items", section, key, "Base value", item, "Price", 0, 1000000);
                if (ImperialStackCapacity(item) > 1)
                    ActualMember("Items", section, key, "Stack capacity", item, "MaxStack", 1, 999);
                if (item is WeaponRecord weapon && weapon.Damage != null)
                {
                    string p = "weapon." + item.Id;
                    var low = ActualNumber("Weapons", section, p + ".damage_min", "Minimum damage",
                        () => weapon.Damage.minDmg, n => { var d = CopyActualDamage(weapon.Damage); d.minDmg = (int)n; weapon.Damage = d; }, 0, 10000, true);
                    var high = ActualNumber("Weapons", section, p + ".damage_max", "Maximum damage",
                        () => weapon.Damage.maxDmg, n => { var d = CopyActualDamage(weapon.Damage); d.maxDmg = (int)n; weapon.Damage = d; }, 0, 10000, true);
                    ActualPairs.Add((low.Key, high.Key));
                    ActualPicker("Weapons", section, p + ".damage_type", "Damage type",
                        () => weapon.Damage.damage ?? "", id => { var d = CopyActualDamage(weapon.Damage); d.damage = id; weapon.Damage = d; }, damageChoices);
                    ActualMember("Weapons", section, p, "Maximum durability", weapon, "MaxDurability", 1, 5000);
                    ActualMember("Weapons", section, p, "Range (tiles)", weapon, "Range", 1, 40);
                    if (!weapon.IsMelee && weapon.MagazineCapacity > 0)
                    {
                        ActualMember("Weapons", section, p, "Magazine capacity", weapon, "MagazineCapacity", 1, 500);
                        ActualMember("Weapons", section, p, "Reload duration (turns)", weapon, "ReloadDuration", 1, 100);
                    }
                }
                else if (item is ResistRecord armor && item is IArmorRecord)
                {
                    string p = "armor." + item.Id;
                    ActualMember("Armor", section, p, "Maximum durability", armor, "MaxDurability", 1, 5000);
                    foreach (string damage in damageChoices.Select(c => c.Id).Where(id => id.Length > 0))
                    {
                        float Get() => armor.ResistSheet == null ? 0f :
                            armor.ResistSheet.Where(r => r.damage == damage).Select(r => r.resistPercent).FirstOrDefault();
                        void Set(double n)
                        {
                            // Preserve unrelated resistances and shared donor records.
                            var copy = (armor.ResistSheet ?? new List<DmgResist>()).Select(r => new DmgResist
                                { damage = r.damage, resistPercent = r.resistPercent }).ToList();
                            int index = copy.FindIndex(r => r.damage == damage);
                            var replacement = new DmgResist { damage = damage, resistPercent = (float)n };
                            if (index < 0) copy.Add(replacement); else copy[index] = replacement;
                            armor.ResistSheet = copy;
                        }
                        ActualNumber("Armor", section, p + ".resist." + damage, damage + " resistance",
                            () => Get(), Set, -100, 100, false);
                    }
                }
                else
                    ActualMember("Items", section, key, "Maximum durability", item, "MaxDurability", 1, 5000);
            }

            foreach (var receipt in ship)
            {
                string id = receipt.OutputItem;
                var edit = new ActualRecipe("Recipes", "item." + id + ".name", "recipe." + id, id, false,
                    () => receipt.RequiredItems, v => receipt.RequiredItems = v,
                    () => receipt.ProduceTimeInHours, n => receipt.ProduceTimeInHours = (float)n,
                    () => new List<ItemQuantity> { new(id, IndustryBatches[id]) },
                    v => IndustryBatches[id] = v[0].Count, itemChoices);
                ActualRecipes.Add(edit);
            }
            foreach (var receipt in stations)
            {
                string section = "iom.mcm.station." + receipt.Id;
                ActualRecipes.Add(new ActualRecipe("Workshops", section, "station." + receipt.Id, receipt.Id, true,
                    () => receipt.InputItems, v => receipt.InputItems = v,
                    () => receipt.ProduceTimeInHours, n => receipt.ProduceTimeInHours = (float)n,
                    () => receipt.OutputItems, v => receipt.OutputItems = v, itemChoices));
            }

            if (_imperialExistingDrops != null)
            {
                var seen = new HashSet<ContentDropRecord>();
                foreach (var pool in Data.FactionDrop._recordsByFactions.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    if (!(pool.Key.EndsWith("_rewardEquipment", StringComparison.Ordinal) ||
                        pool.Key.EndsWith("_rewardConsumables", StringComparison.Ordinal) ||
                        pool.Key.EndsWith("_rewardChips", StringComparison.Ordinal))) continue;
                    foreach (var tier in pool.Value.OrderBy(t => t.Key))
                    {
                        int ordinal = 0;
                        foreach (var drop in tier.Value)
                        {
                            int row = ordinal++;
                            if (_imperialExistingDrops.Contains(drop) || !seen.Add(drop) || drop.ContentIds == null) continue;
                            string group = "iom.mcm.actual.reward." + pool.Key + "." + tier.Key;
                            AddMcmInformationCaption(group, pool.Key + " / Tech " + tier.Key, pool.Key + " / Tech " + tier.Key);
                            string p = "reward." + pool.Key + "." + tier.Key + "." + string.Join("+", drop.ContentIds) + "." + row;
                            ActualNumber("Rewards", group, p, string.Join(" + ", drop.ContentIds.Select(CraftingItemName)) + " weight",
                                () => drop.Weight, n => drop.Weight = (float)n, 0, 100000, false);
                        }
                    }
                }
            }

            for (int band = 4; band <= 16; band++)
            {
                int amount = band;
                foreach (bool dirty in new[] { false, true })
                {
                    bool decay = dirty;
                    int baseline = decay ? (amount + 3) / 4 : amount;
                    var f = ActualNumber("Loot quantities", "Original clean ration band " + amount,
                        RationKey(amount, decay), decay ? "Decayed rations" : "Clean rations",
                        () => baseline, null, 0, 100, true, true);
                }
            }

            foreach (string model in FringeWorldModels.Values.Concat(RegionalApproaches.Select(a => a.Model))
                .Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal))
            {
                string key = "actual.color.station." + model;
                AddActual(new ActualField { Page = "Appearance", Section = "Textured orbital models", Key = key,
                    Label = model.Replace("iom_station_", "").Replace('_', ' ') + " tint",
                    Tip = "Actual station material tint. Save and restart to apply to orbital models.",
                    IsColor = true, Read = () => "#FFFFFFFF" });
            }
        }

        private static string RationKey(int band, bool dirty) => "ration." + band + (dirty ? ".dirty" : ".clean");
        private static int ActualRationCount(int band, bool dirty)
        {
            string key = "actual." + RationKey(band, dirty);
            if (_actualReady && ActualFieldIndex.ContainsKey(key)) return ActualInt(_actualActive, key);
            int clean = (int)Math.Round(band * ImperialSetting("drops.ration_quantity", 100) / 100d,
                MidpointRounding.AwayFromZero);
            return dirty ? (clean + 3) / 4 : clean;
        }

        private static Color ActualStationTint(string model)
        {
            string key = "actual.color.station." + model;
            return _actualReady && ActualFieldIndex.ContainsKey(key) &&
                ColorUtility.TryParseHtmlString(ActualValue(_actualActive, key), out Color tint) ? tint : Color.white;
        }

        private sealed class ActualRecipe
        {
            internal readonly string Id;
            internal readonly bool Station;
            internal readonly List<ActualField> Fields = new();
            private readonly List<(ActualField Item, ActualField Count)> _inputs = new();
            private readonly List<(string Id, ActualField Count)> _outputs = new();
            private readonly Func<List<ItemQuantity>> _readInputs, _readOutputs;
            private readonly Action<List<ItemQuantity>> _writeInputs, _writeOutputs;
            private readonly Func<float> _readHours;
            private readonly Action<double> _writeHours;
            private readonly ActualField _hours;

            internal ActualRecipe(string page, string section, string prefix, string id, bool station,
                Func<List<ItemQuantity>> readInputs, Action<List<ItemQuantity>> writeInputs,
                Func<float> readHours, Action<double> writeHours, Func<List<ItemQuantity>> readOutputs,
                Action<List<ItemQuantity>> writeOutputs, ActualChoice[] choices)
            {
                Id = id; Station = station; _readInputs = readInputs; _readOutputs = readOutputs;
                _writeInputs = writeInputs; _writeOutputs = writeOutputs; _readHours = readHours; _writeHours = writeHours;
                var baseline = (readInputs() ?? new List<ItemQuantity>()).ToArray();
                // Existing slots and two explicitly empty extra slots. Keep
                // unlock and output identities fixed for native ship recipes.
                for (int i = 0; i < baseline.Length + 2; i++)
                {
                    int slot = i;
                    string original = i < baseline.Length ? baseline[i].ItemId : "";
                    var allowed = choices.Any(c => c.Id == original) ? choices :
                        choices.Concat(new[] { new ActualChoice(original, original) }).ToArray();
                    string key = prefix + ".ingredient." + (i < baseline.Length ? original + "." + i : "extra." + (i - baseline.Length));
                    var picker = ActualPicker(page, section, key + ".id", "Ingredient " + (i + 1),
                        () => (readInputs() != null && slot < readInputs().Count) ? readInputs()[slot].ItemId : "",
                        null, allowed, true);
                    var count = ActualNumber(page, section, key + ".count", "Ingredient " + (i + 1) + " quantity",
                        () => (readInputs() != null && slot < readInputs().Count) ? readInputs()[slot].Count : 1,
                        null, 1, 999, true, true);
                    Fields.Add(picker); Fields.Add(count); _inputs.Add((picker, count));
                }
                foreach (var output in readOutputs().GroupBy(q => q.ItemId, StringComparer.Ordinal))
                {
                    string outputId = output.Key;
                    // Native station outputs are looked up when an order
                    // finishes. Do not apply output edits while a matching
                    // station order is active in the loaded campaign.
                    var count = ActualNumber(page, section, prefix + ".output." + outputId,
                        "Output: " + CraftingItemName(outputId),
                        () => readOutputs().Where(q => q.ItemId == outputId).Sum(q => q.Count),
                        null, 1, 999, true, true);
                    if (station) count.Tip += " Existing station orders in a loaded campaign must finish before changing this output.";
                    Fields.Add(count); _outputs.Add((outputId, count));
                }
                _hours = ActualNumber(page, section, prefix + ".hours", "Production time (base hours)",
                    () => readHours(), null, 1, 100000, false, true);
                Fields.Add(_hours);
            }

            internal bool Changed(Dictionary<string,string> a, Dictionary<string,string> b) =>
                Fields.Any(f => ActualValue(a, f.Key) != ActualValue(b, f.Key));

            internal void Validate(Dictionary<string,string> values)
            {
                var selected = _inputs.Select(s => ActualValue(values, s.Item.Key)).Where(id => id.Length != 0).ToArray();
                if (selected.Length == 0) throw new ArgumentException(Id + ": keep at least one ingredient.");
                if (selected.Any(id => Data.Items.GetSimpleRecord<ItemRecord>(id) == null))
                    throw new ArgumentException(Id + ": ingredient is not registered.");
                if (selected.Any(id => _outputs.Any(o => o.Id == id)))
                    throw new ArgumentException(Id + ": an output cannot also be an ingredient.");
                if (selected.GroupBy(id => id).Any(g => g.Count() > 1))
                    throw new ArgumentException(Id + ": use one slot per ingredient and set its total quantity.");
            }

            internal void Apply(Dictionary<string,string> values)
            {
                var inputs = new List<ItemQuantity>();
                foreach (var slot in _inputs)
                {
                    string item = ActualValue(values, slot.Item.Key);
                    if (item.Length != 0) inputs.Add(new ItemQuantity(item, ActualInt(values, slot.Count.Key)));
                }
                _writeInputs(inputs);
                _writeOutputs(_outputs.Select(o => new ItemQuantity(o.Id, ActualInt(values, o.Count.Key))).ToList());
                _writeHours(ParseNumber(ActualValue(values, _hours.Key)));
            }

            internal bool OutputChanged(Dictionary<string,string> a, Dictionary<string,string> b) =>
                _outputs.Any(o => ActualValue(a, o.Count.Key) != ActualValue(b, o.Count.Key));
        }

        private static void WriteActualSettings(Dictionary<string,string> values)
        {
            string path = ActualSettingsPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, new[] { "# Imperium Reforged actual values v2. Stable IDs, no multipliers." }
                    .Concat(ActualFields.Where(f => values.TryGetValue(f.Key, out string v) && v != f.Default)
                        .Select(f => f.Key + "=" + values[f.Key])));
                if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private static void LoadActualSettings()
        {
            var saved = new Dictionary<string,string>(StringComparer.Ordinal);
            bool migrating = !File.Exists(ActualSettingsPath);
            if (migrating)
            {
                // The old code has just applied v1 settings. Record the actual
                // resulting numbers, including legacy global/item multipliers.
                foreach (var f in ActualFields)
                {
                    string raw = f.Read();
                    if (f.Key.StartsWith("actual.ration.", StringComparison.Ordinal))
                    {
                        var parts = f.Key.Split('.');
                        raw = Number(ActualRationCount(int.Parse(parts[2], CultureInfo.InvariantCulture), parts[3] == "dirty"));
                    }
                    try { string v = f.Validate(raw); if (v != f.Default) saved[f.Key] = v; }
                    catch (ArgumentException) { Debug.LogWarning("[IOM actual settings] Could not migrate " + f.Key); }
                }
                if (File.Exists(ImperialSettingsPath)) WriteActualSettings(saved);
            }
            else
            {
                if (new FileInfo(ActualSettingsPath).Length > 4 * 1024 * 1024)
                    throw new InvalidDataException("Actual settings file exceeds 4 MB.");
                foreach (string line in File.ReadAllLines(ActualSettingsPath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    if (!ActualFieldIndex.TryGetValue(line.Substring(0, eq), out var f)) continue;
                    try { saved[f.Key] = f.Validate(line.Substring(eq + 1)); }
                    catch (ArgumentException error) { Debug.LogWarning("[IOM actual settings] " + f.Key + ": " + error.Message); }
                }
            }
            foreach (var pair in ActualPairs)
                if (ParseNumber(ActualValue(saved, pair.Low)) > ParseNumber(ActualValue(saved, pair.High)))
                    saved[pair.High] = ActualValue(saved, pair.Low);
            // Only override changed values. In particular, leave native
            // baseline recipes and resistance lists unmodified.
            var defaults = new Dictionary<string,string>(StringComparer.Ordinal);
            if (!migrating)
            {
                foreach (var recipe in ActualRecipes.Where(r => r.Changed(saved, defaults)))
                {
                    try { recipe.Validate(saved); recipe.Apply(saved); }
                    catch (Exception error)
                    {
                        foreach (var f in recipe.Fields) saved.Remove(f.Key);
                        Debug.LogWarning("[IOM actual settings] Recipe restored to default: " + error.Message);
                    }
                }
                foreach (var f in ActualFields.Where(f => f.Write != null && saved.ContainsKey(f.Key)))
                    f.Write(ActualValue(saved, f.Key));
            }
            _actualSaved = saved;
            _actualActive = new Dictionary<string,string>(saved, StringComparer.Ordinal);
            _actualReady = true;
            Debug.Log("[IOM actual settings] Ready: " + ActualFields.Count + " direct fields, " + ActualRecipes.Count + " editable recipes.");
        }

        private static bool SaveActualSettings(ActualField[] fields, Dictionary<string,object> incoming, out string feedback)
        {
            feedback = "";
            try
            {
                var next = new Dictionary<string,string>(_actualSaved, StringComparer.Ordinal);
                foreach (var f in fields)
                {
                    if (!incoming.TryGetValue(f.Key, out object value)) continue;
                    string parsed = f.FromUi(value);
                    if (parsed == f.Default) next.Remove(f.Key); else next[f.Key] = parsed;
                }
                foreach (var pair in ActualPairs)
                    if (ParseNumber(ActualValue(next, pair.Low)) > ParseNumber(ActualValue(next, pair.High)))
                        throw new ArgumentException("Minimum damage cannot exceed maximum damage.");
                var edits = ActualRecipes.Where(r => r.Changed(next, _actualActive)).ToArray();
                foreach (var recipe in edits) recipe.Validate(next);
                // Native ship orders snapshot their consumed items, count
                // (including our batch) and duration when queued. Station
                // orders resolve output recipes at completion instead.
                var space = SingletonMonoBehaviour<SpaceGameMode>.Instance;
                var stations = space != null && space.isActiveAndEnabled ? space.Get<Stations>() : null;
                if (stations != null)
                    foreach (var recipe in edits.Where(r => r.Station && r.OutputChanged(next, _actualActive)))
                        if (stations.Values.Any(st => st.ItemProduceOrders.Any(o => o.OrderId == recipe.Id)))
                            throw new ArgumentException(recipe.Id + ": finish existing station production orders before changing outputs.");
                var old = new Dictionary<string,string>(_actualActive, StringComparer.Ordinal);
                try
                {
                    foreach (var recipe in edits) recipe.Apply(next);
                    WriteActualSettings(next);
                }
                catch
                {
                    foreach (var recipe in edits) recipe.Apply(old);
                    throw;
                }
                _actualSaved = next;
                foreach (var f in fields.Where(f => f.Live))
                    _actualActive[f.Key] = ActualValue(next, f.Key);
                Debug.Log("[IOM actual settings] Saved; applied " + edits.Length + " recipe edits to new orders. Reopen crafting view to refresh.");
                return true;
            }
            catch (Exception error) { feedback = "Imperium: " + error.Message; return false; }
        }
    }
}
