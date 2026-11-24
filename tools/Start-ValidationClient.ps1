[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$SandboxDirectory,
    [string]$TmlDirectory
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
if (!$TmlDirectory) {
    $TmlDirectory = if ($env:TML_PATH) { $env:TML_PATH } else { Join-Path $project '.local/tModLoader' }
}

$runtime = (Get-Item -LiteralPath $TmlDirectory).FullName
$runner = Join-Path $runtime 'dotnet/dotnet.exe'
if (!(Test-Path -LiteralPath $runner -PathType Leaf)) {
    $runner = (Get-Command dotnet -ErrorAction Stop).Source
}

$sandbox = [IO.Path]::GetFullPath($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($SandboxDirectory))
$localRoot = [IO.Path]::GetFullPath((Join-Path $project '.local'))
$localRootWithSeparator = $localRoot + [IO.Path]::DirectorySeparatorChar
if (!$sandbox.StartsWith($localRootWithSeparator, [StringComparison]::OrdinalIgnoreCase)) {
    throw "SandboxDirectory must be a task-specific directory under $localRoot"
}
if (!(Test-Path -LiteralPath $localRoot)) {
    New-Item -ItemType Directory -Path $localRoot | Out-Null
}
$localRootItem = Get-Item -LiteralPath $localRoot -Force -ErrorAction Stop
if (!$localRootItem.PSIsContainer -or ($localRootItem.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
    throw "The project .local directory must be a real directory: $localRoot"
}

$relativeSandbox = [IO.Path]::GetRelativePath($localRoot, $sandbox)
$sandboxCursor = $localRoot
foreach ($part in ($relativeSandbox -split '[\\/]')) {
    if (!$part) { continue }
    $sandboxCursor = Join-Path $sandboxCursor $part
    if (Test-Path -LiteralPath $sandboxCursor) {
        $directoryItem = Get-Item -LiteralPath $sandboxCursor -Force
        if (!$directoryItem.PSIsContainer -or ($directoryItem.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "SandboxDirectory must not contain a file or link: $sandboxCursor"
        }
    }
}

$temp = Join-Path $sandbox 'temp'
$workshop = Join-Path $sandbox 'workshop'
foreach ($directory in @($sandbox, $temp, $workshop)) {
    $directoryItem = Get-Item -LiteralPath $directory -Force -ErrorAction SilentlyContinue
    if ($directoryItem -and (!$directoryItem.PSIsContainer -or ($directoryItem.Attributes -band [IO.FileAttributes]::ReparsePoint))) {
        throw "Validation directories must not be links: $directory"
    }
}
New-Item -ItemType Directory -Force -Path $sandbox, $temp, $workshop | Out-Null
foreach ($directory in @($sandbox, $temp, $workshop)) {
    $directoryItem = Get-Item -LiteralPath $directory -Force
    if (!$directoryItem.PSIsContainer -or ($directoryItem.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Validation directories must not be links: $directory"
    }
}

$configPath = Join-Path $sandbox 'config.json'
$configItem = Get-Item -LiteralPath $configPath -Force -ErrorAction SilentlyContinue
if ($configItem) {
    if ($configItem.PSIsContainer -or ($configItem.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "The validation config must be a regular file: $configPath"
    }
    $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json -AsHashtable -ErrorAction Stop
    if ($config -isnot [System.Collections.IDictionary]) {
        throw "The validation config must contain a JSON object: $configPath"
    }
} else {
    $config = [ordered]@{}
}
$config['VolumeSound'] = 0.0
$config['VolumeAmbient'] = 0.0
$config['VolumeMusic'] = 0.0
$configTempPath = Join-Path $sandbox ('.config.json.' + [guid]::NewGuid().ToString('N') + '.tmp')
try {
    ConvertTo-Json -InputObject $config -Depth 100 | Set-Content -LiteralPath $configTempPath -Encoding utf8NoBOM
    $configItem = Get-Item -LiteralPath $configPath -Force -ErrorAction SilentlyContinue
    if ($configItem -and ($configItem.PSIsContainer -or ($configItem.Attributes -band [IO.FileAttributes]::ReparsePoint))) {
        throw "The validation config must be a regular file: $configPath"
    }
    [IO.File]::Move($configTempPath, $configPath, $true)
} finally {
    if (Test-Path -LiteralPath $configTempPath) {
        Remove-Item -LiteralPath $configTempPath -Force
    }
}

$startInfo = [Diagnostics.ProcessStartInfo]::new($runner)
$startInfo.WorkingDirectory = $runtime
$startInfo.UseShellExecute = $false
$startInfo.CreateNoWindow = $true
$startInfo.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$startInfo.Environment['TEMP'] = $temp
$startInfo.Environment['TMP'] = $temp
$startInfo.Environment['SDL_AUDIODRIVER'] = 'dummy'
$startInfo.Environment['SDL_AUDIO_DRIVER'] = 'dummy'
$startInfo.Environment['SteamAppId'] = '1281930'
$startInfo.Environment['SteamGameId'] = '1281930'

foreach ($argument in @(
    'tModLoader.dll',
    '-tmlsavedirectory', $sandbox,
    '-steamworkshopfolder', $workshop
)) {
    $startInfo.ArgumentList.Add($argument)
}

$clientProcess = [Diagnostics.Process]::Start($startInfo)
return $clientProcess
