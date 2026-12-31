param(
    [string]$GameDir='D:\steam\steamapps\common\Dyson Sphere Program',
    [string]$Profile=(Join-Path $env:APPDATA 'r2modmanPlus-local\DysonSphereProgram\profiles\AE-Sandbox'),
    [switch]$Fast,
    # The edition for the mod "OrbitalRing": other recipe numbers and the rules in src\Ring.cs.
    [switch]$Ring
)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $cc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $edition=if($Ring){'/define:RING'}else{'/define:STANDARD'}
    $gm=Join-Path $GameDir 'DSPGAME_Data\Managed'
    $be=Join-Path $Profile 'BepInEx'
    $refs=foreach ($file in 'mscorlib','System','System.Core','netstandard','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.ImageConversionModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','UnityEngine.UIModule') {
        $ref=Join-Path $gm ($file+'.dll')
        if (!(Test-Path -LiteralPath $ref)){throw "Missing $ref"}
        "/reference:$ref"
    }
    $refs+=("/reference:"+(Join-Path $gm 'UnityEngine.UI.dll'))
    $refs+=("/reference:"+(Join-Path $gm 'UnityEngine.PhysicsModule.dll'))
    $refs+=("/reference:"+(Join-Path $be 'core\BepInEx.dll'))
    $refs+=("/reference:"+(Join-Path $be 'plugins\CommonAPI-DSPModSave\DSPModSave.dll'))
    $refs+=("/reference:"+(Join-Path $be 'plugins\CommonAPI-CommonAPI\CommonAPI.dll'))
    $refs+=("/reference:"+(Join-Path $be 'plugins\xiaoye97-LDBTool\LDBTool.dll'))
    $refs+=("/reference:"+(Join-Path $be 'core\0Harmony.dll'))
    $art=@('/resource:assets\bodies.bin,AE.bodies')
    foreach($set in '0','1'){
        foreach($map in 'd','n','s'){$art+=('/resource:assets\set'+$set+$map+'.jpg,AE.set'+$set+$map)}
        $art+=('/resource:assets\set'+$set+'e.png,AE.set'+$set+'e')
    }
    if (!(Test-Path -LiteralPath '.\build')){New-Item -ItemType Directory -Path '.\build' | Out-Null}
    function Invoke-AECompilation {
        & $cc $edition /nologo /codepage:65001 /r:System.Drawing.dll /out:build\factory-art.exe src\Core.cs src\Routing.cs src\Research.cs src\Devices.cs src\Shapes.cs src\Chassis.cs Tests\FactoryArt.cs
        if($LASTEXITCODE -ne 0){throw 'Art build failed'}
        & .\build\factory-art.exe
        if($LASTEXITCODE -ne 0){throw 'Icon rendering failed'}
        if (!$Fast) {
            & $cc $edition /nologo /optimize+ /codepage:65001 /out:build\checks.exe src\Core.cs src\Routing.cs src\Clients.cs Tests\Test.cs
            if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
            & .\build\checks.exe
            if($LASTEXITCODE -ne 0){throw 'Tests failed'}
            & $cc $edition /nologo /codepage:65001 /optimize+ /out:build\stress.exe src\Core.cs src\Routing.cs Tests\Stress.cs
            if($LASTEXITCODE -ne 0){throw 'Stress compilation failed'}
            & .\build\stress.exe
            if($LASTEXITCODE -ne 0){throw 'Stress tests failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\techchecks.exe src\Core.cs src\Routing.cs src\Research.cs Tests\Tech.cs
            if($LASTEXITCODE -ne 0){throw 'Tech test compilation failed'}
            & .\build\techchecks.exe
            if($LASTEXITCODE -ne 0){throw 'Tech tests failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\nativetech.exe "/r:$gm\Assembly-CSharp.dll" "/r:$gm\netstandard.dll" "/r:$gm\UnityEngine.CoreModule.dll" src\Core.cs src\Research.cs src\NativeTree.cs Tests\NativeTech.cs
            if($LASTEXITCODE -ne 0){throw 'Tech adapter test compilation failed'}
            & .\build\nativetech.exe $gm
            if($LASTEXITCODE -ne 0){throw 'Tech adapter tests failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\icons-test.exe "/r:$gm\UnityEngine.CoreModule.dll" "/r:$gm\netstandard.dll" src\IconPixels.cs Tests\Registration.cs
            if($LASTEXITCODE -ne 0){throw 'Icon handler build failed'}
            & .\build\icons-test.exe $gm "$PSScriptRoot\build\Icons.bin"
            if($LASTEXITCODE -ne 0){throw 'Icon checks failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\buildings-test.exe src\Core.cs src\Routing.cs src\Research.cs src\Devices.cs src\Shapes.cs src\Chassis.cs src\Body.cs Tests\Buildings.cs
            if($LASTEXITCODE -ne 0){throw 'Building checks compilation failed'}
            & .\build\buildings-test.exe
            if($LASTEXITCODE -ne 0){throw 'Building checks failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\appearance.exe src\Shapes.cs src\Chassis.cs src\StripLayout.cs src\RingShape.cs Tests\Appearance.cs
            if($LASTEXITCODE -ne 0){throw 'Presentation checks failed to compile'}
            & .\build\appearance.exe
            if($LASTEXITCODE -ne 0){throw 'Presentation regression'}
            & $cc $edition /nologo /codepage:65001 /out:build\grid-test.exe src\SlotLayout.cs Tests\Grid.cs
            if($LASTEXITCODE -ne 0){throw 'Grid checks failed to compile'}
            & .\build\grid-test.exe
            if($LASTEXITCODE -ne 0){throw 'Grid checks failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\trays.exe src\SlotLayout.cs Tests\Tray.cs
            if($LASTEXITCODE -ne 0){throw 'Tray tests did not compile'}
            & .\build\trays.exe
            if($LASTEXITCODE -ne 0){throw 'Tray rendering regression'}
        }
        & $cc $edition /nologo /target:library /noconfig /nostdlib /optimize+ /codepage:65001 /out:build\AE.dll /resource:build\Icons.bin,AE.icons /resource:build\Topics.bin,AE.topics @art @refs src\Core.cs src\Clients.cs src\Outside.cs src\Routing.cs src\AE.cs src\Networks.cs src\Members.cs src\Pages.cs src\HandStore.cs src\HandCraft.cs src\Replicator.cs src\StockStat.cs src\StatPanel.cs src\BuildSupply.cs src\PortRack.cs src\Supply.cs src\Consumers.cs src\Fraction.cs src\Fractions.cs src\Ring.cs src\FuelMenu.cs src\HeaderBar.cs src\Bridge.cs src\BuildFrom.cs src\RingShape.cs src\RangeRing.cs src\Terminal.cs src\Shapes.cs src\Visuals.cs src\Research.cs src\NativeTree.cs src\Technology.cs src\Devices.cs src\Chassis.cs src\Body.cs src\Artwork.cs src\FactoryMeshes.cs src\NativeBuildings.cs src\Placement.cs src\Dock.cs src\EquipmentUI.cs src\IconPixels.cs src\BuildStrip.cs src\StripLayout.cs src\SlotLayout.cs src\SlotGraphic.cs src\Skin.cs
        if($LASTEXITCODE -ne 0){throw 'Plugin compilation failed'}
        if (!$Fast) {
            & $cc $edition /nologo /codepage:65001 "/r:$gm\Assembly-CSharp.dll" "/r:$gm\netstandard.dll" "/r:$gm\UnityEngine.CoreModule.dll" /out:build\inventory.exe src\Core.cs src\Routing.cs src\HandStore.cs src\SlotLayout.cs Tests\Inventory.cs
            if($LASTEXITCODE -ne 0){throw 'Native fixture compilation failed'}
            & .\build\inventory.exe $gm
            if($LASTEXITCODE -ne 0){throw 'Native inventory or assembler check failed'}
            & $cc $edition /nologo /codepage:65001 "/r:$gm\Assembly-CSharp.dll" "/r:$gm\netstandard.dll" "/r:$gm\UnityEngine.CoreModule.dll" /out:build\forge.exe src\Core.cs src\Routing.cs src\Fraction.cs src\HandCraft.cs src\StockStat.cs src\BuildSupply.cs src\PortRack.cs src\Supply.cs Tests\Forge.cs
            if($LASTEXITCODE -ne 0){throw 'Crafting fixture compilation failed'}
            & .\build\forge.exe $gm
            if($LASTEXITCODE -ne 0){throw 'Native crafting check failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\contracts.exe Tests\Contract.cs
            if($LASTEXITCODE -ne 0){throw 'Contract harness compilation failed'}
            & .\build\contracts.exe "$PSScriptRoot\build" "$be\core" "$be\plugins\CommonAPI-DSPModSave" "$be\plugins\CommonAPI-CommonAPI" "$be\plugins\xiaoye97-LDBTool" $gm
            if($LASTEXITCODE -ne 0){throw 'Contract check failed'}
            & $cc $edition /nologo /codepage:65001 /out:build\draw.exe /r:System.Drawing.dll src\Shapes.cs Tests\Draw.cs
            if($LASTEXITCODE -ne 0){throw 'Renderer compilation failed'}
            & .\build\draw.exe
            if($LASTEXITCODE -ne 0){throw 'Rendering failed'}
            & $cc $edition /nologo /codepage:65001 /optimize+ /out:build\animate.exe /r:System.Drawing.dll src\Shapes.cs Tests\Animate.cs
            if($LASTEXITCODE -ne 0){throw 'Preview compilation failed'}
            & .\build\animate.exe
            if($LASTEXITCODE -ne 0){throw 'Preview failed'}
            & $cc $edition /nologo /codepage:65001 /r:System.Drawing.dll /out:build\map.exe src\Core.cs src\Research.cs Tests\TechMap.cs
            if($LASTEXITCODE -ne 0){throw 'Map compilation failed'}
            & .\build\map.exe
            if($LASTEXITCODE -ne 0){throw 'Map rendering failed'}
            # The shipped terminal view runs against a small offline UI sink.
            & $cc $edition /nologo /codepage:65001 /out:build\view.exe /r:System.Drawing.dll "/r:$gm\UnityEngine.CoreModule.dll" "/r:$gm\UnityEngine.UI.dll" "/r:$gm\UnityEngine.UIModule.dll" "/r:$gm\UnityEngine.TextRenderingModule.dll" "/r:$gm\netstandard.dll" src\SlotLayout.cs src\Pages.cs src\FuelMenu.cs src\HeaderBar.cs Tests\TerminalPreview.cs
            if($LASTEXITCODE -ne 0){throw 'Terminal preview did not compile'}
            & .\build\view.exe $gm
            if($LASTEXITCODE -ne 0){throw 'Terminal preview failed'}
        }
        Get-Item -LiteralPath .\build\AE.dll | Select-Object FullName,Length,LastWriteTime
    }
    $report=Join-Path $PSScriptRoot 'build\checks.txt'
    if (Test-Path -LiteralPath $report) { Remove-Item -LiteralPath $report }
    if ($Fast) {
        Invoke-AECompilation
    } else {
        $log = New-Object 'System.Collections.Generic.List[string]'
        Invoke-AECompilation | Out-String -Stream -Width 300 | ForEach-Object { $log.Add($_); $_ }
        $log.Add('Validated AE.dll SHA256 ' + (Get-FileHash -LiteralPath .\build\AE.dll -Algorithm SHA256).Hash)
        [IO.File]::WriteAllLines($report, $log.ToArray())
    }
} finally {
    Pop-Location
}
