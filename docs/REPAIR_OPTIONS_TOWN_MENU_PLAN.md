# Plan: "Repair options" in Town Menu (dnSpy-based, no Harmony)

This plan is based only on the TaleWorlds API as inspected via dnSpy (TaleWorlds.CampaignSystem, GameMenus, Conversation, Settlements, etc.). No assumptions; any IDs or types that must be confirmed in the game/SandBox DLLs are explicitly marked.

---

## 1. Goal

Add to the **town menu** (when player is at a town/castle):

- **"Repair options"** (one menu entry)
  - **"Visit blacksmith"** → open map conversation with the **local blacksmith** of the town.
  - **"Visit smithy owner"** (enabled only if the town has a **smithy workshop**) → open map conversation with the **owner** of that smithy (assume only one smithy in town).
  - **"Visit your smithy"** (enabled only if the **player owns a smithy** in that town) → open map conversation with **one of the shopworkers** of the player’s smithy (chosen at random).

Constraints: **no Harmony patches**; use only public/subscription APIs; if reflection is needed, ask first.

---

## 2. Town menu id and “is town” check

- **Menu id:** Use **`"town"`** for the town menu. No castle menu needed.
- **Is it a town?** Treat the current settlement as a town when **`Settlement.CurrentSettlement.Town != null`** (i.e. the settlement has a `Town` component).
- Menus are registered with `CampaignGameStarter.AddGameMenu(menuId, menuText, initDelegate, overlay, flags, relatedObject)` and options with `AddGameMenuOption(menuId, optionId, optionText, condition, consequence, isLeave, index, isRepeatable, relatedObject)`.

---

## 3. Adding the "Repair options" structure (no Harmony)

### 3.1 Option A: Submenu (recommended)

1. **Register a new submenu** in your campaign behavior’s `OnSessionStart` (or wherever you get `CampaignGameStarter starter`):
   - `starter.AddGameMenu("durability_repair_options", "<title for Repair options>", OnInitRepairOptions, GameMenu.MenuOverlayType.SettlementWithCharacters, GameMenu.MenuFlags.None, null)`  
   - In the init delegate, you can set `args.MenuTitle` and optionally add a “Back” option that calls `GameMenu.SwitchToMenu(<town_menu_id>)` (town menu id from step 2).

2. **Add the three choices** to `"durability_repair_options"`:
   - `starter.AddGameMenuOption("durability_repair_options", "visit_blacksmith", "<Visit blacksmith>", condition_blacksmith, consequence_visit_blacksmith, false, -1, false, null)`  
   - `starter.AddGameMenuOption("durability_repair_options", "visit_smithy_owner", "<Visit smithy owner>", condition_smithy_owner, consequence_visit_smithy_owner, false, -1, false, null)`  
   - `starter.AddGameMenuOption("durability_repair_options", "visit_your_smithy", "<Visit your smithy>", condition_your_smithy, consequence_visit_your_smithy, false, -1, false, null)`  
   Conditions are where you enable/disable (and optionally gray out) each line; consequences open the right map conversation and then can return to menu or close as needed.

3. **Add one entry to the existing town menu**:
   - `starter.AddGameMenuOption("town", "durability_repair_options_entry", "<Repair options>", condition_in_town, consequence_switch_to_repair_options, false, index, false, null)`  
   - `condition_in_town`: `args => Settlement.CurrentSettlement?.Town != null` (only show when at a town).  
   - `consequence_switch_to_repair_options`: call `GameMenu.SwitchToMenu("durability_repair_options")`.

So: one new submenu `"durability_repair_options"` and one new option on the `"town"` menu that switches to that submenu.

### 3.2 Option B: Add three options directly to the town menu

Alternatively, add three options directly to the `"town"` menu with the same condition/consequence logic below, without a submenu.

---

## 4. Getting the “current” settlement when the menu runs

- In menu option **condition** and **consequence** delegates you receive `MenuCallbackArgs args`; `args.MenuContext` is the current menu context.
- Use **`Settlement.CurrentSettlement`** as the current town. Only show “Repair options” when `Settlement.CurrentSettlement?.Town != null` (i.e. we are at a town).

---

## 5. “Visit blacksmith” — local blacksmith

- **Who is the blacksmith?**  
  **Notables are never Blacksmith.** (You can confirm in dnSpy: `Helpers.SettlementHelper.SpawnNotablesIfNeeded` never assigns `Occupation.Blacksmith` to a notable.) The “local blacksmith” is a **culture template character**, not a Hero. Use **`settlement.Culture.Blacksmith`** (`CharacterObject`) — see `CultureObject.get_Blacksmith()` in TaleWorlds.CampaignSystem.
- **Opening the conversation (map conversation):**
  - `Campaign.Current.ConversationManager.OpenMapConversation(playerData, partnerData)`.
  - `ConversationCharacterData` ctor: `(CharacterObject character, PartyBase party = null, bool noHorse = false, ...)`.
  - Player: `new ConversationCharacterData(CharacterObject.PlayerCharacter, MobileParty.MainParty?.Party)`.
  - Partner: `new ConversationCharacterData(settlement.Culture.Blacksmith, settlement.Party)` (settlement = current town; ensure `settlement.Culture?.Blacksmith != null` before opening).
- After opening the conversation, the game will show the dialogue; when the conversation ends, the map menu may refresh. You can leave that as-is.

---

## 6. “Visit smithy owner” — only if town has a smithy

- **Condition:**  
  Town has at least one workshop of type smithy. Use `settlement.Town` (non-null when we are at a town).  
  - `bool hasSmithy = settlement.Town?.Workshops != null && settlement.Town.Workshops.Any(w => w.WorkshopType != null && w.WorkshopType.StringId == "smithy");`
