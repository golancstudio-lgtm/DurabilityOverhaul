# Durability Overhaul — Roadmap & Done List

This document summarizes **what is already implemented** in the mod, **community feedback** from Nexus, and a **roadmap** for the next version(s).

---

## 1. What’s Already Done

### v1.0.0.0

### 1.1 Core durability system

- **Per-weapon durability (0–100%)**  
  Stored in a dictionary keyed by `DurabilityKey` (item + amount + battle flag). Only items with `HasWeaponComponent` are treated as durable.

- **Time-based decay**  
  `ReduceDurability` runs on campaign tick; every ~2 days (`durabilityDecayCooldown`) each tracked weapon loses a random amount up to `durabilityDecayMaxValue` (10). Values are clamped 0–100.

- **Battle-only tracking**  
  Durability entries created during battle are marked `fromBattle` and removed when the battle ends (`RemoveAllBattleElements`), so campaign inventory is the source of truth.

- **Save/load**  
  Durability is serialized in `SyncData`: list of strings `"itemId:amount:durabilityValue"`, restored in `RestoreData`. Campaign save-compatible.

- **Inventory sync**  
  `ValidateDurabilityInPlayerInventory` and `ValidateDurabilityOnlyInInventory` keep durability data aligned with main hero inventory and equipment sets; orphaned entries are removed.

### 1.2 Combat integration

- **Damage scaling by durability**  
  `Mission_ApplyDurabilityReductionPatch` prefixes `Mission.RegisterBlow`. Damage is scaled linearly: 50% at 0% durability, 100% at 100% durability. Uses a minimal `ref Blow` so other mods that change damage still work.

- **Compatibility**  
  Design is intended to be compatible with other mods that edit damage (e.g. Custom Damage) by only scaling the blow’s `InflictedDamage`.

### 1.3 UI

- **Inventory tooltip**  
  `ItemMenuVM_AddDurabilityTooltipPatch` adds a “Durability: X%” line to the item tooltip and shows effective damage in parentheses next to the base damage value for durable weapons.

- **Warehouse repair tokens (RT)**  
  When the player is in a **smithy workshop warehouse** inventory screen, `InventoryVMMixin` shows total RT in the left panel (gold-colored number + repair token icon). The Inventory prefab is extended with `WarehouseRepairMaterialsValueContainer` bound to `IsWarehouseRepairMaterialsVisible` and `WarehouseRepairTokensValue`.

### 1.4 Repair

- **Repair locations**  
  - At **notables who own a smithy**: dialogue option “I am afraid my blades have worn off…”.  
  - At **smithy shopworkers** (when talking in the workshop): “I want to repair my weapons” and “Can I repair my weapons here?”.

- **Repair options**  
  - Repair all weapons.  
  - Repair only weapons ≥ 75% durability.  
  - Repair only weapons ≥ 50% durability.  
  Each option has its own RT requirement and gold cost; buttons are disabled when nothing needs repair, relation is too low, or the player cannot pay.

- **Cost model**  
  - RT per weapon bucket: 25 (75→100%), 50 (50→75%), 100 (<50%→100%).  
  - Gold cost = `(RT_needed - RT_from_warehouse) * iron_price * costModifier / RepairCostDivisor` (e.g. notable 1.0, shopworker 0.5).  
  - Warehouse materials (iron + ingots) are converted to RT via `GetRepairTokensPerUnit` (by item value vs. cheapest material).  
  - `ConsumeWarehouseMaterialsForRepair` consumes lowest-RT materials first and reduces gold cost accordingly.

- **Restrictions**  
  - Cannot repair in **enemy towns** (war check).  
  - Notable repair requires relation above a threshold (e.g. -5).  
  - Payment: gold to notable or to settlement depending on dialogue path.

### 1.5 Economy and data

- **Repair materials**  
  Iron and ingots (e.g. `iron`, `ironIngot1`–`ironIngot6`) are recognized; RT per unit is derived from item value. Warehouse roster is read via `WorkshopsCampaignBehavior.GetWarehouseRoster`.

- **Dependencies**  
  Harmony, UIExtenderEx, MCM (Mod Configuration Menu) v5; module depends on Native, SandBoxCore, Sandbox, StoryMode, CustomBattle.

### 1.6 Configuration (MCM)

- **Mod Configuration Menu**  
  Global settings via MCM v5 Fluent Builder (`DurabilityOverhaulSettings`). Options include:
  - **General:** Show debug messages (combat durability messages on/off).
  - **Gameplay:** Relation threshold for repair, repair cost divisor, cost multipliers (own workshop vs. paying notable), RT per weapon bucket (75→100%, 50→75%, &lt;50%).
  - **Decay:** Enable/disable durability decay, decay cooldown (hours), max decay amount per tick.
  - **Combat:** Min damage at 0% durability, max damage at 100% durability; **CombatDecayPerHitMax** (durability decay per hit, v1.0.0.2).
  - **New weapons:** Toggle for new weapons starting at full durability.  
  Settings are read from `DurabilityOverhaulSettings.Instance`; no restart required for most options.

