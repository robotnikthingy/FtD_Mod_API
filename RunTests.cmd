@echo off
rem Runs FtdModApi's offline tests (no game needed). Options: --managed "<game>\From_The_Depths_Data\Managed"  --filter <text>  --verbose
rem Exit code: 0 = every test passed, 1 = some failed, 2 = the tests couldn't run, 3 = build failed.
setlocal
pushd "%~dp0"

rem Use the dotnet that has an SDK: a runtime-only copy (often in Program Files (x86)) can come first on PATH.
set "DOTNET=dotnet"
if exist "%ProgramFiles%\dotnet\sdk\" set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"

"%DOTNET%" build "Tools\ApiTests" -c Release -v quiet -nologo
if %ERRORLEVEL% NEQ 0 (
  echo.
  echo The offline tests did not build. If it says no .NET SDK was found, run RunTests.ps1 from the
  echo PowerShell window you build in, or install the .NET SDK from https://aka.ms/dotnet/download
  popd
  exit /b 3
)
"%DOTNET%" run -c Release --no-build --project "Tools\ApiTests" -- %*
set CODE=%ERRORLEVEL%
popd
exit /b %CODE%
