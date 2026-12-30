# Building Poe2MCP

## Windows x64

Install the .NET 10 SDK and Python 3.12. Use an existing GameHelper installation with GameHelper.dll, GameOffsets.dll, ImGui.NET.dll, Newtonsoft.Json.dll, ClickableTransparentOverlay.dll and Plugins/ItemSkillSocketCheck/source/HoverTooltipReader.cs. PoBCompare.dll is required for live loadouts.

From this directory in PowerShell, replace the example path before running.

~~~powershell
'D:\GameHelper' | Set-Content gamehelper.txt -Encoding UTF8
.\build.ps1
~~~

The build creates a local Python environment, installs dependencies, builds the DLL and server, runs tests, checks a clean extraction and writes both archives in releases. It also updates GameHelper/Plugins/Poe2MCP while preserving config/settings.json. Close active MCP sessions before replacing a running executable. Reload plugins after deployment. Run Install-MCP.bat from the installed plugin once to register Codex.

Use .\build.ps1 -PackageOnly to skip deployment. Use -ReuseServer only for packaging changes when build/dist/Poe2MCP.Server.exe is already current. Building Plugin/Poe2MCP.csproj alone updates just the DLL.

Run `.venv\Scripts\python.exe Server/test_mcp.py` from the repository root to rerun the MCP tool tests after the first build. The tests use local fixtures. `Plugin/Poe2MCPCore.cs` runs the GameHelper lifecycle and schedules exports. `Plugin/Readers/` reads player stats and gear, and `Plugin/Squire/` handles companion equipment and skill stats. `Server/` serves those snapshots and PoB exports over MCP, and `MarketWorker/` builds the standalone Trade worker.

GameHelper location is developer-only in gamehelper.txt. Optional paths.json supplies local documents and log settings for development and first local deployment. Never include these files, reports, logs, snapshots or user settings in either archive. The shipped server resolves its plugin directory from its executable path.


## Automated releases

Set the Actions secret GAMEHELPER_SDK_URL to an HTTPS ZIP of the required GameHelper build references with GameHelper.dll at its root. Set the Actions variable GAMEHELPER_SDK_SHA256 to the archive digest. The workflow runs on version tags and skips builds until the digest is configured. Keep personal data out of the build references.

Update Plugin/Poe2MCP.csproj and plugin.json together. The public SDK lacks HoverTooltipReader.cs. Without a configured SDK, run the local package build and publish the versioned ZIP, plugin.json and SHA256SUMS.txt together.
