param(
    [ValidateSet('Conquest','Bomb','Benchmark','Snow','Menu')][string]$Mode='Menu',
    [ValidateSet('Port','Foundry','Snow','Prism')][string]$Map='Port',
    [switch]$KeepOpen,
    [switch]$Drive,
    [switch]$Falls,
    [switch]$CommandMap,
    [switch]$Construction,
    [switch]$Workshop,
    [string]$InstallDir='C:\Program Files\Nanosoft AS\nanoCAD x64 26.0',
    [string]$Plugin=(Join-Path $PSScriptRoot 'Intercept.dll')
)
$ErrorActionPreference='Stop'
function Assert-StandaloneBenchmark {
    # The launcher may forward -g before the PID of a second instance is known.
    if($Mode -eq 'Benchmark' -and [Diagnostics.Process]::GetProcessesByName('nCad').Length -gt 0){
        throw 'Benchmark skipped. Another nanoCAD session is open. No commands were sent.'
    }
}
Assert-StandaloneBenchmark
if($Workshop -and ($Mode -ne 'Benchmark' -or $Drive -or $Falls -or $CommandMap -or $Construction -or $Map -notin 'Snow','Port')){
    throw 'Use -Workshop with -Mode Benchmark -Map Snow or Port only.'
}
if($Construction -and ($Mode -ne 'Benchmark' -or $Drive -or $Falls -or $CommandMap -or $Map -notin 'Snow','Port')){
    throw 'Use -Construction with -Mode Benchmark -Map Snow or Port only.'
}
if($CommandMap -and ($Mode -ne 'Benchmark' -or $Drive -or $Falls -or $Map -notin 'Snow','Port')){
    throw 'Use -CommandMap with -Mode Benchmark -Map Snow or Port only.'
}
if($Drive -and $Falls){throw 'Choose either -Drive or -Falls.'}
$exe=Join-Path $InstallDir 'nCad.exe'
$template=Join-Path $InstallDir 'UserDataCache\Templates\Default.dwt'
if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw "nanoCAD executable not found: $exe"}
if((Get-Item -LiteralPath $exe).VersionInfo.FileMajorPart -ne 26){throw 'Use nanoCAD 26 x64.'}
$dll=(Resolve-Path -LiteralPath $Plugin).Path
if([IO.Path]::GetFileName($dll) -ne 'Intercept.dll'){throw 'Expected Intercept.dll'}
$cmd=@{Menu='ICMENU';Snow='ICSNOW';Conquest='ICPLAY';Bomb='ICBOMB';Benchmark='ICBENCH'}[$Mode]
$name='IC-'+[Guid]::NewGuid().ToString('N').Substring(0,12)
$work=Join-Path $env:LOCALAPPDATA "Intercept\tests\$name"
New-Item -ItemType Directory -Path $work | Out-Null
$dwg=Join-Path $work "$name.dwg"
$lsp=Join-Path $work 'launch.lsp'
Copy-Item -LiteralPath $template -Destination $dwg
# Only a local LISP entry point is queued while OPEN is active. NETLOAD and the
# game command run after it finishes, in this specific copy of Default.dwt.
$script=@'
(defun c:icrunlocal (/ dll)
 (if (= (strcase (getvar "DWGNAME")) "@NAME@.DWG")
  (progn
   (setq dll "@DLL@")
   (if (findfile dll)
    (progn (command "_.NETLOAD" dll) (command "@COMMAND@")))))
 (princ))
(vl-load-com)
(setq ic-launch-doc (vla-get-activedocument (vlax-get-acad-object)))
(if (= (strcase (vla-get-name ic-launch-doc)) "@NAME@.DWG")
 (vla-sendcommand ic-launch-doc "icrunlocal\n"))
