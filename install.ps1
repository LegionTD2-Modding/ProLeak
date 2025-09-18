# Installs ProLeak and BepInEx 5 into Legion TD 2 (Windows). Run: powershell -ExecutionPolicy Bypass -File install.ps1
param([string]$Game = "", [string]$Version = "", [switch]$Uninstall, [switch]$Purge)
$ErrorActionPreference = "Stop"
$Repo = "LegionTD2-Modding/ProLeak"
$BepInEx = "5.4.23.5"
$BepInExSha256 = "82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4"
# Windows PowerShell 5.1 does not offer TLS 1.2 by default, and GitHub requires it.
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem

# Paths go through -LiteralPath: a Steam library path may contain [ or ], which -Path reads as a wildcard.

function Find-Game {
    $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { return $null }
    $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
    if (-not (Test-Path -LiteralPath $vdf)) { return $null }
    foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
        $dir = Join-Path ($m.Groups[1].Value -replace '\\\\', '\') "steamapps\common\Legion TD 2"
        if (Test-Path -LiteralPath (Join-Path $dir "Legion TD 2.exe")) { return $dir }
    }
    return $null
}

function Zip-Files($zip) {
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try { $archive.Entries | Where-Object { $_.Name -ne "" } | ForEach-Object { $_.FullName -replace '\\', '/' } }
    finally { $archive.Dispose() }
}

# Expand-Archive builds its destination with -Path (wildcards); this one keeps paths literal.
function Expand-Zip($zip, $dest) {
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($entry in $archive.Entries) {
            $target = Join-Path $dest $entry.FullName
            if ($entry.Name -eq "") { [IO.Directory]::CreateDirectory($target) | Out-Null; continue }
            [IO.Directory]::CreateDirectory((Split-Path -Parent $target)) | Out-Null
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
        }
    } finally { $archive.Dispose() }
}

function Assert-Sha256($file, $expected) {
    $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash.ToLower()
    if ($expected -ne $actual) { throw "checksum mismatch for $(Split-Path -Leaf $file)" }
}

function Remove-Path($path, [switch]$Recurse) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force -Recurse:$Recurse -ErrorAction SilentlyContinue }
}

if (-not $Game) { $Game = Find-Game }
if (-not $Game -or -not (Test-Path -LiteralPath (Join-Path $Game "Legion TD 2.exe"))) { throw "Legion TD 2 not found; pass -Game DIR" }
$record = Join-Path $Game "ProLeak/.installed"
$cfg = Join-Path $Game "BepInEx/config/BepInEx.cfg"
# What the installer did to BepInEx.cfg: "created" it or "flipped" HideManagerGameObject.
$cfgRecord = Join-Path $Game "ProLeak/.installed-config"
$owned = "BepInEx/plugins/ProLeak", "ProLeak/lib", "ProLeak/python"

