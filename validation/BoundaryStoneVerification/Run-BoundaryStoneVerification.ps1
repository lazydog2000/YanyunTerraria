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
$fixture = Join-Path $PSScriptRoot '../fixtures/TestArena.wld'
$runDirectory = Join-Path $SandboxDirectory (Get-Date -Format 'yyyyMMdd-HHmmss-fff')
$sandbox = (New-Item -ItemType Directory -Path $runDirectory).FullName
$mods = Join-Path $sandbox 'Mods'
$worlds = Join-Path $sandbox 'Worlds'
$temp = Join-Path $sandbox 'temp'
$workshop = Join-Path $sandbox 'workshop'
New-Item -ItemType Directory -Path $mods,$worlds,$temp,$workshop | Out-Null
Copy-Item -LiteralPath $package -Destination (Join-Path $mods 'DrunkenTwinForms.tmod')
$hash = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash

function Run-Loader {
    param(
        [string]$Name,
        [string[]]$Arguments,
        [string]$Scenario,
        [switch]$Save
    )
    $info = [Diagnostics.ProcessStartInfo]::new($runner)
    $info.WorkingDirectory = $runtime
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.Environment['TEMP'] = $temp
    $info.Environment['TMP'] = $temp
    $info.Environment['PHOB24_SCENARIO'] = $Scenario
    $info.Environment['PHOB24_SAVE'] = $(if ($Save) { '1' } else { '0' })
    foreach ($arg in @('tModLoader.dll', '-tmlsavedirectory', $sandbox, '-steamworkshopfolder', $workshop) + $Arguments) {
        $info.ArgumentList.Add($arg)
    }
    if ($Scenario) {
        $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
        $listener.Start()
        $port = $listener.LocalEndpoint.Port
        $listener.Stop()
        foreach ($arg in @('-server', '-ip', '127.0.0.1', '-port', "$port", '-maxplayers', '2', '-noupnp', '-nosteam')) {
            $info.ArgumentList.Add($arg)
        }
    }

    $lines = [Collections.Generic.List[string]]::new()
    $process = [Diagnostics.Process]::Start($info)
    $stderr = $process.StandardError.ReadToEndAsync()
    $pending = $process.StandardOutput.ReadLineAsync()
    $limit = [DateTime]::UtcNow.AddMinutes(3)
    $started = $false
    $stoppedAfterProbe = $false
    try {
        while ([DateTime]::UtcNow -lt $limit) {
            if (!$pending.Wait(250)) { continue }
            $line = $pending.GetAwaiter().GetResult()
            if ($null -eq $line) { break }
            $lines.Add($line)
            if ($Scenario -and !$started -and $line -match 'Server started') {
                $connection = [Net.Sockets.TcpClient]::new()
                try {
                    $connection.Connect('127.0.0.1', $port)
                    $started = $connection.Connected
                } finally {
                    $connection.Dispose()
                }
                $process.StandardInput.WriteLine('exit-nosave')
                $process.StandardInput.Flush()
                $limit = [DateTime]::UtcNow.AddSeconds(4)
            }
            if ($line -match 'BOUNDARY_STONE_CHECK FAIL|A server.log file containing error') { break }
            $pending = $process.StandardOutput.ReadLineAsync()
        }
        if (!$process.WaitForExit(2000)) {
            if (!$started) { throw "$Name did not reach readiness. See $sandbox." }
            $process.Kill($true)
            $process.WaitForExit()
            $stoppedAfterProbe = $true
        }
        if (($process.ExitCode -ne 0 -and !$stoppedAfterProbe) -or ($Scenario -and !$started)) {
            throw "$Name failed with exit code $($process.ExitCode)."
        }
    } finally {
        if (!$process.HasExited) {
            $process.Kill($true)
            $process.WaitForExit()
        }
        $lines | Set-Content -LiteralPath (Join-Path $sandbox "$Name.stdout.log") -Encoding utf8NoBOM
        $stderr.GetAwaiter().GetResult() | Set-Content -LiteralPath (Join-Path $sandbox "$Name.stderr.log") -Encoding utf8NoBOM
        $process.Dispose()
        if ($Scenario) {
            Copy-Item -LiteralPath (Join-Path $runtime 'tModLoader-Logs/server.log') -Destination (Join-Path $sandbox "$Name.engine.log")
        }
    }
    if ($Scenario) {
        $report = Get-Content -LiteralPath (Join-Path $sandbox "$Name.engine.log") -Raw
        if ($report -notmatch "BOUNDARY_STONE_CHECK PASS $Scenario" -or $report -match '\[(?:[^\]]*/)?(?:ERROR|FATAL)\]') {
            throw "$Name did not pass. See $sandbox."
        }
        if ($Save -and $report -notmatch 'BOUNDARY_STONE_CHECK world save completed') {
            throw "$Name did not finish saving. See $sandbox."
        }
        $report -split '\r?\n' | Where-Object { $_ -match 'BOUNDARY_STONE_CHECK|Boundary stone generated' } | Write-Host
    }
}

Write-Host "PHOB-24 logs and worlds at $sandbox"
Write-Host "Examining SHA-256 $hash"
Run-Loader -Name build-probe -Arguments @('-build', $PSScriptRoot)
'["DrunkenTwinForms","BoundaryStoneVerification"]' | Set-Content -LiteralPath (Join-Path $mods 'enabled.json') -Encoding utf8NoBOM

$oldWorld = Join-Path $worlds 'ExistingWorld.wld'
Copy-Item -LiteralPath $fixture -Destination $oldWorld
Run-Loader -Name old-world -Arguments @('-world', $oldWorld) -Scenario old -Save
if (!(Test-Path -LiteralPath (Join-Path $worlds 'ExistingWorld.twld'))) {
    throw 'The dedicated server did not save modded world data.'
}
Run-Loader -Name reload-world -Arguments @('-world', $oldWorld) -Scenario reload -Save
Run-Loader -Name second-reload -Arguments @('-world', $oldWorld) -Scenario reload

foreach ($seed in '1675012198','942187') {
    $generatedWorld = Join-Path $worlds "Generated-$seed.wld"
    Run-Loader -Name "new-world-$seed" -Arguments @('-world', $generatedWorld, '-autocreate', '1',
        '-worldname', "Generated-$seed", '-seed', $seed) -Scenario generated
}

if ((Get-FileHash -LiteralPath (Join-Path $mods 'DrunkenTwinForms.tmod') -Algorithm SHA256).Hash -ne $hash) {
    throw 'The probe package changed while the server was running.'
}
