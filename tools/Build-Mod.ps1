[CmdletBinding()]
param(
 [string]$TmlDirectory,
 [string]$ModSource,
 [string]$World,
 [string]$SandboxDirectory,
 [switch]$Verify,
 [switch]$SkipBuild
)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
if(!$TmlDirectory){$TmlDirectory=if($env:TML_PATH){$env:TML_PATH}else{Join-Path $project '.local/tModLoader'}}
if(!$ModSource){$ModSource=Join-Path $project 'src/DrunkenTwinForms'}
if(!$World){$World=Join-Path $project 'validation/fixtures/TestArena.wld'}
$runtime=(Get-Item -LiteralPath $TmlDirectory).FullName
$mod=(Get-Item -LiteralPath $ModSource).FullName
$runner=Join-Path $runtime 'dotnet/dotnet.exe'
if(!(Test-Path -LiteralPath $runner)){$runner=(Get-Command dotnet -ErrorAction Stop).Source}
$sandbox=if($SandboxDirectory){$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($SandboxDirectory)}else{Join-Path $project '.local/build'}
$mods=Join-Path $sandbox 'Mods'
$temp=Join-Path $sandbox 'temp'
$logDir=Join-Path $sandbox 'reports'
$workshop=Join-Path $sandbox 'workshop'
New-Item -ItemType Directory -Force -Path $mods,$temp,$logDir,$workshop | Out-Null
function Enable-Mods([string[]]$names) {
 ConvertTo-Json -InputObject $names -Compress | Set-Content -LiteralPath (Join-Path $mods 'enabled.json') -Encoding utf8NoBOM
}
function Get-SourceManifest {
 $hashes=[ordered]@{}
 foreach($file in (Get-ChildItem -LiteralPath $mod -Recurse -Force -File | Sort-Object FullName)){
  $relative=[IO.Path]::GetRelativePath($mod,$file.FullName).Replace('\','/')
  if($relative -match '(^|/)(\.git|\.vs|bin|obj)(/|$)' -or $file.Extension -in @('.user','.suo')){continue}
  $hashes[$relative]=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
 }
 ConvertTo-Json -InputObject $hashes -Compress
}
function Start-Loader([string]$label,[string[]]$loaderArgs,[switch]$server){
 $info=[Diagnostics.ProcessStartInfo]::new($runner)
 $info.WorkingDirectory=$runtime;$info.UseShellExecute=$false;$info.CreateNoWindow=$true
 $info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
 $info.RedirectStandardInput=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
 $info.Environment['TEMP']=$temp;$info.Environment['TMP']=$temp
 $info.ArgumentList.Add('tModLoader.dll')
 if($server){$info.ArgumentList.Add('-server')}
 foreach($a in (@('-tmlsavedirectory',$sandbox,'-steamworkshopfolder',$workshop)+$loaderArgs)){$info.ArgumentList.Add($a)}
 $proc=[Diagnostics.Process]::Start($info)
 $stderr=$proc.StandardError.ReadToEndAsync()
 $lines=[Collections.Generic.List[string]]::new()
 $clock=[Diagnostics.Stopwatch]::StartNew()
 $line=$proc.StandardOutput.ReadLineAsync()
 $listening=$false;$timedOut=$false;$engineFailed=$false;$stopAt=0.0
 try{
  while($clock.Elapsed.TotalSeconds -lt 150){
   if(!$line.Wait(250)){
    if($server -and $listening -and $clock.Elapsed.TotalSeconds -ge $stopAt+4){break}
    continue
   }
   $s=$line.GetAwaiter().GetResult()
   if($null -eq $s){break}
   $lines.Add($s)
   if($server -and $s -match 'A server.log file containing error|Unhandled exception|(?:DUST|ZUN|SIX_SCHOOLS|TEST_ITEMS|HEAVY_LANDING|PAIRED_SCHOOLS)_CHECK FAIL'){
    $engineFailed=$true;break
   }
   if($s -match 'error CS|Exception|error '){Write-Host $s}
   if($server -and !$listening -and $s -match 'Server started'){
    $client=[Net.Sockets.TcpClient]::new()
    try{$client.Connect('127.0.0.1',$port);$listening=$client.Connected}finally{$client.Dispose()}
    $stopAt=$clock.Elapsed.TotalSeconds
    $proc.StandardInput.WriteLine('exit-nosave')
   }
   $line=$proc.StandardOutput.ReadLineAsync()
  }
  $stoppedAfterProbe=$false
  if(!$proc.WaitForExit(2200)){
   $stoppedAfterProbe=$server -and $listening -and !$engineFailed
   $timedOut=!$stoppedAfterProbe
   $proc.Kill($true);$proc.WaitForExit()
  }
  $err=$stderr.GetAwaiter().GetResult()
  $lines | Set-Content -LiteralPath (Join-Path $logDir "$label.stdout.log") -Encoding utf8NoBOM
  $err | Set-Content -LiteralPath (Join-Path $logDir "$label.stderr.log") -Encoding utf8NoBOM
  if($server){
   $engineLog=Join-Path $runtime 'tModLoader-Logs/server.log'
   if(Test-Path -LiteralPath $engineLog){Copy-Item -LiteralPath $engineLog -Destination (Join-Path $logDir "$label.engine.log") -Force}
  }
  if($engineFailed -or $timedOut -or ($proc.ExitCode -ne 0 -and !$stoppedAfterProbe) -or ($server -and !$listening)){
   $lines | Select-Object -Last 14 | Write-Host
   $err -split '\r?\n' | Select-Object -First 12 | Write-Host
   throw "$label failed (exit $($proc.ExitCode)). See $logDir"
  }
  Write-Host "$label OK"
 }finally{if(!$proc.HasExited){$proc.Kill($true);$proc.WaitForExit()};$proc.Dispose()}
}
$package=Join-Path $mods 'DrunkenTwinForms.tmod'
$manifestPath=Join-Path $logDir 'source-manifest.json'
$proofPath=Join-Path $logDir 'compiled-package.json'
$verifiedHashPath=Join-Path $logDir 'verified-package.sha256'
$verifyLogPath=Join-Path $logDir 'verify.engine.log'
try{
 $buildLock=[IO.File]::Open((Join-Path $sandbox 'build.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
}catch [IO.IOException]{
 throw "Cannot lock the build sandbox. Use a separate -SandboxDirectory. $($_.Exception.Message)"
}
try{
 Enable-Mods @('DrunkenTwinForms')
 if(!$SkipBuild -or $Verify){
  [IO.File]::Delete($verifiedHashPath)
 }
 if(!$SkipBuild){
  foreach($path in @($proofPath,$manifestPath,$package)){[IO.File]::Delete($path)}
  $sourceManifest=Get-SourceManifest
  Start-Loader 'build-mod' @('-build',$mod)
  if(!(Test-Path -LiteralPath $package -PathType Leaf)){throw 'The compiler did not produce a mod package.'}
  if($sourceManifest -cne (Get-SourceManifest)){throw 'Source changed during the build. Use a fixed source snapshot.'}
  $sourceManifest | Set-Content -LiteralPath $manifestPath -Encoding utf8NoBOM
  $stagedProof=Join-Path $temp 'compiled-package.json'
  [ordered]@{
   sourceManifestSha256=(Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant()
   packageSha256=(Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
  } | ConvertTo-Json -Compress | Set-Content -LiteralPath $stagedProof -Encoding utf8NoBOM
  [IO.File]::Move($stagedProof,$proofPath)
 }
 if(!(Test-Path -LiteralPath $package -PathType Leaf)){throw 'Mod package missing.'}
 if($Verify){
  $testedHash=(Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash
  $verification='YanyunVerification'
  Start-Loader "build-$verification" @('-build',(Join-Path $project "validation/$verification"))
  Enable-Mods @('DrunkenTwinForms',$verification)
  $worldDir=Join-Path $sandbox 'Worlds'
  New-Item -ItemType Directory -Path $worldDir -Force | Out-Null
  $testWorld=Join-Path $worldDir 'DustArena.wld'
  Copy-Item -LiteralPath $World -Destination $testWorld -Force
  $probe=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$probe.Start()
  $port=$probe.LocalEndpoint.Port;$probe.Stop()
  try{
   [IO.File]::Delete($verifyLogPath)
   Start-Loader 'verify' @('-world',$testWorld,'-port',"$port",'-ip','127.0.0.1','-maxplayers','2','-noupnp') -server
   $report=Get-Content -LiteralPath $verifyLogPath -Raw
   foreach($marker in @('ZUN_CHECK ALL PASSED','DUST_CHECK ALL PASSED','SIX_SCHOOLS_CHECK ALL PASSED','TEST_ITEMS_CHECK ALL PASSED','HEAVY_LANDING_CHECK ALL PASSED','PAIRED_SCHOOLS_CHECK ALL PASSED','PREPARATION_CHECK ALL PASSED','RIME_RECIPE_CHECK ALL PASSED')){
    if(!$report.Contains($marker)){throw "$marker missing. See $logDir"}
   }
   if($report -match '\[(?:[^\]]*/)?(?:ERROR|FATAL)\]'){throw "Engine error during verification. See $logDir"}
   if((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $testedHash){throw 'The mod package changed during verification'}
   $testedHash.ToLowerInvariant() | Set-Content -LiteralPath $verifiedHashPath -Encoding ascii
   $report -split '\r?\n' | Where-Object {$_ -match '(?:DUST|ZUN|SIX_SCHOOLS|TEST_ITEMS|HEAVY_LANDING|PAIRED_SCHOOLS|PREPARATION|RIME_RECIPE)_CHECK' } | ForEach-Object { Write-Host $_.Trim() }
  }finally{Enable-Mods @('DrunkenTwinForms')}
 }
 Write-Output $package
}finally{$buildLock.Dispose()}
