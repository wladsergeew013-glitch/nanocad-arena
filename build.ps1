param(
    [Parameter(Mandatory=$true)][string]$NanoCadRefs,
    [switch]$Verify
)
$ErrorActionPreference = 'Stop'
$refs = (Resolve-Path -LiteralPath $NanoCadRefs).Path
foreach ($module in 'hostmgd.dll','hostdbmgd.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $refs $module))) { throw "SDK reference missing: $module" }
}
foreach ($game in 'Contour26','Intercept') {
    $project = Join-Path $PSScriptRoot "$game/$game.csproj"
    dotnet build $project -c Release "-p:NanoCadRefs=$refs" -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $game" }
    if ($Verify) {
        $checks = Join-Path $PSScriptRoot "Checks/$game"
        dotnet build (Join-Path $checks "Check$game.csproj") -c Release -p:UseSharedCompilation=false
        if ($LASTEXITCODE -ne 0) { throw "Check build failed for $game" }
        $preview = Join-Path $PSScriptRoot "artifacts/$game"
        dotnet (Join-Path $checks "bin/Release/net6.0-windows/Check$game.dll") $preview
        if ($LASTEXITCODE -ne 0) { throw "Checks failed for $game" }
    }
}
