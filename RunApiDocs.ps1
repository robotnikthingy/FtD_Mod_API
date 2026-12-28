# Writes the API reference in docs\api from the code's XML comments, without running the game. Run after changing the API.
# Usage:  .\RunApiDocs.ps1   [--check] [--managed "<game>\From_The_Depths_Data\Managed"]
#   --check  writes nothing; fails when docs\api is out of date.
# Exit code: 0 = done (or up to date), 1 = out of date (--check), 2 = couldn't run, 3 = build failed.
Push-Location $PSScriptRoot
try {
    dotnet build "Tools\ApiDocs" -c Release -v quiet -nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Host "The API docs tool did not build."
        exit 3
    }
    dotnet run -c Release --no-build --project "Tools\ApiDocs" -- @args
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
