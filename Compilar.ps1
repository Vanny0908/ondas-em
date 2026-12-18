$ErrorActionPreference = 'Stop'
$version = '1.3.0'
$productCode = '{BEE9E242-8424-4ED3-AC6B-3528F5253E26}'
$upgradeCode = '{B27494DA-5922-4486-BC0D-6E293FCFDA22}'
$dist = Join-Path $PSScriptRoot 'dist'
$temp = Join-Path $env:TEMP ('ondas-em-' + [Guid]::NewGuid().ToString('N'))
$exeName = 'OndasEM.exe'
$msiName = 'Instalar-OndasEM.msi'
$exe = Join-Path $temp $exeName

function Invoke-ComMethod($Object, [string]$Name, [object[]]$Arguments) {
    for ($i = 0; $i -lt $Arguments.Count; $i++) {
        if ($null -ne $Arguments[$i]) { $Arguments[$i] = $Arguments[$i].PSObject.BaseObject }
    }
    $Object.GetType().InvokeMember($Name, 'InvokeMethod', $null, $Object, $Arguments)
}

function Write-Table([string]$Name, [string]$Columns, [string]$Types, [string]$Keys, [string[]]$Rows) {
    $lines = @($Columns, $Types, "$Name|$Keys") + $Rows
    $table = "$Name.idt"
    $content = ($lines -replace '\|', "`t" -replace '\^', '|') -join "`r`n"
    [IO.File]::WriteAllText((Join-Path $temp $table), "$content`r`n", [Text.Encoding]::ASCII)
    Invoke-ComMethod $database Import @($temp, $table)
}

