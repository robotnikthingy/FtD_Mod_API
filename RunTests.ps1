# Runs FtdModApi's offline tests: the rules that need no running game (saved ids and formats, pipelines, events,
# tunables, ModNet data, keybinds, walker tracking) and the repository's own consistency (versions, docs, patches).
# Usage (from the src folder):  .\RunTests.ps1   [--managed "<game>\From_The_Depths_Data\Managed"] [--filter <text>] [--verbose]
# Exit code: 0 = every test passed, 1 = some failed, 2 = the tests couldn't run, 3 = build failed.
Push-Location $PSScriptRoot
try {
    dotnet build "Tools\ApiTests" -c Release -v quiet -nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Host "The offline tests did not build."
        exit 3
    }
    dotnet run -c Release --no-build --project "Tools\ApiTests" -- @args
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
