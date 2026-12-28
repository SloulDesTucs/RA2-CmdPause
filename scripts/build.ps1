param([string]$Output = "build")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root $Output
$source = Join-Path $out 'source'
New-Item -ItemType Directory -Force $source | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$files = Get-ChildItem $root -Filter '*.cs' | ForEach-Object FullName
& $compiler /nologo /target:winexe /platform:x86 "/out:$out\RA2 - CmdPause.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll $files
if ($LASTEXITCODE) { throw 'Launcher compilation failed' }
& i686-w64-mingw32-gcc -shared -O2 -static "-Wl,--kill-at" -o "$source\RA2-Camera.dll" "$root\Native\RunningCamera.c" -lwinmm
if ($LASTEXITCODE) { throw 'Camera compilation failed' }
& i686-w64-mingw32-gcc -shared -O2 -static "-Wl,--kill-at" -o "$source\RA2-SaveUI.dll" "$root\Native\SaveUi.c" -luser32
if ($LASTEXITCODE) { throw 'Save UI compilation failed' }
foreach ($profile in @('cnc-ddraw', 'cnc-ddraw-yuri')) {
    $directory = Join-Path $root "source\$profile"
    Push-Location $directory
    try {
        & mingw32-make clean
        & mingw32-make
        if ($LASTEXITCODE) { throw "Wrapper compilation failed for $profile" }
    } finally { Pop-Location }
}
New-Item -ItemType Directory -Force "$source\cnc-ddraw" | Out-Null
Copy-Item "$root\source\cnc-ddraw\ddraw.dll" "$source\cnc-ddraw\ddraw-ra2.dll"
Copy-Item "$root\source\cnc-ddraw-yuri\ddraw.dll" "$source\cnc-ddraw\ddraw.dll"
Copy-Item "$root\source\cnc-ddraw\ddraw-default.ini","$root\source\cnc-ddraw\LICENSE","$root\source\cnc-ddraw\Changes.txt" "$source\cnc-ddraw"
Copy-Item "$root\README.txt","$root\CHANGELOG.txt","$root\Display settings guide.txt","$root\LICENSE" $out



$notices = Join-Path $source 'licenses'
New-Item -ItemType Directory -Force $notices | Out-Null
Copy-Item "$root\source\cnc-ddraw\src\detours\LICENSE.md" "$notices\Microsoft Detours.txt"
Copy-Item "$root\source\LodePNG license.txt" $notices
Copy-Item "$root\source\CODE_SIGNING_POLICY.txt" $source
