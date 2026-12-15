# Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only
#
# Provisions a native Klacks installation on Windows: PostgreSQL cluster, secrets, configuration file, version layout
# and the three services (KlacksPostgres, Klacks, KlacksUpdater) plus, when the bundle ships it, the speech recognition
# service KlacksStt (registered Disabled; the updater enables and starts it when the user installs the Parakeet engine).
# Re-running it is safe: existing secrets, the database cluster and installed versions are kept, and a half-configured
# KlacksStt registration is completed (same steps and values as the updater's WindowsSttServiceRegistrar).
# Architecture: the package architecture is the PE machine of app\Klacks.Api.exe in the bundle (x64 or arm64). Before
# anything is changed, Assert-SupportedWindows refuses an arm64 package on a PC without an ARM64 processor (an x64 package
# still runs on Windows on ARM through emulation), and an existing installation whose current\app\Klacks.Api.exe has
# another machine stops the run: switching architectures is a new installation, never an install over the old one.
# The Visual C++ runtime check and vc_redist follow the package architecture.
# The Inno Setup installer only copies the payload and calls this script elevated; everything up to the service
# registration can be run without administrator rights via -NoServices, which starts PostgreSQL and the API as plain
# processes instead (development and CI smoke tests).
#
# Windows PowerShell 5.1 compatible on purpose: it is the only PowerShell every Windows 10/11 machine has.
#
# Layout:  <ProgramRoot>\versions\<x.y.z>\{app,ui,updater,stt}   <ProgramRoot>\current -> junction   <ProgramRoot>\pgsql
#          <DataRoot>\pgdata  <DataRoot>\config\klacks.native.json  <DataRoot>\backups  <DataRoot>\logs
#          <DataRoot>\stt-models
#          (+ API data)
#          After an engine upgrade by the updater the database runs from versioned folders (<ProgramRoot>\pgsql-<major>,
#          <DataRoot>\pgdata-<major>) named in <DataRoot>\config\postgres-engine.json; every PostgreSQL path below goes
#          through Resolve-PostgresEngineLayout, which falls back to pgsql/pgdata while that pointer file is missing.

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$BundleZip,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$PostgresDirectory,
    [string]$ProgramRoot = (Join-Path $env:ProgramFiles 'Klacks'),
    [string]$DataRoot = (Join-Path $env:ProgramData 'Klacks'),
    [int]$HttpPort = 5180,
    [int]$PostgresPort = 5439,
    [string]$Region = '',
    [string]$UpdatePublicKeyPath = '',
    [string]$UpdateManifestBaseUrl = 'https://github.com/HeribertG/Klacks.Api/releases/latest/download',
    [string]$MarketplaceUrl = 'https://klacks-software.ch/store',
    [string]$VcRedistPath = '',
    [int]$HealthTimeoutSeconds = 1800,
    [switch]$AllowUnsignedUpdates,
    [switch]$NoServices
)

$ErrorActionPreference = 'Stop'

$ApiServiceName = 'Klacks'
$UpdaterServiceName = 'KlacksUpdater'
$SttServiceName = 'KlacksStt'
# Loopback port of the local speech recognition service; must equal the SttBaseUrl the updater writes into the provider
# row (SttServiceRegistration.Port in the updater).
$SttPort = 5091
$SttThreads = 2
$SttModelDirectoryName = 'stt-models'
$PostgresServiceName = 'KlacksPostgres'
# A new cluster takes the first free port from -PostgresPort upwards; an existing cluster keeps the port in its postgresql.conf.
$PostgresPortSearchCount = 100
# Windows event log sources of the API and the updater (their ApplicationName). Registered at install time, while
# elevated, so the services never have to create them on their first log write.
$EventLogSources = @('Klacks.Api', 'Klacks.Updater')
$EventLogName = 'Application'
$PostgresSuperUser = 'klacks'
$DatabaseName = 'Klacks'
$ConfigFileName = 'klacks.native.json'
# Pointer to the active PostgreSQL engine, written by the updater when an engine upgrade commits (schema below).
$EngineLayoutFileName = 'postgres-engine.json'
$EngineLayoutSchemaVersion = 1
$LegacyPostgresDirectoryName = 'pgsql'
$LegacyDataDirectoryName = 'pgdata'
# Last status line when Klacks answered its health check; Setup.exe reads it to tell "ready" from "still starting".
$ReadyMarker = 'READY'
$SecretsFileName = 'secrets.json'
$LocalSystemSid = 'S-1-5-18'
$AdministratorsSid = 'S-1-5-32-544'
# pg_ctl register without -U runs the service as LocalSystem, so the account is always passed; it owns the PostgreSQL data.
$NetworkServiceSid = 'S-1-5-20'
$NetworkServiceAccount = 'NT AUTHORITY\NetworkService'
$AuthenticatedUsersSid = 'S-1-5-11'
# Host filtering against DNS rebinding: the browser only ever reaches the PC itself (LAN access is Phase 6b).
$AllowedHosts = 'localhost;127.0.0.1'
# Same as the Docker image: the database never follows the PC's zone, the company zone lives in Klacks.
$PostgresTimeZone = 'UTC'
# vc_redist.<arch> registers itself below these keys (subkey x64 or arm64); depending on the installer version under the
# 64-bit or the WOW6432Node view.
$VcRuntimeKeyRoots = @(
    'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\VisualStudio\14.0\VC\Runtimes')
# PE machine of a package (app\Klacks.Api.exe) -> architecture name; Win32_Processor.Architecture values of the PC.
$PackageArchitectures = @{ 0x8664 = 'x64'; 0xAA64 = 'arm64' }
$ProcessorArchitectureArm64 = 12
$ApiExecutableEntry = 'app/Klacks.Api.exe'
$PeHeaderBytes = 4096
# 1638: a newer version is already installed; 3010: installed, a restart is pending.
$VcRedistSuccessCodes = @(0, 1638, 3010)

