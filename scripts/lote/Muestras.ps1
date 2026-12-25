# Muestras del lote de pruebas. Todos los textos son inventados.
# El braille esperado está escrito a mano a partir del documento técnico B 2 (versión 3, junio de 2023) de la Comisión
# Braille Española. No se debe generar con el propio programa: entonces no probaría nada.

# Frases que aparecen en las muestras, y su braille en BRF. Entre paréntesis, el capítulo de la norma.
$Frases = [ordered]@{
    titulo   = '.A]O .NUEVO EN .LOGRO]O'                             # Año Nuevo en Logroño (4 y 7)
    acentos  = '.EL PING\INO COMI+ CIG\E]AS1 5VERDAD5 6.S/6'         # El pingüino comió cigüeñas, ¿verdad? ¡Sí! (4 y 6.1)
    vocales  = '(RBOL1 CAF!1 AQU/1 CAMI+N1 BA)L'                     # árbol, café, aquí, camión, baúl (4)
    mayus    = '..]AND)1 ..ONCE'                                     # ÑANDÚ, ONCE (7.1)
    numeros  = ".EN #BJBF3 #A'BCD1EF _E Y #C1E _0'"                  # En 2026: 1.234,56 € y 3,5 %. (8.1, 12 y 13)
    fecha    = '.D/A #BE,1#AB,1#BJBF1 #AH"1#EF'                      # Día 25/12/2026, 18:56 (8.1, 12 y 14.3)
    ordinal  = '.EL #1O Y LA #2A'                                    # El 1.º y la 2.ª (8.3)
    signos   = "8.HOLA8 -- DIJO .ANA''' <S/>"                        # «Hola» — dijo Ana… (sí) (6.1 y 6.2)
    web      = ".M(S EN 9WWW'CROKET'TECH9 HOY"                       # Más en www.croket.tech hoy (15.2)
    correo   = '.ESCRIBE A 9ANA"CROKET''TECH9 YA'                    # Escribe a ana@croket.tech ya (15.1)
    enfasis  = '.ES MUY FINO Y CLARO'                                # Es muy fino y claro, con negrita y cursiva (9.1)
    et       = '.TOM ,& .JERRY'                                      # Tom & Jerry (12)
    enlace   = '.LEE LA GU/A R(PIDA AHORA'                           # Lee la guía rápida ahora, con enlace
    cita     = '.QUIEN MADRUGA1 DUERME POCO'                         # Quien madruga, duerme poco
    codigo   = 'TOTAL 7 #A'                                          # total = 1 (12)
    pan      = '.PAN DE JAB/'                                        # Pan de jabí
    queso    = '.QUESO A]EJO'                                        # Queso añejo, dentro de otra lista
    ciudad   = '.C(DIZ'                                              # Cádiz, en una tabla
    dato     = '#ABE'                                                # 125, en una tabla
    nota     = '.NOTA DE ./]IGO'                                     # Nota de Íñigo, al pie
}

$NL = "`n"
$Utf8 = [Text.UTF8Encoding]::new($false)
[Text.Encoding]::RegisterProvider([Text.CodePagesEncodingProvider]::Instance)
$Ansi = [Text.Encoding]::GetEncoding(1252)

$Texto = @(
    'Año Nuevo en Logroño'
    'El pingüino comió cigüeñas, ¿verdad? ¡Sí!'
    'árbol, café, aquí, camión, baúl'
    'ÑANDÚ, ONCE'
    'En 2026: 1.234,56 € y 3,5 %.'
    'Día 25/12/2026, 18:56'
    'El 1.º y la 2.ª'
    '«Hola» — dijo Ana… (sí)'
    'Más en www.croket.tech hoy'
    'Escribe a ana@croket.tech ya'
) -join $NL
$DelTexto = 'titulo', 'acentos', 'vocales', 'mayus', 'numeros', 'fecha', 'ordinal', 'signos', 'web', 'correo'
$Parrafos = $Texto.Split($NL) | Select-Object -Skip 1
$ConMarcado = 'enfasis', 'et', 'enlace', 'cita', 'pan', 'queso', 'ciudad', 'dato', 'codigo'

function ConvertTo-Xml([string]$Value) { [Security.SecurityElement]::Escape($Value) }

