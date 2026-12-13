[CmdletBinding()]
param(
    [string]$NanoCadRefs = '',
    [string[]]$PackageSource = @(),
    [switch]$Verify
)
$ErrorActionPreference = 'Stop'
if (-not [Environment]::Is64BitOperatingSystem -or $env:OS -ne 'Windows_NT') {
    throw 'Build on Windows x64.'
}
$null = Get-Command dotnet -CommandType Application
$version = & dotnet --version
if ($LASTEXITCODE -ne 0 -or [int]($version.Split('.')[0]) -lt 10) {
    throw 'Install .NET SDK 10 for Windows x64.'
}
$withCad = -not [string]::IsNullOrWhiteSpace($NanoCadRefs)
if ($withCad) {
    $refs = (Resolve-Path -LiteralPath $NanoCadRefs).Path
    foreach ($assembly in 'hostmgd.dll','hostdbmgd.dll') {
        if (-not (Test-Path -LiteralPath (Join-Path $refs $assembly) -PathType Leaf)) {
            throw "Reference missing: $assembly. Set -NanoCadRefs to the nanoCAD 26 SDK include-x64 folder."
        }
    }
}
$root = Join-Path $PSScriptRoot 'artifacts/game'
$demo = Join-Path $root 'Windows'
$cad = Join-Path $root 'nanoCAD'
$proof = Join-Path $root 'checks'
function Invoke-ArenaBuild {
    param([string]$Mode, [string]$Project, [string]$Target, [string[]]$Properties = @())
    $sourceArgs = @()
    foreach ($feed in $PackageSource) { $sourceArgs += @('--source', $feed) }
    $path = Join-Path $PSScriptRoot $Project
    & dotnet restore $path @sourceArgs @Properties
    if ($LASTEXITCODE -ne 0) { throw "Restore failed for $Project" }
    & dotnet $Mode $path --no-restore -c Release -o $Target -p:UseSharedCompilation=false @Properties
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $Project" }
}
Invoke-ArenaBuild 'publish' 'InterceptDemo/InterceptDemo.csproj' $demo
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Intercept/README.txt') -Destination $demo
if ($withCad) {
    $cadArgs = @("-p:NanoCadRefs=$refs")
    foreach ($game in 'Intercept','Contour26') {
        $target = Join-Path $cad $game
        Invoke-ArenaBuild 'build' "$game/$game.csproj" $target $cadArgs
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "$game/README.txt") -Destination $target
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Intercept/Start-Intercept.ps1') -Destination (Join-Path $cad 'Intercept')
}
$exe = Join-Path $demo 'InterceptDemo.exe'
if ($Verify) {
    $run = Join-Path $proof ([Guid]::NewGuid().ToString('N'))
    $visual = New-Item -Path (Join-Path $run 'windows') -ItemType Directory -Force
    foreach ($test in '--verify','--garage-test','--supply-test','--cabin-test','--tactics-test','--engineer-test') {
        $child = Start-Process -FilePath $exe -WorkingDirectory $demo -WindowStyle Hidden -PassThru -Wait -ArgumentList $test, ('"' + $visual.FullName + '"')
        if ($child.ExitCode -ne 0) { throw "EXE $test failed. See $($visual.FullName)\error.txt" }
    }
    if ($withCad) {
        $plugin = Join-Path $cad 'Intercept/Intercept.dll'
        $check = Join-Path $run 'checker'
        $results = Join-Path $run 'plugin'
        Invoke-ArenaBuild 'build' 'Checks/Intercept/CheckIntercept.csproj' $check @("-p:InterceptAssembly=$plugin")
        & dotnet (Join-Path $check 'CheckIntercept.dll') $results
        if ($LASTEXITCODE -ne 0) { throw 'DLL checks failed.' }
        $a = (Get-Content -LiteralPath (Join-Path $visual.FullName 'replay.txt') -Raw).Trim()
        $b = (Get-Content -LiteralPath (Join-Path $results 'replay.txt') -Raw).Trim()
        if ($a -notmatch '^[0-9a-f]{64}$' -or $a -ne $b) { throw 'Replay mismatch.' }
        Write-Output "Identical EXE and DLL replay $a"
    }
    Write-Output "Test output $run"
}
Write-Output $exe
if ($withCad) {
    Write-Output (Join-Path $cad 'Intercept/Intercept.dll')
    Write-Output (Join-Path $cad 'Contour26/Contour26.dll')
}
