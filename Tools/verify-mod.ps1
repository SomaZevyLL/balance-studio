#Requires -Version 5.1
<#
.SYNOPSIS
    Fast verification for Mods/Binaries/balance-studio:
      1) Roslyn C# compilation matching src/GameServer.Gateway/Modding/ModScripts.cs
      2) Node.js syntax check (node --check) for all Web/js/*.js files
      3) HTML integrity check for Web/index.html (12 sections with a nested loot filter, and unique ids)
    Also runs isolated C# behavior checks and JS navigation, translation and reference checks.
#>

[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ModDir    = (Resolve-Path (Join-Path $ScriptDir '..')).Path
$RepoRoot  = (Resolve-Path (Join-Path $ModDir '..\..\..')).Path
$TempRoot  = (Resolve-Path -LiteralPath $env:TEMP).ProviderPath
$TempName  = 'balance-studio-verify-' + [Guid]::NewGuid().ToString('N')
$TempDir   = Join-Path $TempRoot $TempName
$lifeName  = 'balance-studio-verify-' + [Guid]::NewGuid().ToString('N')
$lifeDir   = Join-Path $TempRoot $lifeName

$hasErrors = $false

function Write-Step([string]$Title) {
    Write-Host ""
    Write-Host "=== $Title ===" -ForegroundColor Cyan
}

function Write-Pass([string]$Message) {
    Write-Host "[OK] $Message" -ForegroundColor Green
}

function Write-Fail([string]$Message) {
    Write-Host "[FAIL] $Message" -ForegroundColor Red
}

function Test-IsFrameworkDll([string]$Path) {
    $name = [System.IO.Path]::GetFileNameWithoutExtension($Path)
    return $name.StartsWith('System.', [System.StringComparison]::Ordinal) -or
           $name.StartsWith('Microsoft.Win32.', [System.StringComparison]::Ordinal) -or
           $name.StartsWith('Microsoft.VisualBasic', [System.StringComparison]::Ordinal) -or
           ($name -in @('System', 'mscorlib', 'netstandard', 'WindowsBase', 'Microsoft.CSharp'))
}

function Test-IsManagedDll([string]$Path) {
    try {
        [void][System.Reflection.AssemblyName]::GetAssemblyName($Path)
        return $true
    } catch [System.BadImageFormatException] {
        return $false
    } catch {
        return $false
    }
}

function Find-LatestDotNetPath([string]$SubPath, [string]$MajorPrefix) {
    $dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnetCmd) {
        throw "dotnet CLI not found in PATH."
    }
    $dotnetRoot = Split-Path -Parent $dotnetCmd.Source
    $baseDir = Join-Path $dotnetRoot $SubPath
    if (-not (Test-Path $baseDir)) {
        throw "Directory not found: $baseDir"
    }
    $candidates = Get-ChildItem -Path $baseDir -Directory | Where-Object {
        $_.Name -like "$MajorPrefix*"
    } | Sort-Object {
        $v = $null
        if ([System.Version]::TryParse(($_.Name -split '-')[0], [ref]$v)) { $v } else { [System.Version]::new(0, 0) }
    } -Descending

    if (-not $candidates) {
        # Fallback to latest installed version regardless of major prefix
        $candidates = Get-ChildItem -Path $baseDir -Directory | Sort-Object {
            $v = $null
            if ([System.Version]::TryParse(($_.Name -split '-')[0], [ref]$v)) { $v } else { [System.Version]::new(0, 0) }
        } -Descending
    }
    if (-not $candidates) {
        throw "No versions found under $baseDir"
    }
    return $candidates[0].FullName
}

function Find-GatewayBinDir([string]$Root) {
    $candidates = @(
        (Join-Path $Root 'src\GameServer.Gateway\bin\Debug\net10.0'),
        (Join-Path $Root 'src\GameServer.Gateway\bin\Release\net10.0')
    )
    foreach ($dir in $candidates) {
        if ((Test-Path (Join-Path $dir 'GameServer.Gateway.dll')) -and
            (Test-Path (Join-Path $dir 'GameServer.Core.dll')) -and
            (Test-Path (Join-Path $dir 'GameServer.Modding.dll'))) {
            return $dir
        }
    }
    throw "Gateway build outputs not found under src/GameServer.Gateway/bin/{Debug,Release}/net10.0. Build the solution first."
}

function Resolve-ModDependencies([string]$Root, [string]$ModPath) {
    $dlls = New-Object System.Collections.Generic.List[string]

    # Any loose DLLs inside the mod folder itself (matching ModHost.ScriptReferences)
    foreach ($f in (Get-ChildItem -Path $ModPath -Filter '*.dll' -File -ErrorAction SilentlyContinue)) {
        $dlls.Add($f.FullName)
    }

    $manifestPath = Join-Path $ModPath 'mod.json'
    if (-not (Test-Path $manifestPath)) {
        return $dlls
    }

    $manifest = Get-Content -Path $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $depends = @()
    if ($manifest.depends) { $depends = @($manifest.depends) }
    if ($depends.Count -eq 0) { return $dlls }

    # Index Core module manifests (Modules/Core/**/mod.json) and Mods/**/mod.json
    $searchRoots = @(
        (Join-Path $Root 'Modules\Core'),
        (Join-Path $Root 'Mods\Binaries')
    )
    $byId = @{}
    foreach ($sr in $searchRoots) {
        if (-not (Test-Path $sr)) { continue }
        foreach ($mf in (Get-ChildItem -Path $sr -Filter 'mod.json' -Recurse -File -ErrorAction SilentlyContinue)) {
            try {
                $m = Get-Content -Path $mf.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
                $dir = $mf.DirectoryName
                $idKey = if ($m.id) { [string]$m.id } else { $mf.Directory.Name }
                $asmName = if ($m.assembly) { [string]$m.assembly } else { "$($idKey.ToLowerInvariant()).dll" }
                $binCandidate = Join-Path (Join-Path $dir 'bin') $asmName
                $directCandidate = Join-Path $dir $asmName
                $resolved = if (Test-Path $binCandidate) { $binCandidate } elseif (Test-Path $directCandidate) { $directCandidate } else { $null }
                if ($resolved) {
                    $byId[$idKey.ToLowerInvariant()] = $resolved
                }
            } catch {
                # Ignore malformed unrelated manifests
            }
        }
    }

    # Explicit fallbacks for standard Core modules
    $fallbacks = @{
        'game'      = Join-Path $Root 'Modules\Core\Game\bin\game.dll'
        'cosmetics' = Join-Path $Root 'Modules\Core\Item\Cosmetics\bin\cosmetics.dll'
    }

    foreach ($dep in $depends) {
        $key = ([string]$dep).ToLowerInvariant()
        if ($byId.ContainsKey($key)) {
            $dlls.Add($byId[$key])
        } elseif ($fallbacks.ContainsKey($key) -and (Test-Path $fallbacks[$key])) {
            $dlls.Add($fallbacks[$key])
        } else {
            throw "Required mod dependency '$dep' DLL not found (build Core modules first)."
        }
    }

    return $dlls
}

