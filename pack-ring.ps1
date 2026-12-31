# Build, check and pack the edition for the mod "OrbitalRing" without touching the standard build.
# It works in build\ring on a fresh copy of the source. Result: release\Local-AE_OrbitalRing-x.y.z.zip
param(
    [string]$GameDir='D:\steam\steamapps\common\Dyson Sphere Program',
    [string]$Profile=(Join-Path $env:APPDATA 'r2modmanPlus-local\DysonSphereProgram\profiles\AE-Sandbox')
)
$ErrorActionPreference='Stop'
$here=$PSScriptRoot;$work=Join-Path $here 'build\ring';$dist=Join-Path $here 'release'
New-Item -ItemType Directory -Path "$work\src","$work\Tests","$work\assets","$work\build",$dist -Force | Out-Null
foreach($old in [IO.Directory]::GetFiles("$work\src")){Remove-Item -LiteralPath $old}
Copy-Item -Path "$here\src\*.cs" -Destination "$work\src" -Force
Copy-Item -Path "$here\Tests\*.cs" -Destination "$work\Tests" -Force
foreach($name in 'bodies.bin','buildings','tech'){Copy-Item -LiteralPath "$here\assets\$name" -Destination "$work\assets" -Recurse -Force}
Copy-Item -Path "$here\assets\set*" -Destination "$work\assets" -Force
Copy-Item -LiteralPath "$here\build.ps1" -Destination $work -Force
& "$work\build.ps1" -GameDir $GameDir -Profile $Profile -Ring

$dll="$work\build\AE.dll";$report=Get-Content -LiteralPath "$work\build\checks.txt" -Encoding UTF8
if($report[-1] -ne 'Validated AE.dll SHA256 '+(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash){throw 'The full build did not finish'}
$manifest=Get-Content -LiteralPath "$here\ring\manifest.json" -Encoding UTF8 -Raw | ConvertFrom-Json
$version=$manifest.version_number
if([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3) -ne $version){throw 'Manifest and compiled version differ'}
$pkg=Join-Path $work 'package';$plug="$pkg\plugins\Local-AE"
New-Item -ItemType Directory -Path $plug -Force | Out-Null
Copy-Item -LiteralPath $dll -Destination $plug -Force
Copy-Item -LiteralPath "$here\ring\manifest.json","$here\ring\README.md","$work\build\icon.png" -Destination $pkg -Force
$zip="$dist\Local-AE_OrbitalRing-$version.zip"
Compress-Archive -LiteralPath "$pkg\plugins","$pkg\README.md","$pkg\icon.png","$pkg\manifest.json" -DestinationPath $zip -Force
Get-FileHash -LiteralPath $dll,$zip -Algorithm SHA256 | Format-List Hash,Path
