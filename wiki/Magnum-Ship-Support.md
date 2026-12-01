# Magnum ship support

Select fitted gun, missile or laser mounts in Ship Weapons. Gun fires a tight salvo, missile a wider blast with extra warning, laser a narrow line. Sustained Fire adds a firing turn; Increased Salvo adds a shell/missile/cell per turn; Fire Support Reserve adds one call. Friendly fire is possible.

Supply Pod delivers basic ammunition and glue. Mercenary Pod starts at one clone Guardsman; Capacity I gives two, Capacity II gives three. Drop Support Reserve adds one shared supply/troop call. Roster purchases require corresponding Imperial tech; prior rosters remain selectable.

| Tech | Roster |
| --- | --- |
| 1 | PDF |
| 2 | Cadian |
| 3 | Arbites |
| 3 | Valhallan |
| 3 | Steel Legion |
| 4 | Elysian |
| 5 | Krieg |
| 6 | Tempestus |
| 7 | Skitarii |
| 8 | Sororitas |
| 9 | Ordo Xenos |
| 10 | Grey Knights |
| 11 | Golden Paladins |

Supply Pod food: Field Rations → Extended Rations → Emergency Provisions. Medical: Field Medicine → Medical Stores → Trauma Supplies. Ammo: Ammunition Logistics → Specialized Ammunition → Heavy Ordnance → Chemical Ammunition. Ammo Load I–III unlock x2–x4 ammo loads independently of type; food and medical additions accumulate. The HUD drawer shows remaining uses. Confirm target; canceling does not spend a call.


## Travel: Overdrive

Separate from raid call-ins, the system map offers Overdrive travel speed and engine heat. Use the −/+ controls to choose ×1.0–×2.0 before departure. Faster travel generates heat; advance campaign time in the space view after arrival to cool the engine before departing again. Disable Overdrive in MCM Interface → Campaign tools and restart. See [System Map, Asteroids and Overdrive](https://github.com/mrcalzon02/ImperiumOfMan/wiki/System-Map-and-Overdrive).

---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [src/Plugin.ShipSupport.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.ShipSupport.cs) · [src/Plugin.SupplyPodResearch.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.SupplyPodResearch.cs) · [diagnostics/MercenaryPodCapacity.md](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/diagnostics/MercenaryPodCapacity.md) · [src/Plugin.ShipSupportDrawer.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.ShipSupportDrawer.cs)
