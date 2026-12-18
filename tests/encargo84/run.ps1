$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$test = Join-Path $root ('target\check84-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $test | Out-Null
$env:TEMP = $env:TMP = $test
$env:PASTTELITO_HOME = Join-Path $test 'home'
$env:LOCALAPPDATA = Join-Path $test 'local'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = 'WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase','System.Xaml','System.Xml','System.Windows.Forms','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem','Microsoft.VisualBasic' | ForEach-Object { "/r:$fw\$_.dll" }
$sources = Get-ChildItem (Join-Path $root 'launcher-pasttelito\*.cs') | ForEach-Object { $_.FullName }
$exe = Join-Path $test 'test.exe'
# Keep synthetic binaries confined to the test catalog.
$catalog = "$test\legacy-sha256.txt"
Copy-Item "$root\launcher-pasttelito\legacy-sha256.txt" $catalog
$fixtures = @{hook14='ViceHook.dll'; asi14='plugins\Kerosene.asi'; official14='plugins\Kerosene.asi'; core14='vicex\vicex_core.dll'; loader14='vicex.dll'}
foreach ($key in $fixtures.Keys) {
    [IO.File]::WriteAllText("$test\$key", $key)
    $hash = (Get-FileHash "$test\$key").Hash.ToLowerInvariant()
    Add-Content $catalog "$hash $($fixtures[$key])" -Encoding ASCII
}
& "$fw\csc.exe" "/resource:$test\legacy-sha256.txt,Pasttelito.legacy" /nologo /utf8output /main:Pasttelito.Sandbox "/out:$exe" "/resource:$root\launcher-pasttelito\Main.xaml,Pasttelito.Main.xaml" @refs @sources "$root\target\pasttelito-obj\BuildInfo.g.cs" "$PSScriptRoot\Sandbox.cs" "$PSScriptRoot\Migration.cs"
if ($LASTEXITCODE) { throw 'csc' }
& $exe
if ($LASTEXITCODE) { throw 'Sandbox' }
Copy-Item -LiteralPath $exe -Destination "$test\larp.exe"
& "$test\larp.exe"
if ($LASTEXITCODE) { throw 'larp' }
Write-Host $test