(princ)
'@
$script=$script.Replace('@NAME@',$name.ToUpperInvariant()).Replace('@COMMAND@',$cmd).Replace('@DLL@',$dll.Replace('\','\\'))
if($script -match '[^\x00-\x7F]'){
    $copy=Join-Path $work 'Intercept.dll'
    Copy-Item -LiteralPath $dll -Destination $copy
    $script=$script.Replace('"'+$dll.Replace('\','\\')+'"','(strcat (getvar "DWGPREFIX") "Intercept.dll")')
}
Set-Content -LiteralPath $lsp -Value $script -Encoding Ascii
$started=Get-Date
$start=New-Object System.Diagnostics.ProcessStartInfo
$start.FileName=$exe
$start.Arguments='"'+$dwg+'" -g "'+$lsp+'"'
$start.UseShellExecute=$false
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_DWG')
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_MAP')
if($Mode -eq 'Benchmark'){$start.EnvironmentVariables['INTERCEPT_BENCH_MAP']=$Map}
if($Falls -and $Map -ne 'Port'){throw 'Falls needs -Map Port.'}
if($Drive -and ($Mode -ne 'Benchmark' -or $Map -notin 'Snow','Port')){throw 'Use -Drive with -Mode Benchmark -Map Snow or Port.'}
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_DRIVE')
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_FALL')
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_TACTICS')
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_WORKS')
$start.EnvironmentVariables.Remove('INTERCEPT_BENCH_WORKSHOP')
if($Workshop){$start.EnvironmentVariables['INTERCEPT_BENCH_WORKSHOP']='1'}
if($Construction){$start.EnvironmentVariables['INTERCEPT_BENCH_WORKS']='1'}
if($CommandMap){$start.EnvironmentVariables['INTERCEPT_BENCH_TACTICS']='1'}
if($Falls -and $Mode -eq 'Benchmark'){$start.EnvironmentVariables['INTERCEPT_BENCH_FALL']='1'}
if($Drive -and $Mode -eq 'Benchmark'){$start.EnvironmentVariables['INTERCEPT_BENCH_DRIVE']='1'}
$autoClose=$Mode -eq 'Benchmark' -and !$KeepOpen
if($autoClose){$start.EnvironmentVariables['INTERCEPT_BENCH_DWG']=$dwg}
Assert-StandaloneBenchmark
$process=[System.Diagnostics.Process]::Start($start)
$logDir=Join-Path $env:LOCALAPPDATA 'Intercept\logs'
$receipt=Join-Path $logDir "load-$($process.Id).txt"
$target=if($Mode -eq 'Benchmark'){'benchmark.json'}else{'input-state.json'}
# The editor may spend more than a minute starting before NETLOAD.
# Give only this process's fresh DLL receipt its own benchmark deadline.
$waitingForLoad=$true
$limit=$started.AddSeconds(180)
do {
    Start-Sleep -Milliseconds 500
    $loaded=Get-Item -LiteralPath $receipt -ErrorAction SilentlyContinue
    if($waitingForLoad -and $loaded -and $loaded.LastWriteTime -ge $started){
        $waitingForLoad=$false
        $limit=(Get-Date).AddSeconds(100)
    }
    $report=Get-Item -LiteralPath (Join-Path $logDir $target) -ErrorAction SilentlyContinue
    if($loaded -and $loaded.LastWriteTime -ge $started -and $report -and $report.LastWriteTime -ge $loaded.LastWriteTime){
        try {$data=Get-Content -LiteralPath $report.FullName -Raw | ConvertFrom-Json -ErrorAction Stop}
        catch {continue}
        if($data.pid -ne $process.Id){continue}
        if($autoClose){
            if(!$process.WaitForExit(4000) -and $process.StartTime -ge $started.AddSeconds(-1)){
                # Some 26.0 builds flag the freshly opened template as DBMOD=1.
                # Only allow the blank scratch copy to be saved and closed.
                try {
                    & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command {
                        param([int]$TestId,[string]$Scratch)
                        $ErrorActionPreference='Stop'
                        $instances=@(Get-Process nCad -ErrorAction SilentlyContinue)
                        if($instances.Count -ne 1 -or $instances[0].Id -ne $TestId){return}
                        $name=[IO.Path]::GetFileNameWithoutExtension($Scratch)
                        if($name -cnotmatch '^IC-[a-f0-9]{12}$' -or $Scratch -ne "$env:LOCALAPPDATA\Intercept\tests\$name\$name.dwg"){return}
                        # Use the running object table only. Never start a second COM server.
                        $app=[Runtime.InteropServices.Marshal]::GetActiveObject("nanoCAD.Application.26.0")
                        $doc=$app.ActiveDocument
                        if($app.Documents.Count -ne 1 -or $doc.FullName -ne $Scratch -or $doc.GetVariable("CMDACTIVE") -ne 0){return}
                        if($doc.ModelSpace.Count -ne 0 -or $doc.PaperSpace.Count -ne 1){return}
                        if($doc.GetVariable("DBMOD") -ne 1){return}
                        if(!$doc.Saved){$doc.Save()}
                        if($doc.Saved -and $app.Documents.Count -eq 1 -and $app.ActiveDocument.FullName -eq $Scratch -and $doc.GetVariable("CMDACTIVE") -eq 0){
                            $doc.Close($true)
                            if($app.Documents.Count -eq 0){$app.Quit()}
                        }
                    } -Args $process.Id,$dwg
                } catch {Write-Warning $_.Exception.Message}
            }
            if(!$process.WaitForExit(10000)){Write-Warning 'Benchmark complete. Test instance still open.'}
            elseif($process.ExitCode -ne 0){throw "Benchmark saved but nanoCAD exited with code $($process.ExitCode)"}
            else {Write-Host "Benchmark instance $($process.Id) closed."}
        }
        if($Workshop -and ($data.profile -ne 'workshop' -or $data.fleetFrames -lt 1 -or $data.workshopFrames -lt 1 -or
            $data.reservedFrames -lt 1 -or $data.cockpitFrames -lt 1)){
            throw "Workshop trial did not cover all four phases. Check $($report.FullName)"
        }
        if($Mode -eq 'Benchmark'){$data}else{"$cmd ready in $name.dwg. F6 to start, Esc for pause, ICSTOP to exit."}
        return
    }
    if($process.HasExited){throw "nanoCAD exited: $($process.ExitCode)"}
} while((Get-Date) -lt $limit)
if($waitingForLoad){throw "No fresh load receipt for pid $($process.Id). Check $logDir and the nanoCAD command line."}
throw "No fresh $target for pid $($process.Id). Check $logDir and the nanoCAD command line."
