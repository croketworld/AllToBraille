#Requires -Version 7.4
<#
.SYNOPSIS
    Crea las versiones portables de AllToBraille para Windows x64 y Linux x64, sin publicarlas.
.DESCRIPTION
    Deja en la carpeta de salida un .zip con la ventana y la consola para Windows, un .tar.gz con la consola para
    Linux, sus sumas SHA-256 y las notas de la versión. No hace falta instalar .NET para usarlas.
.PARAMETER Salida
    Carpeta donde se dejan. Por defecto, artifacts/portable, que git no guarda.
#>
[CmdletBinding()]
param([string]$Salida = (Join-Path (Split-Path $PSScriptRoot) 'artifacts/portable'))

$ErrorActionPreference = 'Stop'
$repositorio = Split-Path $PSScriptRoot
$version = ([xml](Get-Content (Join-Path $repositorio 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
$trabajo = Join-Path ([IO.Path]::GetTempPath()) "alltobraille-portable-$PID"
$documentos = 'LICENSE', 'THIRD-PARTY-NOTICES.txt', 'README.md', 'CHANGELOG.md', 'docs/AllToBraille-manual-es.pdf', 'docs/AllToBraille-manual-en.pdf'

function Publish-Programa([string]$Proyecto, [string]$Sistema, [string]$Destino) {
    # Sin símbolos y compilando de cero, para no guardar las rutas de este equipo.
    $registro = & dotnet publish (Join-Path $repositorio $Proyecto) -c Release -r $Sistema --self-contained --artifacts-path (Join-Path $trabajo 'compilado') -o $Destino -nologo -v q -p:DebugType=none -p:DebugSymbols=false 2>&1
    if ($LASTEXITCODE -ne 0) { throw "No compila $Proyecto para ${Sistema}:`n$($registro | Select-Object -Last 20 | Out-String)" }
}

function Copy-Documentos([string]$Destino) {
    foreach ($documento in $documentos) { Copy-Item (Join-Path $repositorio $documento) $Destino }
}

# Windows no guarda el permiso de ejecución, así que se pone al crear el archivo.
function Write-Tar([string]$Carpeta, [string]$Archivo) {
    $destino = [IO.File]::Create($Archivo)
    $gzip = [IO.Compression.GZipStream]::new($destino, [IO.Compression.CompressionLevel]::SmallestSize)
    $tar = [Formats.Tar.TarWriter]::new($gzip, [Formats.Tar.TarEntryFormat]::Pax, $false)
    try {
        foreach ($item in Get-ChildItem $Carpeta -Recurse -File | Sort-Object FullName) {
            $nombre = [IO.Path]::GetRelativePath((Split-Path $Carpeta), $item.FullName).Replace('\', '/')
            $entrada = [Formats.Tar.PaxTarEntry]::new([Formats.Tar.TarEntryType]::RegularFile, $nombre)
            $entrada.Mode = [IO.UnixFileMode]($item.Name -ceq 'AllToBraille' ? 0x1ED : 0x1A4) # 755 y 644
            $entrada.ModificationTime = $item.LastWriteTimeUtc
            $entrada.DataStream = $item.OpenRead()
            $tar.WriteEntry($entrada)
            $entrada.DataStream.Dispose()
        }
    }
    finally { $tar.Dispose(); $gzip.Dispose(); $destino.Dispose() }
}

try {
    [void][IO.Directory]::CreateDirectory($Salida)
    $windows = Join-Path $trabajo "AllToBraille-$version-win-x64"
    $linux = Join-Path $trabajo "AllToBraille-$version-linux-x64"
    Publish-Programa 'AllToBraille.CLI' 'win-x64' $windows
    Publish-Programa 'AllToBraille.WinForms' 'win-x64' $windows
    Publish-Programa 'AllToBraille.CLI' 'linux-x64' $linux
    Copy-Documentos $windows
    Copy-Documentos $linux

    $zip = Join-Path $Salida "$(Split-Path $windows -Leaf).zip"
    $tar = Join-Path $Salida "$(Split-Path $linux -Leaf).tar.gz"
    foreach ($anterior in $zip, $tar) { if (Test-Path $anterior) { Remove-Item $anterior } }
    [IO.Compression.ZipFile]::CreateFromDirectory($windows, $zip, [IO.Compression.CompressionLevel]::SmallestSize, $true)
    Write-Tar $linux $tar

    $sumas = foreach ($archivo in $zip, $tar) { "$((Get-FileHash $archivo -Algorithm SHA256).Hash.ToLowerInvariant())  $(Split-Path $archivo -Leaf)" }
    [IO.File]::WriteAllText((Join-Path $Salida 'SHA256SUMS'), ($sumas -join "`n") + "`n")
    Copy-Item (Join-Path $repositorio "docs/release/$version.md") (Join-Path $Salida 'NOTAS.md')
    Get-ChildItem $Salida -File | ForEach-Object { '{0}  {1:N1} MB' -f $_.Name, ($_.Length / 1MB) }
}
finally {
    if (Test-Path $trabajo) { Remove-Item $trabajo -Recurse -Force }
}
