# Findings: Shields, Armor Durability & UI (Bannerlord DLL + Your Mod)

This document summarizes what was found via dnSpy MCP and your codebase so you can add durability to shields and armor, tie effectiveness to durability, and show durability on equipped items. No guesses—only what the game and your mod expose.

---

## 1. Durability for shields and armor (data model)

### 1.1 What counts as shield / armor in the game

- **Shields**  
  - In Bannerlord, shields are **weapons**: they use `ItemObject` with `WeaponComponent`.  
  - `WeaponClass`: `SmallShield`, `LargeShield` (and `Banner`).  
  - So: `item.HasWeaponComponent && (item.PrimaryWeapon.WeaponClass == WeaponClass.SmallShield || item.PrimaryWeapon.WeaponClass == WeaponClass.LargeShield)`, or use `WeaponComponentData.IsShield` where available (e.g. `MissionWeapon.CurrentUsageItem.IsShield`).

- **Armor**  
  - `ItemObject` has `ArmorComponent` and `HasArmorComponent`.  
  - Armor slots (from `TaleWorlds.Core.EquipmentIndex`):  
    - Head = 5, Body = 6, Leg = 7, Gloves = 8, Cape = 9.  
    - Horse = 10, HorseHarness = 11.

- **Equipment layout**  
  - Weapon slots: 0–4 (Weapon0–Weapon3 + ExtraWeaponSlot).  
  - Armor slots: 5–9.  
  - Mount: 10–11.

So for your mod, “durable” should include:

1. **Weapons** (existing): `item.HasWeaponComponent` and not shield-only if you want to keep current behavior, or include shields here.
2. **Shields**: same as weapons but with `PrimaryWeapon.IsShield` (or `WeaponClass` SmallShield/LargeShield).
3. **Armor**: `item.HasArmorComponent` (slots 5–9; optionally 10–11 for harness).

### 1.2 Your existing durability storage

- **Storage**: `ItemRosterElementDurabilityCampaignBehavior` with `DurabilityKey(ItemRosterElement ire, bool fromBattle)` and `Dictionary<DurabilityKey, float>`.
- **Key**: `ItemRosterElement` (EquipmentElement + Amount) + `fromBattle`. No need to change the key type for shields/armor.
- **Helpers.GetInventory**: Already adds equipment slots 0–11 (party roster + Battle/Civilian/Stealth equipment). So equipped shields (in weapon slots) and armor (5–9) are already in the same pool; you only need to treat them as durable.

### 1.3 What to change in your code

- **IsDurable (ItemRosterElement)**  
  Extend so that in addition to “weapon” you consider:
  - **Shield**: `ire.EquipmentElement.Item?.WeaponComponent?.PrimaryWeapon != null` and `PrimaryWeapon.IsShield` (or check `WeaponClass`).
  - **Armor**: `ire.EquipmentElement.Item?.HasArmorComponent == true`.
- **IsDurable (ItemMenuVM)**  
  Same idea: treat shield and armor the same way you treat weapons (e.g. allow durability for items that have weapon component with damage **or** are shield **or** have armor component), so the tooltip and repair logic apply to them.
- **Repair / validation**  
  Reuse the same `DurabilityKey` and behavior: register, get, set durability for these new types; include them in `EnsureAllPlayerWeaponsHaveDurability` (or rename to “EnsureAllPlayerDurableItemsHaveDurability”) and in repair/validation so they are repaired and saved.

Result: **1. Durability for shields and armor** is done by extending “durable” and reusing your existing storage and campaign behavior.

---

## 2. Effectiveness of shields and armor depending on durability

### 2.1 Where damage is applied: `Mission.RegisterBlow`

- **Signature** (from dnSpy):  
  `RegisterBlow(Agent attacker, Agent victim, WeakGameEntity, Blow b, AttackCollisionData& attackCollisionData, MissionWeapon& attackerWeapon, CombatLogData&)`
- Your existing Harmony **Prefix** already receives `attacker`, `victim`, `ref Blow b`, `in MissionWeapon attackerWeapon`. You can add `ref AttackCollisionData attackCollisionData` to the same Prefix.

