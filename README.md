# Poe2MCP

Read PoE2 character, equipment, skill and Squire snapshots through 18 local MCP tools. Run Poe2MCP/Install-MCP.bat for Codex CLI and start a new session.

[Download Windows x64](https://github.com/misternay/Poe2MCP/releases/latest) · [ภาษาไทย](README.th.md)

Choose **Poe2MCP-v1.0.0.zip** under Assets. Extract into GameHelper/Plugins, reload all plugins and enable Poe2MCP.

## Developer guide

For the ready-to-install package see [Thai](docs/README.md) or [English](docs/README.en.md). The source contains Plugin (C#), Server (Python), docs and the installer templates in package.

## Windows x64

Install the .NET 10 SDK and Python 3.12. Use an existing GameHelper installation with GameHelper.dll, GameOffsets.dll, ImGui.NET.dll, Newtonsoft.Json.dll, ClickableTransparentOverlay.dll and Plugins/ItemSkillSocketCheck/source/HoverTooltipReader.cs. PoBCompare.dll is required for live loadouts.

From this directory in PowerShell, replace the example path before running.

~~~powershell
'D:\GameHelper' | Set-Content gamehelper.txt -Encoding UTF8
.\build.ps1
~~~

The build creates a local Python environment, installs dependencies, builds the DLL and server, runs tests, checks a clean extraction and writes both archives in releases. It also updates GameHelper/Plugins/Poe2MCP while preserving config/settings.json. Close active MCP sessions before replacing a running executable. Reload plugins after deployment. Run Install-MCP.bat from the installed plugin once to register Codex.

Use .\build.ps1 -PackageOnly to skip deployment. Use -ReuseServer only for packaging changes when build/dist/Poe2MCP.Server.exe is already current. Building Plugin/Poe2MCP.csproj alone updates just the DLL.

GameHelper location is developer-only in gamehelper.txt. Optional paths.json supplies local documents and log settings for development and first local deployment. Never include these files, reports, logs, snapshots or user settings in either archive. The shipped server resolves its plugin directory from its executable path.


## Automated releases

Set the Actions secret GAMEHELPER_SDK_URL to an HTTPS ZIP of the required GameHelper build references with GameHelper.dll at its root. Set the Actions variable GAMEHELPER_SDK_SHA256 to the archive digest. The workflow runs on version tags and skips builds until the digest is configured. Keep personal data out of the build references.
