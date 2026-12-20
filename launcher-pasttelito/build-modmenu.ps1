# ItsNotPasttelito VI - builds the optional mod menu from source: ViceHook (script hook, MIT) and
# Kerosene (the menu, MIT), with MinHook (BSD-2). Every source is pinned to a commit; nothing
# prebuilt is downloaded. Two small changes are made to fit larp without touching larp:
#  - ViceHook loads the .asi plugins in mods\plugins\ (where the launcher puts Kerosene: larp itself loads every
#    .dll/.asi directly in mods\ but not in subfolders) and then those beside it in mods\, as the original does and
#    the guides of the mods say. One of the same name in both is loaded once.
#  - Kerosene's automatic keys under larp move off larp's own (F5 on foot, F6 mouse, F7 first
#    person, F8 vehicle camera, F9 panel, F10 settings; larp 1.3.0 still has them): menu F4, clean mode F3,
#    ghost F2, noclip F11, first person F12. F2 is only taken in GIMZZY's larp build, not in larp's own.
#
#   powershell -File launcher-pasttelito\build-modmenu.ps1 [-Out target\modmenu] [-Sources <folder>]
#                                                         [-KeroseneZip <zip>] [-KeroseneFromSource]
#
# -Sources: a folder holding clones named vicehook, kerosene and minhook (they are checked out at the
# pinned commits in a copy); without it they are cloned from GitHub into target\modmenu-src.
# Since 1.0.11 the package carries Kerosene's OFFICIAL release for larp (the same zip the launcher updates
# from, Kerosene.cs), pinned below by tag, SHA-256 and commit: only its mods\Kerosene.asi and mods\Kerosene\
# are used (never its ViceHook.dll nor bin\xinput1_4.dll), and its imports must all be in our ViceHook.dll.
# The launcher writes Kerosene's keys out (menu F4, clean F3, ghost F1, noclip F11, first person F12) before
# each start, so the official automatic keys under larp (F5 menu, F8 clean) never apply.
# -KeroseneZip: that zip already downloaded (else it is fetched from GitHub). -KeroseneFromSource: the
# old way, Kerosene built from the pinned commit with the key changes above.
# Output: <Out>\ViceHook.dll, <Out>\plugins\Kerosene.asi, <Out>\plugins\Kerosene\ (the menu's data),
# <Out>\licenses\, <Out>\modmenu-version.txt, <Out>\kerosene-official.txt (official only).
param(
    [string]$Out = "",
    [string]$Sources = "",
    [string]$KeroseneZip = "",
    [switch]$KeroseneFromSource
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Out) { $Out = Join-Path $root 'target\modmenu' }

# Kerosene's official release for larp (github.com/ACDevkit/Kerosene/releases), as GitHub gives its digest.
$official = @{ Tag = 'v0.13.1-alpha'; Zip = 'Kerosene-0.13.1-alpha-larp.zip'
               Sha256 = 'c52a9c74a5204abc10d77c9ac7b42534f9a026adea42d8bdcd27c3c6240cf1ba'
               Commit = '732dd890f33b16819bf4bd81edee52bba9d55f87' }

$pins = @(
    @{ Name = 'vicehook'; Url = 'https://github.com/ACDevkit/vicehook.git'; Commit = '48e0e7f59c7566a8e2a926abe9a1c4c46d49e092' },  # tag kerosene-vicehook-0.13.0: the ViceHook Kerosene 0.13 draws its vehicle pictures with
    @{ Name = 'kerosene'; Url = 'https://github.com/ACDevkit/Kerosene.git'; Commit = 'ceb9154eab26385e9837bc8ff809ce5fcecc3049' },  # 0.10.0-alpha
    @{ Name = 'minhook';  Url = 'https://github.com/TsudaKageyu/minhook.git'; Commit = '9fbd087432700d73fc571118d6a9697a36443d88' }   # v1.3.3
)

$work = Join-Path $root 'target\modmenu-work'
if (Test-Path $work) { Remove-Item -Recurse -Force $work }
New-Item -ItemType Directory -Force $work | Out-Null
foreach ($p in $pins) {
    $dst = Join-Path $work $p.Name
    $src = if ($Sources) { Join-Path $Sources $p.Name } else { $p.Url }
    git clone -q --no-checkout $src $dst
    if ($LASTEXITCODE -ne 0) { throw "clone of $($p.Name) failed" }
    git -C $dst -c advice.detachedHead=false checkout -q $p.Commit
    if ($LASTEXITCODE -ne 0) { throw "$($p.Name): commit $($p.Commit) not found" }
    $head = (git -C $dst rev-parse HEAD).Trim()
    if ($head -ne $p.Commit) { throw "$($p.Name) is at $head, expected $($p.Commit)" }
}