# KLACKS_STATUS_FILE is set by the Setup.exe wrapper: it shows the last line on its progress page.
function Write-Status($message) {
    # Best effort: the wizard or a virus scanner may hold the file for a moment, and a lost line must never abort the install.
    if ($env:KLACKS_STATUS_FILE) { try { Add-Content -Path $env:KLACKS_STATUS_FILE -Value $message -Encoding Ascii } catch { } }
}

function Write-Step($message) {
    Write-Host "==> $message" -ForegroundColor Cyan
    Write-Status $message
}

function New-Secret([int]$bytes = 48) {
    $buffer = New-Object byte[] $bytes
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($buffer)
    return [Convert]::ToBase64String($buffer)
}

function New-DatabasePassword {
    return (New-Secret 32).Replace('+', 'A').Replace('/', 'B').Replace('=', '')
}

function New-DataProtectionCertificate($password) {
    $rsa = [System.Security.Cryptography.RSA]::Create(2048)
    $request = New-Object System.Security.Cryptography.X509Certificates.CertificateRequest(
        'CN=Klacks DataProtection', $rsa,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256,
        [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $certificate = $request.CreateSelfSigned([DateTimeOffset]::UtcNow.AddDays(-1), [DateTimeOffset]::UtcNow.AddYears(10))
    $pfx = $certificate.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx, $password)
    return [Convert]::ToBase64String($pfx)
}

function Set-DirectoryAccess($path, [string[]]$fullControlSids, [string[]]$readSids = @(), [string[]]$modifySids = @()) {
    # Replaces the inherited rights (C:\ProgramData grants every user read and create) with an explicit list.
    # Well-known SIDs, because account names are localised (e.g. VORDEFINIERT\Administratoren on German Windows).
    $acl = New-Object System.Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true, $false)
    $entries = @(
        @{ Sids = $fullControlSids; Rights = 'FullControl' },
        @{ Sids = $readSids; Rights = 'ReadAndExecute' },
        @{ Sids = $modifySids; Rights = 'Modify' })
    foreach ($entry in $entries) {
        foreach ($sid in $entry.Sids) {
            $identity = New-Object System.Security.Principal.SecurityIdentifier($sid)
            $rule = New-Object System.Security.AccessControl.FileSystemAccessRule(
                $identity, $entry.Rights, 'ContainerInherit,ObjectInherit', 'None', 'Allow')
            $acl.AddAccessRule($rule)
        }
    }
    Set-Acl -Path $path -AclObject $acl
}

function Protect-Directory($path) {
    # SYSTEM and Administrators only: Klacks and the updater run as LocalSystem; secrets, backups, documents and
    # import drop folders must not be readable or writable for other users of the PC.
    Set-DirectoryAccess $path @($LocalSystemSid, $AdministratorsSid)
}

function Invoke-Native($file, [string[]]$arguments) {
    & $file @arguments
    if ($LASTEXITCODE -ne 0) { throw "'$file $($arguments -join ' ')' exited with $LASTEXITCODE." }
}

function Get-ServiceSid([string]$serviceName) {
    # The per-service SID Windows derives from the name (S-1-5-80 plus the five little-endian DWORDs of the SHA-1 of
    # the upper-cased UTF-16 name); same computation as ServiceSid in the updater, so no account lookup is needed.
    $sha1 = [System.Security.Cryptography.SHA1]::Create()
    $hash = $sha1.ComputeHash([System.Text.Encoding]::Unicode.GetBytes($serviceName.ToUpperInvariant()))
    $subAuthorities = for ($i = 0; $i -lt 5; $i++) { [BitConverter]::ToUInt32($hash, $i * 4) }
    return 'S-1-5-80-' + ($subAuthorities -join '-')
}

# Brings KlacksStt to the registered state, whatever a previous run left behind. Mirrors the updater's
# WindowsSttServiceRegistrar: the service is created (Disabled) only when it is missing, every other step is
# idempotent, and the Environment value is written last as the "fully registered" marker. The start type of an
# existing service is left alone: the updater switches it to Automatic once the Parakeet engine is installed.
function Register-SttService($serviceName, $executable, $dataRoot) {
    $modelDirectory = Join-Path $dataRoot $SttModelDirectoryName
    $sttEnvironment = @(
        "ASPNETCORE_URLS=http://localhost:$SttPort", "Stt__ModelDirectory=$modelDirectory",
        "Stt__NumThreads=$SttThreads", "AllowedHosts=$AllowedHosts",
        'ASPNETCORE_ENVIRONMENT=Production', 'DOTNET_ENVIRONMENT=Production')
    New-Item -ItemType Directory -Force -Path $modelDirectory | Out-Null
    if (-not (Get-Service -Name $serviceName -ErrorAction SilentlyContinue)) {
        Write-Step "Registering service $serviceName (disabled)"
        New-Service -Name $serviceName -BinaryPathName "`"$executable`"" -DisplayName 'Klacks Speech Recognition' `
            -StartupType Disabled | Out-Null
    }
    else {
        Write-Step "Completing the registration of service $serviceName"
    }
    Invoke-Native 'sc.exe' @('sidtype', $serviceName, 'unrestricted') | Out-Null
    Invoke-Native 'sc.exe' @('config', $serviceName, 'obj=', "NT SERVICE\$serviceName") | Out-Null
    Invoke-Native 'sc.exe' @('failure', $serviceName, 'reset=', '86400',
        'actions=', 'restart/60000/restart/60000/restart/300000') | Out-Null
    Invoke-Native 'sc.exe' @('failureflag', $serviceName, '1') | Out-Null
    # Model downloads land here as the service account; nobody else on the PC may read or change the models.
    Set-DirectoryAccess $modelDirectory @($LocalSystemSid, $AdministratorsSid) @() @((Get-ServiceSid $serviceName))
    $key = "HKLM:\SYSTEM\CurrentControlSet\Services\$serviceName"
    New-ItemProperty -Path $key -Name 'Environment' -PropertyType MultiString -Value $sttEnvironment -Force | Out-Null
}