New-Item -ItemType Directory -Path $dist, $temp -Force | Out-Null
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319/csc.exe'
    $sources = 'Fresnel.cs', 'Reflexion.cs', 'Grafico.cs', 'Calculo.cs' | ForEach-Object { Join-Path $PSScriptRoot $_ }
    $versionInfo = Join-Path $temp 'Version.cs'
    @(
        "[assembly: System.Reflection.AssemblyVersion(`"$version.0`")]"
        "[assembly: System.Reflection.AssemblyFileVersion(`"$version.0`")]"
        "[assembly: System.Reflection.AssemblyInformationalVersion(`"$version`")]"
    ) | Set-Content -LiteralPath $versionInfo -Encoding ASCII
    $sources += $versionInfo
    & $csc /nologo /codepage:65001 /target:winexe /optimize+ "/out:$exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll @sources
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar Ondas EM.' }

    # Windows Installer identifies members of the cabinet by their File-table key.
    $cab = Join-Path $temp 'Ondas.cab'
    $directivas = Join-Path $temp 'Ondas.ddf'
    @(
        '.Set Cabinet=on'
        '.Set Compress=on'
        '.Set CompressionType=MSZIP'
        '.Set CabinetNameTemplate=Ondas.cab'
        '.Set DiskDirectoryTemplate=.'
        '.Set InfFileName=Ondas.inf'
        '.Set RptFileName=Ondas.rpt'
        '"OndasEM.exe" OndasExe'
    ) | Set-Content -LiteralPath $directivas -Encoding ASCII
    Push-Location -LiteralPath $temp
    try { & makecab.exe /F $directivas | Out-Null }
    finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo comprimir Ondas EM.' }

    $installer = New-Object -ComObject WindowsInstaller.Installer
    $msi = Join-Path $temp $msiName
    $database = Invoke-ComMethod $installer OpenDatabase @($msi, 3)
    $summary = $database.GetType().InvokeMember('SummaryInformation', 'GetProperty', $null, $database, @(12))
    $metadata = @{ 2 = 'Installation Database'; 3 = 'Ondas EM'; 4 = 'Ondas EM'; 7 = 'Intel;3082'
        9 = ('{' + [Guid]::NewGuid().ToString().ToUpperInvariant() + '}'); 14 = 400; 15 = 10 }
    foreach ($id in $metadata.Keys) {
        $null = $summary.GetType().InvokeMember('Property', 'SetProperty', $null, $summary, @($id, $metadata[$id]))
    }
    Invoke-ComMethod $summary Persist @()

    Write-Table Property 'Property|Value' 's72|l0' 'Property' @(
        'ProductName|Ondas EM'
        "ProductVersion|$version"
        'ProductLanguage|3082'
        'Manufacturer|Ondas EM'
        "ProductCode|$productCode"
        "UpgradeCode|$upgradeCode"
        'SecureCustomProperties|ONDASANTERIOR;ONDASPOSTERIOR'
        'ARPNOMODIFY|1'
        'DefaultUIFont|Texto'
    )
    Write-Table Upgrade 'UpgradeCode|VersionMin|VersionMax|Language|Attributes|Remove|ActionProperty' 's38|S20|S20|S255|i4|S255|s72' 'UpgradeCode|VersionMin|VersionMax|Language|Attributes' @(
        "$upgradeCode||$version||0||ONDASANTERIOR"
        "$upgradeCode|$version|||2||ONDASPOSTERIOR"
    )
    Write-Table LaunchCondition 'Condition|Description' 's255|l255' 'Condition' @(
        'NOT ONDASPOSTERIOR|Ya hay instalada una version mas reciente de Ondas EM.'
    )
    Write-Table Directory 'Directory|Directory_Parent|DefaultDir' 's72|S72|l255' 'Directory' @(
        'TARGETDIR||SourceDir'
        'LocalAppDataFolder|TARGETDIR|.'
        'UserPrograms|LocalAppDataFolder|Programs'
        'INSTALLDIR|UserPrograms|OndasEM'
        'ProgramMenuFolder|TARGETDIR|.'
    )
    Write-Table Component 'Component|ComponentId|Directory_|Attributes|Condition|KeyPath' 's72|S38|s72|i2|S255|S72' 'Component' @(
        'OndasApp|{83C510FB-D88F-4BD8-9417-AF1DD8DD83B1}|INSTALLDIR|0||OndasExe'
        'MenuShortcut|{7228C531-9507-47A4-8E24-73C03E96E93D}|ProgramMenuFolder|4||ShortcutRegistry'
    )
    Write-Table File 'File|Component_|FileName|FileSize|Version|Language|Attributes|Sequence' 's72|s72|l255|i4|S72|S20|I2|i2' 'File' @(
        "OndasExe|OndasApp|$exeName|$((Get-Item -LiteralPath $exe).Length)|$version.0||16384|1"
    )
    Write-Table Registry 'Registry|Root|Key|Name|Value|Component_' 's72|i2|l255|L255|L0|s72' 'Registry' @(
        'ShortcutRegistry|1|Software\OndasEM|StartMenu|#1|MenuShortcut'
    )
    Write-Table Shortcut 'Shortcut|Directory_|Name|Component_|Target|Arguments|Description|Hotkey|Icon_|IconIndex|ShowCmd|WkDir|DisplayResourceDLL|DisplayResourceId|DescriptionResourceDLL|DescriptionResourceId' 's72|s72|l128|s72|s72|S255|L255|I2|S72|I2|I2|S72|S255|I2|S255|I2' 'Shortcut' @(
        'StartOndas|ProgramMenuFolder|ONDAS~1^Ondas EM|MenuShortcut|[#OndasExe]||Simulador de ondas electromagneticas||||1|INSTALLDIR||||'
    )

    Write-Table Feature 'Feature|Feature_Parent|Title|Description|Display|Level|Directory_|Attributes' 's38|S38|L64|L255|I2|i2|S72|i2' 'Feature' @(
        'Principal||Ondas EM||1|1|INSTALLDIR|0'
    )
    Write-Table FeatureComponents 'Feature_|Component_' 's38|s72' 'Feature_|Component_' @(
        'Principal|OndasApp'
        'Principal|MenuShortcut'
    )
    Write-Table Media 'DiskId|LastSequence|DiskPrompt|Cabinet|VolumeLabel|Source' 'i2|i4|L64|S255|S32|S72' 'DiskId' @(
        '1|1||#Ondas.cab||'
    )
    Write-Table InstallExecuteSequence 'Action|Condition|Sequence' 's72|S255|I2' 'Action' @(
        'FindRelatedProducts||25'
        'LaunchConditions|NOT Installed|100'
        'CostInitialize||800'
        'FileCost||900'
        'CostFinalize||1000'
        'InstallValidate||1400'
        'InstallInitialize||1500'
        'RemoveExistingProducts|ONDASANTERIOR|1501'
        'ProcessComponents||1600'
        'UnpublishFeatures||1800'
        'RemoveRegistryValues||2600'
        'RemoveShortcuts||3200'
        'RemoveFiles||3500'
        'InstallFiles||4000'
        'CreateShortcuts||4500'
        'WriteRegistryValues||5000'
        'RegisterUser||6000'
        'RegisterProduct||6100'
        'PublishFeatures||6300'
        'PublishProduct||6400'
        'InstallFinalize||6600'
    )
    Write-Table TextStyle 'TextStyle|FaceName|Size|Color|StyleBits' 's72|l32|i2|I4|I2' 'TextStyle' @(
        'Texto|Segoe UI|9||0'
        'Titulo|Segoe UI|13||1'
    )
    Write-Table Dialog 'Dialog|HCentering|VCentering|Width|Height|Attributes|Title|Control_First|Control_Default|Control_Cancel' 's72|i2|i2|i2|i2|I4|L128|s50|S50|S50' 'Dialog' @(
        'Bienvenida|50|50|270|103|3|Ondas EM|Instalar|Instalar|Cancelar'
        'Terminado|50|50|270|103|3|Ondas EM|Cerrar|Cerrar|Cerrar'
        'ErrorInstalacion|50|50|270|103|3|Ondas EM|Cerrar|Cerrar|Cerrar'
    )
    Write-Table Control 'Dialog_|Control|Type|X|Y|Width|Height|Attributes|Property|Text|Control_Next|Help' 's72|s50|s20|i2|i2|i2|i2|I4|S50|L0|S50|L50' 'Dialog_|Control' @(
        'Bienvenida|Titulo|Text|15|13|240|19|3||{\Titulo}Instalar Ondas EM||'
        'Bienvenida|Detalle|Text|15|36|240|21|3||El simulador se instala para tu usuario.||'
        'Bienvenida|Instalar|PushButton|133|73|56|17|3||Instalar|Cancelar|'
        'Bienvenida|Cancelar|PushButton|197|73|56|17|3||Cancelar|Instalar|'
        'Terminado|Titulo|Text|15|13|240|19|3||{\Titulo}Ondas EM instalado||'
        'Terminado|Detalle|Text|15|36|240|21|3||Busca Ondas EM en Inicio para abrirlo.||'
        'Terminado|Cerrar|PushButton|197|73|56|17|3||Cerrar|Cerrar|'
        'ErrorInstalacion|Titulo|Text|15|13|240|19|3||{\Titulo}Error de Windows Installer||'
        'ErrorInstalacion|Detalle|Text|15|36|240|21|3||La copia portable OndasEM.exe se puede abrir directamente.||'
        'ErrorInstalacion|Cerrar|PushButton|197|73|56|17|3||Cerrar|Cerrar|'
    )
    Write-Table ControlEvent 'Dialog_|Control_|Event|Argument|Condition|Ordering' 's72|s50|s50|l255|S255|I2' 'Dialog_|Control_|Event|Argument|Condition' @(
        'Bienvenida|Instalar|EndDialog|Return|1|1'
        'Bienvenida|Cancelar|EndDialog|Exit|1|1'
        'Terminado|Cerrar|EndDialog|Return|1|1'
        'ErrorInstalacion|Cerrar|EndDialog|Return|1|1'
    )
    Write-Table InstallUISequence 'Action|Condition|Sequence' 's72|S255|I2' 'Action' @(
        'FindRelatedProducts||25'
        'LaunchConditions|NOT Installed|100'
        'Bienvenida|NOT Installed|1200'
        'ExecuteAction||1300'
        'Terminado|NOT Installed|-1'
        'ErrorInstalacion||-3'
    )
    Write-Table AdminExecuteSequence 'Action|Condition|Sequence' 's72|S255|I2' 'Action' @(
        'CostInitialize||800'
        'FileCost||900'
        'CostFinalize||1000'
        'InstallValidate||1400'
        'InstallInitialize||1500'
        'InstallAdminPackage||3900'
        'InstallFiles||4000'
        'InstallFinalize||6600'
    )

    $stream = Invoke-ComMethod $installer CreateRecord @(2)
    Invoke-ComMethod $stream SetStream @(2, $cab)
    $null = $stream.GetType().InvokeMember('StringData', 'SetProperty', $null, $stream, @(1, 'Ondas.cab'))
    $view = Invoke-ComMethod $database OpenView @('INSERT INTO `_Streams` (`Name`, `Data`) VALUES (?, ?)')
    Invoke-ComMethod $view Execute @($stream)
    Invoke-ComMethod $view Close @()
    Invoke-ComMethod $database Commit @()
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($summary)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($stream)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($database)
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)
    Copy-Item -LiteralPath $exe, $msi -Destination $dist -Force
    Write-Output "Listo. Archivos en $dist"
}
finally {
    foreach ($archivo in Get-ChildItem -LiteralPath $temp -File) {
        Remove-Item -LiteralPath $archivo.FullName -Force -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $temp -ErrorAction SilentlyContinue
}
