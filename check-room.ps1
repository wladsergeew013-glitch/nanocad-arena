[CmdletBinding()]
param(
    [string]$Exe = (Join-Path $PSScriptRoot 'artifacts/game/Windows/InterceptDemo.exe'),
    [string]$PluginCheck = '',
    [string]$Output = (Join-Path $PSScriptRoot 'artifacts')
)
$ErrorActionPreference='Stop'
$Exe=(Resolve-Path -LiteralPath $Exe).Path
if ($PluginCheck) { $PluginCheck=(Resolve-Path -LiteralPath $PluginCheck).Path }
$run=Join-Path $Output ('room-'+[guid]::NewGuid().ToString('N'))
function Start-RoomPeer([string]$program,[string]$root,[string]$role) {
    $options=@('--room-test', ('"'+$root+'"'), $role)
    Start-Process -FilePath $program -ArgumentList $options -WindowStyle Hidden -PassThru -RedirectStandardError (Join-Path $root ($role+'.err'))
}
function Test-ArenaRoom([string]$name,[string]$leader,[string]$guest,[switch]$Snow,[switch]$Full) {
    $root=Join-Path $run $name
    $room=Join-Path $root 'test-room'
    [void][IO.Directory]::CreateDirectory($room)
    if($Snow){[IO.File]::WriteAllText((Join-Path $root 'snow.map'),'1')}
    if($Full){[IO.File]::WriteAllText((Join-Path $root 'full.roster'),'1')}
    Write-Output "Testing $name"
    $stamp=Join-Path $room $(if($Snow){'Intercept-041-glacier.room'}else{'Intercept-041-dry-port.room'})
    $owner=Start-RoomPeer $leader $root 'host'
    for ($i=0; $i -lt 150 -and !$owner.HasExited -and !(Test-Path -LiteralPath $stamp); $i++) {
        Start-Sleep -Milliseconds 100
    }
    if ($owner.HasExited -or !(Test-Path -LiteralPath $stamp)) {throw "Host did not open a room. See $root"}
    $peer=Start-RoomPeer $guest $root 'guest'
    foreach ($p in @($owner,$peer)) {
        if (!$p.WaitForExit(30000)) { $p.Kill(); throw "Room test timed out. See $root" }
        $p.WaitForExit()
    }
    Get-Content -Path "$root/*.txt","$root/*.err" -ErrorAction SilentlyContinue
    if ($owner.ExitCode -ne 0 -or $peer.ExitCode -ne 0) { throw "Room test failed. See $root" }
}
Test-ArenaRoom 'win-win' $Exe $Exe
Test-ArenaRoom 'win-win-full' $Exe $Exe -Full
if($PluginCheck){
    # The checker loads the actual plug-in assembly without starting the CAD UI.
    Test-ArenaRoom 'dll-dll' $PluginCheck $PluginCheck
    Test-ArenaRoom 'win-dll' $Exe $PluginCheck -Full
    Test-ArenaRoom 'dll-win-snow' $PluginCheck $Exe -Snow
}
Write-Output "Two-process room tests passed. $run"
