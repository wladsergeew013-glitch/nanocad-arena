$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot ('artifacts/room-'+[guid]::NewGuid().ToString('N'))
$room=Join-Path $root 'test-room'
New-Item -ItemType Directory -Path $room | Out-Null
$exe=Join-Path $PSScriptRoot 'artifacts/demo/InterceptDemo.exe'
function Start-RoomPeer([string]$role) {
    Start-Process -FilePath $exe -ArgumentList '--room-test', ('"'+$root+'"'), $role -WindowStyle Hidden -PassThru
}
$owner=Start-RoomPeer 'host'
for ($i=0; $i -lt 100 -and !(Test-Path -LiteralPath (Join-Path $room 'Intercept-018.room')); $i++) {
    Start-Sleep -Milliseconds 100
}
$peer=Start-RoomPeer 'guest'
foreach ($p in @($owner,$peer)) {
    if (!$p.WaitForExit(30000)) { $p.Kill(); throw "Room test timed out: $root" }
}
Get-Content -Path "$root/*.txt"
if ($owner.ExitCode -ne 0 -or $peer.ExitCode -ne 0) { throw "Room test failed: $root" }
Write-Output 'Two-process room test passed.'
