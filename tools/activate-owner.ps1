#Requires -Version 7.4
# Owner only. Run locally in PowerShell 7 with the GitHub CLI signed in.
$ErrorActionPreference='Stop'
$repo='wladsergeew013-glitch/nanocad-arena'
if (!$IsWindows){throw 'Windows device activation only'}
$root=Split-Path -Parent $PSScriptRoot
$commit=gh api repos/$repo/commits/main --jq .sha
if ($commit -notmatch '^[a-f0-9]{40}$'){throw 'Cannot determine current main commit'}
if ((gh api user --jq .id) -ne '224397801'){throw 'Owner mismatch'}
$remote=gh api "repos/$repo/contents/.github/workflows/owner-activation.yml?ref=$commit" --jq .content
if ($LASTEXITCODE -or !$remote){throw 'Missing owner activation workflow'}
$workflow=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String(($remote -join '')))
$local=[IO.File]::ReadAllText((Join-Path $root '.github/workflows/owner-activation.yml'))
if ($local.Replace("`r`n","`n") -cne $workflow.Replace("`r`n","`n")){throw 'Review workflow changes before activation'}
$raw=Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\Cryptography' MachineGuid
$id=[Convert]::ToHexString([System.Security.Cryptography.HMACSHA256]::HashData([Text.Encoding]::UTF8.GetBytes($raw.Trim()),[Text.Encoding]::UTF8.GetBytes('Intercept/Desktop/device/v1'))).Substring(0,32)
$proof=[Security.Cryptography.ECDsa]::Create()
$proof.ImportFromPem([IO.File]::ReadAllText((Join-Path $root 'Desktop/license.pub')))
$dir=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Intercept\Desktop'
$dest=Join-Path $dir 'license.txt'
$prefix="IC1.$id"
function Test-InterceptLicense([string]$text){
 try {
  return ($text.Length -lt 200 -and $text.StartsWith($prefix+'.',[StringComparison]::Ordinal) -and
   $proof.VerifyData([Text.Encoding]::UTF8.GetBytes($prefix),[Convert]::FromBase64String($text.Substring($prefix.Length+1)),[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.DSASignatureFormat]::Rfc3279DerSequence))
 } catch {return $false}
}
if(Test-Path -LiteralPath $dest){
 if (Test-InterceptLicense ([IO.File]::ReadAllText($dest).Trim())) { 'Already activated on this device.'; $proof.Dispose(); return }
 throw 'Existing license does not match. Back it up and move it before retrying.'
}
$rsa=[Security.Cryptography.RSA]::Create(3072)
$req=[guid]::NewGuid().ToString('N').ToUpperInvariant()
$name='INTERCEPT_OWNER_'+$req
$payload=@{device=$id;recipient=[Convert]::ToBase64String($rsa.ExportSubjectPublicKeyInfo());request=$req}|ConvertTo-Json -Compress
try{
 $payload | gh secret set $name -R $repo
 if($LASTEXITCODE){throw 'Temporary secret not set'}
 $out=gh workflow run owner-activation.yml --ref main -R $repo -f "request=$req"
 if($LASTEXITCODE){throw 'Cannot dispatch'}
 if($out -match '/runs/(\d+)'){$run=$Matches[1]}else{
  Start-Sleep -Seconds 4
  $run=gh run list -R $repo -w owner-activation.yml --limit 1 --json databaseId --jq '.[0].databaseId'
 }
 if($run -notmatch '^\d+$'){throw 'No run number'}
 "Activation run $run"
 for($i=0;$i -lt 34;$i++){
  Start-Sleep -Seconds 4
  $state=gh api "repos/$repo/actions/runs/$run" --jq '[.status,.conclusion,.head_sha,.actor.id]' | ConvertFrom-Json
  if(!$state){continue}
  if($state[2] -ne $commit -or $state[3] -ne 224397801){throw 'Wrong activation run'}
  if($state[0] -eq 'completed'){break}
 }
 if($state[1] -ne 'success'){throw "Workflow status $($state[0]) $($state[1])"}
 $lines=gh run view $run --log -R $repo
 $m=[regex]::Match(($lines -join [Environment]::NewLine),'IC-SEALED-([A-Za-z0-9+/=]{512})')
 if(!$m.Success){throw 'Missing encrypted reply'}
 $token=[Text.Encoding]::ASCII.GetString($rsa.Decrypt([Convert]::FromBase64String($m.Groups[1].Value),[Security.Cryptography.RSAEncryptionPadding]::OaepSHA256))
 if(!(Test-InterceptLicense $token)){throw 'Invalid license'}
 $null=[IO.Directory]::CreateDirectory($dir)
 $output=[IO.File]::Open($dest,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
 try {$output.Write([Text.Encoding]::ASCII.GetBytes($token))}finally{$output.Dispose()}
 if([IO.File]::ReadAllText($dest) -cne $token){throw 'Persistence error'}
 'Device and signature verified. Installed.'
}finally{
 $rsa.Dispose()
 $proof.Dispose()
 gh secret delete $name -R $repo
 if($LASTEXITCODE){throw "Cleanup required for $name"}
 'Temporary request removed'
}
