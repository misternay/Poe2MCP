param([switch]$PackageOnly,[switch]$ReuseServer)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
function Assert-CommandSuccess {
    if ($LASTEXITCODE -ne 0) {throw "Command failed with code $LASTEXITCODE"}
}
try {
    $gh=(Get-Content -LiteralPath gamehelper.txt -Raw -Encoding UTF8).Trim()
    if (!(Test-Path -LiteralPath (Join-Path $gh 'GameHelper.dll'))) {throw 'Check gamehelper.txt'}
    $python=Join-Path $PSScriptRoot '.venv\Scripts\python.exe'
    if (!(Test-Path -LiteralPath $python)) {
        python -m venv .venv
        Assert-CommandSuccess
    }
    & $python -m pip install --disable-pip-version-check -q -r Server/requirements.txt -r Server/requirements-build.txt
    Assert-CommandSuccess
    dotnet build Plugin/Poe2MCP.csproj -c Release -p:SkipInstall=true --nologo
    Assert-CommandSuccess
    dotnet publish MarketWorker/MarketWorker.csproj -c Release -r win-x64 --self-contained false -o build/market --nologo
    Assert-CommandSuccess
    & $python Server/test_mcp.py
    Assert-CommandSuccess
    if (!$ReuseServer) {
        & $python -m PyInstaller --onefile --noconfirm --noupx --name Poe2MCP.Server --copy-metadata mcp --distpath build/dist --workpath build/work --specpath build --log-level ERROR Server/server.py
        Assert-CommandSuccess
    }
    & $python pack.py
    Assert-CommandSuccess
    if (!$PackageOnly) {
        $target=Join-Path $gh 'Plugins\Poe2MCP'
        foreach ($sub in 'config','data','Server') {
            [IO.Directory]::CreateDirectory((Join-Path $target $sub)) | Out-Null
        }
        $settings=Join-Path $target 'config\settings.json'
        if (!(Test-Path -LiteralPath $settings)) {
            if (Test-Path -LiteralPath paths.json) {Copy-Item -LiteralPath paths.json -Destination $settings}
            else {Copy-Item -LiteralPath package/settings.example.json -Destination $settings}
        }
        $marketTarget=Join-Path $target 'Server/Market'
        [IO.Directory]::CreateDirectory($marketTarget) | Out-Null
        foreach ($file in 'Poe2MCP.Market.exe','Poe2MCP.Market.dll','Poe2MCP.Market.runtimeconfig.json','Poe2MCP.Market.deps.json') {
            Copy-Item -LiteralPath (Join-Path 'build/market' $file) -Destination $marketTarget -Force
        }
        Copy-Item -LiteralPath build/dist/Poe2MCP.Server.exe -Destination (Join-Path $target 'Server') -Force
        Copy-Item -LiteralPath plugin.json,LICENSE,THIRD_PARTY_NOTICES.txt,Plugin/bin/Release/net10.0-windows/Poe2MCP.dll,package/Install-MCP.bat,package/settings.example.json,docs/README.md,docs/README.en.md -Destination $target -Force
        Write-Output "Installed in $target"
    }
    Write-Output 'Validated releases/Poe2MCP.zip and releases/Poe2MCP-source.zip'
} finally {
    Pop-Location
}
