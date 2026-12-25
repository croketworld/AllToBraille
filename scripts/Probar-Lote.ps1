#Requires -Version 7.4
<#
.SYNOPSIS
    Pasa el lote de pruebas de AllToBraille en Windows y en Linux (WSL 2).
.DESCRIPTION
    Compila el programa, crea muestras de todos los formatos y codificaciones, las convierte con distintas culturas en
    los dos sistemas y comprueba el resultado con el braille esperado, escrito a mano según la norma española. El
    resultado debe ser idéntico, byte a byte, en todos los casos. No instala nada ni cambia la distribución.
    Termina con 0 si todo va bien, con 1 si algo falla y con 2 si no se ha podido probar todo.
.PARAMETER Distribucion
    Distribución de WSL 2 que se usa.
.PARAMETER SinLinux
    Prueba solo Windows.
.PARAMETER SinUnitarias
    No pasa las pruebas unitarias.
.PARAMETER Conservar
    No borra las muestras ni los resultados, y dice dónde están.
.EXAMPLE
    pwsh scripts/Probar-Lote.ps1 -Distribucion Ubuntu
#>
[CmdletBinding()]
param(
    [string]$Distribucion = 'Ubuntu',
    [switch]$SinLinux,
    [switch]$SinUnitarias,
    [switch]$Conservar
)

$ErrorActionPreference = 'Stop'
$env:WSL_UTF8 = '1'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$repositorio = Split-Path $PSScriptRoot
. (Join-Path $PSScriptRoot 'lote/Muestras.ps1')

$trabajo = Join-Path ([IO.Path]::GetTempPath()) "alltobraille-lote-$PID"
$entrada = Join-Path $trabajo 'entrada'
$ingles = Join-Path $trabajo 'ingles'
$fallos = [Collections.Generic.List[string]]::new()
$pendiente = [Collections.Generic.List[string]]::new()
$pasadas = [ordered]@{}

function Add-Fallo([string]$Texto) { $fallos.Add($Texto) }

function Invoke-Dotnet([string[]]$Argumentos, [string]$Tarea) {
    $salida = & dotnet @Argumentos 2>&1
    if ($LASTEXITCODE -ne 0) { throw "$Tarea ha fallado:`n$($salida | Select-Object -Last 25 | Out-String)" }
}

function Write-Muestras {
    foreach ($caso in $Casos) {
        $ruta = Join-Path $entrada $caso.Archivo
        [void][IO.Directory]::CreateDirectory((Split-Path $ruta))
        [IO.File]::WriteAllBytes($ruta, $caso.Bytes)
    }
    [void][IO.Directory]::CreateDirectory($ingles)
    foreach ($caso in $CasosIngles) { [IO.File]::WriteAllText((Join-Path $ingles $caso.Archivo), $caso.Texto) }
}

