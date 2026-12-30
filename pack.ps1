$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $manifest = Get-Content -LiteralPath '.\manifest.json' -Encoding UTF8 -Raw | ConvertFrom-Json
    $version = $manifest.version_number
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid manifest version' }
    $dll = Join-Path $PSScriptRoot 'build\AE.dll'
    $versionBuilt = [Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
    if ($versionBuilt -ne $version) { throw 'Manifest and compiled version differ' }
    $report = Get-Content -LiteralPath '.\build\checks.txt' -Encoding UTF8
    $hash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
    if ($report[-1] -ne "Validated AE.dll SHA256 $hash") {
        throw 'Run the full build before packaging. This DLL has no matching test report.'
    }
    $dist = Join-Path $PSScriptRoot 'release'
    $pkg = Join-Path $dist "Local-AE-$version"
    $plug = Join-Path $pkg 'plugins\Local-AE'
    New-Item -ItemType Directory -Path $plug -Force | Out-Null
    Copy-Item -LiteralPath $dll -Destination $plug -Force
    Copy-Item -LiteralPath '.\manifest.json','.\README.md','.\build\icon.png' -Destination $pkg -Force
    $binary = "$dist\Local-AE-$version.zip"
    $sources = "$dist\AE-Source-$version.zip"
    Compress-Archive -LiteralPath "$pkg\plugins","$pkg\README.md","$pkg\icon.png","$pkg\manifest.json" -DestinationPath $binary -Force
    $inputs = @('.\src','.\Tests','.\assets','.\build.ps1','.\fast-build.ps1','.\pack.ps1','.\manifest.json','.\README.md')
    Compress-Archive -LiteralPath $inputs -DestinationPath $sources -Force
    foreach ($file in 'AE-Models.png','AE-Preview.gif','AE-Tech.png','AE-Buildings.png','AE-Terminal.png','checks.txt') {
        Copy-Item -LiteralPath (Join-Path '.\build' $file) -Destination $dist -Force
    }
    Copy-Item -LiteralPath '.\README.md' -Destination $dist -Force
    $entries = Get-FileHash -LiteralPath "$plug\AE.dll",$binary,$sources -Algorithm SHA256
    $entries | ForEach-Object { $_.Hash.ToLowerInvariant() + '  ' + $_.Path.Substring($dist.Length+1).Replace('\','/') } |
        Set-Content -LiteralPath "$dist\SHA256SUMS.txt" -Encoding ASCII
    $entries | Format-List Hash,Path
} finally {
    Pop-Location
}
