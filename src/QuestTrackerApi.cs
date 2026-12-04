using System;
using System.Collections.Generic;
using System.Linq;

namespace ImperiumOfMan.QuestTracking
{
    public enum QuestDisplayStatus { Unknown, Locked, Eligible, Available, Active, Completed, Blocked, AlternateNotSelected }
    public enum QuestRequirementTruth { Unknown, Unmet, Met }
    public enum QuestRequirementMode { All, Any }
    public enum QuestRequirementKind { QuestCompletion, StoryTrigger, Reputation, Item, Time, Branch, Custom }

    // All metadata is explicitly player-facing. No delegates, game-state writes,
    // arbitrary reflection, or private provider methods are invoked by the viewer.
    public sealed class QuestRequirement
    {
        public string Id { get; }
        public string Label { get; }
        public QuestRequirementKind Kind { get; }
        public string RelatedQuestKey { get; }
        public QuestRequirement(string id, string label, QuestRequirementKind kind = QuestRequirementKind.Custom,
            string relatedQuestKey = null)
        {
            Id = QuestTrackerApi.ValidateId(id, nameof(id));
            Label = QuestTrackerApi.ValidateText(label, nameof(label), 512, true);
            Kind = kind;
            RelatedQuestKey = QuestTrackerApi.ValidateText(relatedQuestKey, nameof(relatedQuestKey), 384);
        }
    }

