# Builds "ItsNotPasttelito VI.exe" with the C# compiler of the .NET Framework that every Windows 10/11
# has (no SDK, nothing downloaded). Output: target\pasttelito\ beside this folder's repository root.
#   powershell -ExecutionPolicy Bypass -File launcher-pasttelito\build-pasttelito.ps1 [-Larp <Larp folder>] [-Version 1.0.0] [-Repo owner/name] [-Package]
# -Larp: the unpacked folder of larp's official package (larp-more-better, the one with bin\). larp itself is not copied (the player downloads the engine
#   in the launcher): only the NVIDIA, AMD and Microsoft files of its bin\ that other engines need and do not bring
#   (dlss, fsr, D3D12 and the C++ runtime), to target\pasttelito\engine-files\bin\.
# -Version: the launcher's version (the GitHub release's tag must be the same, e.g. v1.0.1).
# -Repo: the GitHub repository the launcher looks for updates in ("owner/name"; empty: no updates).
# -ModMenu: the folder build-modmenu.ps1 made (ViceHook.dll, plugins\, licenses\), copied to engine-files\menu\.
# -Package: also the zip to attach to the GitHub release (target\pasttelito-release\ItsNotPasttelito-VI-<version>.zip).
param([string]$Larp = '', [string]$ModMenu = '', [string]$Version = '1.0.0', [string]$Repo = '', [switch]$Package)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path $here -Parent
$out = Join-Path $root 'target\pasttelito'
$assets = Join-Path $here 'assets'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path $csc)) { throw "No .NET Framework 4 compiler at $csc" }
New-Item -ItemType Directory -Force $out | Out-Null

# Icon: the 256 px picture for the window and a .ico (16..256, PNG inside) for the exe.
Add-Type -AssemblyName System.Drawing
$src = Join-Path $assets 'ItsNotPasttelito.png'
$png256 = Join-Path $assets 'icon-256.png'
$ico = Join-Path $assets 'ItsNotPasttelito.ico'
if (-not (Test-Path $ico) -or (Get-Item $src).LastWriteTime -gt (Get-Item $ico).LastWriteTime) {
    $img = [Drawing.Image]::FromFile($src)
    function Get-Png([int]$size, [Drawing.Rectangle]$crop) {
        $bmp = New-Object Drawing.Bitmap $size, $size
        $g = [Drawing.Graphics]::FromImage($bmp)
        $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.DrawImage($img, (New-Object Drawing.Rectangle 0, 0, $size, $size), $crop, [Drawing.GraphicsUnit]::Pixel)
        $g.Dispose()
        $ms = New-Object IO.MemoryStream
        $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
        , $ms.ToArray()
    }
    $s = [Math]::Min($img.Width, $img.Height)
    # Big sizes: the whole square picture. Small ones: the cupcake's face, so it reads at 16-32 px.
    $whole = New-Object Drawing.Rectangle 0, 0, $s, $s
    $face = New-Object Drawing.Rectangle ([int]($s * 0.27)), ([int]($s * 0.02)), ([int]($s * 0.52)), ([int]($s * 0.52))
    [IO.File]::WriteAllBytes($png256, (Get-Png 256 $whole))
    $sizes = 16, 24, 32, 48, 64, 128, 256
    $blobs = foreach ($z in $sizes) { , (Get-Png $z $(if ($z -le 32) { $face } else { $whole })) }
    $ms = New-Object IO.MemoryStream
    $bw = New-Object IO.BinaryWriter $ms
    $bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $z = $sizes[$i]; $b = $blobs[$i]
        $bw.Write([byte]($z % 256)); $bw.Write([byte]($z % 256)); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([UInt16]1); $bw.Write([UInt16]32); $bw.Write([UInt32]$b.Length); $bw.Write([UInt32]$offset)
        $offset += $b.Length
    }
    foreach ($b in $blobs) { $bw.Write($b) }
    $bw.Flush()
    [IO.File]::WriteAllBytes($ico, $ms.ToArray())
    $img.Dispose()
    Write-Host "Icon made: $ico"
}

