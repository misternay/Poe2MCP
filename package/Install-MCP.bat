@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not exist "..\..\GameHelper.dll" (
 echo Extract the Poe2MCP folder directly into GameHelper\Plugins first.
 goto fail
)
if not exist "Server\Poe2MCP.Server.exe" goto fail
if not exist "Poe2MCP.dll" goto fail
if not exist "..\PoBCompare\PoBCompare.dll" echo Warning - PoBCompare.dll is required for equipment and Squire.
if not exist config mkdir config
if not exist data mkdir data
if not exist config\settings.json copy /Y settings.example.json config\settings.json >nul
if not exist config\settings.json goto fail
where codex >nul 2>&1
if errorlevel 1 if exist "%LocalAppData%\Programs\OpenAI\Codex\bin\codex.exe" set "PATH=%LocalAppData%\Programs\OpenAI\Codex\bin;%PATH%"
where codex >nul 2>&1
if errorlevel 1 (
 echo Codex CLI not found. For another MCP client, use stdio with this command:
 echo "%CD%\Server\Poe2MCP.Server.exe"
 goto fail
)
call codex mcp add poe2 -- "%CD%\Server\Poe2MCP.Server.exe"
if errorlevel 1 goto fail
echo Installed. Reload GameHelper plugins, enable Poe2MCP and start a new Codex session.
popd
if /I not "%~1"=="--quiet" pause
exit /b 0
:fail
echo Installation incomplete. See README.md.
popd
if /I not "%~1"=="--quiet" pause
exit /b 1
