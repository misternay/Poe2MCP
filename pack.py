import asyncio
import json
import sys
import tempfile
import time
from importlib.metadata import distribution
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from mcp import ClientSession,StdioServerParameters
from mcp.client.stdio import stdio_client

root=Path(__file__).resolve().parent
releases=root/"releases"
releases.mkdir(exist_ok=True)
files={"plugin.json":root/"plugin.json",
       "LICENSE":root/"LICENSE",
       "THIRD_PARTY_NOTICES.txt":root/"THIRD_PARTY_NOTICES.txt",
       "Poe2MCP.dll":root/"Plugin/bin/Release/net10.0-windows/Poe2MCP.dll",
       "Server/Poe2MCP.Server.exe":root/"build/dist/Poe2MCP.Server.exe",
       "Install-MCP.bat":root/"package/Install-MCP.bat",
       "settings.example.json":root/"package/settings.example.json",
       "README.md":root/"docs/README.md","README.en.md":root/"docs/README.en.md"}

for name in ("Poe2MCP.Market.exe", "Poe2MCP.Market.dll", "Poe2MCP.Market.runtimeconfig.json", "Poe2MCP.Market.deps.json"):
    files["Server/Market/"+name]=root/"build/market"/name

def runtime_licenses():
    requirements = (root / "Server/requirements.txt").read_text(encoding="utf-8").splitlines()
    package_names = [line.split("==", 1)[0] for line in requirements if "==" in line]
    runtime = {"Python/LICENSE.txt": Path(sys.base_prefix) / "LICENSE.txt"}
    for package_name in [*package_names, "PyInstaller"]:
        package = distribution(package_name)
        for entry in package.files or []:
            folder = entry.parts[0]
            if not folder.endswith(".dist-info") or len(entry.parts) < 2:
                continue
            if entry.parts[1].lower() == "licenses" or entry.name.lower().startswith(("license", "notice", "copying")):
                name = Path(*entry.parts[1:]).as_posix()
                runtime[f"{package_name}/{name}"] = entry.locate()
    return runtime


async def check(exe,fixture=None):
    env=StdioServerParameters(command=str(exe),args=[],cwd=str(exe.parent.parent))
    async with stdio_client(env) as streams,ClientSession(*streams) as client:
        await client.initialize()
        tools=(await client.list_tools()).tools
        assert len(tools)==20
        assert any(tool.name=="price_check_item" for tool in tools)
        price=await client.call_tool("price_check_item",{
            "item_text":"Rarity: Unique\nSvalinn\nCrucible Tower Shield\n--------\nCorrupted"})
        assert not price.isError and price.structuredContent["status"]=="missing_league", price
        if fixture:
            fixture.write_text(json.dumps(dict(captured=int(time.time()*1000),level=42)))
        r=await client.call_tool("get_live_character",{})
        assert not r.isError and r.structuredContent
        if fixture:
            assert r.structuredContent["character"]["level"]==42
        print("Packaged MCP:",len(tools),"tools, character",r.structuredContent["status"])

if __name__=="__main__":
    archive=releases/"Poe2MCP.tmp"
    with ZipFile(archive,"w",ZIP_DEFLATED,compresslevel=1) as z:
        for name,f in files.items(): z.write(f,"Poe2MCP/"+name)
        for name, path in sorted(runtime_licenses().items()):
            z.write(path, f"Poe2MCP/licenses/{name}")
        z.writestr("Poe2MCP/data/",b"")
    with tempfile.TemporaryDirectory(prefix="Poe2MCP test ") as tmp, ZipFile(archive) as z:
        assert z.testzip() is None
        folder=Path(tmp)/"GameHelper"/"Plugins"
        z.extractall(folder)
        plugin=folder/"Poe2MCP"
        asyncio.run(check(plugin/"Server/Poe2MCP.Server.exe",plugin/"data/character.json"))
    archive.replace(releases/"Poe2MCP.zip")
    source=[root/n for n in ("plugin.json","build.ps1","pack.py","README.md","README.th.md","CHANGELOG.md","LICENSE","THIRD_PARTY_NOTICES.txt",".gitignore","Plugin/Poe2MCP.csproj",
        "Server/squire_compare.py","Server/market.py","Server/builds.py","Server/loadout.py","Server/server.py","Server/test_mcp.py",
        "Server/requirements.txt","Server/requirements-build.txt","package/Install-MCP.bat",
        "package/settings.example.json","docs/BUILD.md","docs/README.md","docs/README.en.md","docs/example.png")]
    plugin_source = root / "Plugin"
    source.extend(sorted(
        path for path in plugin_source.rglob("*.cs")
        if not any(
            part in {"bin", "obj", "inspect"} or part.startswith(".venv")
            for part in path.relative_to(plugin_source).parts[:-1]
        )
    ))
    source.extend((root/"MarketWorker").glob("*.cs"))
    source.extend((root/"MarketWorker").glob("*.csproj"))
    source.extend((root/"MarketWorker"/"Trade").iterdir())
    with ZipFile(archive,"w",ZIP_DEFLATED) as z:
        for f in source: z.write(f,"Poe2MCP/"+f.relative_to(root).as_posix())
    with ZipFile(archive) as z: assert z.testzip() is None
    archive.replace(releases/"Poe2MCP-source.zip")