    public sealed class QuestRequirementGroup
    {
        public QuestRequirementMode Mode { get; }
        public IReadOnlyList<QuestRequirement> Requirements { get; }
        public QuestRequirementGroup(QuestRequirementMode mode, params QuestRequirement[] requirements)
        {
            if (!Enum.IsDefined(typeof(QuestRequirementMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            if (requirements == null || requirements.Length == 0 || requirements.Length > 32 ||
                requirements.Any(r => r == null)) throw new ArgumentException("A requirement group needs 1–32 conditions.");
            Mode = mode;
            Requirements = Array.AsReadOnly(requirements.ToArray());
        }
    }

    public sealed class QuestDefinition
    {
        public string Id { get; }
        public string Title { get; }
        public string FactionId { get; }
        public string OpponentFactionId { get; }
        public string IconFactionId { get; }
        public string Campaign { get; }
        public string Issuer { get; }
        public string StationId { get; }
        public string Objective { get; }
        public string Details { get; }
        public string Rewards { get; }
        public string NativeStoryId { get; }
        public int Order { get; }
        public IReadOnlyList<QuestRequirementGroup> RequirementGroups { get; }

        public QuestDefinition(string id, string title, string factionId = null, string campaign = null,
            string issuer = null, string stationId = null, string objective = null, string details = null,
            string rewards = null, string nativeStoryId = null, string opponentFactionId = null,
            string iconFactionId = null, int order = 0, IEnumerable<QuestRequirementGroup> requirements = null)
        {
            Id = QuestTrackerApi.ValidateId(id, nameof(id));
            Title = QuestTrackerApi.ValidateText(title, nameof(title), 256, true);
            FactionId = QuestTrackerApi.ValidateText(factionId, nameof(factionId), 256);
            OpponentFactionId = QuestTrackerApi.ValidateText(opponentFactionId, nameof(opponentFactionId), 256);
            IconFactionId = QuestTrackerApi.ValidateText(iconFactionId, nameof(iconFactionId), 256);
            Campaign = QuestTrackerApi.ValidateText(campaign, nameof(campaign), 256);
            Issuer = QuestTrackerApi.ValidateText(issuer, nameof(issuer), 512);
            StationId = QuestTrackerApi.ValidateText(stationId, nameof(stationId), 256);
            Objective = QuestTrackerApi.ValidateText(objective, nameof(objective), 2048);
            Details = QuestTrackerApi.ValidateText(details, nameof(details), 8192);
            Rewards = QuestTrackerApi.ValidateText(rewards, nameof(rewards), 2048);
            NativeStoryId = QuestTrackerApi.ValidateText(nativeStoryId, nameof(nativeStoryId), 256);
            if (order < 0 || order > 100000) throw new ArgumentOutOfRangeException(nameof(order));
            Order = order;
            var groups = (requirements ?? Enumerable.Empty<QuestRequirementGroup>()).Take(33).ToArray();
            if (groups.Length > 32 || groups.Any(g => g == null))
                throw new ArgumentException("At most 32 non-null prerequisite groups.");
            var ids = groups.SelectMany(g => g.Requirements).Select(r => r.Id).ToArray();
            if (ids.Length != ids.Distinct(StringComparer.Ordinal).Count())
                throw new ArgumentException("Requirement IDs must be unique within a quest.");
            RequirementGroups = Array.AsReadOnly(groups);
        }
    }

    public sealed class QuestState
    {
        public string Id { get; }
        public QuestDisplayStatus Status { get; }
        public string Reason { get; }
        public IReadOnlyDictionary<string, QuestRequirementTruth> Requirements { get; }
        public QuestState(string id, QuestDisplayStatus status, string reason = null,
            IDictionary<string, QuestRequirementTruth> requirements = null)
        {
            Id = QuestTrackerApi.ValidateId(id, nameof(id));
            if (!Enum.IsDefined(typeof(QuestDisplayStatus), status)) throw new ArgumentOutOfRangeException(nameof(status));
            Status = status;
            Reason = QuestTrackerApi.ValidateText(reason, nameof(reason), 2048);
            var copy = new Dictionary<string, QuestRequirementTruth>(StringComparer.Ordinal);
            if (requirements != null)
            {
                if (requirements.Count > 1024) throw new ArgumentException("Too many requirement states.");
                foreach (var pair in requirements)
                {
                    QuestTrackerApi.ValidateId(pair.Key, "requirementId");
                    if (!Enum.IsDefined(typeof(QuestRequirementTruth), pair.Value))
                        throw new ArgumentException("Invalid requirement state.");
                    copy.Add(pair.Key, pair.Value);
                }
            }
            Requirements = new System.Collections.ObjectModel.ReadOnlyDictionary<string, QuestRequirementTruth>(copy);
        }
        public QuestRequirementTruth Truth(string requirementId) =>
            Requirements.TryGetValue(requirementId, out var value) ? value : QuestRequirementTruth.Unknown;
    }

    public sealed class QuestTrackerEntry
    {
        public string Key { get; }
        public string ProviderId { get; }
        public QuestDefinition Definition { get; }
        public QuestState State { get; }
        internal IReadOnlyList<QuestRequirementGroup> CompletionGroups { get; }
        internal bool NativeActivation { get; }
        internal string Activation { get; }
        internal string Outcome { get; }
        internal string RewardPools { get; }
        internal IReadOnlyList<QuestTrackerItem> RequiredItems { get; }
        internal IReadOnlyList<QuestTrackerItem> RewardItems { get; }
        internal IReadOnlyList<QuestTrackerItem> PoolItems { get; }
        internal QuestTrackerEntry(string key, string providerId, QuestDefinition definition, QuestState state,
            IEnumerable<QuestRequirementGroup> completionGroups = null, bool nativeActivation = false,
            string activation = null, string outcome = null, string rewardPools = null,
            IReadOnlyList<QuestTrackerItem> requiredItems = null, IReadOnlyList<QuestTrackerItem> rewardItems = null,
            IReadOnlyList<QuestTrackerItem> poolItems = null)
        {
            Key = key; ProviderId = providerId; Definition = definition; State = state;
            CompletionGroups = Array.AsReadOnly((completionGroups ?? Enumerable.Empty<QuestRequirementGroup>()).ToArray());
            NativeActivation = nativeActivation;
            Activation = activation ?? string.Empty;
            Outcome = outcome ?? string.Empty;
            RewardPools = rewardPools ?? string.Empty;
            RequiredItems = requiredItems ?? Array.Empty<QuestTrackerItem>();
            RewardItems = rewardItems ?? Array.Empty<QuestTrackerItem>();
            PoolItems = poolItems ?? Array.Empty<QuestTrackerItem>();
        }
    }

    // Public versioned integration contract. The game remains authoritative:
    // this registry only transports immutable display metadata and observed states.
    public static class QuestTrackerApi
    {
        public const int ApiVersion = 1;
        public const string SettingKey = "interface.quest_tracker";
        public const bool EnabledByDefault = true;
        private const int MaxProviderQuests = 2048, MaxQuests = 16384;
        private static readonly object Gate = new object();
        private static readonly Dictionary<string, Dictionary<string, QuestDefinition>> Definitions =
            new Dictionary<string, Dictionary<string, QuestDefinition>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Dictionary<string, QuestState>> States =
            new Dictionary<string, Dictionary<string, QuestState>>(StringComparer.Ordinal);
        private static long _generation, _revision;
        public static long CampaignGeneration { get { lock (Gate) return _generation; } }
        public static long Revision { get { lock (Gate) return _revision; } }

        public static string NativeKey(string storyId) => "native:" + ValidateText(storyId, nameof(storyId), 256, true);
        public static string CustomKey(string providerId, string id) => ProviderId(providerId) + ":" + ValidateId(id, nameof(id));

        // Stable key for a native strategy entry or resolution gate; does not register a mission.
        public static string NativeStrategyKey(string questlineId, string strategyId, bool resolution)
        {
            questlineId = ValidateText(questlineId, nameof(questlineId), 256, true);
            strategyId = ValidateText(strategyId, nameof(strategyId), 256, true);
            string identity = questlineId.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + questlineId + strategyId;
            using var sha = System.Security.Cryptography.SHA256.Create();
            string key = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity))).Replace("-", "").ToLowerInvariant();
            return "native-strategy:" + key + (resolution ? ":resolve" : ":enter");
        }

        // Canonical native quest identifier. Older entry/resolve identifiers remain
        // recognized aliases in the viewer; they do not create additional cards.
        public static string NativeQuestKey(string questlineId, string strategyId) =>
            NativeStrategyKey(questlineId, strategyId, true);