$exe = Join-Path $out 'ItsNotPasttelito VI.exe'
$wpf = Join-Path $fw 'WPF'
$refs = @(
    (Join-Path $wpf 'PresentationFramework.dll'), (Join-Path $wpf 'PresentationCore.dll'), (Join-Path $wpf 'WindowsBase.dll'),
    (Join-Path $fw 'System.Xaml.dll'), (Join-Path $fw 'System.Xml.dll'), (Join-Path $fw 'System.Windows.Forms.dll'),
    (Join-Path $fw 'System.Web.Extensions.dll'), (Join-Path $fw 'System.IO.Compression.dll'), (Join-Path $fw 'System.IO.Compression.FileSystem.dll'), (Join-Path $fw 'Microsoft.VisualBasic.dll')
) | ForEach-Object { "/r:$_" }
# The version and the update repository, written into the program.
if ($Version -notmatch '^\d+(\.\d+){1,3}$') { throw "-Version must be like 1.0.1 (got '$Version')" }
if ($Repo -and $Repo -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { throw "-Repo must be owner/name (got '$Repo')" }
$gen = Join-Path $root 'target\pasttelito-obj'
New-Item -ItemType Directory -Force $gen | Out-Null
$info = Join-Path $gen 'BuildInfo.g.cs'
$infoText = "namespace Pasttelito { public static class BuildInfo { public const string Version = `"$Version`"; public const string Repo = `"$Repo`"; } }"
[IO.File]::WriteAllText($info, $infoText)
$sources = @(Get-ChildItem -LiteralPath $here -Filter *.cs | ForEach-Object { $_.FullName }) + $info
$cscArgs = @('/nologo', '/target:winexe', '/optimize+', '/platform:anycpu', '/utf8output', "/out:$exe", "/win32icon:$ico",
    "/resource:$(Join-Path $here 'Main.xaml'),Pasttelito.Main.xaml", "/resource:$png256,Pasttelito.icon.png") + $refs + $sources
# The profiles' default photos (avatares\*.jpg|png), inside the exe as Pasttelito.avatar.<name>.
$avatars = Join-Path $here 'avatares'
if (Test-Path -LiteralPath $avatars) {
    foreach ($a in Get-ChildItem -LiteralPath $avatars -File | Where-Object { $_.Extension -match '^\.(jpg|jpeg|png)$' } | Sort-Object Name) {
        $cscArgs += "/resource:$($a.FullName),Pasttelito.avatar.$($a.Name)"
    }
}
$cscArgs += "/resource:$(Join-Path $here 'legacy-sha256.txt'),Pasttelito.legacy"
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }
$filesOut = Join-Path $out 'engine-files'
$needed = 'dlss\nvngx_dlss.dll', 'dlss\nvngx_dlssd.dll', 'dlss\nvngx_dlssg.dll',
    'fsr\amd_fidelityfx_loader_dx12.dll', 'fsr\amd_fidelityfx_upscaler_dx12.dll', 'fsr\amd_fidelityfx_framegeneration_dx12.dll',
    'D3D12\D3D12Core.dll', 'D3D12\d3d12SDKLayers.dll', 'msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll'
