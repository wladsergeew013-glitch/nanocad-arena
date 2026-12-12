param(
    [switch]$Verify,
    [switch]$WindowTest,
    [switch]$ComparePlugin,
    [string]$Source = 'https://api.nuget.org/v3/index.json'
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'InterceptDemo/InterceptDemo.csproj'
$publish = Join-Path $PSScriptRoot 'artifacts/demo'
$checks = Join-Path $PSScriptRoot 'artifacts/demo-check'
$packages = Join-Path $PSScriptRoot 'artifacts/nuget-local'
dotnet restore $project --source $Source --packages $packages
if ($LASTEXITCODE -ne 0) { throw 'Demo restore failed' }
dotnet publish $project --no-restore -c Release -p:UseSharedCompilation=false -o $publish
if ($LASTEXITCODE -ne 0) { throw 'Demo publish failed' }
$exe = Join-Path $publish 'InterceptDemo.exe'
if ($Verify -or $ComparePlugin) {
    New-Item -ItemType Directory -Force -Path $checks | Out-Null
    $process = Start-Process -FilePath $exe -ArgumentList '--verify', ('"' + $checks + '"') -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(90000)) {
        $process.Kill()
        throw 'Demo self-test timed out'
    }
    if ($process.ExitCode -ne 0) { throw "Demo self-test failed. See $checks/error.txt" }
    Get-Content -LiteralPath (Join-Path $checks 'result.txt')
}
if ($ComparePlugin) {
    $reference = Join-Path $PSScriptRoot 'artifacts/Intercept/replay.txt'
    if (!(Test-Path -LiteralPath $reference)) { throw 'Run build.ps1 -Verify first.' }
    $actual = Get-Content -LiteralPath (Join-Path $checks 'replay.txt') -Raw
    if ($actual -cne (Get-Content -LiteralPath $reference -Raw)) { throw 'EXE and DLL replay results differ' }
    Write-Output 'EXE and DLL replays match.'
}
if ($WindowTest) {
    New-Item -ItemType Directory -Force -Path $checks | Out-Null
    $process = Start-Process -FilePath $exe -ArgumentList '--window-test', ('"' + $checks + '"') -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(30000)) { $process.Kill(); throw "Window timer timeout" }
    if ($process.ExitCode -ne 0) { throw "Window test failed. See $checks/error.txt" }
    Get-Content -LiteralPath (Join-Path $checks 'window.txt')
}
Write-Output $exe
