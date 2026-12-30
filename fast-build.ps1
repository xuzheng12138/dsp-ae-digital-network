param(
    [string]$GameDir='D:\steam\steamapps\common\Dyson Sphere Program',
    [string]$Profile=(Join-Path $env:APPDATA 'r2modmanPlus-local\DysonSphereProgram\profiles\AE-Sandbox')
)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'build.ps1') -GameDir $GameDir -Profile $Profile -Fast