# Major version of the PostgreSQL binaries below $binDirectory, read from the version resource of postgres.exe (works before
# the Visual C++ runtime is installed, unlike running the binary).
function Get-PostgresBinaryMajor([string]$binDirectory) {
    $postgresExe = Join-Path $binDirectory 'postgres.exe'
    if (-not (Test-Path -LiteralPath $postgresExe)) { throw "postgres.exe is missing below '$binDirectory'." }
    $major = (Get-Item -LiteralPath $postgresExe).VersionInfo.ProductMajorPart
    if (-not $major) { throw "Cannot read the PostgreSQL version of '$postgresExe'." }
    return [int]$major
}

# Major version a cluster was created with (first line of PG_VERSION), or $null when there is no cluster.
function Get-ClusterMajor([string]$dataDirectory) {
    $versionFile = Join-Path $dataDirectory 'PG_VERSION'
    if (-not (Test-Path -LiteralPath $versionFile)) { return $null }
    $text = "$(Get-Content -LiteralPath $versionFile -TotalCount 1)".Trim()
    if ($text -notmatch '^\d+$') { throw "Unexpected content '$text' in '$versionFile'." }
    return [int]$text
}

# Active PostgreSQL layout: PostgresRoot (holds bin, lib, share), DataDirectory and Major (of the pointer; $null for the
# legacy layout). Without the pointer file it is the layout of a first installation (pgsql, pgdata).
# The pointer file is JSON written by the updater's engine upgrade:
#   { "schemaVersion": 1, "major": 19, "postgresDirectory": "<ProgramRoot>\pgsql-19", "dataDirectory": "<DataRoot>\pgdata-19" }
# The folders are pinned to exactly these names below ProgramRoot and DataRoot, so a pointer can never make this elevated
# script run binaries, initialise a cluster or set ACLs anywhere else; links (reparse points) are refused as well.
# Anything unexpected throws before the installer changes something: an unreadable pointer, a cluster folder that does
# not exist, holds another major version or is older than another versioned cluster, or a versioned cluster without a
# pointer. Silently falling back to pgdata would initialise an empty second cluster or reopen an outdated one.
# A missing postgresDirectory is not an error here; the PG_VERSION check and step 3 treat it like a missing pgsql folder.
function Resolve-PostgresEngineLayout([string]$programRoot, [string]$dataRoot, [string]$pointerFile) {
    $versionedClusters = @()
    if (Test-Path -LiteralPath $dataRoot) {
        # -ErrorAction Stop: an unreadable data folder must stop the installer, not look like "no versioned cluster".
        $versionedClusters = @(Get-ChildItem -LiteralPath $dataRoot -Directory -Filter "$LegacyDataDirectoryName-*" -ErrorAction Stop |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'PG_VERSION') })
    }
    if (-not (Test-Path -LiteralPath $pointerFile)) {
        # A versioned cluster without the pointer means the pointer got lost after an engine upgrade: the legacy pgdata
        # would then be the old, outdated database. The updater deletes a versioned cluster of a failed upgrade itself.
        if ($versionedClusters.Count -gt 0) {
            throw "The database folder $(($versionedClusters | ForEach-Object { $_.FullName }) -join ', ') exists, but the PostgreSQL engine pointer '$pointerFile' is missing, so it is unclear which database is current. Nothing was changed; contact Klacks support."
        }
        return [pscustomobject]@{
            Major         = $null
            PostgresRoot  = Join-Path $programRoot $LegacyPostgresDirectoryName
            DataDirectory = Join-Path $dataRoot $LegacyDataDirectoryName
        }
    }
    try {
        $pointer = Get-Content -LiteralPath $pointerFile -Raw -Encoding UTF8 | ConvertFrom-Json
    }
    catch {
        throw "The PostgreSQL engine pointer '$pointerFile' cannot be read ($($_.Exception.Message)). Nothing was changed; contact Klacks support."
    }
    $schemaVersion = "$($pointer.schemaVersion)"
    $majorText = "$($pointer.major)"
    if ($schemaVersion -ne "$EngineLayoutSchemaVersion") {
        throw "The PostgreSQL engine pointer '$pointerFile' has schema version '$schemaVersion', expected $EngineLayoutSchemaVersion. Nothing was changed; contact Klacks support."
    }
    if ($majorText -notmatch '^[1-9]\d*$') {
        throw "The PostgreSQL engine pointer '$pointerFile' names no valid major version ('$majorText'). Nothing was changed; contact Klacks support."
    }
    $major = [int]$majorText
    $postgresDirectory = Join-Path $programRoot "$LegacyPostgresDirectoryName-$major"
    $dataDirectory = Join-Path $dataRoot "$LegacyDataDirectoryName-$major"
    foreach ($pair in @(@("$($pointer.postgresDirectory)", $postgresDirectory), @("$($pointer.dataDirectory)", $dataDirectory))) {
        $named = $pair[0].TrimEnd([char]92)
        if ($named -ine $pair[1]) {
            throw "The PostgreSQL engine pointer '$pointerFile' names the folder '$($pair[0])', expected '$($pair[1])'. Nothing was changed; contact Klacks support."
        }
        $item = Get-Item -LiteralPath $pair[1] -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint)) {
            throw "The PostgreSQL folder '$($pair[1])' is a link. Nothing was changed; contact Klacks support."
        }
    }
    $clusterMajor = Get-ClusterMajor $dataDirectory
    if ($null -eq $clusterMajor) {
        throw "The PostgreSQL engine pointer '$pointerFile' names the database folder '$dataDirectory', which holds no database. Nothing was changed; restore the folder from a backup or contact Klacks support."
    }
    if ($clusterMajor -ne $major) {
        throw "The database in '$dataDirectory' was created with PostgreSQL $clusterMajor, but the engine pointer '$pointerFile' names PostgreSQL $major. Nothing was changed; contact Klacks support."
    }
    $newer = @($versionedClusters | Where-Object { (Get-ClusterMajor $_.FullName) -gt $major } | ForEach-Object { $_.FullName })
    if ($newer.Count -gt 0) {
        throw "The engine pointer '$pointerFile' names PostgreSQL $major, but the newer database folder $($newer -join ', ') exists, so it is unclear which database is current. Nothing was changed; contact Klacks support."
    }
    return [pscustomobject]@{
        Major         = $major
        PostgresRoot  = $postgresDirectory
        DataDirectory = $dataDirectory
    }
}

