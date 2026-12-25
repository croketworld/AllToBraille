---
title: AllToBraille
subtitle: Manual de usuario · versión 0.0.1
lang: es-ES
---

# Qué hace

AllToBraille convierte documentos a braille en español y en inglés. Crea archivos `.brf`, el formato que usan impresoras y líneas braille, o texto con caracteres braille. En Windows tiene ventana y consola; en Linux, consola. Los documentos no salen de tu equipo.

**Pide a una persona usuaria de braille que revise el resultado antes de imprimirlo o publicarlo.** Una traducción automática puede tener errores.

# Instalar

Descarga la versión para tu sistema desde [Releases](https://github.com/croketworld/AllToBraille/releases). No necesita instalación ni tener .NET.

- **Windows x64:** descomprime el `.zip` y abre `AllToBraille.WinForms.exe`, la ventana, o usa `AllToBraille.exe` en la consola. No está firmado, así que Windows puede mostrar un aviso la primera vez.
- **Linux x64:** `tar -xzf AllToBraille-0.0.1-linux-x64.tar.gz` y ejecuta `./AllToBraille` en la carpeta que se crea.

Los ejemplos de este manual usan `alltobraille`; con la descarga, escribe `AllToBraille.exe` en Windows o `./AllToBraille` en Linux.

Para compilarlo desde el código, necesitas el [SDK de .NET 11](https://dotnet.microsoft.com/download/dotnet/11.0) y [Git](https://git-scm.com/downloads). Abre una consola y escribe:

```
git clone https://github.com/croketworld/AllToBraille.git
cd AllToBraille
dotnet pack AllToBraille.CLI --configuration Release --output artifacts
cd ..
dotnet tool install --global CroketWorld.AllToBraille --add-source AllToBraille/artifacts
```

Para comprobarlo, escribe `alltobraille --version`. Para abrir la ventana, en Windows:

```
dotnet run --project AllToBraille/AllToBraille.WinForms --configuration Release
```

# Convertir con la ventana

![Ventana de AllToBraille](../images/ventana-es.png)

1. Arrastra documentos o carpetas a la ventana, o pulsa **Añadir archivos…** o **Añadir carpeta…**.
2. Elige el **idioma de los documentos**. Cada idioma tiene sus propios signos braille.
3. Elige dónde **guardar**. Si lo dejas vacío, cada resultado queda junto a su documento.
4. Pulsa **Convertir**.
5. Lee el **resultado**: abajo aparece cada archivo creado, los avisos y los errores.

Para quitar un documento de la lista, selecciónalo y pulsa **Quitar** o la tecla **Supr**. Si pulsas **Cancelar**, lo que ya se ha convertido se conserva.

| Ajuste | Para qué sirve |
| --- | --- |
| Archivo que se crea | **BRF** para impresoras y líneas braille, o texto con caracteres braille para verlo en pantalla. |
| Celdas por línea | Ancho del papel o de la línea braille. Lo habitual es 40. Con 0 no se ajusta. |
| Líneas por página | Alto del papel. Lo habitual es 25. Con 0 no hay páginas. |
| Reemplazar los archivos que ya existen | Si no lo marcas, el archivo nuevo recibe un número. |
| Entrar en las subcarpetas | Convierte también lo que hay dentro de cada carpeta. |

La ventana recuerda tus ajustes. Puedes cambiar su idioma arriba, a la derecha.

# Convertir con la consola

![AllToBraille en la consola](../images/consola-es.png)

| Quiero… | Escribo… |
| --- | --- |
| Convertir un documento | `alltobraille carta.docx` |
| Convertir un documento en inglés | `alltobraille --language en letter.docx` |
| Convertir una carpeta y guardar en otra | `alltobraille apuntes --output braille` |
| Texto con caracteres braille | `alltobraille --unicode carta.docx` |
| Páginas de 32 celdas y 27 líneas | `alltobraille --width 32 --lines 27 carta.docx` |
| Convertir los documentos de una lista | `alltobraille --list documentos.txt` |
| Reemplazar los archivos que ya existen | `alltobraille --overwrite carta.docx` |
| Guardar un registro | `alltobraille --log registro.txt carta.docx` |
| Ver todas las opciones | `alltobraille --help` |

Una lista es un archivo de texto con una ruta en cada línea.

## Con el menú

Si escribes solo `alltobraille`, se abre un menú con las mismas funciones. Escribe el número de la opción y pulsa Intro.

![Menú de AllToBraille](../images/menu-es.png)

# Qué documentos lee

Lee texto, HTML, XML, JSON, Markdown, CSV, TSV, YAML, RTF, DOCX, ODT, EPUB, PDF, XLSX y PPTX, entre otros. Escribe `alltobraille --formats` para ver la lista completa.

No lee los formatos antiguos DOC, XLS y PPT. Guárdalos antes como DOCX, XLSX o PPTX. Tampoco lee PDF escaneados: son imágenes, sin texto.

# Qué braille crea

- El español sigue el documento B 2 de la Comisión Braille Española. El inglés sigue el Unified English Braille.
- Es braille sin contracciones, también llamado grado 1.
- Si un carácter no tiene signo en braille, el programa te avisa y deja un hueco o usa la letra más parecida.
- No hay signos de matemáticas avanzadas ni de música, y las páginas no llevan número.

# Si algo no va bien

| Qué pasa | Qué puedes hacer |
| --- | --- |
| La consola no encuentra `alltobraille` | Cierra la consola y abre otra. |
| «No hay documentos» | Comprueba que la carpeta tiene formatos que el programa lee. |
| Un PDF no da texto | Está escaneado. Pásalo antes por un programa que reconozca el texto. |
| No se puede guardar junto al documento | Elige otra carpeta con **Guardar en** o con `--output`. |
| Los signos no son los correctos | Comprueba que has elegido el idioma del documento, no el del programa. |
| Es otra cosa | Pulsa **Informar de un problema**, o escribe `alltobraille --support`. |

# Desinstalar

```
dotnet tool uninstall --global CroketWorld.AllToBraille
```