### v1.0.0.1

- **Localization & MCM** — Localization for new strings and MCM options are implemented in v1.0.0.1.
- **Battle log / combat debug messages** — Option in MCM to turn combat durability messages on/off; **off by default** in v1.0.0.1 so battle log spam is avoided unless the player enables it.

### v1.0.0.2

- **Fixed "Duplicate key on load" bug** — Save/load now includes a `fromBattle` parameter; on restore, the code checks that `DurabilityKey` is not already in the dictionary before adding, preventing duplicate-key crashes on campaign load.
- **Combat decay on hit** — Every hit applies durability decay based on MCM setting **CombatDecayPerHitMax** (configurable per-hit decay amount).
- **Combat log durability decay visibility** — Combat log durability messages are shown only when **both**: (1) MCM debug messages is enabled (option was already in v1.0.0.1), **and** (2) the attacker or the victim is the main player.
- **Ranged attacks: bow + missile durability** — Ranged damage now uses **both** bow and missile durability (previously only missile). The combined factor is **multiplicative**: e.g. 70% bow × 60% missile → 0.7 × 0.6 = 0.42 → **42%** effective damage scale.
- **Repair at blacksmith** — In addition to smithy workshops, weapons can now be repaired at town blacksmiths; blacksmith repairs **cost more** than smithy workshop repairs.

---

## 2. Community feedback (Nexus posts)

Summary of posts and your responses:

| User | Date | Feedback | Your response |
|------|------|----------|----------------|
| **jordan830503** | 05 Mar 2026 | Will it work on **version 1.2.12**? Been waiting for a durability mod. Do **AI lords’ armors** have durability too? | Built for Bannerlord **1.3.14**; can’t confirm 1.2.12. **Every agent on the battlefield** (player and AI) has durability applied to their weapons. |
| **Company2lostops** | 05 Mar 2026 | Can you **stop the durability log spam** in battle (bottom left)? Option to turn it off? Had to stop using until **crashes** are fixed; looking forward to next update. | Found core problem from bug report; will fix in next update. **v1.0.0.1**: added MCM option to turn battle log messages off; **off by default**. |
| **Tatersaladen21** | 03 Mar 2026 | Few smithies in the world; **hard to figure out how to repair**. Can’t repair at **blacksmiths** in every town? | Explained: talk to notable who owns smithy, or buy workshop and talk to shopkeepers, or change workshop production to smithy. **Repair at town blacksmith**: might add in next update, possibly more expensive at blacksmith. |
| **Cartoonist57** | 02 Mar 2026 | Enthusiastic; reminds of RBM’s armor durability (single-battle, restored after). Suggests **integrating with RBM’s system**. | *"I will try my best to integrate my mod with RBM's system in the future."* |
| **Vonbalt** | 02 Mar 2026 | Asks if you plan to **expand to armors** in the future. Any gold sink welcome. | *"Yes, my original idea was to include armors and shields. I will surely add it in the future!"* |
| **MountBladeKnightYu** | 03 Mar 2026 | Positive comment (Chinese), looking forward to translation. | — |

**Takeaways for roadmap:** RBM integration (committed), armor + shield durability (committed), **clearer in-game guidance** so players can discover repair (notables, own smithy, workshop type), **repair at blacksmith** (town forge / blacksmith NPC, possibly more expensive), and **version compatibility** (mod built for 1.3.14).

---

## 3. Roadmap for next version(s)

### 3.0 Committed (from your Nexus replies)

| Item | Description |
|------|-------------|
| **RBM integration** | Integrate with Realistic Battle Mod’s armor durability system (RBM’s is per-battle; yours is persistent—clarify how they interact, e.g. RBM battle damage vs. your campaign decay/repair). |
| **Armor & shield durability** | Extend the system to armors and shields as originally planned; same repair flow (smithy/notables) and UI (tooltip, optional list indicator). |

### 3.1 High priority (polish & correctness)

| Item | Description |
|------|-------------|
| **Remove combat debug messages** | ~~Combat messages on every blow; MCM to turn off.~~ **Done in v1.0.0.1**: option in MCM, off by default. |
| **Shields (v1)** | Currently only weapons have durability; armor and shields are planned in §3.0. For v1, document "weapons only" in description or keep shield logic consistent. |

### 3.2 Content and balance