function Get-Carpetas { $Casos | ForEach-Object { (Split-Path $_.Archivo).Replace('\', '/') } | Sort-Object -Unique }

function Invoke-Windows([string]$Nombre, [bool]$Invariante) {
    $programa = Join-Path $trabajo 'win-x64/AllToBraille.exe'
    $destino = Join-Path $trabajo "salida/$Nombre"
    $anterior = $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT
    $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $Invariante ? '1' : '0'
    foreach ($carpeta in Get-Carpetas) {
        $salida = Join-Path $destino $carpeta
        [void][IO.Directory]::CreateDirectory($salida)
        & $programa --lang es --no-recursive --width 0 --lines 0 --log "$salida/registro.log" --output $salida (Join-Path $entrada $carpeta) *> $null
        Set-Content "$salida/codigo" $LASTEXITCODE
    }
    & $programa --lang es --output "$destino/pagina" (Join-Path $entrada 'texto/utf8-lf.txt') *> $null
    & $programa --lang es --unicode --output "$destino/unicode" (Join-Path $entrada 'texto/utf8-lf.txt') *> $null
    & $programa --lang es --language en --width 0 --lines 0 --output "$destino/ingles" $ingles *> $null
    $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $anterior
    $pasadas[$Nombre] = $destino
}

# El mismo recorrido que en Windows. Recibe la carpeta de trabajo y, para cada pasada, nombre, idioma del sistema y modo.
$guionLinux = @'
set -u
trabajo=$1; shift
programa=$(mktemp -d)
trap 'rm -rf "$programa"' EXIT
cp -r "$trabajo/linux-x64/." "$programa"
chmod +x "$programa/AllToBraille"
while [ $# -ge 3 ]; do
  nombre=$1; export LANG=$2 LC_ALL=$2 DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=$3; shift 3
  destino=$trabajo/salida/$nombre
  find "$trabajo/entrada" -type d | while IFS= read -r carpeta; do
    relativa=${carpeta#"$trabajo/entrada"}
    [ -n "$(find "$carpeta" -maxdepth 1 -type f)" ] || continue
    salida=$destino$relativa
    mkdir -p "$salida"
    "$programa/AllToBraille" --lang es --no-recursive --width 0 --lines 0 --log "$salida/registro.log" --output "$salida" "$carpeta" >/dev/null 2>&1 </dev/null
    echo $? > "$salida/codigo"
  done
  "$programa/AllToBraille" --lang es --output "$destino/pagina" "$trabajo/entrada/texto/utf8-lf.txt" >/dev/null 2>&1
  "$programa/AllToBraille" --lang es --unicode --output "$destino/unicode" "$trabajo/entrada/texto/utf8-lf.txt" >/dev/null 2>&1
  "$programa/AllToBraille" --lang es --language en --width 0 --lines 0 --output "$destino/ingles" "$trabajo/ingles" >/dev/null 2>&1
done
'@

function Invoke-Linux {
    $lista = & wsl.exe --list --verbose 2>$null
    $linea = $lista | Where-Object { $_ -match "^\s*\*?\s*$([regex]::Escape($Distribucion))\s+(\S+)\s+(\d)\s*$" } | Select-Object -First 1
    if (-not $linea) { $pendiente.Add("Linux: no existe la distribución «$Distribucion» en WSL."); return }
    $estabaParada = $linea -notmatch 'Running|En ejecución'
    try {
        $raiz = & wsl.exe --distribution $Distribucion --exec wslpath -a ($trabajo.Replace('\', '/')) 2>$null
        if ($LASTEXITCODE -ne 0 -or -not $raiz) { $pendiente.Add("Linux: «$Distribucion» no puede ver los discos de Windows."); return }
        & wsl.exe --distribution $Distribucion --exec test -r "$raiz/entrada" 2>$null
        if ($LASTEXITCODE -ne 0) { $pendiente.Add("Linux: «$Distribucion» no puede leer $raiz."); return }

        $argumentos = @()
        & wsl.exe --distribution $Distribucion --exec sh -c 'find /usr/lib* /lib* -name "libicuuc.so*" 2>/dev/null | grep -q .'
        if ($LASTEXITCODE -eq 0) {
            foreach ($cultura in 'es_ES.UTF-8', 'en_US.UTF-8', 'tr_TR.UTF-8', 'C') { $argumentos += "linux-$($cultura.Split('.')[0])", $cultura, '0' }
        }
        else { $pendiente.Add("Linux: «$Distribucion» no tiene la biblioteca libicu; solo se ha probado el modo sin ella.") }
        $argumentos += 'linux-sin-icu', 'C', '1'

        [IO.File]::WriteAllText((Join-Path $trabajo 'lote.sh'), $guionLinux.Replace("`r`n", "`n"))
        & wsl.exe --distribution $Distribucion --exec sh "$raiz/lote.sh" $raiz @argumentos
        if ($LASTEXITCODE -ne 0) { Add-Fallo "Linux: el recorrido ha terminado con $LASTEXITCODE." }
        for ($index = 0; $index -lt $argumentos.Count; $index += 3) { $pasadas[$argumentos[$index]] = Join-Path $trabajo "salida/$($argumentos[$index])" }
    }
    finally {
        # Se deja como estaba. Nunca se apaga WSL entero, porque puede usarlo otro programa.
        if ($estabaParada) { & wsl.exe --terminate $Distribucion *> $null }
    }
}

function Get-Resultado([string]$Pasada, [string]$Archivo) {
    $carpeta = Join-Path $Pasada (Split-Path $Archivo)
    @{ Ruta = Join-Path $carpeta "$([IO.Path]::GetFileNameWithoutExtension($Archivo)).brf"; Registro = Join-Path $carpeta 'registro.log'; Codigo = Join-Path $carpeta 'codigo' }
}

function Test-Caso([string]$Nombre, [string]$Pasada, [hashtable]$Caso) {
    $donde = "$Nombre, $($Caso.Archivo)"
    $resultado = Get-Resultado $Pasada $Caso.Archivo
    if (-not (Test-Path -LiteralPath $resultado.Registro)) { Add-Fallo "${donde}: el programa no ha llegado a terminar."; return }
    $registro = [IO.File]::ReadAllText($resultado.Registro)
    $existe = Test-Path -LiteralPath $resultado.Ruta
    if ($Caso.Falla) {
        if ($existe) { Add-Fallo "${donde}: debía dar error y ha creado un archivo." }
        if ($registro -notmatch "Error: [^\n]*$([regex]::Escape((Split-Path $Caso.Archivo -Leaf)))" -or (Get-Content $resultado.Codigo) -ne '1') { Add-Fallo "${donde}: no ha avisado del error." }
        return
    }
    if (-not $existe) {
        $motivo = $registro.Split("`n") | Where-Object { $_ -match 'Error' -and $_.Contains((Split-Path $Caso.Archivo -Leaf)) } | Select-Object -First 1
        Add-Fallo "${donde}: no hay resultado. $motivo"
        return
    }

    $brf = [IO.File]::ReadAllText($resultado.Ruta)
    if ($Caso.ContainsKey('Exacto') -and $brf -cne $Caso.Exacto) { Add-Fallo "${donde}:`n    esperado: $($Caso.Exacto)`n    obtenido: $brf" }
    if ($Caso.Igual -and $brf -cne [IO.File]::ReadAllText((Get-Resultado $Pasada $Caso.Igual).Ruta)) { Add-Fallo "${donde}: no coincide con $($Caso.Igual)." }
    $desde = 0
    foreach ($frase in $Caso.Frases) {
        $posicion = $brf.IndexOf($Frases[$frase], $desde, [StringComparison]::Ordinal)
        if ($posicion -lt 0) { Add-Fallo "${donde}: falta «$frase» ($($Frases[$frase])) o no está en su orden." } else { $desde = $posicion + $Frases[$frase].Length }
    }
    foreach ($frase in $Caso.Tambien) { if (-not $brf.Contains($Frases[$frase])) { Add-Fallo "${donde}: falta «$frase» ($($Frases[$frase]))." } }
    foreach ($resto in $Caso.Sin) { if ($brf.Contains($resto)) { Add-Fallo "${donde}: sobra «$resto»." } }
    if ($Caso.Aviso) {
        if ($registro -notmatch "Aviso: [^\n]*$([regex]::Escape($Caso.Aviso))") { Add-Fallo "${donde}: no avisa de «$($Caso.Aviso)»." }
    }
}

function Test-Pasada([string]$Nombre, [string]$Pasada) {
    foreach ($caso in $Casos) { Test-Caso $Nombre $Pasada $caso }
    # Las muestras de formatos solo llevan signos conocidos: un aviso significa que ha quedado marcado sin quitar.
    foreach ($registro in Get-ChildItem (Join-Path $Pasada 'formatos'), (Join-Path $Pasada 'texto') -Recurse -Filter registro.log -ErrorAction SilentlyContinue) {
        $avisos = [IO.File]::ReadAllLines($registro.FullName) | Where-Object { $_ -match 'Aviso:' }
        if ($avisos) { Add-Fallo "$Nombre, $($registro.Directory.Name): aviso inesperado: $($avisos -join ' ')" }
    }
    foreach ($caso in $CasosIngles) {
        $ruta = Join-Path $Pasada "ingles/$([IO.Path]::ChangeExtension($caso.Archivo, '.brf'))"
        $brf = (Test-Path $ruta) ? [IO.File]::ReadAllText($ruta) : '(nada)'
        if ($brf -cne $caso.Exacto) { Add-Fallo "$Nombre, inglés, $($caso.Archivo): esperado $($caso.Exacto), obtenido $brf" }
    }
    $pagina = Join-Path $Pasada 'pagina/utf8-lf.brf'
    if (-not (Test-Path $pagina)) { Add-Fallo "${Nombre}: no hay resultado con el tamaño de página normal." }
    elseif ([IO.File]::ReadAllText($pagina).Split("`r`n") | Where-Object { $_.Length -gt 40 }) { Add-Fallo "${Nombre}: hay líneas de más de 40 celdas." }

    # Año Nuevo en Logroño, en braille Unicode.
    $unicode = Join-Path $Pasada 'unicode/utf8-lf.unicode.txt'
    $primera = (Test-Path $unicode) ? [IO.File]::ReadAllLines($unicode)[0] : '(nada)'
    if ($primera -cne '⠨⠁⠻⠕⠀⠨⠝⠥⠑⠧⠕⠀⠑⠝⠀⠨⠇⠕⠛⠗⠕⠻⠕') { Add-Fallo "${Nombre}: el braille Unicode no es el esperado: $primera" }
}

# Los nombres van en NFC en los dos sistemas, así que se comparan tal cual.
function Get-Huellas([string]$Pasada) {
    $huellas = @{}
    foreach ($archivo in Get-ChildItem $Pasada -Recurse -File -ErrorAction SilentlyContinue | Where-Object Name -ne 'registro.log') {
        $huellas[[IO.Path]::GetRelativePath($Pasada, $archivo.FullName)] = $archivo.Name -eq 'codigo' ? (Get-Content $archivo.FullName) : (Get-FileHash -LiteralPath $archivo.FullName).Hash
    }
    $huellas
}

function Compare-Pasadas {
    $base = @($pasadas.Keys)[0]
    $esperadas = Get-Huellas $pasadas[$base]
    foreach ($nombre in @($pasadas.Keys) | Select-Object -Skip 1) {
        $obtenidas = Get-Huellas $pasadas[$nombre]
        foreach ($ruta in @($esperadas.Keys) + @($obtenidas.Keys) | Sort-Object -Unique) {
            if ($esperadas[$ruta] -ne $obtenidas[$ruta]) { Add-Fallo "${nombre}: $ruta no es igual que en $base." }
        }
    }
}

# Los formatos que declara el programa deben tener todos su muestra.
function Test-Cobertura {
    $declarados = (& (Join-Path $trabajo 'win-x64/AllToBraille.exe') --formats).Split(' ')
    $probados = $Casos | Where-Object { -not $_.Falla } | ForEach-Object { [IO.Path]::GetExtension($_.Archivo) } | Sort-Object -Unique
    foreach ($formato in $declarados | Where-Object { $_ -notin $probados }) { Add-Fallo "No hay muestra del formato $formato." }
    $declarados.Count
}

try {
    [void][IO.Directory]::CreateDirectory($trabajo)
    $consola = Join-Path $repositorio 'AllToBraille.CLI'
    Write-Host 'Compilando...'
    foreach ($sistema in @('win-x64') + ($SinLinux ? @() : @('linux-x64'))) {
        Invoke-Dotnet @('publish', $consola, '-c', 'Release', '-r', $sistema, '--self-contained', '-o', (Join-Path $trabajo $sistema), '-nologo', '-v', 'q') "La compilación para $sistema"
    }
    if (-not $SinUnitarias) {
        Write-Host 'Pruebas unitarias...'
        foreach ($modo in '0', '1') {
            $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $modo
            try { Invoke-Dotnet @('test', (Join-Path $repositorio 'AllToBraille.Tests'), '-c', 'Release', '--nologo', '-v', 'q') 'Alguna prueba unitaria' }
            catch { Add-Fallo "$_" }
            finally { $env:DOTNET_SYSTEM_GLOBALIZATION_INVARIANT = $null }
        }
    }

    Write-Muestras
    $formatos = Test-Cobertura
    Write-Host "Windows: $($Casos.Count + $CasosIngles.Count) muestras de $formatos formatos..."
    Invoke-Windows 'windows' $false
    Invoke-Windows 'windows-sin-icu' $true
    if (-not $SinLinux) {
        Write-Host "Linux ($Distribucion)..."
        Invoke-Linux
    }
    foreach ($nombre in $pasadas.Keys) {
        $antes = $fallos.Count
        Test-Pasada $nombre $pasadas[$nombre]
        Write-Host ('  {0,-16} {1}' -f $nombre, ($fallos.Count -eq $antes ? 'bien' : "$($fallos.Count - $antes) fallos"))
    }
    Compare-Pasadas
}
finally {
    if ($Conservar) { Write-Host "Muestras y resultados: $trabajo" }
    elseif (Test-Path $trabajo) { Remove-Item $trabajo -Recurse -Force }
}

$fallos | ForEach-Object { Write-Host "FALLO  $_" -ForegroundColor Red }
$pendiente | ForEach-Object { Write-Host "SIN PROBAR  $_" -ForegroundColor Yellow }
if ($fallos.Count -gt 0) { Write-Host "Resultado: $($fallos.Count) fallos."; exit 1 }
if ($pendiente.Count -gt 0) { Write-Host 'Resultado: sin fallos, pero no se ha probado todo.'; exit 2 }
Write-Host 'Resultado: todo bien, e idéntico en todos los sistemas y culturas.'
exit 0
