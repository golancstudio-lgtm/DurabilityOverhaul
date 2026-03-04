================================================================================
  DURABILITY OVERHAUL - TRANSLATION TEMPLATE
================================================================================

This folder is a template for creating a new language translation. The game will
NOT load "Template" as a language; copy and customize it to add your language.

UPDATING YOUR TRANSLATION WHEN THE MOD ADDS NEW STRINGS
-------------------------------------------------------
When a new mod version adds more lines to the English file, run the PowerShell
script in the parent folder (ModuleData/Languages/) to merge new entries into
your translated file without losing your work:

  powershell -ExecutionPolicy Bypass -File Update-Translation.ps1 ^
    "std_module_strings_xml.xml" ^
    "DE\std_module_strings_xml_ger-DE.xml"

Replace the second argument with your language folder and filename. New strings
are added with English text so you can search for English in your file to find
what still needs translating.

QUICK START
-----------
1. Copy this entire "Template" folder.
2. Rename the copy to your language folder name (e.g. FR, JP, RU, CNs, CNt).
   Use the same folder codes as in the game's Native module if your language
   already exists there (e.g. DE=German, FR=French, JP=Japanese).
3. In the renamed folder, rename:
   std_module_strings_xml_TEMPLATE.xml  -->  std_module_strings_xml_<suffix>.xml
   Examples:
     French:   std_module_strings_xml_fre-FR.xml
     Japanese: std_module_strings_xml_jpn.xml
     Russian:  std_module_strings_xml_rus.xml
     Chinese:  std_module_strings_xml-zho-CN.xml
4. Edit the strings XML file:
   - Change <tag language="YourLanguage" /> to your language name exactly as
     shown in the game's language list (e.g. "Français", "日本語", "Русский").
   - Translate every text="..." value. Do NOT change any id="..." or remove
     variables like {ORIG_DAMAGE}, {GOLD_ICON}, {OWNER.LINK}, {IRED100}, etc.
   - Use &#10; for line breaks inside text.
5. Edit language_data.xml in the same folder:
   - id and name: same as your <tag language="..." /> value.
   - subtitle_extension: short locale code (e.g. fr, jpn, ru).
   - supported_iso: comma-separated locale codes. Copy from the game's
     Native\ModuleData\Languages\<YourLang>\language_data.xml if your language
     exists there (e.g. DE: "de,deu,ger,de-de,...").
   - text_processor: use EnglishTextProcessor for most languages; use
     GermanTextProcessor for German. Check Native's language_data for others.
   - In <LanguageFile xml_path="..."> replace "Template/std_module_strings_xml_TEMPLATE.xml"
     with "<YourFolder>/std_module_strings_xml_<your-suffix>.xml"
     e.g. "FR/std_module_strings_xml_fre-FR.xml".
6. Save all files as UTF-8 encoding.
7. Put the translation inside the mod: the mod's ModuleData/Languages folder
   should contain your new folder (e.g. FR/) with language_data.xml and your
   renamed strings XML. If you are making a standalone translation mod, mirror
   the same structure (ModuleData/Languages/<YourLang>/...) and depend on
   Durability Overhaul.

REFERENCE: EXISTING GERMAN (DE)
-------------------------------
The mod includes a full German translation in the DE folder. You can open
  DE/language_data.xml
  DE/std_module_strings_xml_ger-DE.xml
as working examples alongside this template.

VARIABLES TO KEEP UNCHANGED IN TRANSLATIONS
-------------------------------------------
Do not translate or remove these placeholders; the game fills them at runtime:
  {ORIG_DAMAGE}, {NEW_DAMAGE}, {PERCENT}   - debug damage message
  {OWNER.LINK}                             - link to workshop owner
  {?OWNER.GENDER}her{?}him{\?}             - gender-based "her"/"him"
  {IRED100}, {IRED75}, {IRED50}, {IRED0}   - weapon counts by durability band
  {IRED0_RPCOST}, {IRED50_RPCOST}, {IRED75_RPCOST}  - repair cost (gold)
  {GOLD_ICON}                              - gold icon

================================================================================