| Item | Description |
|------|-------------|
| **Decay triggers** | ~~Combat use decay.~~ **Done in v1.0.0.2**: combat decay on hit (MCM **CombatDecayPerHitMax**). Time-based decay remains; maintenance now tied to use as well. |
| **Durability on loot / shop** | New weapons (bought or looted) could start at 100% or at a random band (e.g. 80–100%) for variety. |
| **Broken state** | Optionally at 0% durability: weapon could become unusable until repaired, or have a strong damage penalty (already partially there with 50% min damage). |
| **Repair option “only below X%”** | Some players may want “repair only weapons below 50%” to save cost; consider adding such an option. |

### 3.3 UX and immersion

| Item | Description |
|------|-------------|
| **Durability in list view** | Show a small durability indicator (e.g. bar or %) next to weapons in the inventory list, not only in the tooltip. |
| **Notifications** | Optional message when a weapon drops below a threshold (e.g. 25% or 50%) so the player is reminded to repair. |
| **Smithing** | If the game’s smithing system allows, consider letting the player repair at a forge using materials (and maybe skill) as an alternative to NPC repair. |
| **Clearer repair discoverability** | After Tatersaladen21’s feedback: in-game hint or tutorial tip on *where* to repair (notable with smithy, own workshop, changing workshop to smithy), or a short line in mod description / load screen. |
| **Repair at blacksmith** | Request from posts: add a repair option when visiting a blacksmith (e.g. town forge / blacksmith NPC), in addition to notables who own smithies and workshop shopworkers. |

### 3.4 Technical and compatibility

| Item | Description |
|------|-------------|
| **Compatibility** | Test with popular mods (e.g. Custom Damage, RBM, troop overhauls) and document compatibility. |
| **Performance** | Decay loop iterates all durability entries every cooldown; if the dictionary grows large (e.g. many companions/party inventory), consider batching or culling. |
| **Localization** | ~~All new strings (dialogue, tooltips, messages) through `GameTexts` / localization.~~ **Done in v1.0.0.1.** |

### 3.5 Stretch / later

- **Companion/party member weapons** (decay and repair for non-main-hero equipment).  
- **Difficulty or campaign options** to scale decay and repair cost.  
- **Additional localization** (e.g. Chinese) for users like MountBladeKnightYu (framework in v1.0.0.1).

---

## 4. Bugs (tracking & solution version)

| Bug | Type | Where | Solution version |
|-----|------|-------|------------------|
| **Duplicate key on save load** | `System.ArgumentException`: "An item with the same key has already been added." | `Dictionary.Add` in `ItemRosterElementDurabilityCampaignBehavior.RestoreData(List<string> dataToSave)` at line 692, called from `SyncData(IDataStore dataStore)` at line 677. Triggered during campaign load: `CampaignBehaviorManager.LoadBehaviorData` → `Campaign.OnInitialize` → `CampaignStoryMode.DoLoadingForGameType` → `SandBoxGameManager.DoLoadingForGameManager` → `GameLoadingState.OnTick`. | **v1.0.0.2** — Added `fromBattle` to save/load; only add to dictionary if key not already present. |

### Duplicate key on load — details

- **Type:** `System.ArgumentException`
- **Message:** `An item with the same key has already been added.`
- **Stack trace (mod):**
  - `System.Collections.Generic.Dictionary<TKey, TValue>.Add(TKey key, TValue value)`
  - `DurabilityOverhaul.Behavior.ItemRosterElementDurabilityCampaignBehavior.RestoreData(List<string> dataToSave)` at `ItemRosterElementDurabilityCampaignBehavior.cs:line 692`
  - `DurabilityOverhaul.Behavior.ItemRosterElementDurabilityCampaignBehavior.SyncData(IDataStore dataStore)` at `ItemRosterElementDurabilityCampaignBehavior.cs:line 677`
- **TaleWorlds load flow:** `CampaignBehaviorManager.LoadBehaviorData` → `Campaign.OnInitialize()` → `CampaignStoryMode.DoLoadingForGameType(...)` → `SandBoxGameManager.DoLoadingForGameManager(...)` → `GameLoadingState.OnTick(...)`.

*Fixed in v1.0.0.2: added `fromBattle` parameter to save/load serialization and check that `DurabilityKey` is not already in the dictionary before adding in `RestoreData`.*

---

## 5. How to use this roadmap

1. **Revisit §2** when new posts appear and add them to the table.  
2. **Pick a target** for the next release (e.g. “polish only” = §3.1, or “polish + decay rework” = §3.1 + part of §3.2).  
3. **Tick off items** in this file or in issues as you implement them.  
4. **Update the “What’s already done”** section when you ship new features so it stays accurate.  
5. **§4 Bugs:** When a bug is fixed, set its *Solution version* in the table and add a brief fix note if useful.

---

*Last updated from codebase, Nexus description, and Nexus posts (March 2026).*
