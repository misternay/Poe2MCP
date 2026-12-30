# Poe2MCP | Windows x64 installation

[Thai](README.md)

1. Start with a working GameHelper setup. Equipment and Squire readers require a compatible Plugins/PoBCompare/PoBCompare.dll. The PoBCompare UI can remain disabled.
2. Extract Poe2MCP.zip into Plugins. Check that the DLL is at GameHelper/Plugins/Poe2MCP/Poe2MCP.dll without an extra nested folder.
3. For Codex CLI, double-click Install-MCP.bat. It registers or replaces the current user's poe2 server. Start a new Codex session. Repeat this step after moving GameHelper.
4. In GameHelper, reload all plugins and enable Poe2MCP. Enter the game. The packaged server requires no separate Python installation or .NET SDK.
5. For other local stdio clients, set the command to the full path of Server/Poe2MCP.Server.exe with no arguments. The client starts the executable.

If the installer cannot find Codex, install the CLI, confirm that codex runs from PowerShell and run the batch file again.

## Settings

The installer creates config/settings.json on first use. Other clients can copy settings.example.json there manually. Leave documents empty to use Windows Documents. Set log only for area history. Use forward slashes in JSON paths.

~~~json
{"documents":"","log":"D:/SteamLibrary/steamapps/common/Path of Exile 2/logs/Client.txt"}
~~~

Before updating, close MCP sessions using the EXE. Extract the new archive, preserve config/settings.json and start a fresh session. Share only the original release archive to keep personal data and settings private.


## PoBCompare.dll SHA-256

~~~text
462D35BFDF8400FF7A669C68A0A22235AC8FEE9EF38B14F842358C0B5D7C7F2B
682860000A5F204792BAA3A39CE25E913F1A1236CAF99BD6B8B29B04706464F7
~~~

## Plugin view

LIVE shows the character and resource bars. Equipment counts reader groups. SQUIRE / AUTO lists detected items. Expand Manual capture for the fallback slot picker or Diagnostics for timestamps and tooltip status.

## 1. Everyday use

1. Enter an area or your hideout in PoE2. Open GameHelper and enable **Poe2MCP** under **Plugins**. After replacing a plugin DLL, select **Reload all plugins** once.
2. Wait 3–5 seconds and check the **Character** and **Loadout** lines in Poe2MCP. An optional tooltip message only means the plugin is waiting for an item with **Grants Skill**.
3. Start a new Codex session after registering the MCP server or updating the server. When switching characters, recheck the level, equipment and snapshot age.

Try asking your assistant:

> Run analyze_current_character and get_live_loadout. Check the level and snapshot age, then identify weaknesses in my current character. If live data is unavailable, tell me before using a saved build.

> Call get_live_loadout with section Gear and search Ring 1. Explain the ring's modifiers using the actual rolls.

> Check the Passive and Skill sections. Which IDs are missing from my local game data?

Look for a status of `recent`. Match the reported level and at least one equipped item against the game. A loadout count of 5/5 means all five readers returned results. Individual slots can still be empty or unreadable.

## 2. Tool reference

| Tools | Purpose |
|---|---|
| get_live_character | Check level, XP, life, mana, energy shield and area level. |
| get_live_details | Read skill IDs, buffs, flask flags and raw stats. The items and buffsAndActions sources may overlap. Never add them together. |
| analyze_current_character | Review current data, resistance gaps against a 75% target and PoB export status. |
| get_live_squire | Inspect six companion slots and gems in Summon Squire. Unit HP and stats require an owned_match. An unconfirmed unit has no verified stats. Summon level is the gem level. A missing slot may be unreadable. |
| get_live_loadout | Choose summary, Gear, ExtraGear, Skill, Passive or Jewel as the section. Use search to filter slots or passive labels. |
| get_hovered_item, get_skills | Hover an English Grants Skill item for about one second. Check source to distinguish verified socket counts from estimates. |
| list_builds, get_character, get_build_stats | List saved PoB XML builds and inspect character stats. |
| get_equipment, get_build_skills, get_passive_tree | Inspect equipment, gem groups and passives from XML. |
| analyze_build, compare_builds | Analyze a saved build or compare before and after files. Deltas include all configuration changes. |
| compare_items | Compare copied item text with an XML equipment slot. This tool does not simulate DPS. |
| value_loot | Provide quantities and optionally budget_divine. Check the league, timestamp and excluded entries in the result. Uses Plugins/LootValue/price_cache.json and does not scan your stash. |
| get_session_stats | Count area generation events from the last 8 MiB of the English Client.txt log. An event does not establish map completion. |

