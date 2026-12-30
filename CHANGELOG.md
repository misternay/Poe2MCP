# Changelog

## 1.0.5

- Organize the plugin source into player readers and Squire readers.
- Include the nested readers in the source ZIP, keeping generated files and runtime snapshots out.

## 1.0.4

- Resolve class-specific passive names and stats using the class in saved PoB builds.
- Flag class-dependent passives in live snapshots when the character's class is unavailable.
- Include build instructions, documentation and the MIT license in the source archive.

## 1.0.3

- Report game-provided per-skill damage, speed and cooldown for the verified Squire.
- Add compare_squire_damage to compare skill snapshots under matching reported buffs, stacks and weapon set.
- Read jewels socketed in player gloves separately from passive-tree jewels, and report check time and change time by section.
- Improve Squire panel detection and mark unverified equipment slots without claiming they are empty.

## 1.0.2

- Add price_check_item for Instant Buyout price checks from pasted item text or the Windows clipboard.
- Bundle a standalone Trade worker. Poe2Market and a running GameHelper are optional for price checks.
- Return matched and reference offers separately, with Trade links and details about which modifiers were compared.

## 1.0.1

GameHelper GitHub install and updates. See the README before the first upgrade.

## 1.0.0

Read PoE2 character, equipment, skill and Squire snapshots through 18 local MCP tools. Run Poe2MCP/Install-MCP.bat for Codex CLI and start a new session.