if ($Larp) {
    $from = Join-Path (Resolve-Path -LiteralPath $Larp).Path.TrimEnd('\') 'bin'
    if (Test-Path $filesOut) { Remove-Item -Recurse -Force $filesOut }
    foreach ($f in $needed) {
        $file = Join-Path $from $f
        if (-not (Test-Path -LiteralPath $file)) { throw "-Larp: no $f in $from" }
        $to = Join-Path $filesOut "bin\$f"
        New-Item -ItemType Directory -Force (Split-Path $to -Parent) | Out-Null
        Copy-Item -LiteralPath $file -Destination $to
    }
    Write-Host "engine files copied beside it: $filesOut"
}
if ($ModMenu) {
    # The optional mod menu, copied into each engine the player installs: the engine loads mods\ViceHook.dll itself, ViceHook loads mods\plugins\*.asi.
    $mfrom = (Resolve-Path -LiteralPath $ModMenu).Path.TrimEnd('\')
    if (-not (Test-Path (Join-Path $mfrom 'ViceHook.dll')) -or -not (Test-Path (Join-Path $mfrom 'plugins\Kerosene.asi'))) { throw "-ModMenu: no ViceHook.dll or plugins\Kerosene.asi in $mfrom" }
    $modsOut = Join-Path $filesOut 'menu'
    if (Test-Path $modsOut) { Remove-Item -Recurse -Force $modsOut }
    New-Item -ItemType Directory -Force $modsOut | Out-Null
    Copy-Item -Path (Join-Path $mfrom '*') -Destination $modsOut -Recurse -Force
    Write-Host "mod menu copied: $modsOut"
}
Write-Host "Built: $exe (version $Version, updates: $(if ($Repo) { $Repo } else { 'none' }))"

if ($Package) {
    # The zip for the GitHub release: the launcher, engine-files\, the readme, the licence and THIRD-PARTY.txt.
    foreach ($f in $needed) { if (-not (Test-Path (Join-Path $filesOut "bin\$f"))) { throw "-Package needs engine-files\bin\$f beside the launcher (give -Larp)" } }
    $rel = Join-Path $root 'target\pasttelito-release'
    $stage = Join-Path $rel "ItsNotPasttelito-VI-$Version"
    if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
    New-Item -ItemType Directory -Force $stage | Out-Null
    Copy-Item -LiteralPath $exe, (Join-Path $here 'README.md') -Destination $stage
    Copy-Item -LiteralPath $filesOut -Destination $stage -Recurse
    $license = Join-Path $root 'LICENSE'
    if (-not (Test-Path $license)) { throw "No LICENSE at $license" }
    Copy-Item -LiteralPath $license -Destination $stage
    $third = @(
        'ItsNotPasttelito VI does not include an engine: larp, Vodka or another is downloaded by the launcher when you choose it.',
        '',
        'The NVIDIA (DLSS), AMD (FSR) and Microsoft (D3D12, Visual C++ runtime) DLLs in engine-files\bin come',
        "unchanged from larp's official package (larp-more-better v0.6.3: https://github.com/larp-more-better/larp-more-better),",
        'each under its own licence.'
    )
    if (Test-Path (Join-Path $filesOut 'menu\ViceHook.dll')) {
        $third += @('', 'The optional mod menu in engine-files\menu (off by default), put together by build-modmenu.ps1:',
            '  ViceHook (MIT) - https://github.com/0x000NULL/vicehook (larp-support branch of https://github.com/ACDevkit/vicehook), built from source,',
            '  Kerosene (MIT) - https://github.com/ACDevkit/Kerosene, its official release unchanged, MinHook (BSD-2-Clause) - https://github.com/TsudaKageyu/minhook.',
            '  Their licences and third-party notes: engine-files\menu\licenses\.')
    }
    $third = $third -join "`r`n"
    [IO.File]::WriteAllText((Join-Path $stage 'THIRD-PARTY.txt'), $third + "`r`n")
    $zip = Join-Path $rel "ItsNotPasttelito-VI-$Version.zip"
    # (The updater up to 1.0.15 leaves out everything under a folder called mods: none may be in the package.)
    if (Get-ChildItem -Recurse -Directory $stage | Where-Object { $_.Name -eq 'mods' }) { throw 'a folder called mods is in the package' }
    if (Test-Path $zip) { Remove-Item -Force $zip }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
    $hash = (Get-FileHash -Algorithm SHA256 $zip).Hash.ToLowerInvariant()
    Write-Host "Package: $zip"
    Write-Host "SHA-256: $hash"
}
