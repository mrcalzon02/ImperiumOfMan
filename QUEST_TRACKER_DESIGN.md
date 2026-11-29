# Magnum quest-chain tracker — public integration API v1

Status: source prototype; native compilation and headed UI verification required. This is a read-only campaign browser, not a new quest engine.

## Optional interface

- MCM page **IOM - Interface**, section **Campaign tools**, option **Quest tracker**.
- Default **On** (`interface.quest_tracker=1`); Off is 0, stored through the existing atomic settings writer. Save and restart like the other Imperium settings. If there is no settings file or MCM is absent, the tracker defaults to On.
- Right-edge QUESTS tab in the Comms Node, standard Research and Occult Research screens. Off prevents creation of the overlay/tab and polling its catalog. Disabling the display never modifies quests, factions, saves, progression, or provider registration.
- The prototype uses the existing orthogonal graph layout; drag/pan, zoom buttons, search, faction/state filtering, pages and a scrollable details inspector. Each page is bounded to 120 visible nodes. Yellow links denote optional/OR dependencies; no fabricated connections for unexposed requirements.
- Native story mission records are enumerated dynamically after configuration. Native actual offers and completion override provider state. The built-in Imperial, Chaos and Heresy adapters expose verified predecessor, branch, standing and evidence requirements. Generic native/mod questline and strategy condition decoding needs a separate API audit; unknown conditions remain unknown rather than guessed.
- No final debriefs, secret solutions or hidden ending text are read by the catalog.

## API contract

Reference `ImperiumOfMan.dll` and use namespace `ImperiumOfMan.QuestTracking`. API version is `QuestTrackerApi.ApiVersion == 1`. Optional consumers can detect the assembly and bind the public API if installed; avoid a mandatory dependency if you want the mod to work without Imperium.

Definitions and observed state are separate. Registration is data-only: the tracker does not execute callbacks, inspect private script methods, or advance quests. A provider publishes an entire named catalog and then a state snapshot for the currently loaded campaign generation. The host resets the state snapshots on space load, so publish fresh state after loading a campaign and whenever your authoritative quest state changes. Re-publish with the latest `CampaignGeneration` if the method rejects a stale generation. Definitions remain registered across loads; removal only removes display entries.

```csharp
using ImperiumOfMan.QuestTracking;
using System.Collections.Generic;

const string provider = "example.mod";
var requiredQuest = QuestTrackerApi.NativeKey("example_native_intro");
var customKey = QuestTrackerApi.CustomKey(provider, "survey");
QuestTrackerApi.PublishDefinitions(provider, new[]
{
    new QuestDefinition("survey", "Recover the survey ledger",
        factionId: "example_faction",
        opponentFactionId: "iom_faction",
        campaign: "Survey Office",
        issuer: "Survey Commissioner",
        stationId: "example_station",
        objective: "Recover the marked ledger and extract.",
        rewards: "Survey schematic",
        order: 2,
        requirements: new[]
        {
            new QuestRequirementGroup(QuestRequirementMode.All,
                new QuestRequirement("intro", "Complete the introductory mission",
                    QuestRequirementKind.QuestCompletion, requiredQuest),
                new QuestRequirement("permit", "Possess survey authorization",
                    QuestRequirementKind.Custom))
        })
});
// During an active campaign, replace these example observations with your
// own real quest state. Never claim Available until actually offered.
long generation = QuestTrackerApi.CampaignGeneration;
if (generation != 0)
    QuestTrackerApi.PublishStates(provider, generation, new[]
    {
        new QuestState("survey", QuestDisplayStatus.Locked, "Survey authorization missing.",
            new Dictionary<string, QuestRequirementTruth>
            {
                ["intro"] = QuestRequirementTruth.Met,
                ["permit"] = QuestRequirementTruth.Unmet
            })
    });
```

### Identity and graph rules

- Provider IDs and local quest IDs are 1–128 ASCII letters, digits, underscores, dots or hyphens. The `native` namespace is reserved. Native keys use `NativeKey(storyId)`, script-only quests use `CustomKey(providerId, localId)`.
- Use `nativeStoryId` when supplementing an existing registered native story instead of duplicating its node. Only one provider may augment a native story. Dependencies should use the canonical native key for a native target.
- Faction and station IDs refer to registered native definitions. `iconFactionId` optionally selects a different registered faction descriptor's emblem. Missing descriptors fall back to a neutral glyph. Custom mods may supply their own faction descriptors through the native registration system.
- Each requirement group uses ALL or ANY; groups are combined with AND. Each condition has a stable local ID, label, kind and optional referenced quest key. Condition truth is Met, Unmet, or Unknown. A missing condition state is Unknown; missing quest state is Unknown. Include a branch condition for conditional links. Do not encode alternatives as mandatory edges.
- Display statuses: Unknown, Locked, Eligible (requirements met but no offer), Available, Active, Completed, Blocked, AlternateNotSelected. Include an accurate concise reason for hover and details. Publish only text safe for the player to see; omit unrevealed outcomes. All metadata is immutable and copied into bounded snapshots; the registry permits 2,048 quests/provider and 16,384 total.
- Third-party definitions appear automatically when published; native story records appear even without a provider. Script-only quests which publish nothing cannot be discovered. The API does not modify any native record, reward or story trigger.
- `RemoveProvider(providerId)` removes only that provider's display metadata. The tracker remains optional independently of providers.

## Acceptance

Native compile; pure API diagnostics for registration, state generations, collision handling, OR group preservation, read-only snapshots and defaults. Headed check: enabled by default; toggle off after restart and verify tab absent; verify Comms/Research and existing crafting drawer remain separate; verify native and custom provider nodes, icons, darkened click/hover behavior, page/filter/zoom, OR links, and no save or quest mutation. Do not equate compile with UI acceptance.
