---
title: AllToBraille
subtitle: User guide · version 0.0.1
lang: en-GB
---

# What it does

AllToBraille converts documents to Spanish and English Braille. It creates `.brf` files, the format that embossers and Braille displays use, or text with Braille characters. On Windows it has a window and a console program; on Linux, a console program. Your documents never leave your computer.

**Ask a Braille reader to check the result before you emboss or publish it.** An automatic translation can have mistakes.

# Install

Download the version for your system from [Releases](https://github.com/croketworld/AllToBraille/releases). It needs no installation and no .NET.

- **Windows x64:** extract the `.zip` and open `AllToBraille.WinForms.exe`, the window, or use `AllToBraille.exe` in the console. It is not signed, so Windows may show a warning the first time.
- **Linux x64:** `tar -xzf AllToBraille-0.0.1-linux-x64.tar.gz` and run `./AllToBraille` in the new folder.

The examples in this guide use `alltobraille`; with the download, type `AllToBraille.exe` on Windows or `./AllToBraille` on Linux.

To build it from the code, you need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and [Git](https://git-scm.com/downloads). Open a console and type:

```
git clone https://github.com/croketworld/AllToBraille.git
cd AllToBraille
dotnet pack AllToBraille.CLI --configuration Release --output artifacts
cd ..
dotnet tool install --global CroketWorld.AllToBraille --add-source AllToBraille/artifacts
```

To check it, type `alltobraille --version`. To open the window, on Windows:

```
dotnet run --project AllToBraille/AllToBraille.WinForms --configuration Release
```

# Convert with the window

![The AllToBraille window](../images/window-en.png)

1. Drag documents or folders to the window, or press **Add files…** or **Add folder…**.
2. Choose the **language of the documents**. Each language has its own Braille signs.
3. Choose where to **save**. If you leave it empty, each result goes beside its document.
4. Press **Convert**.
5. Read the **result**: each new file, the warnings and the errors appear at the bottom.

To take a document off the list, select it and press **Remove** or the **Delete** key. If you press **Cancel**, what is already converted is kept.

| Setting | What it is for |
| --- | --- |
| File to create | **BRF** for embossers and Braille displays, or text with Braille characters to see it on the screen. |
| Cells in a line | The width of the paper or the Braille display. 40 is usual. With 0, lines are not fitted. |
| Lines in a page | The height of the paper. 25 is usual. With 0, there are no pages. |
| Replace files that already exist | If you do not tick it, the new file gets a number. |
| Go into subfolders | Also converts what is inside each folder. |

The window remembers your settings. You can change its language at the top right.

# Convert with the console

![AllToBraille in the console](../images/console-en.png)

| I want to… | I type… |
| --- | --- |
| Convert a document in English | `alltobraille --language en letter.docx` |
| Convert a document in Spanish | `alltobraille carta.docx` |
| Convert a folder and save to another | `alltobraille --language en notes --output braille` |
| Get text with Braille characters | `alltobraille --language en --unicode letter.docx` |
| Use pages of 32 cells and 27 lines | `alltobraille --language en --width 32 --lines 27 letter.docx` |
| Convert the documents of a list | `alltobraille --language en --list documents.txt` |
| Replace files that already exist | `alltobraille --language en --overwrite letter.docx` |
| Keep a log | `alltobraille --language en --log log.txt letter.docx` |
| See every option | `alltobraille --help` |

Documents are read as Spanish unless you add `--language en`. A list is a text file with one path on each line.

## With the menu

If you type only `alltobraille`, a menu with the same functions opens. Type the number of the option and press Enter.

![The AllToBraille menu](../images/menu-en.png)

# Documents it reads

It reads text, HTML, XML, JSON, Markdown, CSV, TSV, YAML, RTF, DOCX, ODT, EPUB, PDF, XLSX and PPTX, among others. Type `alltobraille --formats` to see the complete list.

It does not read the old DOC, XLS and PPT formats. Save them first as DOCX, XLSX or PPTX. It does not read scanned PDF files either: they are pictures, with no text.

# The Braille it creates

- Spanish follows document B 2 of the Comisión Braille Española. English follows Unified English Braille.
- It is uncontracted Braille, also called grade 1.
- If a character has no Braille sign, the program tells you and leaves a blank or uses the closest letter.
- There are no signs for advanced mathematics or music, and pages have no numbers.

# If something goes wrong

| What happens | What you can do |
| --- | --- |
| The console cannot find `alltobraille` | Close the console and open another one. |
| It says that there are no documents | Check that the folder has formats that the program reads. |
| A PDF gives no text | It is scanned. Use a program that recognises text on it first. |
| It cannot save beside the document | Choose another folder with **Save to** or with `--output`. |
| The signs are not right | Check that you chose the language of the document, not of the program. |
| Something else | Press **Report a problem**, or type `alltobraille --support`. |

# Uninstall

```
dotnet tool uninstall --global CroketWorld.AllToBraille
```