# One exact change in a file: the text must be there exactly once.
function Edit-Once([string]$file, [string]$from, [string]$to) {
    $t = [IO.File]::ReadAllText($file)
    $nl = if ($t.Contains("`r`n")) { "`r`n" } else { "`n" }  # the file's own line ends
    $from = $from -replace "`r?`n", $nl; $to = $to -replace "`r?`n", $nl
    $n = ([regex]::Matches($t, [regex]::Escape($from))).Count
    if ($n -ne 1) { throw "$file : expected the text once, found it $n times: $from" }
    [IO.File]::WriteAllText($file, $t.Replace($from, $to), (New-Object Text.UTF8Encoding($false)))
}
$core = Join-Path $work 'vicehook\src\core.cpp'
Edit-Once $core @'
    WIN32_FIND_DATAW fd;
    HANDLE h = FindFirstFileW((g_dir + L"\\*.asi").c_str(), &fd);
    if (h == INVALID_HANDLE_VALUE) {
        vhLog("no .asi plugins in %s (ViceMenu.asi and other plugins go beside ViceHook.dll)", utf8(g_dir).c_str());
        return 0;
    }
'@ @'
    struct Found { const wchar_t* sub; std::wstring file; };  // ItsNotPasttelito VI: those in plugins\ and those beside this DLL
    std::vector<Found> found;
    for (const wchar_t* sub : {L"\\plugins", L""}) {
        WIN32_FIND_DATAW one;
        HANDLE h = FindFirstFileW((g_dir + sub + L"\\*.asi").c_str(), &one);
        if (h == INVALID_HANDLE_VALUE) continue;
        do {
            bool twice = false;
            for (auto& f : found) twice = twice || _wcsicmp(f.file.c_str(), one.cFileName) == 0;
            if (twice) vhLog("plugin %s is in the plugins folder too: that one is used", utf8(one.cFileName).c_str());
            else found.push_back({sub, one.cFileName});
        } while (FindNextFileW(h, &one));
        FindClose(h);
    }
    if (found.empty()) {
        vhLog("no .asi plugins in %s nor in its plugins folder", utf8(g_dir).c_str());
        return 0;
    }
'@
Edit-Once $core @'
        CreateDirectoryW(copies.c_str(), nullptr);
    }
    do {
        std::wstring path = g_dir + L"\\" + fd.cFileName;
'@ @'
        CreateDirectoryW(copies.c_str(), nullptr);
        CreateDirectoryW((copies + L"p").c_str(), nullptr);  // those of plugins\ (unshadow)
    }
    for (const Found& one : found) {
        struct { const wchar_t* cFileName; } fd{one.file.c_str()};
        std::wstring path = g_dir + one.sub + L"\\" + fd.cFileName;
'@
Edit-Once $core 'std::wstring copy = copies + L"\\" + fd.cFileName;' 'std::wstring copy = copies + (*one.sub ? L"p\\" : L"\\") + fd.cFileName;'
Edit-Once $core @'
    } while (FindNextFileW(h, &fd));
    FindClose(h);
    return g_plugins.size();
'@ @'
    }
    return g_plugins.size();
'@
Edit-Once $core 'return g_dir + wcsrchr(path, L''\\'');' @'
const wchar_t* name = wcsrchr(path, L'\\');
    return g_dir + (name[-1] == L'p' ? L"\\plugins" : L"") + name;
'@
$cml = Join-Path $work 'vicehook\CMakeLists.txt'
$t = [IO.File]::ReadAllText($cml); $a = $t.IndexOf('find_package(Python3 REQUIRED'); $e = 'add_custom_target(nativedb_page ALL DEPENDS ${CMAKE_BINARY_DIR}/natives.html)'; $z = $t.IndexOf($e)
if ($a -lt 0 -or $z -lt $a) { throw 'ViceHook CMakeLists.txt: the native database page is not where expected' }
[IO.File]::WriteAllText($cml, $t.Substring(0, $a) + '# (the site page needs Python: not built here)' + $t.Substring($z + $e.Length), (New-Object Text.UTF8Encoding($false)))
$ui = Join-Path $work 'kerosene\src\ui.cpp'
Edit-Once $ui 'const int kAutoLarp[] = {VK_F5, VK_F8, VK_F4, VK_F11, VK_F12};' 'const int kAutoLarp[] = {VK_F4, VK_F3, VK_F2, VK_F11, VK_F12};  // ItsNotPasttelito VI: off larp''s F5-F10'
Edit-Once $ui @'
    if (layer() == Layer::Larp && (vk == VK_F2 || vk == VK_F6 || vk == VK_F7 || vk == VK_F9 || vk == VK_F10)) {
        if (who) *who = vk == VK_F2 ? "the mouse release in GIMZZY's larp" : vk == VK_F6 ? "larp's mouse release"
                      : vk == VK_F7 ? "larp's first-person view" : vk == VK_F9 ? "larp's performance panel" : "larp's settings menu";
'@ @'
    if (layer() == Layer::Larp && vk >= VK_F5 && vk <= VK_F10) {
        if (who) *who = vk == VK_F9 ? "larp's performance panel" : vk == VK_F10 ? "larp's settings menu"
                      : vk == VK_F5 ? "larp's on-foot mode" : vk == VK_F6 ? "larp's mouse release"
                      : vk == VK_F7 ? "larp's first-person view" : "larp's vehicle camera";
'@

# MSVC x64 (Visual Studio or its Build Tools).
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) { throw 'no Visual Studio / Build Tools (vswhere.exe) for the mod menu' }
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vs) { throw 'no MSVC x64 tools' }
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$cmake = Join-Path $vs 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
if (-not (Test-Path $cmake)) { throw 'no CMake in Visual Studio / Build Tools (C++ CMake tools for Windows) for ViceHook' }