- **Who to talk to:**  
  Owner of the first smithy: `Workshop smithy = settlement.Town.Workshops.FirstOrDefault(w => w.WorkshopType?.StringId == "smithy"); Hero owner = smithy?.Owner;`
- **Consequence:**  
  If `owner != null`, open map conversation with `new ConversationCharacterData(owner.CharacterObject, settlement.Party)` (and same player data as above).

---

## 7. “Visit your smithy” — only if player owns a smithy in town

- **Condition:**  
  `settlement.Town?.Workshops != null && settlement.Town.Workshops.Any(w => w.Owner == Hero.MainHero && w.WorkshopType?.StringId == "smithy")`.
- **Who to talk to (shopworkers):**  
  In dnSpy, **`WorkshopsCharactersCampaignBehavior.AddShopWorkersToTownCenter`** adds shopworkers to the settlement’s **LocationComplex** via **`Location.AddCharacter`**: for each workshop it creates `LocationCharacter` instances with **`SpecialTargetTag = workshop.Tag`** and adds them to the **"center"** location. So:
  - Get the player’s smithy: `Workshop mySmithy = settlement.Town.Workshops.FirstOrDefault(w => w.Owner == Hero.MainHero && w.WorkshopType?.StringId == "smithy");`
  - Get location characters: `settlement.LocationComplex.GetListOfCharacters()`.
  - Filter by `lc.SpecialTargetTag == mySmithy.Tag` and collect `lc.Character` (CharacterObject). **Pick one at random.**  
  - **Fallback when on map:** When the player is in the town menu (map), the “center” location may not be loaded yet, so `GetListOfCharacters()` may be empty. In that case use the same template the game uses for shopworkers: **`settlement.Culture.ShopWorker`** (see `AddShopWorkersToTownCenter`: `CharacterObject shopWorker = settlement.Culture.ShopWorker`). So: if the filtered list has any character, use a random one’s `.Character`; otherwise use `settlement.Culture.ShopWorker` with `settlement.Party`.
- **Consequence:**  
  Open map conversation with `new ConversationCharacterData(shopworkerCharacter, settlement.Party)` (and same player data).

---

## 8. API summary (from dnSpy)

| Need | API (assembly) |
|------|----------------|
| Add submenu | `CampaignGameStarter.AddGameMenu(menuId, menuText, initDelegate, overlay, flags, relatedObject)` |
| Add option to menu | `CampaignGameStarter.AddGameMenuOption(menuId, optionId, optionText, condition, consequence, isLeave, index, isRepeatable, relatedObject)` |
| Switch to another menu | `GameMenu.SwitchToMenu(menuId)` |
| Open map conversation | `Campaign.Current.ConversationManager.OpenMapConversation(playerData, partnerData)` |
| Conversation partner data | `new ConversationCharacterData(CharacterObject, PartyBase, ...)` |
| Current settlement / is town | `Settlement.CurrentSettlement`; town when `Settlement.CurrentSettlement.Town != null` |
| Town workshops | `Settlement.Town.Workshops` (array of `Workshop`) |
| Workshop type | `Workshop.WorkshopType.StringId` (e.g. `"smithy"`) |
| Workshop owner | `Workshop.Owner` (Hero) |
| Workshop tag | `Workshop.Tag` (string, e.g. `"workshop_0"`) |
| Local blacksmith (template) | `settlement.Culture.Blacksmith` (CharacterObject); notables are never Blacksmith |
| Shopworker template (fallback) | `settlement.Culture.ShopWorker` (same as in `AddShopWorkersToTownCenter`) |
| Location characters (shopworkers) | `settlement.LocationComplex.GetListOfCharacters()`; filter by `LocationCharacter.SpecialTargetTag == workshop.Tag`; use `.Character`; fallback to `Culture.ShopWorker` if empty (e.g. on map) |
| Player character / party | `CharacterObject.PlayerCharacter`, `MobileParty.MainParty.Party` |

---

## 9. References (already confirmed via dnSpy)

- **Menu id:** `"town"`; town check: `Settlement.CurrentSettlement.Town != null`.
- **Blacksmith:** Notables are never `Occupation.Blacksmith` (see `Helpers.SettlementHelper.SpawnNotablesIfNeeded`). Use **`settlement.Culture.Blacksmith`** (CharacterObject) for the map conversation.
- **Shopworkers:** `WorkshopsCharactersCampaignBehavior.AddShopWorkersToTownCenter` adds them to `LocationComplex` via `Location.AddCharacter` with `SpecialTargetTag = workshop.Tag`. Use `GetListOfCharacters()` filtered by that tag; if none (e.g. when on map), use **`settlement.Culture.ShopWorker`**.

---

## 10. Localization

Add strings for:

- Menu title for “Repair options” submenu (if used).
- “Repair options”, “Visit blacksmith”, “Visit smithy owner”, “Visit your smithy”.

Use your existing localization pattern (e.g. `{=...}` in `std_module_strings_xml.xml` and `TextObject` in code).

---

## 11. No Harmony / no reflection

- Use only public (or internal if your mod is in the same assembly) types and methods: `CampaignGameStarter`, `GameMenu`, `ConversationManager`, `Settlement`, `Town`, `Workshop`, `LocationComplex`, `LocationCharacter`, `ConversationCharacterData`, `Occupation`, etc.
- Do **not** patch any methods. If you need something that is not exposed (e.g. a list of shopworkers on `Workshop`), first try `LocationComplex.GetListOfCharacters()` and `SpecialTargetTag`; if that is insufficient, **ask before using reflection**.

This plan gives you a concrete, step-by-step way to add “Repair options” to the town menu and the three visit options using only the APIs you inspected in dnSpy, with clear points to verify in the SandBox/game DLLs.