## 3. Optional PoB modeling

1. In PoB2, import the current character using **Passive Tree and Jewels** and **Items and Skills**. Select the main skill, configure combat conditions and save under Documents/Path of Building (PoE2)/Builds.
2. For a synced XML file, enable PoBCompare in GameHelper, select the saved build, enable LiveSync and ExportLiveBuild, then select **Reload build**. Return to the game and check **Last synced**.
3. Pass `@PoBCompare` as the build argument to select Plugins/PoBCompare/config/Live.xml. Most saved-build tools select the newest file in Builds when the name is empty. compare_items defaults to @PoBCompare.
4. Verify the character yourself. Only analyze_current_character checks both the 120-second export age limit and the character level. A matching level cannot establish identity. Unreadable slots may retain old values.
5. To compare DPS, duplicate the build in PoB, change just one item and keep the main skill and conditions identical. Save both files and call compare_builds.

Reference data comes from Data and TreeData under Documents/Path of Building Community (PoE2). If unknown_passive_ids or unknown_gem_ids contains entries, rely on raw game IDs and values. Avoid drawing conclusions about effects or DPS from unmatched labels. Check data versions even if all names resolve. For class-dependent passives in a live snapshot, look up class_dependent_passive_ids in the in-game tree for your character.

## 4. Troubleshooting and removal

~~~powershell
Get-ChildItem .\data
codex mcp get poe2
~~~

| Symptom | What to check |
|---|---|
| waiting or expired | Enter an area, enable Poe2MCP and verify character.json and details.json are updating. Live snapshots expire after five seconds. |
| waiting_for_readers or section_unavailable | Check the Loadout message, PoBCompare.dll version and loadout.json timestamp. Polling runs every 1.5 seconds and retains the latest values between changes. |
| Missing hover.json | Focus the game and hover a Grants Skill item. The latest capture is available for 120 seconds. |
| export_status is missing | Live.xml is absent. Direct live tools can still work. |
| MCP fails to start | Verify config/settings.json, the server executable and the paths reported by codex mcp get poe2. Start a new session. |
| Incorrect values after an update | Check GameHelper and reader compatibility. Verify values against the in-game character panel before relying on them. |

Disable Poe2MCP in GameHelper to stop exports. The plugin attempts to remove its snapshot files on disable. Run `codex mcp remove poe2` to unregister the server without deleting the project. The server communicates locally over stdio. Your AI client may send tool results to its provider according to your settings.

## Reading Squire equipment

Call get_live_squire and inspect equipment and its per-slot status. If an equipped item is missing, open the Squire panel in Skills and the Poe2MCP settings in GameHelper. Click Manual capture > Weapon > Capture and hover the Squire weapon for two seconds within 20 seconds. Repeat for other slots as needed. Avoid hovering player gear while capture is armed.

- mapped_slots identifies inventory slots learned through hovering for this session.
- manual_captures contains user-selected tooltip snapshots. They can be out of date and disappear from MCP results after 120 seconds.
- empty_slot means the checked inventory was empty. The current game version might use another inventory.
- Click Manual capture > Clear to correct a mistaken selection. Switching characters or reloading the plugin also resets mappings.

## Squire Auto (experimental)

Open the Squire equipment view in Skills for three seconds without pressing Capture. Check Squire Auto in Poe2MCP or call get_live_squire and inspect panel_status.

- visible means the open panel returned items. Check the weapon name against the game, especially with dual wielding.
- last_seen keeps the previous panel_equipment for up to 120 seconds separately from current equipment.
- waiting means the reader has yet to identify the panel. Try Manual capture > Weapon > Capture once with the panel open to help match its layout for this session. Individual capture remains available.
- reader_unavailable means you should check the installed DLL and reload plugins. Detection uses the English Squire label and may miss some layouts or languages.

## Check item prices

Use **price_check_item** with the full English item text, or press Ctrl+C over a PoE2 item and ask your assistant to price the clipboard item. The tool uses Instant Buyout and returns comparable asking prices and Trade links. Broader searches appear separately as references.

The market worker ships with Poe2MCP and uses the .NET 10 x64 runtime. It can look up pasted items with GameHelper closed. Pass the exact Trade league name when a LootValue cache is unavailable or when pricing in a different league.
