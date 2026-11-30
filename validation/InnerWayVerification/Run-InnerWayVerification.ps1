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
$hash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
$sandbox = (New-Item -ItemType Directory -Force -Path (Join-Path $SandboxDirectory (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))).FullName
$mods = Join-Path $sandbox 'Mods'
$temp = Join-Path $sandbox 'temp'
$workshop = Join-Path $sandbox 'workshop'
$world = Join-Path $sandbox 'Worlds/TestArena.wld'
New-Item -ItemType Directory -Path $mods,$temp,$workshop,(Split-Path $world) | Out-Null
$stagedPackage = Join-Path $mods 'DrunkenTwinForms.tmod'
Copy-Item -LiteralPath $package -Destination $stagedPackage
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../fixtures/TestArena.wld') -Destination $world

function Invoke-Loader([string]$Name, [string[]]$Arguments, [switch]$DedicatedServer) {
    $info = [Diagnostics.ProcessStartInfo]::new($runner)
    $info.WorkingDirectory = $runtime
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.Environment['TEMP'] = $temp
    $info.Environment['TMP'] = $temp
    if ($DedicatedServer) {
        $info.Environment['PHOB40_INNER_WAYS'] = '1'
    }
    foreach ($argument in @('tModLoader.dll', '-tmlsavedirectory', $sandbox, '-steamworkshopfolder', $workshop) + $Arguments) {
        $info.ArgumentList.Add($argument)
    }

    $lines = [Collections.Generic.List[string]]::new()
    $process = [Diagnostics.Process]::Start($info)
    $stderr = $process.StandardError.ReadToEndAsync()
    $pending = $process.StandardOutput.ReadLineAsync()
    $deadline = [DateTime]::UtcNow.AddSeconds(60)
    $listening = $false
    $engineFailed = $false
    try {
        while ([DateTime]::UtcNow -lt $deadline) {
            if (!$pending.Wait(200)) { continue }
            $line = $pending.GetAwaiter().GetResult()
            if ($null -eq $line) { break }
            $lines.Add($line)
            if ($DedicatedServer -and !$listening -and $line -match 'Server started') {
                $probe = [Net.Sockets.TcpClient]::new()
                try {
                    $probe.Connect('127.0.0.1', $port)
                    $listening = $probe.Connected
                } finally {
                    $probe.Dispose()
                }
                $process.StandardInput.WriteLine('exit-nosave')
                $process.StandardInput.Flush()
                $deadline = [DateTime]::UtcNow.AddSeconds(4)
            }
            if ($line -match 'INNER_WAY_CHECK FAIL|A server.log file containing error') {
                $engineFailed = $true
                break
            }
            $pending = $process.StandardOutput.ReadLineAsync()
        }
        $exited = $process.WaitForExit(2000)
        if ($engineFailed -or ($exited -and $process.ExitCode -ne 0) -or
            ($DedicatedServer -and !$listening) -or (!$exited -and !$listening)) {
            throw "$Name failed. See $sandbox."
        }
    } finally {
        if (!$process.HasExited) {
            $process.Kill($true)
            $process.WaitForExit()
        }
        $lines | Set-Content -LiteralPath (Join-Path $sandbox "$Name.stdout.log") -Encoding utf8NoBOM
        $stderr.GetAwaiter().GetResult() | Set-Content -LiteralPath (Join-Path $sandbox "$Name.stderr.log") -Encoding utf8NoBOM
        $process.Dispose()
        $engineLog = Join-Path $runtime 'tModLoader-Logs/server.log'
        if ($DedicatedServer -and (Test-Path -LiteralPath $engineLog)) {
            Copy-Item -LiteralPath $engineLog -Destination (Join-Path $sandbox "$Name.engine.log")
        }
    }
}

$probeSource = (New-Item -ItemType Directory -Path (Join-Path $sandbox 'probe/InnerWayVerification')).FullName
foreach ($file in 'build.txt','InnerWayVerificationSystem.cs') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $probeSource
}
'["DrunkenTwinForms"]' | Set-Content -LiteralPath (Join-Path $mods 'enabled.json') -Encoding utf8NoBOM
Invoke-Loader -Name build-probe -Arguments @('-build', $probeSource)
'["DrunkenTwinForms","InnerWayVerification"]' | Set-Content -LiteralPath (Join-Path $mods 'enabled.json') -Encoding utf8NoBOM
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$listener.Start()
$port = $listener.LocalEndpoint.Port
$listener.Stop()
Invoke-Loader -Name verify -DedicatedServer -Arguments @('-server', '-world', $world, '-ip', '127.0.0.1',
    '-port', "$port", '-maxplayers', '2', '-noupnp', '-nosteam')

$report = Get-Content -LiteralPath (Join-Path $sandbox 'verify.engine.log') -Raw
if (!$report.Contains('INNER_WAY_CHECK ALL PASSED') -or $report -match '\[(?:[^\]]*/)?(?:ERROR|FATAL)\]') {
    throw "Inner-way verification failed. See $sandbox."
}
if ((Get-FileHash -LiteralPath $stagedPackage -Algorithm SHA256).Hash.ToLowerInvariant() -ne $hash) {
    throw 'The verified package changed during the probe.'
}
Write-Host "Package SHA-256 $hash"
$report -split '\r?\n' | Where-Object { $_ -match 'INNER_WAY_CHECK' } | Write-Host
Write-Output $sandbox