if ($Uninstall) {
    $cfgState = if (Test-Path -LiteralPath $cfgRecord) { (Get-Content -LiteralPath $cfgRecord -Raw).Trim() } else { "" }
    if ($cfgState -eq "created") { Remove-Path $cfg }
    elseif ($cfgState -eq "flipped" -and (Test-Path -LiteralPath $cfg)) {
        (Get-Content -LiteralPath $cfg) -replace '^HideManagerGameObject = true', 'HideManagerGameObject = false' |
            Set-Content -LiteralPath $cfg
    }
    Remove-Path $cfgRecord
    if (Test-Path -LiteralPath $record) {
        $listed = @(Get-Content -LiteralPath $record)
        $listed | ForEach-Object { Remove-Path (Join-Path $Game $_) }
        Remove-Path $record
        foreach ($d in $owned) { Remove-Path (Join-Path $Game $d) -Recurse }
        $bepinexDir = Join-Path $Game "BepInEx"
        if ($listed -contains "winhttp.dll" -and (Test-Path -LiteralPath $bepinexDir)) {
            Get-ChildItem -LiteralPath $bepinexDir -Recurse -Directory | Sort-Object { $_.FullName.Length } -Descending |
                Where-Object { -not (Get-ChildItem -LiteralPath $_.FullName -Force) } |
                ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
            if (-not (Get-ChildItem -LiteralPath $bepinexDir -Force)) { Remove-Item -LiteralPath $bepinexDir -Force }
        }
    }
    if ($Purge) { Remove-Path (Join-Path $Game "ProLeak") -Recurse }
    Write-Host "ProLeak removed from $Game"
    exit 0
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("proleak-" + [guid]::NewGuid())
[IO.Directory]::CreateDirectory($work) | Out-Null
try {
    # PROLEAK_OFFLINE_DIR reads each file from that folder instead of downloading it.
    function Fetch($name, $url) {
        if ($env:PROLEAK_OFFLINE_DIR) { Copy-Item -LiteralPath (Join-Path $env:PROLEAK_OFFLINE_DIR $name) -Destination (Join-Path $work $name) }
        else { Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile (Join-Path $work $name) }
    }
    if (-not $Version) {
        try { $Version = (Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest").tag_name }
        catch { $Version = "" }
        if (-not $Version) { throw "could not find the latest release of $Repo; check the network or pass -Version vX.Y.Z" }
    }
    $v = $Version.TrimStart("v")
    $zip = Join-Path $work "ProLeak_$v.zip"
    Fetch "ProLeak_$v.zip" "https://github.com/$Repo/releases/download/v$v/ProLeak_$v.zip"
    Fetch "SHA256SUMS" "https://github.com/$Repo/releases/download/v$v/SHA256SUMS"
    $line = Get-Content -LiteralPath (Join-Path $work "SHA256SUMS") | Where-Object { $_ -like "* ProLeak_$v.zip" } | Select-Object -First 1
    if (-not $line) { throw "checksum mismatch for ProLeak_$v.zip" }
    Assert-Sha256 $zip $line.Split(" ")[0]

    $bepFiles = @()
    if (-not (Test-Path -LiteralPath (Join-Path $Game "winhttp.dll"))) {
        $bep = Join-Path $work "bepinex.zip"
        Fetch "bepinex.zip" "https://github.com/BepInEx/BepInEx/releases/download/v$BepInEx/BepInEx_win_x64_$BepInEx.zip"
        Assert-Sha256 $bep $BepInExSha256
        Expand-Zip $bep $Game
        # BepInEx came from here, so uninstalling removes it too.
        $bepFiles = @(Zip-Files $bep)
    } elseif (Test-Path -LiteralPath $record) {
        $bepFiles = @(Get-Content -LiteralPath $record | Where-Object { $_ -notmatch '^(BepInEx/plugins/ProLeak|ProLeak)/' })
    }

    $cfgState = if (Test-Path -LiteralPath $cfgRecord) { (Get-Content -LiteralPath $cfgRecord -Raw).Trim() } else { "" }
    if (Test-Path -LiteralPath $cfg) {
        $lines = @(Get-Content -LiteralPath $cfg)
        if ($lines -contains "HideManagerGameObject = false") {
            $lines -replace '^HideManagerGameObject = false', 'HideManagerGameObject = true' | Set-Content -LiteralPath $cfg
            # A file this installer created stays "created" through upgrades.
            if ($cfgState -ne "created") { $cfgState = "flipped" }
        }
    } else {
        [IO.Directory]::CreateDirectory((Split-Path -Parent $cfg)) | Out-Null
        Set-Content -LiteralPath $cfg -Value "[Chainloader]`r`nHideManagerGameObject = true"
        $cfgState = "created"
    }

    $pkg = Join-Path $work "pkg"
    Expand-Zip $zip $pkg
    foreach ($d in "ProLeak/plugins", "ProLeak/config") { [IO.Directory]::CreateDirectory((Join-Path $Game $d)) | Out-Null }
    if ($cfgState) { Set-Content -LiteralPath $cfgRecord -Value $cfgState }
    $files = @(Zip-Files $zip | Where-Object { $_ -match '^(BepInEx|ProLeak)/' })
    foreach ($d in $owned) { Remove-Path (Join-Path $Game $d) -Recurse }
    Copy-Item -LiteralPath (Join-Path $pkg "BepInEx"), (Join-Path $pkg "ProLeak") -Destination $Game -Recurse -Force
    $bepFiles + $files | Set-Content -LiteralPath $record
    Write-Host "ProLeak $v installed into $Game"
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
