# Durability Overhaul — Roadmap & Done List

Summary of **implemented features**, **community feedback**, **roadmap**, and **bug tracking**.

---

## Table of contents

1. [Implemented features](#1-implemented-features) — Core system, combat, UI, repair, MCM  
2. [Version history](#version-history) — v1.0.0.1 … v1.0.1.1  
3. [Community feedback](#2-community-feedback-nexus-posts) — Nexus posts and takeaways  
4. [Roadmap](#3-roadmap-for-next-versions) — Committed, high priority, content, UX, technical  
5. [Bugs](#4-bugs-tracking--solution-version) — Known issues and fixes  
6. [How to use this doc](#5-how-to-use-this-roadmap)

---

## 1. Implemented features

*Base implementation (v1.0.0.0) plus version-specific additions listed in [Version history](#version-history).*

### 1.1 Core durability system

- **Per-item durability (0–100%)** — Dictionary keyed by `DurabilityKey` (item + amount + battle flag). Items with `HasWeaponComponent` **or `HasArmorComponent`** are durable (weapons, shields, armor).
- **Time-based decay** — `ReduceDurability` on campaign tick; every ~2 days each tracked weapon loses up to `durabilityDecayMaxValue` (10). Clamped 0–100.
- **Battle-only tracking** — Entries created in battle are `fromBattle` and removed when battle ends (`RemoveAllBattleElements`).
- **Save/load** — Serialized in `SyncData` as `"itemId:amount:durabilityValue"`; restored in `RestoreData`. Campaign save-compatible.
- **Inventory sync** — `ValidateDurabilityInPlayerInventory` and `ValidateDurabilityOnlyInInventory` align data with main hero inventory; orphaned entries removed.

### 1.2 Combat integration

- **Damage scaling** — `Mission_ApplyDurabilityReductionPatch` prefixes `Mission.RegisterBlow`. Linear: 50% at 0% durability, 100% at 100%. Minimal `ref Blow` for mod compatibility.
- **Ranged** — Bow and missile durability both apply; combined factor is multiplicative (e.g. 70% × 60% → 42%). *Added v1.0.0.2.*
- **Armor & shield scaling** — When blocking with a shield or taking a hit on armored body parts, low durability on that shield/armor **increases damage taken** (inverse multiplier) and also decays durability. *Added v1.0.1.0.*

### 1.3 UI

- **Inventory tooltip** — “Durability: X%” and effective damage in parentheses for durable weapons (`ItemMenuVM_AddDurabilityTooltipPatch`).
- **Equipped gear durability** — In the inventory screen, main hero’s equipped slots (head, cloak, torso, gloves, boots, mount, harness, weapons, banner) show a durability `%` when the item is durable. *Added v1.0.1.0.*
- **In-battle durability HUD** — Gauntlet HUD shows current durability for main agent’s weapon, shield, and body armor during missions via **icons** (replaced text in v1.0.1.1); refreshes on hits and weapon switches and hides when not relevant. *Added v1.0.1.0; icons v1.0.1.1.*
- **Warehouse repair tokens (RT)** — In smithy workshop warehouse screen, total RT shown in left panel (gold number + icon). `InventoryVMMixin`; prefab `WarehouseRepairMaterialsValueContainer`.

### 1.4 Repair

- **Locations** — Notables who own a smithy (dialogue “I am afraid my blades have worn off…”); smithy shopworkers (“I want to repair my weapons”); **town blacksmith** (higher cost). *Blacksmith added v1.0.0.2.*
- **Options** — Repair all; ≥75%; ≥50%. Each has RT + gold cost; disabled when nothing to repair, low relation, or can’t pay. All options affect **all durable gear** (weapons, shields, armor).
- **Cost model** — RT buckets: 25 (75→100%), 50 (50→75%), 100 (&lt;50%→100%). Gold = `(RT_needed - RT_warehouse) * iron_price * costModifier / RepairCostDivisor`. Location-specific cost multipliers (own smithy, notable, blacksmith) come from MCM. Warehouse materials are valued by market price, converted to RT via `GetRepairTokensPerUnit`, and consumed cheapest-RT-first via `ConsumeWarehouseMaterialsForRepair`.
- **Restrictions** — No repair in enemy towns; notable repair needs relation above threshold (e.g. -5).

### 1.5 Economy and data

- **Repair materials** — Iron and ingots; RT per unit from item value. Warehouse roster via `WorkshopsCampaignBehavior.GetWarehouseRoster`.
- **Dependencies** — Harmony, UIExtenderEx, MCM v5; module: Native, SandBoxCore, Sandbox, StoryMode, CustomBattle.

### 1.6 Configuration (MCM)

- **General** — Show debug messages (combat durability log on/off).
- **Gameplay** — Relation threshold, repair cost divisor, cost multipliers, RT per bucket.
- **Decay** — Enable/disable, cooldown (hours), max decay per tick.
- **Combat** — Min/max damage at 0%/100% durability; **CombatDecayPerHitMax** (per-hit decay). *Per-hit decay v1.0.0.2.*
- **New weapons** — Toggle for new weapons at full durability.  
Settings from `DurabilityOverhaulSettings.Instance`; most options no restart.

---

## Version history

| Version | Additions |
|---------|-----------|
| **v1.0.0.1** | Localization & MCM for new strings. Combat debug messages option in MCM; **off by default**. |
| **v1.0.0.2** | **Fixes:** Duplicate key on load (fromBattle + duplicate-key check in RestoreData). IsDurable null (safeguard: if ItemObject null → return false). **Features:** Combat decay on hit (CombatDecayPerHitMax). Ranged uses bow + missile durability (multiplicative). Combat log only when debug on and **player or rider** is involved. Repair at blacksmith (higher cost). |
| **v1.0.1.0** | **Features:** Armor & shield durability in core system; armor/shield damage scaling and decay in combat; repair options now clearly apply to all durable gear; inventory equipped-slot durability and in-battle durability HUD; documented per-location repair cost multipliers and smarter warehouse material usage. **Docs:** Roadmap updated to reflect implemented armor/shield systems and existing behavior. |
| **v1.0.1.1** | **UI:** Replaced text-based in-battle durability HUD with **icon-based** display for weapon, shield, and body armor durability. |

---

## 2. Community feedback (Nexus posts)

| User | Date | Feedback | Response |
|------|------|----------|----------|
| **jordan830503** | 05 Mar 2026 | 1.2.12? AI lords’ armor durability? | Built for 1.3.14. Every agent has weapon durability. |
| **Company2lostops** | 05 Mar 2026 | Log spam; crashes | Fixed crashes; v1.0.0.1: MCM option, off by default. |
| **Tatersaladen21** | 03 Mar 2026 | Few smithies; repair at blacksmith? | Explained repair locations; **v1.0.0.2:** repair at blacksmith (higher cost). |
| **Cartoonist57** | 02 Mar 2026 | RBM integration? | Will try to integrate with RBM. |
| **Vonbalt** | 02 Mar 2026 | Armor durability? | Yes, armors and shields planned. |
| **MountBladeKnightYu** | 03 Mar 2026 | Chinese translation | — |

**Takeaways:** RBM integration; armor & shield durability; clearer repair discoverability; version note (1.3.14).

---

## 3. Roadmap for next versions

### 3.0 Committed

| Item | Description |
|------|-------------|
| **RBM integration** | Integrate with RBM’s armor durability (per-battle); clarify vs. this mod’s persistent decay/repair. |
| **Armor & shield durability** | ~~Extend to armors and shields; same repair flow and UI.~~ **Implemented in v1.0.1.0** (core, combat scaling, repair, UI); future work is tuning and balance. |

### 3.1 High priority

| Item | Status |
|------|--------|
| Combat debug messages | Done v1.0.0.1 (MCM, off by default). |
| Shield/armor tuning & clarity | Armor & shields are implemented (v1.0.1.0); remaining work is balance tuning and clearer messaging (tooltips, descriptions). |

### 3.2 Content and balance

| Item | Status |
|------|--------|
| Decay from combat | Done v1.0.0.2 (CombatDecayPerHitMax). |
| Durability on loot/shop | Optional: new weapons at 100% or random band (e.g. 80–100%). |
| Broken state | At 0%: unusable or stronger penalty (50% min already exists). |
| Repair “only below X%” | Option to repair only below 50% to save cost. |

### 3.3 UX and immersion

| Item | Description |
|------|-------------|
| Durability in list view | Small bar or % next to weapons in inventory list. |
| Notifications | Message when weapon below 25% or 50%. |
| Smithing | Player repair at forge with materials/skill if possible. |
| Clearer repair discoverability | Hint/tutorial on where to repair. |
| Repair at blacksmith | Done v1.0.0.2 (higher cost). |

### 3.4 Technical and compatibility

| Item | Status |
|------|--------|
| Compatibility | Test with Custom Damage, RBM, troop mods; document. |
| Performance | Decay loop; consider batching/culling if dictionary grows. |
| Localization | Done v1.0.0.1. |

### 3.5 Stretch

- Companion/party weapon decay and repair.
- Difficulty/campaign options for decay and cost.
- Additional languages (e.g. Chinese); framework in v1.0.0.1.

---

## 4. Bugs (tracking & solution version)

| Bug | Type | Where | Solution |
|-----|------|-------|----------|
| **Duplicate key on load** | `ArgumentException` | `RestoreData` → `Dictionary.Add` (duplicate key). Load path: CampaignBehaviorManager → Campaign.OnInitialize → … | **v1.0.0.2** — fromBattle in save/load; only add if key not present. |
| **IsDurable null** | `NullReferenceException` | `IsDurable` when `EquipmentElement.ItemObject` is null. | **v1.0.0.2** — If null, return false. |

### Duplicate key on load — details

- **Message:** “An item with the same key has already been added.”
- **Stack:** `Dictionary.Add` → `RestoreData` (line 692) → `SyncData` (line 677). Load: `CampaignBehaviorManager.LoadBehaviorData` → `Campaign.OnInitialize()` → `CampaignStoryMode.DoLoadingForGameType` → `SandBoxGameManager.DoLoadingForGameManager` → `GameLoadingState.OnTick`.
- **Fix (v1.0.0.2):** fromBattle in serialization; check key not in dictionary before Add in RestoreData.

### IsDurable null — details

- **Cause:** Edge case with null `ItemObject` in `EquipmentElement` when `IsDurable` is called.
- **Fix (v1.0.0.2):** Safeguard: if `ItemObject` is null, return false.

---

## 5. How to use this roadmap

1. **§2** — Add new Nexus posts to the table and takeaways.
2. **§3** — Pick a target for next release; tick off items as done.
3. **§1 + Version history** — Update when shipping features.
4. **§4** — When a bug is fixed, set solution version and add a short note.

---

*Last updated March 2026 (codebase, Nexus description, Nexus posts).*