# ==============================================================================
# 1. C# Roslyn compilation (matching src/GameServer.Gateway/Modding/ModScripts.cs)
# ==============================================================================
Write-Step "1/3 C# Roslyn Compilation (balance-studio/Server)"
try {
    New-Item -Path $TempDir -ItemType Directory | Out-Null

    $sdkDir     = Find-LatestDotNetPath -SubPath 'sdk' -MajorPrefix '10.'
    $cscDll     = Join-Path $sdkDir 'Roslyn\bincore\csc.dll'
    if (-not (Test-Path $cscDll)) {
        throw "Roslyn compiler not found at: $cscDll"
    }

    $runtimeDir = Find-LatestDotNetPath -SubPath 'shared\Microsoft.NETCore.App' -MajorPrefix '10.'
    $gatewayDir = Find-GatewayBinDir -Root $RepoRoot

    $runtimeConfig = Join-Path $gatewayDir 'GameServer.Gateway.runtimeconfig.json'

    # Build reference list matching ModScripts.Platform + ModHost.ScriptReferences
    $refs = New-Object System.Collections.Generic.List[string]
    foreach ($dll in (Get-ChildItem -Path $runtimeDir -Filter '*.dll' -File)) {
        if ((Test-IsFrameworkDll $dll.FullName) -and (Test-IsManagedDll $dll.FullName)) {
            $refs.Add($dll.FullName)
        }
    }

    $coreDlls = @(
        (Join-Path $gatewayDir 'GameServer.Modding.dll'),
        (Join-Path $gatewayDir 'GameServer.Gateway.dll'),
        (Join-Path $gatewayDir 'GameServer.Core.dll')
    )
    foreach ($c in $coreDlls) {
        if (-not (Test-Path $c)) { throw "Core assembly missing: $c" }
        $refs.Add($c)
    }

    foreach ($depDll in (Resolve-ModDependencies -Root $RepoRoot -ModPath $ModDir)) {
        $refs.Add($depDll)
    }

    # The SDK builds only the verification driver. Resolve LanguageVersion.Latest
    # and compile both the scripts and StudioChecks with Gateway's own Roslyn.
    $refPath = Join-Path $TempDir 'references.txt'
    [IO.File]::WriteAllLines($refPath, [string[]]($refs | Select-Object -Unique))
    $driver = Join-Path $TempDir 'VerifyScripts.dll'
    $driverRefs = @($refs | ForEach-Object { "-r:`"$_`"" })
    foreach ($name in @('Microsoft.CodeAnalysis.dll', 'Microsoft.CodeAnalysis.CSharp.dll')) {
        $path = Join-Path $gatewayDir $name
        Copy-Item -LiteralPath $path -Destination $TempDir
        $driverRefs += "-r:`"$path`""
    }
    $rspPath = Join-Path $TempDir 'driver.rsp'
    [IO.File]::WriteAllLines($rspPath, [string[]]$driverRefs)
    # As in SDK builds, allow framework reference unification for the driver only
    # (Roslyn targets .NET 9, Gateway runs on .NET 10). Script diagnostics are unfiltered.
    & dotnet $cscDll -nologo -nowarn:1701 -target:exe "-out:$driver" "@$rspPath" (Join-Path $ScriptDir 'VerifyScripts.cs')
    if ($LASTEXITCODE -ne 0) { throw "Could not build the Roslyn verification driver." }

    foreach ($ref in $refs) {
        if ((Split-Path -Parent $ref) -ne $runtimeDir) {
            Copy-Item -LiteralPath $ref -Destination $TempDir
        }
    }
    # Runtime-only dependencies for the isolated behavior checks.
    foreach ($dll in @('GameServer.Storage.dll','GameServer.Data.dll','Microsoft.Data.Sqlite.dll','SQLitePCLRaw*.dll','runtimes/win-x64/native/e_sqlite3.dll')) {
        Copy-Item -Path (Join-Path $gatewayDir $dll) -Destination $TempDir
    }
    Push-Location -LiteralPath $TempDir
    try {
        if ($env:BS_RELEASE_ZIP) {
            $unpacked = Join-Path $TempDir 'release'
            Expand-Archive -LiteralPath $env:BS_RELEASE_ZIP -DestinationPath $unpacked
            $expected = @(Get-ChildItem -LiteralPath (Join-Path $ModDir 'Server') -Filter '*.cs' -File)
            $actual = @(Get-ChildItem -LiteralPath $unpacked -Filter '*.cs' -File)
            if (!$expected.Count -or $expected.Count -ne $actual.Count) { throw 'Wrong script count in ZIP' }
            foreach ($file in $expected) {
                if ((Get-FileHash $file.FullName).Hash -ne (Get-FileHash (Join-Path $unpacked $file.Name)).Hash) { throw $file.Name }
            }
            & dotnet exec --runtimeconfig $runtimeConfig $driver $unpacked $refPath (Join-Path $ScriptDir 'StudioChecks.cs')
            if ($LASTEXITCODE -ne 0) { throw "Release ZIP Roslyn compilation failed." }
        }
        & dotnet exec --runtimeconfig $runtimeConfig $driver $ModDir $refPath (Join-Path $ScriptDir 'StudioChecks.cs')
        if ($LASTEXITCODE -ne 0) { throw "Gateway Roslyn compilation failed." }
        $checkDll = Join-Path $TempDir 'StudioChecks.dll'
        # Owner HTTP checks use AreaFrames in the isolated QoL process even without a browser.
        Copy-Item -LiteralPath $runtimeConfig -Destination (Join-Path $TempDir 'StudioChecks.runtimeconfig.json')
        # Exercise the real mod in a pristine catalog, separate from the mutation fixtures.
        New-Item -Path $lifeDir -ItemType Directory | Out-Null
        Push-Location -LiteralPath $lifeDir
        try {
            & dotnet exec --runtimeconfig $runtimeConfig $checkDll $RepoRoot --lifecycle
            if ($LASTEXITCODE -ne 0) { throw "Mod lifecycle checks failed." }
        } finally {
            Pop-Location
        }
        & dotnet exec --runtimeconfig $runtimeConfig $checkDll $RepoRoot
        if ($LASTEXITCODE -ne 0) { throw "C# behavior checks failed." }
        # Initialize Game after WorldLoader in a fresh process using BuilderChecks' TEMP catalogs.
        & dotnet exec --runtimeconfig $runtimeConfig $checkDll $RepoRoot --forest
        if ($LASTEXITCODE -ne 0) { throw "Native forest checks failed." }
    } finally {
        Pop-Location
    }
} catch {
    $hasErrors = $true
    Write-Fail "C# check error: $($_.Exception.Message)"
} finally {
    foreach ($name in @($lifeName, $TempName)) {
        $dir = Join-Path $TempRoot $name
        if (-not (Test-Path -LiteralPath $dir)) { continue }
        $target = Get-Item -LiteralPath $dir
        if ($target.Parent.FullName -ne $TempRoot -or $target.Name -ne $name -or
            ($target.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected verification directory: $dir"
        }
        Remove-Item -LiteralPath $target.FullName -Recurse -Force
    }
}

# ==============================================================================
# 2. JavaScript syntax check (node --check)
# ==============================================================================
Write-Step "2/3 JavaScript Syntax Check (Web/js/*.js)"
try {
    $nodeCmd = Get-Command node -ErrorAction SilentlyContinue
    if (-not $nodeCmd) {
        throw "node not found in PATH."
    }
    $jsDir = Join-Path $ModDir 'Web\js'
    $jsFiles = @(Get-ChildItem -Path $jsDir -Filter '*.js' -File | Sort-Object Name)
    if ($jsFiles.Count -eq 0) {
        throw "No .js files found in $jsDir"
    }

    $browserScripts = @(Get-ChildItem -LiteralPath $ScriptDir -Filter 'verify-*-browser.js' -File | Sort-Object Name)
    foreach ($suite in 'trees', 'qol', 'p6', 'wave2', 'filter', 'cosmetics', 'death-recap', 'drop-feed', 'savestates') {
        if ($browserScripts.Name -notcontains "verify-$suite-browser.js") { throw "Missing browser suite: $suite" }
    }
    $jsFiles += $browserScripts
    $jsFailed = 0
    foreach ($js in $jsFiles) {
        $nodeOut = & node --check $js.FullName 2>&1
        if ($LASTEXITCODE -ne 0) {
            $jsFailed++
            $hasErrors = $true
            Write-Fail "$($js.Name):"
            $nodeOut | ForEach-Object { Write-Host "  $_" }
        }
    }

    if ($jsFailed -eq 0) {
        Write-Pass "Checked $($jsFiles.Count) JS files: 0 syntax errors."
        & node (Join-Path $ScriptDir 'verify-web.js')
        if ($LASTEXITCODE -ne 0) { throw "Web contract checks failed." }
        # Save States uses its own synthetic HTTP fixture outside StudioChecks.
        if ($env:BS_TOOLS_BROWSER -eq '1') {
            & node (Join-Path $ScriptDir 'verify-savestates-browser.js')
            if ($LASTEXITCODE -ne 0) { throw "Save States browser checks failed." }
        }
    }
} catch {
    $hasErrors = $true
    Write-Fail "JS check error: $($_.Exception.Message)"
}

# ==============================================================================
# 3. HTML check (Web/index.html: <section> balance & duplicate id="")
# ==============================================================================
Write-Step "3/3 HTML Integrity Check (Web/index.html)"
try {
    $indexPath = Join-Path $ModDir 'Web\index.html'
    if (-not (Test-Path $indexPath)) {
        throw "File not found: $indexPath"
    }

    $rawHtml = [System.IO.File]::ReadAllText($indexPath, [System.Text.Encoding]::UTF8)

    # P6.2d: both independent origins must load all themes before the first frame.
    $guestHtml = [IO.File]::ReadAllText((Join-Path $ModDir 'Web\portal.html'), [Text.Encoding]::UTF8)
    $studioCss = [IO.File]::ReadAllText((Join-Path $ModDir 'Web\design.css'), [Text.Encoding]::UTF8)
    $studioThemes = @('default', 'newyear-2027', 'obsidian', 'atlas', 'faridun', 'vaal', 'slate', 'parchment')
    foreach ($surface in @($rawHtml, $guestHtml)) {
        foreach ($asset in @('/design.css', '/js/studio-dom.js', '/js/studio-sprites.js', '/js/studio-ui.js', '/js/theme-manager.js')) {
            if (($surface.Split([string[]]@('"' + $asset + '"'), [StringSplitOptions]::None)).Count -ne 2) {
                throw "Each shell must load $asset exactly once."
            }
        }
        foreach ($theme in $studioThemes) {
            if (-not $surface.Contains("'$theme'") -or
                ($theme -ne 'default' -and -not $studioCss.Contains('html[data-theme="' + $theme + '"]'))) {
                throw "Missing Balance Studio theme $theme."
            }
        }
    }
    if (-not $guestHtml.Contains("includes(th)?th:'obsidian'") -or -not $rawHtml.Contains("includes(th)?th:'slate'")) {
        throw 'The initial theme must match the surface.'
    }
    foreach ($layout in @('eclipse','atlas','chronicle')) {
        if (-not $guestHtml.Contains("'" + $layout + "'")) { throw "Missing guest layout $layout." }
    }
    foreach ($asset in @('/js/portal-shell.js','/js/portal-views.js','/portal.css')) {
        if (-not $guestHtml.Contains('"' + $asset + '"') -or -not (Test-Path -LiteralPath (Join-Path $ModDir ('Web' + $asset)) -PathType Leaf)) {
            throw "Missing local portal asset $asset."
        }
    }
    Write-Pass 'Shared local assets, three guest layouts and eight initial themes checked on both listeners.'

    foreach ($asset in @('/js/admin-shell.js','/admin.css')) {
    if (($rawHtml.Split([string[]]@('"' + $asset + '"'), [StringSplitOptions]::None)).Count -ne 2 -or
        $guestHtml.Contains('"' + $asset + '"') -or
        -not (Test-Path -LiteralPath (Join-Path $ModDir ('Web' + $asset)) -PathType Leaf)) {
        throw "Missing or misplaced local admin asset $asset."
    }
}
if (([regex]::Matches($rawHtml, 'class="ad-nav-group"')).Count -ne 3 -or
    -not $rawHtml.Contains('aria-orientation="vertical"') -or -not $rawHtml.Contains('id="studioFooter"')) {
    throw 'Expected the grouped admin tablist and its own footer row.'
}
Write-Pass 'Three admin tab groups, separate action row and local admin assets checked.'

# Mask HTML comments and <script>...</script> bodies while preserving line numbers
    $maskPreservingLines = {
        param([System.Text.RegularExpressions.Match]$m)
        return ([regex]::Replace($m.Value, '[^\r\n]', ' '))
    }
    $cleanHtml = [regex]::Replace($rawHtml, '<!--[\s\S]*?-->', $maskPreservingLines)
    $cleanHtml = [regex]::Replace($cleanHtml, '<script\b[^>]*>[\s\S]*?</script>', $maskPreservingLines, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)

    $htmlOk = $true

    # 3a. Check <section> / </section> tag balance
    $lines = $cleanHtml -split "`r?`n"
    $sectionStack = New-Object System.Collections.Generic.Stack[int]
    $openCount = 0
    $closeCount = 0
    $unmatchedCloses = New-Object System.Collections.Generic.List[int]

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $lineNum = $i + 1
        $matches = [regex]::Matches($lines[$i], '</?section\b[^>]*>', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
        foreach ($m in $matches) {
            if ($m.Value.StartsWith('</', [System.StringComparison]::Ordinal)) {
                $closeCount++
                if ($sectionStack.Count -eq 0) {
                    $unmatchedCloses.Add($lineNum)
                } else {
                    [void]$sectionStack.Pop()
                }
            } else {
                $openCount++
                $sectionStack.Push($lineNum)
            }
        }
    }

    if ($cleanHtml -notmatch 'id="panelLootFilter"[^>]+data-view="filter"') {
        $hasErrors = $true
        Write-Fail "Missing loot filter view."
    }
    if (([regex]::Matches($cleanHtml, 'data-lsub="bosses"')).Count -ne 1 -or $cleanHtml -notmatch 'id="lootSubBosses"') {
        $hasErrors = $true
        Write-Fail "Expected one boss subtab in Loot."
    }
    $expectedSections = 12
    if ($openCount -ne $expectedSections -or $closeCount -ne $expectedSections) {
        $hasErrors = $true
        Write-Fail "Expected $expectedSections top-level sections."
    }
    if ($unmatchedCloses.Count -gt 0 -or $sectionStack.Count -gt 0) {
        $htmlOk = $false
        $hasErrors = $true
        Write-Fail "<section> tag mismatch (opened: $openCount, closed: $closeCount)."
        if ($unmatchedCloses.Count -gt 0) {
            Write-Host "  Unmatched </section> at line(s): $($unmatchedCloses -join ', ')"
        }
        if ($sectionStack.Count -gt 0) {
            $unclosed = @($sectionStack.ToArray())
            [Array]::Reverse($unclosed)
            Write-Host "  Unclosed <section> opened at line(s): $($unclosed -join ', ')"
        }
    } else {
        Write-Pass "<section> tags balanced ($openCount open / $closeCount close)."
    }

    # 3b. Check duplicate id="..." attributes
    $seenIds = @{}
    $duplicates = New-Object System.Collections.Generic.List[string]
    $totalIds = 0

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $lineNum = $i + 1
        $idMatches = [regex]::Matches($lines[$i], '\bid\s*=\s*"([^"]+)"', [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
        foreach ($m in $idMatches) {
            $idVal = $m.Groups[1].Value
            $totalIds++
            if ($seenIds.ContainsKey($idVal)) {
                $duplicates.Add("id=`"$idVal`" (first at line $($seenIds[$idVal]), duplicate at line $lineNum)")
            } else {
                $seenIds[$idVal] = $lineNum
            }
        }
    }

    if ($duplicates.Count -gt 0) {
        $htmlOk = $false
        $hasErrors = $true
        Write-Fail "Found $($duplicates.Count) duplicate id attribute(s) in Web/index.html:"
        foreach ($d in $duplicates) {
            Write-Host "  - $d"
        }
    } else {
        Write-Pass "No duplicate id attributes found ($totalIds unique IDs)."
    }
} catch {
    $hasErrors = $true
    Write-Fail "HTML check error: $($_.Exception.Message)"
}

Write-Host ""
if ($hasErrors) {
    Write-Host "RESULT: FAILED" -ForegroundColor Red
    exit 1
} else {
    Write-Host "RESULT: ALL CHECKS PASSED" -ForegroundColor Green
    exit 0
}