# Removes one service from the dependency list of another (sc.exe "depend= /" clears the list).
function Remove-ServiceDependency([string]$serviceName, [string]$dependencyName) {
    $key = "HKLM:\SYSTEM\CurrentControlSet\Services\$serviceName"
    $dependencies = @((Get-ItemProperty -Path $key -Name 'DependOnService' -ErrorAction SilentlyContinue).DependOnService | Where-Object { $_ })
    if ($dependencies -notcontains $dependencyName) { return }
    $remaining = @($dependencies | Where-Object { $_ -ne $dependencyName })
    $dependValue = if ($remaining.Count -gt 0) { $remaining -join '/' } else { '/' }
    Write-Step "Service $serviceName no longer depends on $dependencyName"
    Invoke-Native 'sc.exe' @('config', $serviceName, 'depend=', $dependValue) | Out-Null
}

function Get-ClusterPort([string]$dataDirectory) {
    $conf = Join-Path $dataDirectory 'postgresql.conf'
    if (-not (Test-Path -LiteralPath $conf)) { return $null }
    $port = $null
    foreach ($line in Get-Content -LiteralPath $conf) {
        if ($line -match '^\s*port\s*=\s*(\d+)') { $port = [int]$Matches[1] }
    }
    return $port
}

# Free = nobody listens on it and it can be bound (Hyper-V/WSL excluded port ranges refuse the bind without a listener).
function Test-PortFree([int]$port) {
    if (Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue) { return $false }
    $listener = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, $port)
    try { $listener.Start(); return $true } catch { return $false } finally { $listener.Stop() }
}

function Select-FreePort([int]$firstPort, [int]$count) {
    for ($port = $firstPort; $port -lt $firstPort + $count; $port++) {
        if (Test-PortFree $port) { return $port }
    }
    throw "No free port for PostgreSQL between $firstPort and $($firstPort + $count - 1)."
}

function Test-VcRuntime([string]$architecture) {
    foreach ($root in $VcRuntimeKeyRoots) {
        $entry = Get-ItemProperty -Path (Join-Path $root $architecture) -ErrorAction SilentlyContinue
        if ($entry -and $entry.Installed -eq 1) { return $true }
    }
    return $false
}

# PE machine (e.g. 0x8664, 0xAA64) from the first bytes of a stream; throws when it is no PE file.
function Read-PeMachine([System.IO.Stream]$stream, [string]$name) {
    $header = New-Object byte[] $PeHeaderBytes
    $read = 0
    while ($read -lt $header.Length) {
        $count = $stream.Read($header, $read, $header.Length - $read)
        if ($count -le 0) { break }
        $read += $count
    }
    if ($read -lt 64 -or $header[0] -ne 0x4D -or $header[1] -ne 0x5A) { throw "'$name' is not a Windows program file." }
    $peOffset = [BitConverter]::ToInt32($header, 0x3C)
    if ($peOffset -le 0 -or $peOffset + 6 -gt $read -or [BitConverter]::ToUInt32($header, $peOffset) -ne 0x4550) {
        throw "'$name' is not a Windows program file."
    }
    return [int][BitConverter]::ToUInt16($header, $peOffset + 4)
}

function Get-ArchitectureName([int]$machine, [string]$name) {
    if (-not $PackageArchitectures.ContainsKey($machine)) { throw ("'{0}' has the unsupported machine type 0x{1:X4}." -f $name, $machine) }
    return $PackageArchitectures[$machine]
}

# Architecture of the package: machine of app/Klacks.Api.exe inside the bundle ZIP.
function Get-BundleArchitecture([string]$bundlePath) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($bundlePath)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName.Replace('\', '/') -eq $ApiExecutableEntry } | Select-Object -First 1
        if (-not $entry) { throw "The bundle '$bundlePath' contains no $ApiExecutableEntry." }
        $stream = $entry.Open()
        try { $machine = Read-PeMachine $stream $ApiExecutableEntry } finally { $stream.Dispose() }
    }
    finally {
        $zip.Dispose()
    }
    return Get-ArchitectureName $machine $ApiExecutableEntry
}

# Architecture of an installed Klacks.Api.exe; an unreadable file stops the run (fail closed).
function Get-InstalledArchitecture([string]$apiExe) {
    $stream = [System.IO.File]::OpenRead($apiExe)
    try { $machine = Read-PeMachine $stream $apiExe } finally { $stream.Dispose() }
    return Get-ArchitectureName $machine $apiExe
}