        // Replaces a provider's entire catalog atomically. Call after config registration
        // or whenever its authored definitions change; do not publish hidden endings.
        public static void PublishDefinitions(string providerId, IEnumerable<QuestDefinition> definitions)
        {
            providerId = ProviderId(providerId);
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));
            var rows = definitions.Take(MaxProviderQuests + 1).ToArray();
            if (rows.Length > MaxProviderQuests || rows.Any(x => x == null))
                throw new ArgumentException("Provider quest limit exceeded or null definition.");
            var next = rows.ToDictionary(x => x.Id, StringComparer.Ordinal);
            var nativeIds = rows.Where(x => !string.IsNullOrEmpty(x.NativeStoryId)).Select(x => x.NativeStoryId).ToArray();
            if (nativeIds.Distinct(StringComparer.Ordinal).Count() != nativeIds.Length)
                throw new ArgumentException("A native story can only have one provider definition.");
            lock (Gate)
            {
                if (Definitions.Where(p => p.Key != providerId).Sum(p => p.Value.Count) + next.Count > MaxQuests)
                    throw new InvalidOperationException("Quest catalog capacity exceeded.");
                var occupied = new HashSet<string>(Definitions.Where(p => p.Key != providerId)
                    .SelectMany(p => p.Value.Values).Where(d => !string.IsNullOrEmpty(d.NativeStoryId))
                    .Select(d => d.NativeStoryId), StringComparer.Ordinal);
                if (nativeIds.Any(occupied.Contains))
                    throw new ArgumentException("Another provider already augments one of these native stories.");
                Definitions[providerId] = next;
                States.Remove(providerId); // old states no longer describe the new schema
                _revision++;
            }
        }

        // Publish a complete per-provider state snapshot for the current campaign generation.
        // A stale generation is rejected without modifying the current save's display.
        public static bool PublishStates(string providerId, long campaignGeneration, IEnumerable<QuestState> states)
        {
            providerId = ProviderId(providerId);
            if (states == null) throw new ArgumentNullException(nameof(states));
            var rows = states.Take(MaxProviderQuests + 1).ToArray();
            if (rows.Length > MaxProviderQuests || rows.Any(x => x == null))
                throw new ArgumentException("Provider state limit exceeded or null state.");
            var next = rows.ToDictionary(s => s.Id, StringComparer.Ordinal);
            lock (Gate)
            {
                if (campaignGeneration == 0 || campaignGeneration != _generation) return false;
                if (!Definitions.TryGetValue(providerId, out var catalog))
                    throw new InvalidOperationException("Publish definitions before states.");
                foreach (var row in next.Values)
                {
                    if (!catalog.TryGetValue(row.Id, out var definition))
                        throw new ArgumentException("Unregistered quest state: " + row.Id);
                    var conditionIds = new HashSet<string>(definition.RequirementGroups
                        .SelectMany(g => g.Requirements).Select(r => r.Id), StringComparer.Ordinal);
                    if (row.Requirements.Keys.Any(id => !conditionIds.Contains(id)))
                        throw new ArgumentException("Unregistered requirement state: " + row.Id);
                }
                States[providerId] = next;
                _revision++;
                return true;
            }
        }

        public static void RemoveProvider(string providerId)
        {
            providerId = ProviderId(providerId);
            lock (Gate)
            {
                bool removed = Definitions.Remove(providerId);
                removed |= States.Remove(providerId);
                if (removed) _revision++;
            }
        }

        public static IReadOnlyList<QuestTrackerEntry> ReadSnapshot()
        {
            lock (Gate)
            {
                var output = new List<QuestTrackerEntry>();
                foreach (var provider in Definitions.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    States.TryGetValue(provider.Key, out var states);
                    foreach (var d in provider.Value.Values.OrderBy(q => q.Id, StringComparer.Ordinal))
                    {
                        QuestState state = null;
                        states?.TryGetValue(d.Id, out state);
                        output.Add(new QuestTrackerEntry(CustomKey(provider.Key, d.Id), provider.Key, d,
                            state ?? new QuestState(d.Id, QuestDisplayStatus.Unknown, "Provider has not published a state for this campaign.")));
                    }
                }
                return output.AsReadOnly();
            }
        }

        // Called only by the host on the native space-load boundary.
        internal static void BeginCampaign()
        {
            lock (Gate) { _generation++; States.Clear(); _revision++; }
        }

        internal static string ValidateId(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 128 ||
                value.Any(c => !(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_' || c == '-' || c == '.')))
                throw new ArgumentException("Expected an identifier of 1–128 ASCII letters, digits, underscores, dots or hyphens.", name);
            return value;
        }
        internal static string ValidateText(string value, string name, int limit, bool required = false)
        {
            if ((required && string.IsNullOrWhiteSpace(value)) || (value != null && value.Length > limit))
                throw new ArgumentException("Missing or overlong display value.", name);
            return value ?? "";
        }
        private static string ProviderId(string value)
        {
            value = ValidateId(value, nameof(value));
            if (string.Equals(value, "native", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "native-strategy", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The native namespace is reserved.");
            return value;
        }
    }
}
