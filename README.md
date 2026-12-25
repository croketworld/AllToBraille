<h1 align="center">AllToBraille</h1>

<p align="center"><b><a href="#es">Español</a> · <a href="#en">English</a></b></p>

---

<a id="es"></a>

## Español

AllToBraille convierte documentos a braille en español y en inglés. Crea archivos `.brf`, el formato que usan impresoras y líneas braille, o texto con caracteres braille Unicode. Tiene una ventana para Windows y un programa de consola para Windows y Linux.

> Una traducción automática puede tener errores. Pide a una persona usuaria de braille que revise el resultado antes de imprimirlo o publicarlo.

El [manual de usuario](docs/AllToBraille-manual-es.pdf) explica cada paso con capturas. También [en inglés](docs/AllToBraille-manual-en.pdf).

[Ejemplo](#es-ejemplo) · [Funciones](#es-funciones) · [Formatos](#es-formatos) · [Instalación](#es-instalacion) · [Ventana](#es-ventana) · [Consola](#es-consola) · [Pruebas](#es-pruebas) · [Límites](#es-limites) · [Licencia](#es-licencia)

<a id="es-ejemplo"></a>

### Ejemplo

Con este texto en `nota.txt`:

```text
Hola, mañana es 25.
¿Vienes tú?
```

`alltobraille nota.txt` crea `nota.brf`:

```text
.HOLA1 MA]ANA ES #BE'
5.VIENES T)5
```

Y `alltobraille nota.txt --unicode` crea `nota.unicode.txt`:

```text
⠨⠓⠕⠇⠁⠂⠀⠍⠁⠻⠁⠝⠁⠀⠑⠎⠀⠼⠃⠑⠄
⠢⠨⠧⠊⠑⠝⠑⠎⠀⠞⠾⠢
```

<a id="es-funciones"></a>

### Funciones

- **Español e inglés**, cada uno con sus signos: mayúsculas, tildes, números, fracciones, ordinales, monedas, unidades y direcciones de internet.
- **Página braille:** ajusta las líneas y las páginas al tamaño que elijas, sin partir palabras que quepan en una línea.
- **Varios documentos a la vez:** archivos, carpetas y listas.
- **Avisa** de los caracteres que no tienen signo propio en braille.
- **No modifica los originales** ni reemplaza archivos sin tu permiso.
- **Ventana, menú de consola y opciones** en español y en inglés.

<a id="es-formatos"></a>

### Formatos

Lee texto, HTML, XML, JSON, Markdown, CSV, TSV, YAML, RTF, DOCX, ODT, EPUB, PDF, XLSX, PPTX y otros. La lista completa está en [Formatos](docs/FORMAT-SUPPORT.es-ES.md).

No lee DOC, XLS ni PPT antiguos, documentos de Google ni PDF escaneados sin texto.

<a id="es-instalacion"></a>

### Instalación

Descarga la versión para tu sistema desde [Releases](https://github.com/croketworld/AllToBraille/releases). No necesita instalación ni tener .NET.

- **Windows x64:** descomprime el `.zip` y abre `AllToBraille.WinForms.exe`, la ventana, o usa `AllToBraille.exe` en la consola. No está firmado, así que Windows puede mostrar un aviso la primera vez.
- **Linux x64:** `tar -xzf AllToBraille-0.0.1-linux-x64.tar.gz` y ejecuta `./AllToBraille` en la carpeta que se crea.

También puedes compilarlo desde el código, con el [SDK de .NET 11](https://dotnet.microsoft.com/download) y Git.

```bash
git clone https://github.com/croketworld/AllToBraille.git
cd AllToBraille
dotnet pack AllToBraille.CLI --configuration Release --output artifacts
cd ..
dotnet tool install --global CroketWorld.AllToBraille --add-source AllToBraille/artifacts
```

Con eso funciona `alltobraille` en la terminal, desde cualquier carpeta. Para abrir la ventana, en Windows:

```bash
dotnet run --project AllToBraille/AllToBraille.WinForms --configuration Release
```

<a id="es-ventana"></a>

### Ventana

![Ventana de AllToBraille](docs/images/ventana-es.png)

1. Añade archivos o carpetas con los botones, o arrástralos a la ventana.
2. Elige el idioma de los documentos y el archivo que quieres crear.
3. Pulsa **Convertir**. El resultado de cada documento aparece abajo.

Puedes cancelar cuando quieras: lo que ya se ha convertido se conserva. La ventana recuerda tus opciones.

<a id="es-consola"></a>

### Consola

![AllToBraille en la consola](docs/images/consola-es.png)

Sin argumentos se abre un menú. También puedes indicarlo todo de una vez:

```bash
alltobraille carta.docx
alltobraille apuntes --output braille
alltobraille --language en --unicode letter.txt
```

| Opción | Para qué sirve |
| --- | --- |
| `-o`, `--output CARPETA` | Dónde guardar. Si no la indicas, junto a cada documento |
| `-l`, `--language es` o `en` | Idioma de los documentos. Por defecto, español |
| `-u`, `--unicode` | Crear texto braille Unicode en lugar de `.brf` |
| `--width CELDAS` | Celdas de una línea en `.brf`. Por defecto, 40; con 0 no se ajusta |
| `--lines LÍNEAS` | Líneas de una página en `.brf`. Por defecto, 25; con 0 no hay páginas |
| `--grade 1` | Grado del braille. Solo hay 1, sin contracciones |
| `--list ARCHIVO` | Convertir los documentos de una lista `.json` o `.txt` |
| `--no-recursive` | No entrar en las subcarpetas |
| `--overwrite` | Reemplazar los archivos que ya existen. Si no, el nuevo recibe un número |
| `--silent` | Mostrar solo los errores |
| `--log ARCHIVO` | Añadir a un archivo los resultados y los errores |
| `--formats` | Mostrar los formatos que puede leer |
| `--lang es` o `en` | Idioma del programa |
| `--menu` | Abrir el menú |
| `--support` | Abrir la página para informar de un problema |
| `--version`, `--help` | Mostrar la versión o la ayuda |

El programa termina con 0 si todo va bien, con 1 si falla algún documento y con 2 si una opción no es correcta. Hay listas de ejemplo en [samples](samples).

<a id="es-pruebas"></a>

### Compilar y probar

```bash
dotnet test AllToBraille.Tests --configuration Release
```

`AllToBraille.WinForms.Tests` prueba la ventana: solo funciona en Windows y la abre mientras dura.

El lote completo convierte muestras de todos los formatos, con distintas codificaciones y culturas, en Windows y en Linux con WSL 2. Compara el resultado con braille escrito a mano según la norma y entre los dos sistemas. Necesita PowerShell 7 y no instala nada:

```bash
pwsh scripts/Probar-Lote.ps1 -Distribucion Ubuntu
```

Con `-SinLinux` solo prueba Windows. Termina con 0 si todo va bien, con 1 si hay fallos y con 2 si no se ha podido probar todo. `scripts/Crear-Portable.ps1` prepara las versiones portables para Windows y Linux.

| Carpeta | Contenido |
| --- | --- |
| `AllToBraille.Core` | Lectura de documentos y traducción a braille |
| `AllToBraille.CLI` | Programa de consola |
| `AllToBraille.WinForms` | Ventana para Windows |
| `AllToBraille.Tests`, `AllToBraille.WinForms.Tests` | Pruebas |
| `packages` | Paquetes de MarkupToPlain que necesita el proyecto |
| `scripts` | Lote de pruebas, con sus muestras, y versiones portables |

<a id="es-limites"></a>

### Límites

- Solo hay braille sin contracciones (grado 1).
- No hay signos propios de matemáticas avanzadas ni de música.
- No numera las páginas.
- La negrita, la cursiva y los enlaces se escriben como texto normal, sin sus signos.
- Los grupos de millares separados con un espacio normal, como `10 200 300`, se leen como números distintos. Con punto o con espacio de no separación se unen.
- En Linux usa la biblioteca ICU. Si no está, funciona igual con `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`.

El español sigue el documento técnico B 2 de la Comisión Braille Española; el inglés, el Unified English Braille.

<a id="es-licencia"></a>

### Créditos y licencia

Creado por [CroketWorld](https://croket.tech). Lee los documentos con [MarkupToPlain](https://github.com/croketworld/MarkupToPlain) y [PdfPig](https://github.com/UglyToad/PdfPig). Licencia MIT: consulta [LICENSE](LICENSE) y los [avisos de otras bibliotecas](THIRD-PARTY-NOTICES.txt).

---

<a id="en"></a>

## English

AllToBraille converts documents to Spanish and English Braille. It creates `.brf` files, the format that embossers and Braille displays use, or text with Unicode Braille characters. It has a window for Windows and a console program for Windows and Linux.

> An automatic translation can have mistakes. Ask a Braille reader to check the result before embossing or publishing it.

The [user guide](docs/AllToBraille-manual-en.pdf) explains every step with pictures. Also [in Spanish](docs/AllToBraille-manual-es.pdf).

[Example](#en-example) · [Features](#en-features) · [Formats](#en-formats) · [Installation](#en-installation) · [Window](#en-window) · [Console](#en-console) · [Tests](#en-tests) · [Limits](#en-limits) · [Licence](#en-licence)

<a id="en-example"></a>

### Example

With this text in `note.txt`:

```text
Hello, tomorrow is the 25th.
Are you coming?
```

`alltobraille note.txt --language en` creates `note.brf`:

```text
,HELLO1 TOMORROW IS THE #BETH4
,ARE YOU COMING8
```

And `alltobraille note.txt --language en --unicode` creates `note.unicode.txt`:

```text
⠠⠓⠑⠇⠇⠕⠂⠀⠞⠕⠍⠕⠗⠗⠕⠺⠀⠊⠎⠀⠞⠓⠑⠀⠼⠃⠑⠞⠓⠲
⠠⠁⠗⠑⠀⠽⠕⠥⠀⠉⠕⠍⠊⠝⠛⠦
```

<a id="en-features"></a>

### Features

- **Spanish and English**, each with its own signs: capitals, accents, numbers, fractions, ordinals, currencies, units and internet addresses.
- **Braille page:** it fits lines and pages to the size that you choose, without splitting words that fit in a line.
- **Several documents at once:** files, folders and lists.
- **It warns you** about characters without a Braille sign of their own.
- **It does not change the originals** or replace files without your permission.
- **Window, console menu and options** in Spanish and English.

<a id="en-formats"></a>

### Formats

It reads text, HTML, XML, JSON, Markdown, CSV, TSV, YAML, RTF, DOCX, ODT, EPUB, PDF, XLSX, PPTX and others. The full list is in [Formats](docs/FORMAT-SUPPORT.en-GB.md).

It does not read old DOC, XLS or PPT files, Google documents or scanned PDFs without text.

<a id="en-installation"></a>

### Installation

Download the version for your system from [Releases](https://github.com/croketworld/AllToBraille/releases). It needs no installation and no .NET.

- **Windows x64:** extract the `.zip` and open `AllToBraille.WinForms.exe`, the window, or use `AllToBraille.exe` in the console. It is not signed, so Windows may show a warning the first time.
- **Linux x64:** `tar -xzf AllToBraille-0.0.1-linux-x64.tar.gz` and run `./AllToBraille` in the new folder.

You can also build it from the code, with the [.NET 11 SDK](https://dotnet.microsoft.com/download) and Git.

```bash
git clone https://github.com/croketworld/AllToBraille.git
cd AllToBraille
dotnet pack AllToBraille.CLI --configuration Release --output artifacts
cd ..
dotnet tool install --global CroketWorld.AllToBraille --add-source AllToBraille/artifacts
```

After that, `alltobraille` works in the terminal. To open the window, on Windows:

```bash
dotnet run --project AllToBraille/AllToBraille.WinForms --configuration Release
```

<a id="en-window"></a>

### Window

![The AllToBraille window](docs/images/window-en.png)

1. Add files or folders with the buttons, or drag them to the window.
2. Choose the language of the documents and the file that you want to create.
3. Press **Convert**. The result of each document appears below.

You can cancel at any time: what was already converted is kept. The window remembers your settings.

<a id="en-console"></a>

### Console

![AllToBraille in the console](docs/images/console-en.png)

Without arguments, a menu opens. You can also say everything at once:

```bash
alltobraille --language en letter.docx
alltobraille --language en notes --output braille
alltobraille --language en --unicode letter.txt
```

| Option | What it does |
| --- | --- |
| `-o`, `--output FOLDER` | Where to save. If you leave it out, beside each document |
| `-l`, `--language es` or `en` | Language of the documents. Spanish by default |
| `-u`, `--unicode` | Create Unicode Braille text instead of `.brf` |
| `--width CELLS` | Cells in a `.brf` line. 40 by default; 0 does not fit it |
| `--lines LINES` | Lines in a `.brf` page. 25 by default; 0 does not use pages |
| `--grade 1` | Braille grade. There is only 1, uncontracted |
| `--list FILE` | Convert the documents of a `.json` or `.txt` list |
| `--no-recursive` | Do not go into subfolders |
| `--overwrite` | Replace existing files. Otherwise the new one gets a number |
| `--silent` | Only show errors |
| `--log FILE` | Add the results and the errors to a file |
| `--formats` | Show the formats that it can read |
| `--lang es` or `en` | Language of the program |
| `--menu` | Open the menu |
| `--support` | Open the page to report a problem |
| `--version`, `--help` | Show the version or the help |

The program ends with 0 if all goes well, 1 if a document fails and 2 if an option is wrong. There are sample lists in [samples](samples).

<a id="en-tests"></a>

### Building and testing

```bash
dotnet test AllToBraille.Tests --configuration Release
```

`AllToBraille.WinForms.Tests` tests the window: it only works on Windows and opens it while it runs.

The full batch converts samples of every format, with several encodings and cultures, on Windows and on Linux with WSL 2. It compares the result with Braille written by hand after the standard, and between both systems. It needs PowerShell 7 and installs nothing:

```bash
pwsh scripts/Probar-Lote.ps1 -Distribucion Ubuntu
```

With `-SinLinux` it only tests Windows. It ends with 0 if all goes well, 1 if something fails and 2 if not everything could be tested. `scripts/Crear-Portable.ps1` prepares the portable versions for Windows and Linux.

| Folder | Contents |
| --- | --- |
| `AllToBraille.Core` | Document reading and Braille translation |
| `AllToBraille.CLI` | Console program |
| `AllToBraille.WinForms` | Window for Windows |
| `AllToBraille.Tests`, `AllToBraille.WinForms.Tests` | Tests |
| `packages` | MarkupToPlain packages that the project needs |
| `scripts` | Test batch, with its samples, and portable versions |

<a id="en-limits"></a>

### Limits

- There is only uncontracted Braille (grade 1).
- There are no signs for advanced mathematics or music.
- It does not number the pages.
- Bold, italics and links are written as normal text, without their signs.
- On Linux it uses the ICU library. Without it, it works the same with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`.

Spanish follows technical document B 2 of the Comisión Braille Española; English follows Unified English Braille.

<a id="en-licence"></a>

### Credits and licence

Created by [CroketWorld](https://croket.tech). It reads documents with [MarkupToPlain](https://github.com/croketworld/MarkupToPlain) and [PdfPig](https://github.com/UglyToad/PdfPig). MIT licence: see [LICENSE](LICENSE) and the [notices of other libraries](THIRD-PARTY-NOTICES.txt).