# Refuses a package the processor of this PC cannot run: arm64 needs an ARM64 processor; x64 runs on x64 and, through
# emulation, on Windows on ARM. Win32_Processor reports the real processor, also from an emulated process.
function Assert-SupportedWindows([string]$packageArchitecture) {
    if ($packageArchitecture -ne 'arm64') { return }
    $processor = [int](Get-CimInstance Win32_Processor | Select-Object -First 1).Architecture
    if ($processor -ne $ProcessorArchitectureArm64) {
        throw "This Klacks package is built for arm64 processors, but this PC reports processor architecture $processor. Use the x64 package (klacks-office-pc-win-x64.zip or Klacks-Setup-win-x64.exe) instead. Nothing was changed."
    }
}

function Wait-Healthy($url, $timeoutSeconds, $process, $serviceName) {
    $deadline = (Get-Date).AddSeconds($timeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ($process -and $process.HasExited) { throw "Klacks exited during start-up with code $($process.ExitCode)." }
        if ($serviceName -and (Get-Service -Name $serviceName).Status -eq 'Stopped') { throw "Service $serviceName stopped during start-up." }
        try {
            $response = Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 10
            if ($response.StatusCode -eq 200) { return $true }
        }
        catch { }
        Start-Sleep -Seconds 5
    }
    return $false
}

if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$') { throw "'$Version' is not a valid version." }
if (-not (Test-Path (Join-Path $PostgresDirectory 'bin\pg_ctl.exe'))) { throw "No PostgreSQL binaries below '$PostgresDirectory'." }

$versionsDirectory = Join-Path $ProgramRoot 'versions'
$versionDirectory = Join-Path $versionsDirectory $Version
$currentLink = Join-Path $ProgramRoot 'current'
$configDirectory = Join-Path $DataRoot 'config'
$engineLayout = Resolve-PostgresEngineLayout $ProgramRoot $DataRoot (Join-Path $configDirectory $EngineLayoutFileName)
$postgresRoot = $engineLayout.PostgresRoot
$postgresBin = Join-Path $postgresRoot 'bin'
$pgData = $engineLayout.DataDirectory
if ($null -ne $engineLayout.Major) { Write-Step "PostgreSQL $($engineLayout.Major) in $postgresRoot, database in $pgData (engine pointer)" }
$logDirectory = Join-Path $DataRoot 'logs'
$backupDirectory = Join-Path $DataRoot 'backups'
$secretsFile = Join-Path $configDirectory $SecretsFileName
$configFile = Join-Path $configDirectory $ConfigFileName

$packageArchitecture = Get-BundleArchitecture $BundleZip
Write-Step "Package architecture: $packageArchitecture"
Assert-SupportedWindows $packageArchitecture
$installedApiExe = Join-Path $currentLink 'app\Klacks.Api.exe'
if (Test-Path -LiteralPath $installedApiExe) {
    $installedArchitecture = Get-InstalledArchitecture $installedApiExe
    if ($installedArchitecture -ne $packageArchitecture) {
        throw "The Klacks installation in $ProgramRoot runs on $installedArchitecture, this package is built for $packageArchitecture. An installation cannot change its architecture: keep using the $installedArchitecture package, or back up the data, uninstall Klacks and install the $packageArchitecture package. Nothing was changed."
    }
}

