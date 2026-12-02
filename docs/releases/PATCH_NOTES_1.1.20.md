# Imperium Reforged 1.1.20 — Direct-value configuration and recipe editor

**Status:** committed source candidate, native compilation and headed MCM acceptance outstanding. Not published to Steam.

## Configuration

- Replaced percentage-multiplier controls with actual per-record values. Weapon pages expose minimum and maximum damage, damage type, durability, range, magazine capacity and reload duration where supported.
- Armor pages expose actual resistance values by registered damage type and actual maximum durability.
- Item pages expose native weight, price, stack capacity and supported durability. Reward entries expose their actual selection weight, not a probability multiplier.
- Removed the old blanket balancing multipliers from the visible IOM menu. Genuine drop probabilities remain percentages. Room settings, toggles and native palette choices remain available.
- On MCM versions with the audited numeric-control method, IOM's actual fields use the numeric input without the percentage slider. Other mods' controls are untouched. Older MCM versions retain the native numeric control fallback.
- Migrate prior multiplier configuration to effective actual values in settings-actual-v2.ini; preserve settings-v1.ini for rollback and ordinary non-multiplier settings. Store picker identities by stable native ID, not list position.

## Recipe editor

- Mod-managed Magnum recipes and item-only station workshop recipes expose native item pickers for every existing ingredient and two extra optional slots. Select None to remove an ingredient. Enter actual quantities for each ingredient and each output, and actual base production hours.
- Save applies recipe changes to the current running game's registered recipes and to the next launch. Reopen the production or crafting-map view to refresh its displayed recipe. Native recipe unlocks and the identity of each ship recipe's output remain intact.
- Native ship orders already queued retain their consumed inputs, duration and output count. Live workshop output changes are rejected when a matching order exists in the currently loaded space campaign; workshop orders in unloaded saves still resolve their outputs from the current global recipe when they complete.
- MCM itself currently exposes its menu in the main-menu game mode. Mid-raid access is not added by this patch.
- Reject empty ingredient lists, duplicate input slots, unknown item IDs, direct input/output self-feeding, invalid numeric values and inverted weapon damage ranges.

## Appearance

- Added real MCM color pickers for the nine textured station/asteroid material patterns. Tint applies on restart. Full weapon/armor sprite recoloring is not included in this candidate.
- Weapon damage-type picker uses damage IDs found in registered native/mod records. Native ammunition rules remain authoritative for weapons that derive damage type from ammo.

## Verification

- Source includes commits e1e964933a8a85446f655d1768d42fe8ffa223b8, af68a63a12b963874efde18e9fdd1a09ca111c88 and a5a295dd47f1f0bdf8136ce4d9510d3e25712529.
- Required headed acceptance: show actual armor and weapon values in the real MCM view; select an ingredient and save a new quantity; confirm native recipe record changes without restarting; inspect real color and damage selectors; protect and restore original configuration and saves.
- The preceding compact Saturn candidate completed its sampled native trips and returned images, but exceeded the provisional travel-time budget. Do not claim that budget was met.
