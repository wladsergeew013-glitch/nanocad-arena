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
$gameVersion = ([xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Intercept/Gameplay.props') -Raw)).Project.PropertyGroup.Version
$acceptance = Join-Path $PSScriptRoot "Checks/Acceptance/Intercept-$gameVersion.html"
Copy-Item -LiteralPath $acceptance -Destination $root
$exe = Join-Path $demo 'InterceptDemo.exe'
if ($Verify) {
    $run = Join-Path $proof ([Guid]::NewGuid().ToString('N'))
    $visual = New-Item -Path (Join-Path $run 'windows') -ItemType Directory -Force
    foreach ($test in '--verify','--garage-test','--crews-test','--supply-test','--cabin-test','--tactics-test','--engineer-test','--sights-test','--command-test','--grenade-test','--map-render-test') {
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
        $mossA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'moss-check.txt')
        $mossB = Get-FileHash -LiteralPath (Join-Path $results 'moss-check.txt')
        if ($mossA.Hash -ne $mossB.Hash) { throw 'MOSS IX contact mismatch.' }
        Write-Output "Identical MOSS IX checks $($mossA.Hash)"
        $heatA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'aurora-check.txt')
        $heatB = Get-FileHash -LiteralPath (Join-Path $results 'aurora-check.txt')
        if ($heatA.Hash -ne $heatB.Hash) { throw 'AURORA checks disagree.' }
        Write-Output "Identical AURORA checks $($heatA.Hash)"
        $groupsA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'groups-check.txt')
        $groupsB = Get-FileHash -LiteralPath (Join-Path $results 'groups-check.txt')
        if ($groupsA.Hash -ne $groupsB.Hash) { throw 'Vehicle group checks disagree.' }
        Write-Output "Identical vehicle group checks $($groupsA.Hash)"
        $autoA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'autopilot-check.txt')
        $autoB = Get-FileHash -LiteralPath (Join-Path $results 'autopilot-check.txt')
        if($autoA.Hash -ne $autoB.Hash){throw 'Autopilot checks disagree.'}
        Write-Output "Identical autopilot checks $($autoA.Hash)"
        $deskA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'desk-check.txt')
        $deskB = Get-FileHash -LiteralPath (Join-Path $results 'desk-check.txt')
        if ($deskA.Hash -ne $deskB.Hash) { throw 'Tactical map controls disagree.' }
        Write-Output "Identical map controls $($deskA.Hash)"
        $outfitA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'outfit-check.txt')
        $outfitB = Get-FileHash -LiteralPath (Join-Path $results 'outfit-check.txt')
        if ($outfitA.Hash -ne $outfitB.Hash) { throw 'Infantry loadouts disagree.' }
        Write-Output "Identical infantry loadouts $($outfitA.Hash)"
        $previewA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'preview-check.txt')
        $previewB = Get-FileHash -LiteralPath (Join-Path $results 'preview-check.txt')
        if ($previewA.Hash -ne $previewB.Hash) { throw 'Gallery, collisions or camera differ across builds' }
        Write-Output "Identical preview checks $($previewA.Hash)"
        $squadA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'squad-check.txt')
        $squadB = Get-FileHash -LiteralPath (Join-Path $results 'squad-check.txt')
        if($squadA.Hash -ne $squadB.Hash){throw 'Squad checks disagree.'}
        Write-Output "Identical squad checks $($squadA.Hash)"
        $castA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'grenade-check.txt')
        $castB = Get-FileHash -LiteralPath (Join-Path $results 'grenade-check.txt')
        if ($castA.Hash -ne $castB.Hash) { throw 'Grenade paths or fuses disagree.' }
        Write-Output "Identical grenade checks $($castA.Hash)"
        $aidA = Get-FileHash -LiteralPath (Join-Path $visual.FullName 'aid-check.txt')
        $aidB = Get-FileHash -LiteralPath (Join-Path $results 'aid-check.txt')
        if ($aidA.Hash -ne $aidB.Hash) { throw 'Field aid checks disagree.' }
        Write-Output "Identical field aid checks $($aidA.Hash)"
    }
    $tester = if ($withCad) { Join-Path $check 'CheckIntercept.exe' } else { '' }
    & (Join-Path $PSScriptRoot 'check-room.ps1') -Exe $exe -PluginCheck $tester -Output $run
    # Only use examples from this run. Personal replays live outside the build.
    foreach ($case in @{'aurora-demo'='AURORA-demo.html'; 'moss-demo'='MOSS-IX-demo.html'; 'aid-demo'='Field-aid-demo.html'; 'squad-demo'='Squad-demo.html'}.GetEnumerator()) {
        $samples = @(Get-ChildItem -LiteralPath (Join-Path $visual.FullName $case.Key) -File -Filter '*.html')
        if ($samples.Count -ne 1) { throw "Expected one replay in $($case.Key)." }
        Copy-Item -LiteralPath $samples[0].FullName -Destination (Join-Path $root $case.Value)
    }
    Write-Output "Test output $run"
}
Write-Output $exe
if ($withCad) {
    Write-Output (Join-Path $cad 'Intercept/Intercept.dll')
    Write-Output (Join-Path $cad 'Contour26/Contour26.dll')
}