### 2.2 `AttackCollisionData` (TaleWorlds.MountAndBlade)

Relevant for shields and armor:

- **Shield block**:  
  - `AttackBlockedWithShield`  
  - `CorrectSideShieldBlock`  
  - `CollidedWithShieldOnBack`  
  - `IsShieldBroken`
- **Body part hit**:  
  - `VictimHitBodyPart` → `BoneBodyPartType`: `Head`, `Neck`, `Chest`, `Abdomen`, `ShoulderLeft`, `ShoulderRight`, `ArmLeft`, `ArmRight`, `Legs`.
- **Damage**:  
  - `AbsorbedByArmor` (int)  
  - `InflictedDamage` (int)  
  - (The `Blow` also has damage; both may be used by the game.)

So in the same Prefix you can:

- Use **weapon durability** (attacker) as you already do.
- If `attackCollisionData.AttackBlockedWithShield`: get the **victim’s shield**, its durability, then scale damage (or absorbed amount) by shield durability and apply shield decay.
- If the hit is on body: map **VictimHitBodyPart** to an armor **EquipmentIndex** (see below), get that armor’s durability, then scale **AbsorbedByArmor** and/or **InflictedDamage** by armor durability and apply armor decay.

### 2.3 Mapping body part → armor slot

- Head → EquipmentIndex.Head (5)  
- Neck → could use Head (5) or Cape (9) depending on design.  
- Chest, Abdomen → EquipmentIndex.Body (6)  
- ShoulderLeft, ShoulderRight, ArmLeft, ArmRight → EquipmentIndex.Gloves (8) (or a single “arm” slot if the game uses it).  
- Legs → EquipmentIndex.Leg (7)

Cape (9) is optional; Horse/HorseHarness (10–11) only if you add durability for mount equipment.

### 2.4 Agent.Equipment vs Agent.SpawnEquipment (confirmed in dnSpy)

- **Agent.Equipment** (type `MissionEquipment`): mission-layer equipment with **weapon slots only** (indices 0–4). Each slot is a `MissionWeapon`. Used for combat (e.g. shield block, wielded weapons). Created from `SpawnEquipment` when the agent is built: `this.Equipment = missionEquipment ?? new MissionEquipment(this.SpawnEquipment, banner)`.
- **Agent.SpawnEquipment** (type `Equipment`): **full campaign equipment** (all slots 0–11: weapons 0–4, Head 5, Body 6, Leg 7, Gloves 8, Cape 9, Horse 10, HorseHarness 11). Set by `InitializeSpawnEquipment(Equipment)`. Used when building the agent and when refreshing visuals (`UpdateSpawnEquipmentAndRefreshVisuals` → `Equipment.FillFrom(SpawnEquipment, ...)`).

So:
- **Shield in mission**: use **victim.Equipment** (MissionEquipment). Find the first slot `i` in 0–4 with `victim.Equipment[i].CurrentUsageItem?.IsShield == true`. That’s the shield; use its `MissionWeapon` to build `EquipmentElement`/`ItemRosterElement` for your durability lookup.
- **Armor in mission**: use **victim.SpawnEquipment** (Equipment). For a body hit, map `VictimHitBodyPart` to `EquipmentIndex` (e.g. Head→5, Body→6, Leg→7, Gloves→8, Cape→9) and read `victim.SpawnEquipment[slot]` to get the `EquipmentElement` for that armor piece, then get/apply durability via your behavior.

### 2.5 Getting victim’s shield in mission (summary)

- **Agent.Equipment** = MissionEquipment (weapon slots 0–4).
- Find first slot `i` with `victim.Equipment[i].CurrentUsageItem?.IsShield == true`; that’s the shield.
- **MissionWeapon** has `.Item` and `.ItemModifier`. Build `ItemRosterElement(ee, 1)` with `EquipmentElement(Item, ItemModifier)` and `DurabilityKey(ire, fromBattle: true)` for your behavior.

So for **shield effectiveness**: in the Prefix, if `AttackBlockedWithShield`, get victim’s shield from `victim.Equipment`, get/create durability for that item, scale damage (or absorbed) by durability, and apply decay to that shield.

