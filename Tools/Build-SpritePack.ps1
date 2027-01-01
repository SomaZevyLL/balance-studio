#requires -Version 7.6
<#
.SYNOPSIS
  Builds the optional, private sprite pack from the installed LocalExile client.
  Reads only 2D assets through the same read-only GameFileSystem as PoEDataExtractor.
  Requires the existing PoEDataExtractor, Tools/ooz, clang++ and Windows SDK. No downloads.
#>
[CmdletBinding()]
param(
    [string] $Root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..')).Path,
    [string] $Client = (Join-Path $Root 'Client')
)
$ErrorActionPreference = 'Stop'
$pack = Join-Path $PSScriptRoot 'Sprites.local.pack'
$temp = "$pack.$([guid]::NewGuid().ToString('N')).tmp"
$worker = Join-Path $Root 'Tools\ooz\ooz_worker.mjs'
$extractor = @('Debug','Release') | ForEach-Object {
    Join-Path $Root "Tools\PoEDataExtractor\bin\$_\net10.0"
} | Where-Object { Test-Path -LiteralPath (Join-Path $_ 'PoEDataExtractor.dll') } | Select-Object -First 1
if (!$extractor -or !(Test-Path -LiteralPath $worker)) { throw 'Local PoEDataExtractor and Tools/ooz are required.' }
foreach ($name in 'LibGGPK3', 'OozSharp', 'GameServer.Data', 'PoEDataExtractor') {
    [Reflection.Assembly]::LoadFrom((Join-Path $extractor "$name.dll")) | Out-Null
}
if (!('BalanceStudio.DdsSprites' -as [type])) {
    Add-Type -Path @((Join-Path $PSScriptRoot '..\Server\StudioPng.cs'), (Join-Path $PSScriptRoot 'DdsSprites.cs'))
}

# The UI atlases use BC7. Windows' software Direct3D device handles this locally.
# A separate, short-lived helper keeps all native code out of the game server.
function Read-AtlasPixels([byte[]] $Data, [Diagnostics.Process] $Codec) {
    if ($Data.Length -lt 148 -or [Text.Encoding]::ASCII.GetString($Data,84,4) -ne 'DX10') {
        throw 'Unsupported atlas header.'
    }
    $width = [BitConverter]::ToInt32($Data,16)
    $height = [BitConverter]::ToInt32($Data,12)
    $format = [BitConverter]::ToInt32($Data,128)
    if ($width -le 0 -or $height -le 0 -or $width -gt 4096 -or $height -gt 4096) {
        throw 'Unexpected atlas dimensions.'
    }
    $pixels = [byte[]]::new($width * $height * 4)
    if ($format -in 28,29) {
        [Buffer]::BlockCopy($Data,148,$pixels,0,$pixels.Length)
    } elseif ($format -in 98,99) {
        $size = [int]([Math]::Ceiling($width/4) * [Math]::Ceiling($height/4) * 16)
        if ($size + 148 -gt $Data.Length) { throw 'Incomplete BC7 sheet.' }
        $stream = $Codec.StandardInput.BaseStream
        $stream.Write($Data,16,4)
        $stream.Write($Data,12,4)
        $stream.Write($Data,148,$size)
        $stream.Flush()
        $Codec.StandardOutput.BaseStream.ReadExactly($pixels,0,$pixels.Length)
    } else {
        throw "Unsupported atlas format $format"
    }
    return ,$pixels
}

