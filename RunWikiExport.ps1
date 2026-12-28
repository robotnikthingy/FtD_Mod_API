# Writes docs\ as GitHub wiki pages into a folder, normally a clone of the wiki. Doesn't commit or push.
# Usage:  .\RunWikiExport.ps1 <folder> [branch]
#   branch: the branch that links to code point at (default: main).
# Exit code: 0 = done, 1 = a page or link is wrong (nothing written), 2 = couldn't run, 3 = build failed.
param([Parameter(Mandatory = $true)][string]$Folder, [string]$Branch = "main")
$Folder = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Folder)
Push-Location $PSScriptRoot
try {
    dotnet build "Tools\ApiDocs" -c Release -v quiet -nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Host "The API docs tool did not build."
        exit 3
    }
    dotnet run -c Release --no-build --project "Tools\ApiDocs" -- --wiki $Folder --branch $Branch
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