### 2.6 Getting victim’s armor in mission (summary)

- **Agent.SpawnEquipment** is the full campaign `Equipment` (all slots 0–11). Use it for armor.
- Map `VictimHitBodyPart` → `EquipmentIndex` (Head→5, Body→6, Leg→7, Gloves→8, Cape→9), then `victim.SpawnEquipment[slot]` gives the `EquipmentElement` for that armor. Get/apply durability via your behavior (same `ItemRosterElement` + `DurabilityKey` pattern).

### 2.7 Blow.InflictedDamage vs AttackCollisionData (verified in Agent.HandleBlow)

- **Agent.HandleBlow(ref Blow b, in AttackCollisionData collisionData)** uses **b.InflictedDamage** for applying damage: it sets `b.DamagedPercentage = (float)b.InflictedDamage / this.HealthLimit`, then computes health reduction from `(float)b.InflictedDamage` and sets `this.Health`. So **modifying Blow.InflictedDamage in your Prefix is correct** and is what the game uses for the main damage path.
- **AttackCollisionData** is passed to `HandleBlow` and used for: sound (hit sound, armor type), `Mission.OnAgentHit(..., in b, in collisionData, ...)`, and in `CreateBlowFromBlowAsReflection` the game copies `collisionData.InflictedDamage` into the reflected collision. So if you ever need to affect reflection or other callers that read `AttackCollisionData.InflictedDamage`, you could set it in the Prefix too; for normal damage, **Blow.InflictedDamage is sufficient**.

### 2.8 Scaling and decay

- **Shield**:  
  - Same pattern as weapons: e.g. scale damage that goes through by (100 - shieldDurabilityFactor) or scale the “blocked” amount by shieldDurabilityFactor; and decay shield durability on block (e.g. `TryApplyCombatDecay` for the shield ItemRosterElement).
- **Armor**:  
  - Scale effective absorption/damage by armor durability. The main damage path uses `Blow.InflictedDamage`; you can also update `AttackCollisionData.InflictedDamage` and `AbsorbedByArmor` in the Prefix if you want consistency with any code that reads those (e.g. reflection).
- **Decay**:  
  - For shield: when `AttackBlockedWithShield`, reduce that shield’s durability in your behavior.  
  - For armor: when there is a body hit, reduce the hit slot’s armor durability in your behavior.

So: **2. Effectiveness** is implemented in the same `Mission.RegisterBlow` Prefix by (a) using `AttackCollisionData` for block and body part, (b) getting victim shield from `victim.Equipment`, (c) getting victim armor from campaign equipment (once you have Agent → Equipment), and (d) scaling damage/absorption and applying decay for shield and armor.

---

## 3. UI: Durability of equipped items (weapons, armor, shields)

### 3.0 In-battle UI (mission HUD) – where to show durability during combat

- The **in-battle** HUD is **not** the inventory window; it is the mission overlay. Relevant prefab: **`Native/GUI/Prefabs/Mission/MainAgentHUD.xml`**, which embeds **`AgentStatus.xml`**.
- **AgentStatus** (when `IsCombatUIActive` / `IsAgentStatusPrioritized`) shows:
  - **AgentHealth** / **AgentHealthMax** (hero health bar)
  - **ShieldHealth** / **ShieldHealthMax** (shield bar; `ShowShieldHealthBar`) – this is the game’s **mission-layer** shield hit points (`MissionWeapon.HitPoints`), not campaign durability.
  - **HorseHealth** / **HorseHealthMax** (mount bar)
  - **PrimaryWeapon** / **OffhandWeapon** (weapon icons; `ImageIdentifierWidget` with optional `AgentAmmoTextWidget` for ammo).