function Add-AtlasSprites($Game, $Writer, $Index) {
    $sheets = @{}
    $common = 'Common/(Icon(Str|Int|Dex)\w*|League(Mirage|Standard))'
    $ingame = 'InGame/(Hideout/HideoutImages/[^/]+|Faridun/[^/]+|Sanctum/\w+BossIcon|Strongholds/StrongholdMapBoss\w+)'
    foreach ($manifest in 'uiimages1','uidivinationimages') {
        $raw = $null
        if (!$Game.TryReadFile("art/$manifest.txt",[ref]$raw)) { throw "Missing $manifest." }
        foreach ($line in ([Text.Encoding]::Unicode.GetString($raw).TrimStart([char]0xfeff) -split '\r?\n')) {
            if ($line -notmatch '^"([^"]+)" "([^"]+\.dds)" (\d+) (\d+) (\d+) (\d+)\s*$') { continue }
            $entry = $Matches
            $name = $entry[1]
            if ($name -notmatch "^Art/2DArt/UIImages/($common|$ingame)$" -and
                $name -notmatch '^Art/2DItems/Divination/Images/[^/]+$') { continue }
            $key = $name.ToLowerInvariant().Replace(' ', '_sp_').Replace("'", '_qt_')
            if ($key.Length -gt 220 -or $key -notmatch '^art/[a-z0-9_/-]+$' -or $Index.ContainsKey($key)) { continue }
            $file = $entry[2].ToLowerInvariant()
            if (!$sheets.ContainsKey($file)) { $sheets[$file] = [Collections.Generic.List[object]]::new() }
            $sheets[$file].Add(@($key,[int]$entry[3],[int]$entry[4],[int]$entry[5],[int]$entry[6]))
        }
    }

    $exe = Join-Path ([IO.Path]::GetTempPath()) ("bs-bc7-" + [guid]::NewGuid().ToString('N') + '.exe')
    $codec = $null
    try {
        $compiler = (Get-Command 'clang++.exe' -CommandType Application | Select-Object -First 1).Source
        & $compiler -std=c++17 -O2 (Join-Path $PSScriptRoot 'Bc7Surface.cpp') -o $exe -ld3d11 -ld3dcompiler
        if ($LASTEXITCODE -ne 0) { throw 'Could not compile the BC7 helper.' }
        $processInfo = [Diagnostics.ProcessStartInfo]::new($exe)
        $processInfo.CreateNoWindow = $true
        $processInfo.UseShellExecute = $false
        $processInfo.RedirectStandardInput = $true
        $processInfo.RedirectStandardOutput = $true
        $codec = [Diagnostics.Process]::Start($processInfo)
        foreach ($file in ($sheets.Keys | Sort-Object)) {
            $dds = $null
            if (!$Game.TryReadFile($file,[ref]$dds)) { throw "Missing local atlas $file." }
            $rgba = Read-AtlasPixels $dds $codec
            $width = [BitConverter]::ToInt32($dds,16)
            foreach ($sprite in $sheets[$file]) {
                $key, $left, $top, $right, $bottom = $sprite
                if ($Index.ContainsKey($key)) { continue }
                $png = [BalanceStudio.DdsSprites]::Crop($rgba,$width,$left,$top,$right,$bottom)
                $Index.Add($key, @([long]$Writer.BaseStream.Position, [int]$png.Length))
                $Writer.Write($png)
            }
        }
        $codec.StandardInput.Close()
        $codec.WaitForExit()
        if ($codec.ExitCode -ne 0) { throw 'BC7 worker failed.' }
    } finally {
        if ($codec) {
            $codec.StandardInput.Close()
            $codec.StandardOutput.Close()
            $codec.WaitForExit()
            $codec.Dispose()
        }
        if ([IO.File]::Exists($exe)) { [IO.File]::Delete($exe) }
    }
}

$decoder = $null
$game = $null
$writer = $null
try {
    $decoder = [PoEDataExtractor.NodeOodleDecoder]::new((Get-Command 'node' -CommandType Application | Select-Object -First 1).Source, $worker)
    $game = [GameServer.Data.Ggpk.GameFileSystem]::Open($Client, $decoder, 64MB)
    $writer = [IO.BinaryWriter]::new([IO.File]::Open($temp, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write))
    # BSI1 | index offset (i64) | PNGs | count (i32) | key (BinaryWriter UTF8), offset (i64), size (i32)
    $writer.Write([Text.Encoding]::ASCII.GetBytes('BSI1'))
    $writer.Write([long]0)
    $index = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::OrdinalIgnoreCase)
    $omitted = 0
    foreach ($path in $game.EnumeratePaths()) {
        if ($path -notmatch '^art/(2ditems|2dart/skillicons/passives/ascendants)/[a-z0-9_/ ''-]+(?:\.png)?\.dds$' -or $path.Length -gt 224) { continue }
        $key = $path.Substring(0, $path.Length - 4).ToLowerInvariant().Replace(".png", "_png").Replace(" ", "_sp_").Replace("'", "_qt_")
        if ($index.ContainsKey($key)) { continue }
        $dds = $null
        if (!$game.TryReadFile($path, [ref]$dds)) { $omitted++; continue }
        $png = [BalanceStudio.DdsSprites]::Convert($key, $dds)
        if (!$png.Length) { $omitted++; continue }
        $index.Add($key, @([long]$writer.BaseStream.Position, [int]$png.Length))
        $writer.Write($png)
        if (($index.Count % 2000) -eq 0) { Write-Output "Converted $($index.Count) sprites" }
    }
    Write-Output "Decoding local class, hideout, league and divination card sheets"
    Add-AtlasSprites $game $writer $index
    if (!$index.ContainsKey('art/2dart/uiimages/common/iconstr') -or !$index.ContainsKey('art/2ditems/divination/images/thedoctor')) {
        throw 'Incomplete client UI sheets. Existing pack has not been replaced.'
    }
    if (!$index.ContainsKey('art/2ditems/currency/currencyrerollrare') -or !$index.ContainsKey('art/2ditems/gems/fireball')) {
        throw 'Incomplete client art. Existing pack has not been replaced.'
    }
    $offset = $writer.BaseStream.Position
    $writer.Write([int]$index.Count)
    foreach ($pair in $index.GetEnumerator()) {
        $writer.Write([string]$pair.Key)
        $writer.Write([long]$pair.Value[0])
        $writer.Write([int]$pair.Value[1])
    }
    $writer.BaseStream.Position = 4
    $writer.Write([long]$offset)
    $writer.Dispose()
    $writer = $null
    [IO.File]::Move($temp, $pack, $true)
    Write-Output "$($index.Count) local PNG sprites, $omitted skipped. Reload Balance Studio after rebuilding."
}
finally {
    if ($writer) { $writer.Dispose() }
    if ($game) { $game.Dispose() }
    if ($decoder) { $decoder.Dispose() }
    if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
}