function New-Zip([Collections.Specialized.OrderedDictionary]$Entries) {
    $memory = [IO.MemoryStream]::new()
    $zip = [IO.Compression.ZipArchive]::new($memory, [IO.Compression.ZipArchiveMode]::Create, $true)
    foreach ($name in $Entries.Keys) {
        $stream = $zip.CreateEntry($name).Open()
        $bytes = $Utf8.GetBytes($Entries[$name])
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Dispose()
    }
    $zip.Dispose()
    , $memory.ToArray()
}

# Un PDF de una página con letra estándar y las líneas dadas.
function New-Pdf([string[]]$Lines) {
    $content = 'BT /F1 12 Tf 50 780 Td 24 TL' + $NL
    foreach ($line in $Lines) { $content += '<' + [Convert]::ToHexString($Ansi.GetBytes($line)) + '> Tj T*' + $NL }
    $content += 'ET'
    $objects = @(
        '<< /Type /Catalog /Pages 2 0 R >>'
        '<< /Type /Pages /Kids [3 0 R] /Count 1 >>'
        '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>'
        "<< /Length $($content.Length) >>${NL}stream${NL}$content${NL}endstream"
        '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>'
    )
    $pdf = "%PDF-1.4$NL"
    $offsets = foreach ($index in 0..4) { $pdf.Length; $pdf += "$($index + 1) 0 obj$NL$($objects[$index])${NL}endobj$NL" }
    $xref = $pdf.Length
    $pdf += "xref${NL}0 6${NL}0000000000 65535 f $NL" + (($offsets | ForEach-Object { '{0:D10} 00000 n ' -f $_ }) -join $NL)
    $pdf += "${NL}trailer << /Size 6 /Root 1 0 R >>${NL}startxref${NL}$xref${NL}%%EOF"
    , [Text.Encoding]::ASCII.GetBytes($pdf)
}

function ConvertTo-Rtf([string]$Value) {
    -join ($Value.ToCharArray() | ForEach-Object { if ([int]$_ -lt 128) { $_ } else { "\u$([int]$_)?" } })
}

# --- Contenido de cada formato -------------------------------------------------------------------------------------

$Markdown = @"
# Año Nuevo en Logroño

$($Parrafos -join "$NL$NL")

Es **muy** *fino* y claro

Tom &amp; Jerry