- The ViewModel that provides these properties (e.g. `AgentHealth`, `ShieldHealth`, `PrimaryWeapon`) is **not** in `TaleWorlds.MountAndBlade.ViewModelCollection.HUD` (that assembly has `MissionAgentTakenDamageVM`, `MissionMainAgentEquipmentControllerVM`, etc.). It is likely created by the mission screen/layer that loads `MainAgentHUD` (e.g. in `TaleWorlds.MountAndBlade` or the GauntletUI mission screen). The **radial equip/drop menu** uses **MissionMainAgentEquipmentControllerVM**, which already shows shield **HitPoints** in the weapon name string for the radial (e.g. `"Shield Name (HP / MaxHP)"`).
- **To show campaign durability in battle** you can: (1) **Locate the ViewModel** that backs the AgentStatus widget (e.g. the mission screen that sets the DataSource for the HUD) and add a mixin or patch that adds durability properties and binds them in a mod overlay of `AgentStatus.xml` or `MainAgentHUD.xml`. (2) **Or** add a **mission logic** that creates a small custom widget (e.g. text or bar) next to the existing shield/weapon area and updates it from `Agent.Main` + your durability behavior each tick. Either way, you need to read `Agent.Main.Equipment` (for weapon/shield slots) and `Agent.Main.SpawnEquipment` (for armor slots) and your campaign durability storage, then expose that to the HUD (via a new property on the existing VM or a new widget with its own data source).

### 3.1 Tooltip (item details)

- You already patch **ItemMenuVM.SetItem** and add a “Durability: X%” line to the tooltip.
- When the player selects an **equipped** item (e.g. helmet or shield) in the inventory, the same `ItemMenuVM` shows that item and your patch runs.
- So as soon as **IsDurable** includes shields and armor (and they are in the player’s inventory/equipment so your behavior has a durability value), the **existing tooltip** will show durability for equipped weapons, shields, and armor. No new UI is required for the tooltip.

### 3.2 Where equipped slots are defined (Native/Sandbox)

- **Inventory (Sandbox)**  
  - `E:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord\Modules\SandBox\GUI\Prefabs\Inventory\Inventory.xml`  
  - Left panel: e.g. `Parameter.ItemDataSource="{CharacterHelmSlot}"`, `Parameter.EquipmentIndex="5"`, and similarly for Cloak (9), Torso (6), Glove (8), Boot (7), Mount (10), Harness (11).  
  - Right panel: `CharacterWeapon1Slot` … `CharacterWeapon4Slot`, `CharacterBannerSlot` with `Parameter.EquipmentIndex="0"` etc.
- **Equipped slot prefab**  
  - `SandBox\GUI\Prefabs\Inventory\InventoryEquippedItemSlot.xml`: takes `ItemDataSource`, `EquipmentIndex`, etc.; the slot widget uses `DataSource="*ItemDataSource"`.
- **Armor numbers**  
  - The same Inventory screen already shows “armor” values next to the character (e.g. head/body/arm/leg/horse) via `InventoryArmorAnimationTextWidget` and properties like `@CurrentCharacterHeadArmor`, `@CurrentCharacterBodyArmor`, etc. So the pattern “property on the screen VM → widget” is already there.

### 3.3 Showing durability on the slot (number or bar)

Two approaches:

**Option A – Per-slot properties on the inventory VM**

- Your mod already has a **ViewModel mixin** on **SPInventoryVM** (e.g. `InventoryVMMixin` with `RefreshValues`), used for warehouse repair tokens.
- Add more properties, e.g. `CharacterHelmSlotDurability`, `CharacterTorsoSlotDurability`, … for each slot that can have durability (weapons 1–4, shield if you track it separately, 5–9 for armor, optionally 10–11).
- In the mixin’s refresh, for the current character read equipment for each slot, get durability from `ItemRosterElementDurabilityCampaignBehavior` for the corresponding `ItemRosterElement`, and set the property (e.g. string `"87%"` or int for binding).
- In your **mod’s** Inventory XML (e.g. `_Module\GUI\Prefabs\Inventory\Inventory.xml`), add a small **TextWidget** (or similar) next to each equipped slot, bound to the corresponding durability property (e.g. `Text="@CharacterHelmSlotDurability"`). You can follow the same layout pattern as the existing armor numbers (`InventoryArmorAnimationTextWidget` + FloatAmount).

**Option B – Durability on the item VM used for the slot**

