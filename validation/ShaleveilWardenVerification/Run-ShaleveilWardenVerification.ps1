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
$worlds = Join-Path $sandbox 'Worlds'
New-Item -ItemType Directory -Path $mods,$temp,$workshop,$worlds | Out-Null
Copy-Item -LiteralPath $package -Destination (Join-Path $mods 'DrunkenTwinForms.tmod')
$world = Join-Path $worlds 'ShaleveilWarden.wld'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../fixtures/TestArena.wld') -Destination $world

function Invoke-Loader([string]$Name, [string[]]$Arguments, [switch]$Server) {
    $info = [Diagnostics.ProcessStartInfo]::new($runner)
    $info.WorkingDirectory = $runtime
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.Environment['TEMP'] = $temp
    $info.Environment['TMP'] = $temp
    foreach ($arg in @('tModLoader.dll', '-tmlsavedirectory', $sandbox, '-steamworkshopfolder', $workshop) + $Arguments) {
        $info.ArgumentList.Add($arg)
    }
    if ($Server) {
        $info.Environment['PHOB49_SCENARIO'] = $Name
        $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
        $listener.Start()
        $port = $listener.LocalEndpoint.Port
        $listener.Stop()
        foreach ($arg in @('-server', '-world', $world, '-ip', '127.0.0.1', '-port', "$port",
            '-maxplayers', '3', '-noupnp', '-nosteam')) {
            $info.ArgumentList.Add($arg)
        }
    }

    $lines = [Collections.Generic.List[string]]::new()
    $process = [Diagnostics.Process]::Start($info)
    $stderr = $process.StandardError.ReadToEndAsync()
    $pending = $process.StandardOutput.ReadLineAsync()
    $limit = [DateTime]::UtcNow.AddMinutes(2)
    $started = $false
    try {
        while ([DateTime]::UtcNow -lt $limit) {
            if (!$pending.Wait(250)) { continue }
            $line = $pending.GetAwaiter().GetResult()
            if ($null -eq $line) { break }
            $lines.Add($line)
            if ($Server -and !$started -and $line -match 'Server started') {
                $probe = [Net.Sockets.TcpClient]::new()
                try {
                    $probe.Connect('127.0.0.1', $port)
                    $started = $probe.Connected
                } finally {
                    $probe.Dispose()
                }
                $process.StandardInput.WriteLine('exit-nosave')
                $process.StandardInput.Flush()
                $limit = [DateTime]::UtcNow.AddSeconds(8)
            }
            if ($line -match 'SHALEVEIL_CHECK FAIL|A server.log file containing error') {
                throw "$Name failed. See $sandbox. $line"
            }
            $pending = $process.StandardOutput.ReadLineAsync()
        }
        if (!$process.WaitForExit(1000) -and !$started) {
            throw "$Name did not finish. See $sandbox."
        }
        if (!$process.HasExited) {
            $process.Kill($true)
            $process.WaitForExit()
        } elseif ($process.ExitCode -ne 0) {
            throw "$Name failed with exit code $($process.ExitCode). See $sandbox."
        }
        if ($Server -and !$started) {
            throw "$Name did not reach server readiness. See $sandbox."
        }
    } finally {
        if (!$process.HasExited) {
            $process.Kill($true)
            $process.WaitForExit()
        }
        $lines | Set-Content -LiteralPath (Join-Path $sandbox "$Name.stdout.log") -Encoding utf8NoBOM
        $stderr.GetAwaiter().GetResult() | Set-Content -LiteralPath (Join-Path $sandbox "$Name.stderr.log") -Encoding utf8NoBOM
        $process.Dispose()
        if ($Server) {
            Copy-Item -LiteralPath (Join-Path $runtime 'tModLoader-Logs/server.log') -Destination (Join-Path $sandbox "$Name.engine.log")
        }
    }
    if ($Server) {
        $report = Get-Content -LiteralPath (Join-Path $sandbox "$Name.engine.log") -Raw
        if ($report -notmatch "SHALEVEIL_CHECK PASS $Name" -or $report -match '\[(?:[^\]]*/)?(?:ERROR|FATAL)\]') {
            throw "$Name did not pass. See $sandbox."
        }
        $report -split '\r?\n' | Where-Object { $_ -match 'SHALEVEIL_CHECK' } | Write-Host
    }
}

Write-Host "PHOB-49 package SHA-256 $hash"
Write-Host "PHOB-49 sandbox $sandbox"
$probeSource = (New-Item -ItemType Directory -Force -Path (Join-Path $sandbox 'probe-source/ShaleveilWardenVerification')).FullName
foreach ($file in 'build.txt','ShaleveilWardenVerificationSystem.cs') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $probeSource
}
Invoke-Loader -Name build-probe -Arguments @('-build', $probeSource)
'["DrunkenTwinForms","ShaleveilWardenVerification"]' | Set-Content -LiteralPath (Join-Path $mods 'enabled.json') -Encoding utf8NoBOM
Invoke-Loader -Name fight -Arguments @() -Server
if (!(Test-Path -LiteralPath (Join-Path $worlds 'ShaleveilWarden.twld'))) {
    throw 'The fight did not create a modded world save.'
}
Invoke-Loader -Name reload -Arguments @() -Server
if ((Get-FileHash -LiteralPath (Join-Path $mods 'DrunkenTwinForms.tmod') -Algorithm SHA256).Hash.ToLowerInvariant() -ne $hash) {
    throw 'The probe package changed while the server was running.'
}