# Switching "current" to another version is the updater's job (backup, migration, health gate, rollback); installing over
# a different active version would leave "current" on the old one and silently keep running it.
if (Test-Path -LiteralPath $currentLink) {
    $activeTarget = [string](Get-Item -LiteralPath $currentLink -Force).Target
    $activeVersion = if ($activeTarget) { Split-Path -Leaf $activeTarget.TrimEnd('\') } else { '' }
    if ($activeVersion -and $activeVersion -ne $Version) {
        throw "Klacks $activeVersion is already installed in $ProgramRoot; this package contains $Version. Update Klacks from within Klacks (Settings > Software Updates) instead of installing over it."
    }
}

# An existing database cluster only starts with PostgreSQL binaries of its own major version. Already installed binaries
# are kept (step 3 copies the payload only when they are missing), otherwise the package's binaries are used. A mismatch
# (e.g. data of an earlier PostgreSQL 17 installation that the uninstaller kept, and a package with PostgreSQL 19) stops
# here before anything is changed; the data stays untouched. Moving data to a new major version is the updater's engine
# upgrade, never this script's; after it, $pgData and $postgresBin are the versioned folders of the engine pointer.
$clusterMajor = Get-ClusterMajor $pgData
if ($null -ne $clusterMajor) {
    $runtimeBin = if (Test-Path (Join-Path $postgresBin 'pg_ctl.exe')) { $postgresBin } else { Join-Path $PostgresDirectory 'bin' }
    $runtimeMajor = Get-PostgresBinaryMajor $runtimeBin
    if ($clusterMajor -ne $runtimeMajor) {
        throw "The existing Klacks database in '$pgData' was created with PostgreSQL $clusterMajor, but this installation would run PostgreSQL $runtimeMajor ('$runtimeBin'). PostgreSQL cannot open data of another major version, so the installation was stopped and the database was left unchanged. Back up the folder '$pgData' and contact Klacks support for the move to PostgreSQL $runtimeMajor."
    }
}

# After an engine upgrade the KlacksPostgres service has to run the folders of the pointer: a service still on the old
# cluster (or a pointer left behind after a revert) would start another database than the one configured below. pg_ctl
# writes the paths quoted and with forward slashes into ImagePath; the updater switches it with sc.exe config binPath=.
if (($null -ne $engineLayout.Major) -and -not $NoServices) {
    $postgresImagePath = (Get-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Services\$PostgresServiceName" -Name 'ImagePath' -ErrorAction SilentlyContinue).ImagePath
    if ($postgresImagePath) {
        $normalizedImagePath = $postgresImagePath.Replace('/', '\')
        foreach ($expectedPath in @((Join-Path $postgresBin 'pg_ctl.exe'), $pgData)) {
            if ($normalizedImagePath.IndexOf("`"$expectedPath`"", [StringComparison]::OrdinalIgnoreCase) -lt 0) {
                throw "The service $PostgresServiceName runs '$postgresImagePath', but the engine pointer names '$expectedPath'. Nothing was changed; contact Klacks support."
            }
        }
    }
}

# --- 1. Directories -----------------------------------------------------------------------------------------------
Write-Step "Preparing $ProgramRoot and $DataRoot"
foreach ($directory in @($ProgramRoot, $versionsDirectory, $DataRoot, $configDirectory, $logDirectory, $backupDirectory)) {
    New-Item -ItemType Directory -Force -Path $directory | Out-Null
}
if (-not $NoServices) {
    Protect-Directory $DataRoot
    Protect-Directory $configDirectory
    # Program files: only administrators may change them (the updater trusts an existing versions\<v> folder); the
    # PostgreSQL service account must still execute its binaries.
    Set-DirectoryAccess $ProgramRoot @($LocalSystemSid, $AdministratorsSid) @($AuthenticatedUsersSid)
}

if (-not $UpdatePublicKeyPath -and -not $AllowUnsignedUpdates) {
    throw 'Pass -UpdatePublicKeyPath (the vendor update signing key): without it updates and region packages are not verified. -AllowUnsignedUpdates is for test runs only.'
}
if (-not $UpdatePublicKeyPath) {
    Write-Warning 'Updates and region packages are NOT signature-verified on this installation (-AllowUnsignedUpdates).'
}

# --- 1b. Microsoft Visual C++ runtime (PostgreSQL and pgvector are MSVC builds) ----------------------------------
if (Test-VcRuntime $packageArchitecture) {
    Write-Step "Microsoft Visual C++ runtime ($packageArchitecture) is installed"
}
elseif ($VcRedistPath) {
    Write-Step "Installing the Microsoft Visual C++ runtime ($packageArchitecture)"
    $vcProcess = Start-Process -FilePath $VcRedistPath -ArgumentList '/install', '/quiet', '/norestart' -Wait -PassThru
    if ($VcRedistSuccessCodes -notcontains $vcProcess.ExitCode) { throw "vc_redist exited with $($vcProcess.ExitCode)." }
    if (-not (Test-VcRuntime $packageArchitecture)) { throw "The Microsoft Visual C++ runtime ($packageArchitecture) is still missing after vc_redist." }
}
else {
    Write-Warning "The Microsoft Visual C++ runtime ($packageArchitecture) is not installed; PostgreSQL or the AI search may not start without it."
}

# --- 2. Secrets (generated once, kept on re-run) -------------------------------------------------------------------
if (Test-Path $secretsFile) {
    $secrets = Get-Content -Raw $secretsFile | ConvertFrom-Json
    Write-Step 'Reusing existing secrets'
}
else {
    Write-Step 'Generating secrets'
    $dataProtectionPassword = New-Secret 24
    $secrets = [pscustomobject]@{
        DatabasePassword             = New-DatabasePassword
        JwtSecret                    = New-Secret 64
        DataProtectionCertificate    = New-DataProtectionCertificate $dataProtectionPassword
        DataProtectionPassword       = $dataProtectionPassword
    }
    $secrets | ConvertTo-Json | Set-Content -Encoding UTF8 $secretsFile
}

# --- 3. PostgreSQL binaries and cluster ---------------------------------------------------------------------------
if (-not (Test-Path (Join-Path $postgresBin 'pg_ctl.exe'))) {
    Write-Step "Copying PostgreSQL binaries from $PostgresDirectory"
    New-Item -ItemType Directory -Force -Path $postgresRoot | Out-Null
    foreach ($part in @('bin', 'lib', 'share')) {
        Copy-Item -Recurse -Force (Join-Path $PostgresDirectory $part) (Join-Path $postgresRoot $part)
    }
}
if (-not (Test-Path (Join-Path $postgresRoot 'lib\vector.dll'))) { throw 'pgvector (lib\vector.dll) is missing from the PostgreSQL payload.' }

$postgresDataSids = @($LocalSystemSid, $AdministratorsSid, $NetworkServiceSid)
$clusterExists = Test-Path (Join-Path $pgData 'PG_VERSION')
$clusterPort = if ($clusterExists) { Get-ClusterPort $pgData } else { $null }
if ($clusterPort) {
    if ($clusterPort -ne $PostgresPort) { Write-Step "The existing database keeps its port $clusterPort" }
    $PostgresPort = $clusterPort
}
else {
    $requestedPort = $PostgresPort
    $PostgresPort = Select-FreePort $requestedPort $PostgresPortSearchCount
    if ($PostgresPort -ne $requestedPort) { Write-Step "Port $requestedPort is in use; PostgreSQL uses port $PostgresPort" }
}
if (-not $clusterExists) {
    Write-Step 'Initialising the database cluster'
    if (-not $NoServices) {
        # initdb drops the Administrators group from its token, so the installing account itself needs access while
        # it creates the cluster; that grant is removed again right after.
        New-Item -ItemType Directory -Force -Path $pgData | Out-Null
        $installingUserSid = [System.Security.Principal.WindowsIdentity]::GetCurrent().User.Value
        Set-DirectoryAccess $pgData ($postgresDataSids + $installingUserSid)
    }
    # initdb drops the Administrators group from its token, so the password file must not live in the protected config directory.
    $passwordFile = [System.IO.Path]::GetTempFileName()
    try {
        Set-Content -NoNewline -Encoding ASCII -Path $passwordFile -Value $secrets.DatabasePassword
        Invoke-Native (Join-Path $postgresBin 'initdb.exe') @('-D', $pgData, '-U', $PostgresSuperUser, '-E', 'UTF8',
            '--auth-local=scram-sha-256', '--auth-host=scram-sha-256', "--pwfile=$passwordFile", '--no-instructions')
    }
    finally {
        Remove-Item -Force -ErrorAction SilentlyContinue $passwordFile
    }
}
# Also after a run that stopped between initdb and this block: without it PostgreSQL would listen on its default port.
if (-not $clusterPort) {
    Add-Content -Path (Join-Path $pgData 'postgresql.conf') -Value @(
        '', '# Klacks native installation', "port = $PostgresPort", "listen_addresses = 'localhost'",
        "timezone = '$PostgresTimeZone'", "log_timezone = '$PostgresTimeZone'")
}
if (-not $NoServices) { Set-DirectoryAccess $pgData $postgresDataSids }

$pgCtl = Join-Path $postgresBin 'pg_ctl.exe'
if ($NoServices) {
    & $pgCtl status -D $pgData *> $null
    if ($LASTEXITCODE -ne 0) {
        Write-Step 'Starting PostgreSQL (process mode)'
        Invoke-Native $pgCtl @('start', '-D', $pgData, '-w', '-l', (Join-Path $logDirectory 'postgres.log'))
    }
}
else {
    if (-not (Get-Service -Name $PostgresServiceName -ErrorAction SilentlyContinue)) {
        Write-Step "Registering service $PostgresServiceName"
        Invoke-Native $pgCtl @('register', '-N', $PostgresServiceName, '-U', $NetworkServiceAccount, '-D', $pgData, '-S', 'auto', '-w')
    }
    # Installations registered before the account was passed run PostgreSQL as LocalSystem. The data directory above
    # already grants NetworkService; Klacks (which depends on the service) is stopped with it and started again in step 6.
    # No password argument: Windows PowerShell 5.1 drops empty native arguments and built-in accounts need none.
    $postgresAccount = (Get-CimInstance -ClassName Win32_Service -Filter "Name='$PostgresServiceName'").StartName
    if ($postgresAccount -ne $NetworkServiceAccount) {
        Write-Step "Moving service $PostgresServiceName from $postgresAccount to $NetworkServiceAccount"
        Stop-Service -Name $PostgresServiceName -Force -ErrorAction SilentlyContinue
        Invoke-Native 'sc.exe' @('config', $PostgresServiceName, 'obj=', $NetworkServiceAccount) | Out-Null
    }
    Start-Service -Name $PostgresServiceName
}

# --- 4. Program version and "current" junction -------------------------------------------------------------------
if (-not (Test-Path $versionDirectory)) {
    Write-Step "Installing Klacks $Version"
    $staging = Join-Path $ProgramRoot ('staging\' + [guid]::NewGuid().ToString('N'))
    Expand-Archive -Path $BundleZip -DestinationPath $staging
    Move-Item -Path $staging -Destination $versionDirectory
}
if (-not (Test-Path $currentLink)) {
    cmd /c mklink /J "$currentLink" "$versionDirectory" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not create the junction $currentLink." }
}

# --- 5. Configuration file (read by the API and the updater) -----------------------------------------------------
Write-Step "Writing $configFile"
$baseUrl = "http://localhost:$HttpPort"
$loopbackUrl = "http://127.0.0.1:$HttpPort"
$connectionString = "Host=localhost;Port=$PostgresPort;Database=$DatabaseName;Username=$PostgresSuperUser;Password=$($secrets.DatabasePassword)"
$publicKey = ''
if ($UpdatePublicKeyPath) { $publicKey = (Get-Content -Raw $UpdatePublicKeyPath).Replace("`r`n", "`n").Trim() }
$regionFile = ''
if ($Region) {
    $regionFile = Join-Path $currentLink ("app\deploy\onprem\regions\" + $Region.ToLowerInvariant() + '.json')
    if (-not (Test-Path $regionFile)) { throw "No region profile '$Region' in the bundle ($regionFile)." }
}

$config = [ordered]@{
    Urls              = $loopbackUrl
    AllowedHosts      = $AllowedHosts
    ConnectionStrings = [ordered]@{ DefaultConnection = $connectionString }
    JwtSettings       = [ordered]@{ Secret = $secrets.JwtSecret; ValidAudience = $baseUrl; ValidIssuer = $baseUrl }
    DataProtection    = [ordered]@{ CertificateBase64 = $secrets.DataProtectionCertificate; CertificatePassword = $secrets.DataProtectionPassword }
    Hosting           = [ordered]@{ UiRoot = (Join-Path $currentLink 'ui') }
    Database          = [ordered]@{ InitializeOnStartup = $true }
    Cors              = [ordered]@{ Host = $baseUrl; Home = $baseUrl }
    PasswordReset     = [ordered]@{ BaseUrl = $baseUrl }
    Mcp               = [ordered]@{ PublicBaseUrl = $baseUrl }
    # Pinned here (this file is loaded last): a customer PC never runs as the Playground, and the store is reached
    # through its public address - appsettings.Production.json names the Docker-internal host of the server stack.
    Deployment        = [ordered]@{ IsPlayground = $false }
    LanguagePlugins   = [ordered]@{ MarketplaceUrl = $MarketplaceUrl }
    # InitialAutoEnabled/InitialNotifyOnly: automatic updates are on for a new office-PC installation. Seeded into the
    # database only while no update setting is saved, so re-running this installer never overrides the admin UI.
    Update            = [ordered]@{
        ManifestBaseUrl    = $UpdateManifestBaseUrl
        SignaturePublicKey = $publicKey
        InitialAutoEnabled = 'true'
        InitialNotifyOnly  = 'false'
    }
    RegionSetup       = [ordered]@{ File = $regionFile }
    Updater           = [ordered]@{
        Mode                 = 'Native'
        NativeProgramRoot    = $ProgramRoot
        NativeServiceName    = $ApiServiceName
        ConnectionString     = $connectionString
        PostgresBinDirectory = $postgresBin
        BackupDirectory      = $backupDirectory
        HealthUrl            = "$loopbackUrl/internal/health/deep"
        VersionUrl           = "$loopbackUrl/api/Version"
        SignaturePublicKey   = $publicKey
        SttBaseUrl           = "http://localhost:$SttPort"
        NativeSttServiceName = $SttServiceName
    }
}
$config | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 $configFile

# --- 6. Klacks and updater -------------------------------------------------------------------------------------
$apiExe = Join-Path $currentLink 'app\Klacks.Api.exe'
$updaterExe = Join-Path $currentLink 'updater\Klacks.Updater.exe'
$environment = @("Hosting__DataRoot=$DataRoot", 'ASPNETCORE_ENVIRONMENT=Production', 'DOTNET_ENVIRONMENT=Production')
$apiProcess = $null
$healthServiceName = $null

if ($NoServices) {
    Write-Step 'Starting Klacks (process mode)'
    $startInfo = New-Object System.Diagnostics.ProcessStartInfo $apiExe
    $startInfo.UseShellExecute = $false
    $startInfo.WorkingDirectory = $env:SystemRoot
    foreach ($entry in $environment) {
        $pair = $entry.Split('=', 2)
        $startInfo.EnvironmentVariables[$pair[0]] = $pair[1]
    }
    $apiProcess = [System.Diagnostics.Process]::Start($startInfo)
}
else {
    # Register every service first and start them without waiting: Klacks reports "start pending" while it migrates
    # (up to 30 min on a first start), and Start-Service would block on it, so a later service was never registered.
    # Wait-Healthy below is the only place that waits.
    # The updater has no dependency on KlacksPostgres: an engine upgrade stops PostgreSQL while the updater keeps running,
    # and the service control manager refuses to stop a service that a running service depends on. It waits for the
    # database itself. Klacks keeps the dependency.
    $services = @(@{ Name = $ApiServiceName; Exe = $apiExe; Display = 'Klacks'; DependsOn = @($PostgresServiceName) })
    if (Test-Path $updaterExe) {
        $services += @{ Name = $UpdaterServiceName; Exe = $updaterExe; Display = 'Klacks Updater'; DependsOn = @() }
    }
    else {
        Write-Warning "The bundle contains no updater ($updaterExe); service $UpdaterServiceName is not registered."
    }
    foreach ($source in $EventLogSources) {
        # Best effort: the services log through a fail-safe provider and can still create the source themselves.
        try {
            if (-not [System.Diagnostics.EventLog]::SourceExists($source)) {
                Write-Step "Registering event log source $source"
                [System.Diagnostics.EventLog]::CreateEventSource($source, $EventLogName)
            }
        }
        catch {
            Write-Warning "Event log source $source could not be registered: $($_.Exception.Message)"
        }
    }
    foreach ($service in $services) {
        if (-not (Get-Service -Name $service.Name -ErrorAction SilentlyContinue)) {
            Write-Step "Registering service $($service.Name)"
            $serviceArguments = @{
                Name           = $service.Name
                BinaryPathName = "`"$($service.Exe)`""
                DisplayName    = $service.Display
                StartupType    = 'Automatic'
            }
            # Windows PowerShell 5.1 does not bind an empty -DependsOn list.
            if ($service.DependsOn.Count -gt 0) { $serviceArguments['DependsOn'] = $service.DependsOn }
            New-Service @serviceArguments | Out-Null
            $key = "HKLM:\SYSTEM\CurrentControlSet\Services\$($service.Name)"
            New-ItemProperty -Path $key -Name 'Environment' -PropertyType MultiString -Value $environment -Force | Out-Null
            sc.exe failure $service.Name reset= 86400 actions= restart/60000/restart/60000/restart/300000 | Out-Null
            # Also recover when the service reports itself stopped with an error code, not only after a crash.
            sc.exe failureflag $service.Name 1 | Out-Null
        }
    }
    # Installations registered before the engine upgrade existed: the updater service still depends on PostgreSQL.
    if (Get-Service -Name $UpdaterServiceName -ErrorAction SilentlyContinue) {
        Remove-ServiceDependency $UpdaterServiceName $PostgresServiceName
    }
    # The speech recognition service is registered but never started here: Disabled until the user installs the
    # Parakeet engine, at which point the updater (LocalSystem) switches it to Automatic and starts it.
    $sttExe = Join-Path $currentLink 'stt\Klacks.Stt.exe'
    if (Test-Path $sttExe) {
        Register-SttService $SttServiceName $sttExe $DataRoot
    }
    else {
        Write-Warning "The bundle contains no speech recognition service ($sttExe); service $SttServiceName is not registered."
    }
    foreach ($service in $services) {
        $controller = Get-Service -Name $service.Name
        if ($controller.Status -eq 'Stopped') {
            Write-Step "Starting service $($service.Name)"
            $controller.Start()
        }
    }
    $healthServiceName = $ApiServiceName
}

# --- 7. Health -------------------------------------------------------------------------------------------------------
Write-Step "Waiting for Klacks on $loopbackUrl (first start migrates the database, this can take a few minutes)"
if (Wait-Healthy "$loopbackUrl/internal/health/deep" $HealthTimeoutSeconds $apiProcess $healthServiceName) {
    Write-Host "Klacks $Version is running: $baseUrl" -ForegroundColor Green
    Write-Status $ReadyMarker
}
else {
    Write-Warning "Klacks is still starting after $HealthTimeoutSeconds seconds (the first start downloads about 700 MB of AI models). Open $baseUrl later; logs: $logDirectory"
}
Write-Host "First visit:  Klacks asks you to create your own admin account (if it shows the sign-in page instead: admin@test.com  /  P@ssw0rt1)" -ForegroundColor Green