- If the `ItemDataSource` for each slot is a single-item ViewModel (e.g. `SPItemVM` or an equipped-item VM), you can add a **mixin** to that type with a property like `DurabilityText` or `DurabilityPercent`.
- In the mixin, from the item’s `ItemRosterElement` (or equivalent) resolve your behavior and get durability, and set the property.
- Then in the **InventoryEquippedItemSlot** prefab (your copy under _Module if you override it), add a child **TextWidget** with `Text="@DurabilityText"` (or similar). Every slot that uses this VM would then show durability without one property per slot on the main VM.

Option A is explicit and matches the existing “CurrentCharacterXxxArmor” pattern; Option B is DRY. **Slot item type**: `CharacterHelmSlot` / `CharacterWeapon1Slot` etc. are of type **SPItemVM** (confirmed).

### 3.4 What you already have in your mod

- **Inventory XML**: `_Module\GUI\Prefabs\Inventory\Inventory.xml` (and `DurabilityOverhaulSpriteData.xml`).
- **Mixin**: `InventoryVMMixin` for `SPInventoryVM` with `RefreshValues` and warehouse RT visibility.
- So for **3. UI**, you can either extend this mixin with per-slot durability properties and bind them in your Inventory XML (Option A), or add a mixin to the slot item VM type and add one widget in the equipped-slot prefab (Option B).

---

## 4. Summary checklist

| Goal | What to do |
|------|------------|
| **1. Durability for shields and armor** | Extend `IsDurable` (and any filters in `GetInventory` / repair) so that shields (`HasWeaponComponent` + `PrimaryWeapon.IsShield`) and armor (`HasArmorComponent`) are treated as durable. Reuse existing `DurabilityKey` and `ItemRosterElementDurabilityCampaignBehavior`. Register/validate them in repair and save. |
| **2. Effectiveness** | In `Mission.RegisterBlow` Prefix: (a) keep current weapon durability scaling; (b) if `AttackBlockedWithShield`, get victim’s shield from `victim.Equipment` (MissionEquipment), get/apply shield durability and decay; (c) if body hit, map `VictimHitBodyPart` to `EquipmentIndex`, get victim’s armor from **victim.SpawnEquipment** (campaign Equipment), get/apply armor durability and decay. Modifying **Blow.InflictedDamage** is sufficient (HandleBlow uses it); optionally set `AttackCollisionData` fields for consistency. |
| **3. UI** | Tooltip: already done once IsDurable includes shield/armor. Inventory on-slot: per-slot durability on SPInventoryVM (mixin) or on SPItemVM (mixin). **In-battle**: AgentStatus (MainAgentHUD) shows health/shield bar/weapons; VM not in ViewModelCollection.HUD—find mission VM or use mission logic + custom widget to show durability. |

---

## 5. Resolved / confirmed (no longer open)

1. **Agent → campaign Equipment**  
   Use **Agent.SpawnEquipment** (type `Equipment`). It holds the full campaign equipment (all slots 0–11), including armor. No need to resolve Origin for armor in mission.

2. **Slot item ViewModel type**  
   **SPItemVM** (confirmed for `CharacterHelmSlot` etc.).

3. **RegisterBlow and damage flow**  
   **Blow.InflictedDamage** is what **Agent.HandleBlow** uses for the main damage path. Modifying it in the Prefix is correct. `AttackCollisionData` is used for sounds, `OnAgentHit`, and reflection; you can optionally set `AttackCollisionData.InflictedDamage` / `AbsorbedByArmor` in the Prefix for consistency.

## 6. Still to do for in-battle durability UI

- **Find the ViewModel** that backs the mission AgentStatus (the one that exposes `AgentHealth`, `ShieldHealth`, `PrimaryWeapon`, etc.). It is not in ViewModelCollection.HUD; likely in the mission screen or mission logic that loads `MainAgentHUD`. Once found, add a mixin or patch to expose durability (e.g. per-slot or combined) and add a small widget in a mod overlay of `AgentStatus.xml` or `MainAgentHUD.xml` to show it. Alternatively, add a **mission logic** that creates and updates a custom durability widget from `Agent.Main` + your behavior.
