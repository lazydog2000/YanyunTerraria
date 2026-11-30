[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$TmlDirectory,
    [Parameter(Mandatory)][string]$SandboxDirectory,
    [Parameter(Mandatory)][string]$VerifiedPackage
)

$ErrorActionPreference = 'Stop'
$runtime = (Get-Item -LiteralPath $TmlDirectory).FullName
$runner = Join-Path $runtime 'dotnet/dotnet.exe'
$package = (Get-Item -LiteralPath $VerifiedPackage).FullName
$hash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash
$sandbox = (New-Item -ItemType Directory -Force -Path (
    Join-Path $SandboxDirectory (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))).FullName
$mods = Join-Path $sandbox 'Mods'
$temp = Join-Path $sandbox 'temp'
$workshop = Join-Path $sandbox 'workshop'
$players = Join-Path $sandbox 'Players'
New-Item -ItemType Directory -Path $mods,$temp,$workshop,$players | Out-Null
$stagedPackage = Join-Path $mods 'DrunkenTwinForms.tmod'
Copy-Item -LiteralPath $package -Destination $stagedPackage

function Invoke-Loader([string]$Label, [string[]]$Arguments, [switch]$Server) {
    $info = [Diagnostics.ProcessStartInfo]::new($runner)
    $info.WorkingDirectory = $runtime
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.Environment['TEMP'] = $temp
    $info.Environment['TMP'] = $temp
    $info.Environment['PHOB28_PLAYERS'] = $players
    foreach ($arg in @('tModLoader.dll','-tmlsavedirectory',$sandbox,'-steamworkshopfolder',$workshop) + $Arguments) {
        $info.ArgumentList.Add($arg)
    }

    $lines = [Collections.Generic.List[string]]::new()
    $process = [Diagnostics.Process]::Start($info)
    $stderr = $process.StandardError.ReadToEndAsync()
    $deadline = [DateTime]::UtcNow.AddMinutes(2)
    $ready = $false
    try {
        $line = $process.StandardOutput.ReadLineAsync()
        while ([DateTime]::UtcNow -lt $deadline) {
            if (!$line.Wait(250)) { continue }
            $value = $line.GetAwaiter().GetResult()
            if ($null -eq $value) { break }
            $lines.Add($value)
            if ($value -match 'MEDICINE_BOX_CHECK FAIL|A server.log file containing error') { break }
            if ($Server -and !$ready -and $value -match 'Server started') {
                $ready = $true
                $process.StandardInput.WriteLine('exit-nosave')
                $process.StandardInput.Flush()
                $deadline = [DateTime]::UtcNow.AddSeconds(4)
            }
            $line = $process.StandardOutput.ReadLineAsync()
        }
        $exited = $process.WaitForExit(2000)
        if ((!$exited -and !$ready) -or ($exited -and $process.ExitCode -ne 0) -or ($Server -and !$ready)) {
            $lines | Select-Object -Last 18 | Write-Host
            throw "$Label failed. See $sandbox"
        }
    } finally {
        if (!$process.HasExited) {
            $process.Kill($true)
            $process.WaitForExit()
        }
        $lines | Set-Content -LiteralPath (Join-Path $sandbox "$Label.stdout.log") -Encoding utf8NoBOM
        $stderr.GetAwaiter().GetResult() | Set-Content -LiteralPath (Join-Path $sandbox "$Label.stderr.log") -Encoding utf8NoBOM
        $process.Dispose()
        if ($Server) {
            Copy-Item -LiteralPath (Join-Path $runtime 'tModLoader-Logs/server.log') -Destination (Join-Path $sandbox "$Label.engine.log")
        }
    }
}

Write-Host "Medicine box probe at $sandbox"
Write-Host "Examining SHA-256 $hash"
Invoke-Loader -Label build-probe -Arguments @('-build',$PSScriptRoot)
'["DrunkenTwinForms","MedicineBoxVerification"]' | Set-Content -LiteralPath (Join-Path $mods 'enabled.json') -Encoding utf8NoBOM

$world = Join-Path $sandbox 'MedicineBox.wld'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../fixtures/TestArena.wld') -Destination $world
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0)
$listener.Start()
$port = $listener.LocalEndpoint.Port
$listener.Stop()
Invoke-Loader -Label verify -Arguments @('-server','-world',$world,'-ip','127.0.0.1','-port',"$port",'-noupnp','-nosteam') -Server
$log = Get-Content -LiteralPath (Join-Path $sandbox 'verify.engine.log') -Raw
if ($log -notmatch 'MEDICINE_BOX_CHECK ALL PASSED' -or $log -match '\[(?:[^\]]*/)?(?:ERROR|FATAL)\]') {
    throw "Medicine box verification did not pass. See $sandbox"
}
if ((Get-FileHash -LiteralPath $stagedPackage -Algorithm SHA256).Hash -ne $hash) {
    throw 'The package changed during the probe.'
}
$log -split '\r?\n' | Where-Object { $_ -match 'MEDICINE_BOX_CHECK' } | Write-Host