Lee la [guía rápida](https://croket.tech/guia) ahora

> Quien madruga, duerme poco

- Pan de jabí
  - Queso añejo

| Lugar | Total |
| --- | --- |
| Cádiz | 125 |

``````
total = 1
``````
"@

$CuerpoHtml = @"
<h1>A&ntilde;o Nuevo en Logro&#241;o</h1>
$(($Parrafos | ForEach-Object { "<p>$(ConvertTo-Xml $_)</p>" }) -join $NL)
<p>Es <b>muy</b> <em>fino</em> y claro</p>
<p>Tom &amp; Jerry</p>
<p>Lee la <a href="https://croket.tech/guia">guía rápida</a> ahora</p>
<blockquote>Quien madruga, duerme poco</blockquote>
<ul><li>Pan de jabí<ul><li>Queso añejo</li></ul></li></ul>
<table><tr><th>Lugar</th><th>Total</th></tr><tr><td>Cádiz</td><td>125</td></tr></table>
<pre>total = 1</pre>
"@
$Html = "<!DOCTYPE html><html lang=`"es`"><head><title>Portada</title><style>p { color: red }</style><script>var oculto = 1;</script></head><body>$NL$CuerpoHtml$NL</body></html>"
$Xhtml = ('<?xml version="1.0" encoding="utf-8"?><html xmlns="http://www.w3.org/1999/xhtml"><head><title>Portada</title></head><body>' + $CuerpoHtml.Replace('&ntilde;', '&#241;') + '</body></html>')

$Xml = '<?xml version="1.0"?><notas>' + (($Texto.Split($NL) | ForEach-Object { "<nota>$(ConvertTo-Xml $_)</nota>" }) -join $NL) + '</notas>'
$Json = [ordered]@{ titulo = 'Año Nuevo en Logroño'; notas = @($Parrafos) } | ConvertTo-Json
$Yaml = "titulo: Año Nuevo en Logroño${NL}notas:$NL" + (($Parrafos | ForEach-Object { "  - `"$_`"" }) -join $NL)
$Csv = "Lugar,Texto$NL" + (($Texto.Split($NL) | ForEach-Object { "Cádiz,`"$_`"" }) -join $NL)
$Tsv = "Lugar`tTexto$NL" + (($Texto.Split($NL) | ForEach-Object { "Cádiz`t$_" }) -join $NL)

$Rtf = '{\rtf1\ansi\ansicpg1252{\fonttbl{\f0 Arial;}}{\b A\''f1o Nuevo en Logro\''f1o}\par ' +
    (($Parrafos | ForEach-Object { ConvertTo-Rtf $_ }) -join "\par$NL") + '\par Es {\b muy} {\i fino} y claro\par Tom & Jerry\par}'

$Word = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"'
function New-WordParagraph([string]$Value) { "<w:p><w:r><w:t xml:space=`"preserve`">$(ConvertTo-Xml $Value)</w:t></w:r></w:p>" }
$Docx = New-Zip ([ordered]@{
        '[Content_Types].xml'          = '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/footnotes.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footnotes+xml"/></Types>'
        '_rels/.rels'                  = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>'
        'word/_rels/document.xml.rels' = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footnotes" Target="footnotes.xml"/></Relationships>'
        'word/footnotes.xml'           = "<w:footnotes $Word><w:footnote w:id=`"2`">$(New-WordParagraph 'Nota de Íñigo')</w:footnote></w:footnotes>"
        'word/document.xml'            = "<w:document $Word><w:body><w:p><w:pPr><w:pStyle w:val=`"Heading1`"/></w:pPr><w:r><w:t>Año Nuevo en Lo</w:t></w:r><w:r><w:t>groño</w:t></w:r></w:p>" +
        (-join ($Parrafos | ForEach-Object { New-WordParagraph $_ })) +
        '<w:p><w:r><w:t xml:space="preserve">Es </w:t></w:r><w:r><w:rPr><w:b/></w:rPr><w:t>muy</w:t></w:r><w:r><w:t xml:space="preserve"> </w:t></w:r><w:r><w:rPr><w:i/></w:rPr><w:t>fino</w:t></w:r><w:r><w:t xml:space="preserve"> y claro</w:t></w:r><w:r><w:footnoteReference w:id="2"/></w:r></w:p>' +
        (New-WordParagraph 'Tom & Jerry') +
        "<w:tbl><w:tr><w:tc>$(New-WordParagraph 'Cádiz')</w:tc><w:tc>$(New-WordParagraph '125')</w:tc></w:tr></w:tbl></w:body></w:document>"
    })

$Office = 'xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0" xmlns:table="urn:oasis:names:tc:opendocument:xmlns:table:1.0" xmlns:draw="urn:oasis:names:tc:opendocument:xmlns:drawing:1.0"'
$TablaOdf = '<table:table table:name="Hoja"><table:table-row><table:table-cell office:value-type="string"><text:p>Cádiz</text:p></table:table-cell><table:table-cell office:value-type="string"><text:p>125</text:p></table:table-cell></table:table-row>'
$ParrafosOdf = -join ($Parrafos | ForEach-Object { "<text:p>$(ConvertTo-Xml $_)</text:p>" })
function New-OpenDocument([string]$Type, [string]$Body) {
    New-Zip ([ordered]@{
            'mimetype'              = "application/vnd.oasis.opendocument.$Type"
            'META-INF/manifest.xml' = "<manifest:manifest xmlns:manifest=`"urn:oasis:names:tc:opendocument:xmlns:manifest:1.0`"><manifest:file-entry manifest:full-path=`"/`" manifest:media-type=`"application/vnd.oasis.opendocument.$Type`"/><manifest:file-entry manifest:full-path=`"content.xml`" manifest:media-type=`"text/xml`"/></manifest:manifest>"
            'content.xml'           = "<office:document-content $Office office:version=`"1.3`"><office:body>$Body</office:body></office:document-content>"
        })
}
$CuerpoOdt = "<office:text><text:h text:outline-level=`"1`">Año Nuevo en Logroño</text:h>$ParrafosOdf<text:p>Es <text:span>muy</text:span> <text:span>fino</text:span> y claro<text:note text:note-class=`"footnote`"><text:note-citation>1</text:note-citation><text:note-body><text:p>Nota de Íñigo</text:p></text:note-body></text:note></text:p><text:p>Tom &amp; Jerry</text:p><text:list><text:list-item><text:p>Pan de jabí</text:p><text:list><text:list-item><text:p>Queso añejo</text:p></text:list-item></text:list></text:list-item></text:list>$TablaOdf</table:table></office:text>"
$FilasOdf = -join ($Texto.Split($NL) | ForEach-Object { "<table:table-row><table:table-cell office:value-type=`"string`"><text:p>$(ConvertTo-Xml $_)</text:p></table:table-cell></table:table-row>" })
$MarcoOdf = "<draw:page draw:name=`"p1`"><draw:frame><draw:text-box><text:p>Año Nuevo en Logroño</text:p>$ParrafosOdf</draw:text-box></draw:frame></draw:page>"

$Epub = New-Zip ([ordered]@{
        'mimetype'               = 'application/epub+zip'
        'META-INF/container.xml' = '<container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="libro.opf" media-type="application/oebps-package+xml"/></rootfiles></container>'
        'libro.opf'              = '<package xmlns="http://www.idpf.org/2007/opf" version="3.0"><metadata/><manifest><item id="c1" href="uno.xhtml" media-type="application/xhtml+xml"/></manifest><spine><itemref idref="c1"/></spine></package>'
        'uno.xhtml'              = $Xhtml
    })

$Hoja = 'xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"'
$Fila = 0
$Xlsx = New-Zip ([ordered]@{
        '[Content_Types].xml'        = '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>'
        '_rels/.rels'                = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>'
        'xl/workbook.xml'            = "<workbook $Hoja xmlns:r=`"http://schemas.openxmlformats.org/officeDocument/2006/relationships`"><sheets><sheet name=`"Hoja`" sheetId=`"1`" r:id=`"r1`"/></sheets></workbook>"
        'xl/_rels/workbook.xml.rels' = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>'
        'xl/worksheets/sheet1.xml'   = "<worksheet $Hoja><sheetData>" + (-join ($Texto.Split($NL) | ForEach-Object { $Fila++; "<row r=`"$Fila`"><c r=`"A$Fila`" t=`"inlineStr`"><is><t>$(ConvertTo-Xml $_)</t></is></c><c r=`"B$Fila`"><v>125</v></c></row>" })) + '</sheetData></worksheet>'
    })

$Dibujo = 'xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"'
$Pptx = New-Zip ([ordered]@{
        '[Content_Types].xml'              = '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/ppt/presentation.xml" ContentType="application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml"/><Override PartName="/ppt/slides/slide1.xml" ContentType="application/vnd.openxmlformats-officedocument.presentationml.slide+xml"/></Types>'
        '_rels/.rels'                      = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="ppt/presentation.xml"/></Relationships>'
        'ppt/presentation.xml'             = "<p:presentation $Dibujo><p:sldIdLst><p:sldId id=`"256`" r:id=`"r1`"/></p:sldIdLst></p:presentation>"
        'ppt/_rels/presentation.xml.rels'  = '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slide" Target="slides/slide1.xml"/></Relationships>'
        'ppt/slides/slide1.xml'            = "<p:sld $Dibujo><p:cSld><p:spTree><p:sp><p:txBody>" + (-join ($Texto.Split($NL) | ForEach-Object { "<a:p><a:r><a:t>$(ConvertTo-Xml $_)</a:t></a:r></a:p>" })) + '</p:txBody></p:sp></p:spTree></p:cSld></p:sld>'
    })

$Subtitulos = 1..$Texto.Split($NL).Count | ForEach-Object { "$_$NL" + ('00:00:{0:D2},000 --> 00:00:{0:D2},900' -f $_) + "$NL$($Texto.Split($NL)[$_ - 1])$NL" }
$Vtt = "WEBVTT$NL$NL" + (($Subtitulos -join $NL) -replace '(\d\d),(\d{3})', '$1.$2')

$Lineas = $Parrafos -join "$NL$NL"
$TextoXml = -join ($Parrafos | ForEach-Object { "<{0}>$(ConvertTo-Xml $_)</{0}>" })
$Marcados = [ordered]@{
    'rst'     = "Año Nuevo en Logroño$NL====================$NL$NL$Lineas$NL${NL}Es **muy** *fino* y claro$NL$NL- Pan de jabí$NL$NL  - Queso añejo$NL"
    'adoc'    = "= Año Nuevo en Logroño$NL$NL$Lineas$NL${NL}Es *muy* _fino_ y claro$NL$NL* Pan de jabí$NL** Queso añejo$NL"
    'org'     = "* Año Nuevo en Logroño$NL$NL$Lineas$NL${NL}Es *muy* /fino/ y claro$NL$NL- Pan de jabí$NL  - Queso añejo$NL"
    'textile' = "h1. Año Nuevo en Logroño$NL$NL$Lineas$NL${NL}Es *muy* _fino_ y claro$NL$NL* Pan de jabí$NL** Queso añejo$NL"
    'wiki'    = "= Año Nuevo en Logroño =$NL$NL$Lineas$NL${NL}Es '''muy''' ''fino'' y claro$NL$NL* Pan de jabí$NL** Queso añejo$NL"
    'bbcode'  = "[size=20]Año Nuevo en Logroño[/size]$NL$NL$Lineas$NL${NL}Es [b]muy[/b] [i]fino[/i] y claro$NL$NL[list][*]Pan de jabí[*]Queso añejo[/list]$NL"
    'tex'     = "\documentclass{article}\begin{document}$NL\section{Año Nuevo en Logroño}$NL$NL$($Lineas.Replace('%', '\%'))$NL${NL}Es \textbf{muy} \emph{fino} y claro$NL$NL\begin{itemize}$NL\item Pan de jabí$NL\begin{itemize}$NL\item Queso añejo$NL\end{itemize}$NL\end{itemize}$NL\end{document}$NL"
    'typ'     = "= Año Nuevo en Logroño$NL$NL$($Lineas.Replace('@', '\@'))$NL${NL}Es *muy* _fino_ y claro$NL$NL- Pan de jabí$NL  - Queso añejo$NL"
}
$Alias = @{
    rst = 'rst', 'rest'; adoc = 'adoc', 'asciidoc', 'asc'; org = , 'org'; textile = , 'textile'; wiki = 'wiki', 'mediawiki'
    bbcode = 'bbcode', 'bbc'; tex = 'tex', 'latex'; typ = , 'typ'
}

$BasadosEnXml = [ordered]@{
    'docbook'  = '<article xmlns="http://docbook.org/ns/docbook" version="5.0"><title>Año Nuevo en Logroño</title>' + ($TextoXml -f 'para') + '</article>'
    'dbk'      = '<article xmlns="http://docbook.org/ns/docbook" version="5.0"><title>Año Nuevo en Logroño</title>' + ($TextoXml -f 'para') + '</article>'
    'dita'     = '<topic id="a"><title>Año Nuevo en Logroño</title><body>' + ($TextoXml -f 'p') + '</body></topic>'
    'jats'     = '<article><body><sec><title>Año Nuevo en Logroño</title>' + ($TextoXml -f 'p') + '</sec></body></article>'
    'tei'      = '<TEI xmlns="http://www.tei-c.org/ns/1.0"><text><body><head>Año Nuevo en Logroño</head>' + ($TextoXml -f 'p') + '</body></text></TEI>'
    'opml'     = '<opml version="2.0"><head><title>Portada</title></head><body>' + (-join ($Texto.Split($NL) | ForEach-Object { "<outline text=`"$(ConvertTo-Xml $_)`"/>" })) + '</body></opml>'
    'svg'      = '<svg xmlns="http://www.w3.org/2000/svg">' + (-join ($Texto.Split($NL) | ForEach-Object { "<text>$(ConvertTo-Xml $_)</text>" })) + '</svg>'
}

$Mapa = '<map><title>Año Nuevo en Logroño</title><topicref navtitle="Pan de jabí"><topicmeta><navtitle>Pan de jabí</navtitle></topicmeta></topicref></map>'
$Formula = '<math xmlns="http://www.w3.org/1998/Math/MathML"><mi>x</mi><mo>=</mo><mn>125</mn></math>'

# --- Casos ---------------------------------------------------------------------------------------------------------

# Archivo: ruta relativa. Frases: deben aparecer, en ese orden. Igual: archivo con el que debe coincidir el resultado.
# Exacto: resultado completo. Falla: debe dar error y no crear nada. Aviso: carácter del que debe avisar.
$Casos = [Collections.Generic.List[hashtable]]::new()
# Cada carpeta se convierte de una vez: la extensión va también en el nombre para que no haya dos resultados iguales.
function Get-NombreUnico([string]$Archivo) { $Archivo -match '^(formatos|codificaciones|fallos)/' ? ($Archivo -replace '\.(\w+)$', '-$1.$1') : $Archivo }

function Add-Caso([string]$Archivo, $Contenido, [hashtable]$Esperado, [Text.Encoding]$Codificacion = $Utf8) {
    if ($Esperado.Igual) { $Esperado.Igual = Get-NombreUnico $Esperado.Igual }
    [byte[]]$bytes = $Contenido -is [byte[]] ? $Contenido : ($Codificacion.GetPreamble() + $Codificacion.GetBytes($Contenido))
    $Casos.Add(@{ Archivo = (Get-NombreUnico $Archivo); Bytes = $bytes } + $Esperado)
}

$ExactoTexto = ($DelTexto | ForEach-Object { $Frases[$_] }) -join "`r`n"
$Utf8Bom = [Text.UTF8Encoding]::new($true)

# Codificaciones, finales de línea y nombres.
Add-Caso 'texto/utf8-lf.txt' $Texto @{ Exacto = $ExactoTexto }
Add-Caso 'texto/utf8-crlf.txt' $Texto.Replace($NL, "`r`n") @{ Exacto = $ExactoTexto }
Add-Caso 'texto/utf8-bom.txt' $Texto @{ Exacto = $ExactoTexto } $Utf8Bom
Add-Caso 'texto/utf16-le.txt' $Texto @{ Exacto = $ExactoTexto } ([Text.Encoding]::Unicode)
Add-Caso 'texto/utf16-be.txt' $Texto @{ Exacto = $ExactoTexto } ([Text.Encoding]::BigEndianUnicode)
Add-Caso 'texto/windows-1252.txt' $Texto @{ Exacto = $ExactoTexto } $Ansi
# Con las tildes separadas de su letra, como las escribe macOS. Los ordinales no cambian.
Add-Caso 'texto/tildes-separadas.txt' $Texto.Normalize([Text.NormalizationForm]::FormD) @{ Exacto = $ExactoTexto }
Add-Caso 'texto/año de ñus y camión.txt' $Texto @{ Exacto = $ExactoTexto }
Add-Caso 'texto/subcarpeta ñ/notas.txt' $Texto @{ Exacto = $ExactoTexto }

# Signos sueltos, con su resultado completo.
Add-Caso 'signos/puntuacion.txt' 'uno, dos; tres: cuatro. ¿Y? ¡No! «a» “b” ‘‘c’’ [d] {e} (f) - – — …' @{ Exacto = 'UNO1 DOS2 TRES3 CUATRO'' 5.Y5 6.NO6 8A8 8B8 ,8C,8 (D) "LE_1 <F> - - -- ''''''' }
Add-Caso 'signos/simbolos.txt' '5 + 3 = 8, 9 × 2, 8 ÷ 4, 7 %, 5 ‰, § 2, ¶ 3, © ® ™ a@b' @{ Exacto = '#E 6 #C 7 #H1 #I 8 #B1 #H "1 #D1 #G _01 #E _001 + #B1 % #C1 <.C> <.R> <.T.M> A"B' }
Add-Caso 'signos/monedas.txt' '4,23 €, $10, £10, ¥5, 20 ¢' @{ Exacto = '#D1BC _E1 _S#AJ1 "!#AJ1 _Y#E1 #BJ ^C' }
Add-Caso 'signos/numeros.txt' '501.439.678; 73,81; 73.81; 73’’81; 3.er piso; ¾ y ½; 8b; 234ae; 1:100' @{ Exacto = '#EJA''DCI''FGH2 #GC1HA2 #GC1HA2 #GC1HA2 #3R PISO2 #C4 Y #A22 #H"B2 #BCD"A"E2 #A"1#AJJ' }
Add-Caso 'signos/medidas.txt' '9°18’’27”; 25 ºC; 20 cm²; 50 km/h; una pantalla de 7"' @{ Exacto = '#I0#AH\#BG\\2 #BE 0.C2 #BJ CM*#B2 #EJ KM,1H2 UNA PANTALLA DE #G\\' }
Add-Caso 'signos/abreviaturas.txt' 'n.º 3, M.ª, D.ª, 44 a. C., 476 d. C., 9 a. m., 5 p. m., O.N.U., siglo XXI' @{ Exacto = 'N''O #C1 .M''A1 .D''A1 #DD A.C1 #DGF D.C1 #I A''M''1 #E P''M''1 .O.N.U1 SIGLO .XXI' }
Add-Caso 'signos/direcciones.txt' "https://www.croket.tech/a?b=1`ncbes2021@once.es`nmira #DíadelaMúsica" @{ Exacto = "WWW'CROKET'TECH/A5B7*`r`nCBES<+<*`"ONCE'ES`r`nMIRA #.D;/ADELA.M;)SICA" }
Add-Caso 'signos/emoji.txt' 'hola 😀 adiós' @{ Exacto = 'HOLA   ADI+S'; Aviso = '😀' }
Add-Caso 'signos/tilde-suelta.txt' "x$([char]0x0304) y" @{ Exacto = 'X Y'; Aviso = [string][char]0x0304 }

# Formatos.
foreach ($extension in 'md', 'markdown') { Add-Caso "formatos/marcas.$extension" $Markdown @{ Frases = $DelTexto + $ConMarcado } }
Add-Caso 'formatos/nota-al-pie.md' "Hola[^1]$NL$NL[^1]: Nota de Íñigo$NL" @{ Frases = , 'nota' }
Add-Caso 'formatos/marcas.mdx' $Markdown @{ Frases = $DelTexto + 'enfasis' }
foreach ($extension in 'html', 'htm') { Add-Caso "formatos/pagina.$extension" $Html @{ Frases = $DelTexto + $ConMarcado; Sin = 'OCULTO', 'COLOR' } }
foreach ($extension in 'xhtml', 'xht') { Add-Caso "formatos/pagina.$extension" $Xhtml @{ Frases = $DelTexto + $ConMarcado } }
Add-Caso 'formatos/datos.xml' $Xml @{ Frases = $DelTexto }
foreach ($extension in $BasadosEnXml.Keys) { Add-Caso "formatos/articulo.$extension" $BasadosEnXml[$extension] @{ Frases = $DelTexto } }
Add-Caso 'formatos/mapa.ditamap' $Mapa @{ Frases = 'titulo', 'pan' }
foreach ($extension in 'mathml', 'mml') { Add-Caso "formatos/formula.$extension" $Formula @{ Frases = , 'dato' } }
foreach ($extension in 'json', 'jsonc') { Add-Caso "formatos/datos.$extension" $Json @{ Frases = $DelTexto } }
foreach ($extension in 'jsonl', 'ndjson') { Add-Caso "formatos/datos.$extension" (($Texto.Split($NL) | ForEach-Object { @{ nota = $_ } | ConvertTo-Json -Compress }) -join $NL) @{ Frases = $DelTexto } }
foreach ($extension in 'yaml', 'yml') { Add-Caso "formatos/datos.$extension" $Yaml @{ Frases = $DelTexto } }
Add-Caso 'formatos/ajustes.toml' "titulo = `"Año Nuevo en Logroño`"$NL[pedido]$NL`nuno = `"Pan de jabí`"$NL" @{ Frases = 'titulo', 'pan' }
foreach ($extension in 'ini', 'cfg', 'conf') { Add-Caso "formatos/ajustes.$extension" "[pedido]${NL}titulo=Año Nuevo en Logroño${NL}uno=Pan de jabí$NL" @{ Frases = 'titulo', 'pan' } }
Add-Caso 'formatos/ajustes.properties' "titulo=Año Nuevo en Logroño${NL}uno=Pan de jab\u00ED$NL" @{ Frases = 'titulo', 'pan' }
Add-Caso 'formatos/tabla.csv' $Csv @{ Frases = @('ciudad') + $DelTexto }
Add-Caso 'formatos/tabla.tsv' $Tsv @{ Frases = @('ciudad') + $DelTexto }
foreach ($kind in $Marcados.Keys) { foreach ($extension in $Alias[$kind]) { Add-Caso "formatos/marcas.$extension" $Marcados[$kind] @{ Frases = $DelTexto + 'enfasis', 'pan', 'queso' } } }
Add-Caso 'formatos/carta.rtf' $Rtf @{ Frases = $DelTexto + 'enfasis', 'et' }
Add-Caso 'formatos/subtitulos.srt' ($Subtitulos -join $NL) @{ Frases = $DelTexto }
Add-Caso 'formatos/subtitulos.vtt' $Vtt @{ Frases = $DelTexto }
Add-Caso 'formatos/carta.docx' $Docx @{ Frases = $DelTexto + 'enfasis', 'et', 'ciudad', 'dato'; Tambien = , 'nota' }
foreach ($extension in 'odt', 'ott') { Add-Caso "formatos/carta.$extension" (New-OpenDocument 'text' $CuerpoOdt) @{ Frases = $DelTexto + 'enfasis', 'et', 'pan', 'queso', 'ciudad', 'dato'; Tambien = , 'nota' } }
foreach ($extension in 'ods', 'ots') { Add-Caso "formatos/hoja.$extension" (New-OpenDocument 'spreadsheet' "<office:spreadsheet>$TablaOdf$FilasOdf</table:table></office:spreadsheet>") @{ Frases = @('ciudad', 'dato') + $DelTexto } }
foreach ($extension in 'odp', 'otp') { Add-Caso "formatos/diapositivas.$extension" (New-OpenDocument 'presentation' "<office:presentation>$MarcoOdf</office:presentation>") @{ Frases = $DelTexto } }
foreach ($extension in 'odg', 'otg') { Add-Caso "formatos/dibujo.$extension" (New-OpenDocument 'graphics' "<office:drawing>$MarcoOdf</office:drawing>") @{ Frases = $DelTexto } }
Add-Caso 'formatos/libro.epub' $Epub @{ Frases = $DelTexto + $ConMarcado }
Add-Caso 'formatos/hoja.xlsx' $Xlsx @{ Frases = @('titulo', 'dato') + ($DelTexto | Select-Object -Skip 1) }
Add-Caso 'formatos/diapositivas.pptx' $Pptx @{ Frases = $DelTexto }
Add-Caso 'formatos/carta.pdf' (New-Pdf $Texto.Split($NL)) @{ Frases = $DelTexto }

# Los formatos de texto, en las demás codificaciones, dan lo mismo que en UTF-8.
$Codificaciones = [ordered]@{ 'utf8-bom' = $Utf8Bom; 'utf16-le' = [Text.Encoding]::Unicode; 'utf16-be' = [Text.Encoding]::BigEndianUnicode; 'windows-1252' = $Ansi }
$DeTexto = [ordered]@{ 'marcas.md' = $Markdown; 'pagina.html' = $Html; 'datos.xml' = $Xml; 'datos.json' = $Json; 'datos.yaml' = $Yaml; 'tabla.csv' = $Csv; 'marcas.rst' = $Marcados['rst']; 'subtitulos.srt' = $Subtitulos -join $NL }
foreach ($name in $DeTexto.Keys) {
    foreach ($encoding in $Codificaciones.Keys) { Add-Caso "codificaciones/$encoding/$name" $DeTexto[$name] @{ Igual = "formatos/$name" } $Codificaciones[$encoding] }
    Add-Caso "codificaciones/crlf/$name" $DeTexto[$name].Replace("`r`n", $NL).Replace($NL, "`r`n") @{ Igual = "formatos/$name" }
}

# Lo que no se puede leer.
foreach ($extension in 'txt', 'md', 'html', 'docx', 'odt', 'epub', 'xlsx', 'pptx', 'pdf', 'rtf') { Add-Caso "fallos/vacio.$extension" ([byte[]]::new(0)) @{ Falla = $true } }
Add-Caso 'fallos/en-blanco.txt' " $NL `t $NL" @{ Falla = $true }
Add-Caso 'fallos/cortado.docx' ([byte[]]$Docx[0..700]) @{ Falla = $true }
Add-Caso 'fallos/cortado.odt' ([byte[]]$Epub[0..500]) @{ Falla = $true }
Add-Caso 'fallos/cortado.epub' ([byte[]]$Epub[0..500]) @{ Falla = $true }
Add-Caso 'fallos/no-es.pdf' 'esto no es un PDF' @{ Falla = $true }
Add-Caso 'fallos/sin-texto.pdf' (New-Pdf @()) @{ Falla = $true }
Add-Caso 'fallos/roto.json' '{ "a": ' @{ Falla = $true }

# Inglés, según Unified English Braille.
$CasosIngles = @(
    @{ Archivo = 'signs.txt'; Texto = "Hello, World! It's 25% off."; Exacto = ',HELLO1 ,WORLD6 ,IT''S #BE.0 OFF4' }
    @{ Archivo = 'accents.txt'; Texto = 'The café in A Coruña'; Exacto = ',THE CAF^/E IN ,A ,CORU^]NA' }
    @{ Archivo = 'numbers.txt'; Texto = '1,234.56 and £10'; Exacto = '#A1BCD4EF AND @L#AJ' }
)
