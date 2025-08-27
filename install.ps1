# Installs ProLeak and BepInEx 5 into Legion TD 2 (Windows). Run: powershell -ExecutionPolicy Bypass -File install.ps1
param([string]$Game = "", [string]$Version = "", [switch]$Uninstall, [switch]$Purge)
$ErrorActionPreference = "Stop"
$Repo = "LegionTD2-Modding/ProLeak"
$BepInEx = "5.4.23.5"
$BepInExSha256 = "82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4"
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Find-Game {
    $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue).SteamPath
    if (-not $steam) { return $null }
    $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
    if (-not (Test-Path $vdf)) { return $null }
    foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
        $dir = Join-Path ($m.Groups[1].Value -replace '\\\\', '\') "steamapps\common\Legion TD 2"
        if (Test-Path (Join-Path $dir "Legion TD 2.exe")) { return $dir }
    }
    return $null
}

function Zip-Files($zip) {
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try { $archive.Entries | Where-Object { $_.Name -ne "" } | ForEach-Object { $_.FullName -replace '\\', '/' } }
    finally { $archive.Dispose() }
}

function Assert-Sha256($file, $expected) {
    $actual = (Get-FileHash -Algorithm SHA256 $file).Hash.ToLower()
    if ($expected -ne $actual) { throw "checksum mismatch for $(Split-Path -Leaf $file)" }
}

if (-not $Game) { $Game = Find-Game }
if (-not $Game -or -not (Test-Path (Join-Path $Game "Legion TD 2.exe"))) { throw "Legion TD 2 not found; pass -Game DIR" }
$record = Join-Path $Game "ProLeak/.installed"
$owned = "BepInEx/plugins/ProLeak", "ProLeak/lib", "ProLeak/python"

if ($Uninstall) {
    if (Test-Path $record) {
        $listed = @(Get-Content $record)
        $listed | ForEach-Object { Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $Game $_) }
        Remove-Item -Force $record
        foreach ($d in $owned) { Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $Game $d) }
        $bepinexDir = Join-Path $Game "BepInEx"
        if ($listed -contains "winhttp.dll" -and (Test-Path $bepinexDir)) {
            Get-ChildItem -Recurse -Directory $bepinexDir | Sort-Object { $_.FullName.Length } -Descending |
                Where-Object { -not (Get-ChildItem -Force $_.FullName) } | Remove-Item -Force
            if (-not (Get-ChildItem -Force $bepinexDir)) { Remove-Item -Force $bepinexDir }
        }
    }
    if ($Purge) { Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $Game "ProLeak") }
    Write-Host "ProLeak removed from $Game"
    exit 0
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("proleak-" + [guid]::NewGuid())
New-Item -ItemType Directory $work | Out-Null
try {
    # PROLEAK_OFFLINE_DIR reads each file from that folder instead of downloading it.
    function Fetch($name, $url) {
        if ($env:PROLEAK_OFFLINE_DIR) { Copy-Item (Join-Path $env:PROLEAK_OFFLINE_DIR $name) (Join-Path $work $name) }
        else { Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile (Join-Path $work $name) }
    }
    if (-not $Version) { $Version = (Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest").tag_name }
    $v = $Version.TrimStart("v")
    $zip = Join-Path $work "ProLeak_$v.zip"
    Fetch "ProLeak_$v.zip" "https://github.com/$Repo/releases/download/v$v/ProLeak_$v.zip"
    Fetch "SHA256SUMS" "https://github.com/$Repo/releases/download/v$v/SHA256SUMS"
    $line = Get-Content (Join-Path $work "SHA256SUMS") | Where-Object { $_ -like "* ProLeak_$v.zip" } | Select-Object -First 1
    if (-not $line) { throw "checksum mismatch for ProLeak_$v.zip" }
    Assert-Sha256 $zip $line.Split(" ")[0]

    $bepFiles = @()
    if (-not (Test-Path (Join-Path $Game "winhttp.dll"))) {
        $bep = Join-Path $work "bepinex.zip"
        Fetch "bepinex.zip" "https://github.com/BepInEx/BepInEx/releases/download/v$BepInEx/BepInEx_win_x64_$BepInEx.zip"
        Assert-Sha256 $bep $BepInExSha256
        Expand-Archive -Force $bep $Game
        # BepInEx came from here, so uninstalling removes it too.
        $bepFiles = @(Zip-Files $bep)
    } elseif (Test-Path $record) {
        $bepFiles = @(Get-Content $record | Where-Object { $_ -notmatch '^(BepInEx/plugins/ProLeak|ProLeak)/' })
    }
    $cfg = Join-Path $Game "BepInEx/config/BepInEx.cfg"
    if (Test-Path $cfg) { (Get-Content $cfg) -replace '^HideManagerGameObject = false', 'HideManagerGameObject = true' | Set-Content $cfg }
    else { New-Item -Force -ItemType File $cfg -Value "[Chainloader]`r`nHideManagerGameObject = true`r`n" | Out-Null }

    $pkg = Join-Path $work "pkg"
    Expand-Archive -Force $zip $pkg
    New-Item -Force -ItemType Directory (Join-Path $Game "ProLeak/plugins"), (Join-Path $Game "ProLeak/config") | Out-Null
    $files = @(Zip-Files $zip | Where-Object { $_ -match '^(BepInEx|ProLeak)/' })
    foreach ($d in $owned) { Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $Game $d) }
    Copy-Item -Recurse -Force (Join-Path $pkg "BepInEx"), (Join-Path $pkg "ProLeak") $Game
    $bepFiles + $files | Set-Content $record
    Write-Host "ProLeak $v installed into $Game"
} finally {
    Remove-Item -Recurse -Force $work
}