$b = Join-Path $work 'build'
New-Item -ItemType Directory -Force $b | Out-Null
$cmd = @"
@echo off
call "$vcvars" >nul || exit /b 1
cd /d "$work"
set CF=/nologo /O2 /MT /utf-8 /DNOMINMAX /D_CRT_SECURE_NO_WARNINGS
cl %CF% /c /Iminhook\include /Fobuild\ minhook\src\buffer.c minhook\src\hook.c minhook\src\trampoline.c minhook\src\hde\hde64.c || exit /b 1
lib /nologo /out:build\minhook.lib build\buffer.obj build\hook.obj build\trampoline.obj build\hde64.obj || exit /b 1
"$cmake" -S vicehook -B build\vh -G Ninja -DCMAKE_BUILD_TYPE=Release >build\vh-configure.log 2>&1 || (type build\vh-configure.log & exit /b 1)
"$cmake" --build build\vh --target ViceHook >build\vh-build.log 2>&1 || (type build\vh-build.log & exit /b 1)
copy /y build\vh\ViceHook.dll build\ >nul || exit /b 1
copy /y build\vh\ViceHook.lib build\ >nul || exit /b 1
mkdir build\k 2>nul
cl %CF% /std:c++17 /EHsc /LD /Ikerosene\sdk\vicehook\inc /Ikerosene\src /Fobuild\k\ kerosene\src\*.cpp /link /LIBPATH:build ViceHook.lib user32.lib gdi32.lib /OUT:build\Kerosene.asi || exit /b 1
"@
$bat = Join-Path $work 'build.cmd'
[IO.File]::WriteAllText($bat, $cmd, (New-Object Text.ASCIIEncoding))
cmd /c "`"$bat`""
if ($LASTEXITCODE -ne 0) { throw 'mod menu build failed' }

if (Test-Path $Out) { Remove-Item -Recurse -Force $Out }
$plugins = Join-Path $Out 'plugins'
New-Item -ItemType Directory -Force $plugins, (Join-Path $Out 'licenses') | Out-Null
Copy-Item (Join-Path $b 'ViceHook.dll') $Out
[IO.File]::WriteAllText((Join-Path $Out 'vicehook.sha256'), (Get-FileHash (Join-Path $Out 'ViceHook.dll')).Hash.ToLowerInvariant())
Copy-Item (Join-Path $b 'Kerosene.asi') $plugins
Copy-Item -Recurse (Join-Path $work 'kerosene\data') (Join-Path $plugins 'Kerosene')
# Files the menu writes for the player (never shipped, so an update never overwrites them).
foreach ($f in 'settings.ini', 'state.ini', 'outfits.ini', 'bookmarks.txt', 'locations_fixes.txt', 'selftest.run', 'lab.run') {
    $x = Join-Path $plugins "Kerosene\$f"; if (Test-Path $x) { Remove-Item -Force $x }
}
$lic = Join-Path $Out 'licenses'
Copy-Item (Join-Path $work 'vicehook\LICENSE') (Join-Path $lic 'ViceHook-LICENSE.txt')
Copy-Item (Join-Path $work 'vicehook\NOTICE.md') (Join-Path $lic 'ViceHook-NOTICE.md')
Copy-Item (Join-Path $work 'kerosene\LICENSE') (Join-Path $lic 'Kerosene-LICENSE.txt')
Copy-Item (Join-Path $work 'kerosene\release\THIRD-PARTY.txt') (Join-Path $lic 'Kerosene-THIRD-PARTY.txt')
Copy-Item (Join-Path $work 'minhook\LICENSE.txt') (Join-Path $lic 'MinHook-LICENSE.txt')
$keroseneCommit = $pins[1].Commit
if (-not $KeroseneFromSource) {
    # The official Kerosene in place of the one built here.
    $zip = $KeroseneZip
    if (-not $zip) {
        $zip = Join-Path $work $official.Zip
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        (New-Object Net.WebClient).DownloadFile("https://github.com/ACDevkit/Kerosene/releases/download/$($official.Tag)/$($official.Zip)", $zip)
    }
    $sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash.ToLowerInvariant()
    if ($sha -ne $official.Sha256) { throw "Kerosene $($official.Tag): SHA-256 $sha, expected $($official.Sha256)" }
    $kx = Join-Path $work 'kerosene-official'
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $kx)
    $kasi = Join-Path $kx 'mods\Kerosene.asi'; $kdata = Join-Path $kx 'mods\Kerosene'
    if (-not (Test-Path $kasi) -or -not (Test-Path (Join-Path $kdata 'banner.png'))) { throw "Kerosene $($official.Tag): no mods\Kerosene.asi or mods\Kerosene in the zip" }
    # Every function it takes from ViceHook.dll must be in ours.
    $dumpbin = Get-ChildItem (Join-Path $vs 'VC\Tools\MSVC') -Recurse -Filter dumpbin.exe | Where-Object { $_.FullName -match 'Hostx64\\x64' } | Select-Object -First 1
    $imports = (& $dumpbin.FullName /nologo "/imports:ViceHook.dll" $kasi) -join "`n"
    $imports = $imports.Substring(0, [Math]::Max(0, $imports.IndexOf('Summary')))   # (not the section sizes after it)
    $need = $imports -split "`n" | Where-Object { $_ -match '^\s+[0-9A-F]+\s+(\S+)$' } | ForEach-Object { $Matches[1] }
    $have = & $dumpbin.FullName /nologo /exports (Join-Path $Out 'ViceHook.dll') | Where-Object { $_ -match '^\s+\d+\s+[0-9A-F]+\s+[0-9A-F]+\s+(\S+)' } | ForEach-Object { $Matches[1] }
    if (-not $need) { throw "Kerosene $($official.Tag): it imports nothing from ViceHook.dll" }
    $missing = $need | Where-Object { $have -notcontains $_ }
    if ($missing) { throw "Kerosene $($official.Tag) needs from ViceHook.dll what ours lacks: $($missing -join ', ')" }
    Remove-Item -Recurse -Force (Join-Path $plugins 'Kerosene'), (Join-Path $plugins 'Kerosene.asi')
    Copy-Item $kasi $plugins
    Copy-Item -Recurse $kdata (Join-Path $plugins 'Kerosene')
    foreach ($f in 'settings.ini', 'state.ini', 'outfits.ini', 'bookmarks.txt', 'locations_fixes.txt', 'selftest.run', 'lab.run') {
        $x = Join-Path $plugins "Kerosene\$f"; if (Test-Path $x) { Remove-Item -Force $x }
    }
    Copy-Item -Force (Join-Path $kx 'licenses\Kerosene-LICENSE.txt') (Join-Path $lic 'Kerosene-LICENSE.txt')
    Copy-Item -Force (Join-Path $kx 'licenses\THIRD-PARTY.txt') (Join-Path $lic 'Kerosene-THIRD-PARTY.txt')
    [IO.File]::WriteAllText((Join-Path $Out 'kerosene-official.txt'), $official.Tag)
    $keroseneCommit = $official.Commit
}
[IO.File]::WriteAllText((Join-Path $Out 'modmenu-version.txt'), "kerosene=$keroseneCommit vicehook=$($pins[0].Commit)`r`n")
[IO.File]::WriteAllText((Join-Path $Out 'locations.sha256'), (Get-FileHash (Join-Path $plugins 'Kerosene\locations.txt')).Hash.ToLowerInvariant())
"Mod menu built: $Out (ViceHook $($pins[0].Commit.Substring(0,7)), Kerosene " + $(if ($KeroseneFromSource) { $keroseneCommit.Substring(0,7) + ' built here' } else { "$($official.Tag) official" }) + ", MinHook v1.3.3)"

# Record the final packaged bytes after the official payload has been selected.
$manifest = Join-Path $Out '.pasttelito-menu.sha256'
$base = (Resolve-Path -LiteralPath $Out).Path.TrimEnd('\')
$lines = Get-ChildItem -LiteralPath $base -File -Recurse | Where-Object { $_.FullName -ne $manifest } | ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() + ' ' + $_.FullName.Substring($base.Length + 1)
}
[IO.File]::WriteAllLines($manifest, [string[]]$lines)
