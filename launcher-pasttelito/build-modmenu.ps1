# ItsNotPasttelito VI - builds the optional mod menu from source: ViceHook (script hook, MIT) and
# Kerosene (the menu, MIT), with MinHook (BSD-2). Every source is pinned to a commit; nothing
# prebuilt is downloaded. Two small changes are made to fit larp without touching larp:
#  - ViceHook loads its .asi plugins from mods\plugins\ (larp itself loads every .dll/.asi directly
#    in mods\ but not in subfolders), so the menu is never loaded twice.
#  - Kerosene's automatic keys under larp move off larp's own (F5 on foot, F6 mouse, F7 first
#    person, F8 vehicle camera, F9 panel, F10 settings; larp 1.3.0 still has them): menu F4, clean mode F3,
#    ghost F2, noclip F11, first person F12. F2 is only taken in GIMZZY's larp build, not in larp's own.
#
#   powershell -File launcher-pasttelito\build-modmenu.ps1 [-Out target\modmenu] [-Sources <folder>]
#
# -Sources: a folder holding clones named vicehook, kerosene and minhook (they are checked out at the
# pinned commits in a copy); without it they are cloned from GitHub into target\modmenu-src.
# Output: <Out>\ViceHook.dll, <Out>\plugins\Kerosene.asi, <Out>\plugins\Kerosene\ (the menu's data),
# <Out>\licenses\.
param(
    [string]$Out = "",
    [string]$Sources = ""
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Out) { $Out = Join-Path $root 'target\modmenu' }

$pins = @(
    @{ Name = 'vicehook'; Url = 'https://github.com/ACDevkit/vicehook.git'; Commit = '1f455cf52d5d4e4d722792cc6cebd95b3d009377' },  # larp-support: ViceHook 0.3.2 + larp, overlay over the window in front (Kerosene 0.10.0's)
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
Edit-Once $core 'FindFirstFileW((g_dir + L"\\*.asi").c_str(), &fd);' 'FindFirstFileW((g_dir + L"\\plugins\\*.asi").c_str(), &fd);'
Edit-Once $core 'std::wstring path = g_dir + L"\\" + fd.cFileName;' 'std::wstring path = g_dir + L"\\plugins\\" + fd.cFileName;'
Edit-Once $core 'return g_dir + wcsrchr(path, L''\\'');' 'return g_dir + L"\\plugins" + wcsrchr(path, L''\\'');'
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

$b = Join-Path $work 'build'
New-Item -ItemType Directory -Force $b | Out-Null
$cmd = @"
@echo off
call "$vcvars" >nul || exit /b 1
cd /d "$work"
set CF=/nologo /O2 /MT /utf-8 /DNOMINMAX /D_CRT_SECURE_NO_WARNINGS
cl %CF% /c /Iminhook\include /Fobuild\ minhook\src\buffer.c minhook\src\hook.c minhook\src\trampoline.c minhook\src\hde\hde64.c || exit /b 1
lib /nologo /out:build\minhook.lib build\buffer.obj build\hook.obj build\trampoline.obj build\hde64.obj || exit /b 1
cl %CF% /DWIN32_LEAN_AND_MEAN /std:c++17 /EHa /LD /Iminhook\include /Fobuild\ vicehook\src\core.cpp vicehook\src\overlay.cpp vicehook\src\console.cpp vicehook\src\trace.cpp vicehook\src\input.cpp vicehook\src\spawn.cpp /link build\minhook.lib psapi.lib user32.lib gdi32.lib ole32.lib /OUT:build\ViceHook.dll /IMPLIB:build\ViceHook.lib || exit /b 1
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
"Mod menu built: $Out (ViceHook $($pins[0].Commit.Substring(0,7)), Kerosene $($pins[1].Commit.Substring(0,7)), MinHook v1.3.3)"
