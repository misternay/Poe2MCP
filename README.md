# Poe2MCP

Ask your AI assistant about the Path of Exile 2 character you are playing. A local MCP server exposes 20 tools for checking character snapshots, equipment, skills, Squire gear and item prices.

[**Download for Windows x64**](https://github.com/misternay/Poe2MCP/releases/latest) · [ภาษาไทย](README.th.md) · [Full setup guide](docs/README.en.md)

![Example character check showing a level 42 character and a level 41 saved build](docs/example.png)

*Illustrated example using test data. A level mismatch is a reason to refresh the export before using its estimates.*

## Install with GameHelper 3.1.0 or later

Close the MCP client before updating so the server executable can be replaced. The plugin refreshes live snapshots after reload. Run Install-MCP.bat once for a new Codex setup.

Open **Settings → Plugins → Add from GitHub** and paste https://github.com/misternay/Poe2MCP . Choose **Use DLL**, confirm and enable the plugin. For later releases use **Check for updates → Update**.

## Connect your first character

1. Download **Poe2MCP-v1.0.4.zip** under Assets and extract it into `GameHelper/Plugins`. The server is included.
2. For **Codex CLI**, run `Poe2MCP/Install-MCP.bat`. It registers or replaces the current user's **poe2** server. Start a new Codex session.
3. In GameHelper, select **Reload all plugins**, enable **Poe2MCP** and enter an area. Wait 3–5 seconds and check the level under **LIVE**.

Equipment and Squire reads require a compatible **PoBCompare.dll**. See [supported builds and settings](docs/README.en.md#pobcomparedll-sha-256).

## Try these prompts

**Check the active build**

> Use analyze_current_character and get_live_loadout. Show the character level and snapshot age first. Flag any mismatch with my saved build, then suggest three upgrades using verified gear.

**Inspect Squire equipment**

Open the Squire equipment view in Skills for three seconds, then ask your assistant:

> Run get_live_squire. Which weapon is visible now? List the equipped items and flag anything that only appears in last_seen.

**Check a potential upgrade**

> Use get_hovered_item to read the item under my cursor. Compare its Life and resistance rolls with the equipped item in that slot. Tell me which values are missing.

<details>
<summary>Other MCP clients and troubleshooting</summary>

For a local stdio client, point its command to `GameHelper/Plugins/Poe2MCP/Server/Poe2MCP.Server.exe` using the full path and no arguments.

- **Waiting for granted skill tooltip** refers to the optional skill reader. Hover an item with Grants Skill to populate it.
- **Expired** means the snapshot needs refreshing. Return to the game and check the timestamp in Diagnostics.
- **Squire Auto** is experimental. If the panel stays undetected, use **Manual capture**. Earlier captures can remain available for up to 120 seconds.

The server runs locally. Your MCP client receives tool results and may send them to its model provider. Keep snapshots and personal settings private when sharing files.

</details>

[Build from source](docs/BUILD.md) · [Changelog](CHANGELOG.md) · [Report an issue](https://github.com/misternay/Poe2MCP/issues)

Original Poe2MCP code is available under the MIT license. The plugin assembly also includes `HoverTooltipReader.cs` from ItemSkillSocketCheck under permission to distribute it with Poe2MCP. [MIT License](LICENSE) · [Build dependencies](docs/BUILD.md)

## Check item prices

Use **price_check_item** with the full English item text, or press Ctrl+C over a PoE2 item and ask your assistant to price the clipboard item. The tool uses Instant Buyout and returns comparable asking prices and Trade links. Broader searches appear separately as references.

The market worker ships with Poe2MCP and uses the .NET 10 x64 runtime. It can look up pasted items with GameHelper closed. Pass the exact Trade league name when a LootValue cache is unavailable or when pricing in a different league.

For Squire upgrades, call **compare_squire_damage** with **save** before the swap and **compare** after the swap. The tool checks recorded combat conditions before returning a DPS delta. **get_live_loadout** reports when each section was checked and when its values changed. Unverified Squire equipment slots may still contain items.
