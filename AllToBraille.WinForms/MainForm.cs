using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using AllToBraille.Core;
using AllToBraille.Core.Braille;
using AllToBraille.Core.Conversion;

namespace AllToBraille.WinForms;

/// <summary>Main window: chooses documents and settings, and shows the results.</summary>
[SuppressMessage("Reliability", "CA2213", Justification = "The form's control hierarchy disposes these child controls.")]
internal sealed class MainForm : Form
{
    private const string SupportUrl = "https://github.com/croketworld/AllToBraille/issues/new";

    private readonly string _settingsPath;
    private readonly BrailleConverter _converter = new();
    private readonly ListBox _items = new() { Name = "lstItems", Dock = DockStyle.Fill, SelectionMode = SelectionMode.MultiExtended, HorizontalScrollbar = true, IntegralHeight = false };
    private readonly Button _addFiles = new() { Name = "btnAddFiles", AutoSize = true };
    private readonly Button _addFolder = new() { Name = "btnAddFolder", AutoSize = true };
    private readonly Button _remove = new() { Name = "btnRemove", AutoSize = true };
    private readonly Button _support = new() { Name = "btnSupport", AutoSize = true };
    private readonly ComboBox _interfaceLanguage = new() { Name = "comboInterfaceLanguage", DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly ComboBox _language = new() { Name = "comboLanguage", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox _format = new() { Name = "comboFormat", DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly NumericUpDown _cells = new() { Name = "numCells", Maximum = 100, Width = 70 };
    private readonly NumericUpDown _lines = new() { Name = "numLines", Maximum = 100, Width = 70 };
    private readonly TextBox _output = new() { Name = "txtOutput", Dock = DockStyle.Fill };
    private readonly Button _browse = new() { Name = "btnBrowse", AutoSize = true };
    private readonly CheckBox _overwrite = new() { Name = "chkOverwrite", AutoSize = true };
    private readonly CheckBox _recursive = new() { Name = "chkRecursive", AutoSize = true };
    private readonly TextBox _log = new() { Name = "txtLog", Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false };
    private readonly ProgressBar _progress = new() { Name = "progress", Dock = DockStyle.Fill };
    private readonly Button _convert = new() { Name = "btnConvert", AutoSize = true };
    private readonly Button _cancel = new() { Name = "btnCancel", AutoSize = true, Enabled = false };
    private readonly Label _itemsLabel = CreateLabel("lblItems"), _languageLabel = CreateLabel("lblLanguage"), _formatLabel = CreateLabel("lblFormat"), _cellsLabel = CreateLabel("lblCells"), _linesLabel = CreateLabel("lblLines"), _outputLabel = CreateLabel("lblOutput"), _logLabel = CreateLabel("lblLog"), _interfaceLabel = CreateLabel("lblInterfaceLanguage");
    private TableLayoutPanel? _settingsPanel;
    private CancellationTokenSource? _running;
    private bool _closeWhenDone;

    /// <summary>Creates the window with the settings of the last time.</summary>
    public MainForm(WindowSettings settings, string settingsPath)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settingsPath = settingsPath;
        Name = "MainForm";
        Text = ProductName;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(720, 560);
        ClientSize = new Size(860, 640);
        AllowDrop = true;
        AcceptButton = _convert;
        BuildLayout();
        ApplyTexts();
        LoadSettings(settings);
        ConnectEvents();
        UpdateControls();
    }

    /// <summary>Opens a web page. The tests change it.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Action<string> OpenPage { get; set; } = static address => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose();

    /// <summary>Adds files, folders or lists, without repeating any.</summary>
    internal void AddInputs(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            if (!_items.Items.Cast<string>().Contains(path, StringComparer.OrdinalIgnoreCase))
                _items.Items.Add(path);
        }

        UpdateControls();
    }

    private static Label CreateLabel(string name) => new() { Name = name, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 3, 3) };

    [SuppressMessage("Reliability", "CA2000", Justification = "The parent controls own and dispose the panels.")]
    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 7 };
        foreach (var style in new RowStyle[] { new(SizeType.AutoSize), new(SizeType.AutoSize), new(SizeType.Percent, 55), new(SizeType.AutoSize), new(SizeType.AutoSize), new(SizeType.Percent, 45), new(SizeType.AutoSize) })
            root.RowStyles.Add(style);

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var documents = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        documents.Controls.AddRange([_addFiles, _addFolder, _remove]);
        var program = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        program.Controls.AddRange([_interfaceLabel, _interfaceLanguage, _support]);
        top.Controls.Add(documents, 0, 0);
        top.Controls.Add(program, 1, 0);

        _settingsPanel = new TableLayoutPanel { Name = "pnlSettings", Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 4, Margin = Padding.Empty };
        _settingsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _settingsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _settingsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _settingsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _settingsPanel.Controls.Add(_languageLabel, 0, 0);
        _settingsPanel.Controls.Add(_language, 1, 0);
        _settingsPanel.Controls.Add(_formatLabel, 2, 0);
        _settingsPanel.Controls.Add(_format, 3, 0);
        _settingsPanel.Controls.Add(_cellsLabel, 0, 1);
        _settingsPanel.Controls.Add(_cells, 1, 1);
        _settingsPanel.Controls.Add(_linesLabel, 2, 1);
        _settingsPanel.Controls.Add(_lines, 3, 1);
        var output = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        output.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        output.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        output.Controls.Add(_output, 0, 0);
        output.Controls.Add(_browse, 1, 0);
        _settingsPanel.Controls.Add(_outputLabel, 0, 2);
        _settingsPanel.Controls.Add(output, 1, 2);
        _settingsPanel.SetColumnSpan(output, 3);
        _settingsPanel.Controls.Add(_overwrite, 0, 3);
        _settingsPanel.SetColumnSpan(_overwrite, 2);
        _settingsPanel.Controls.Add(_recursive, 2, 3);
        _settingsPanel.SetColumnSpan(_recursive, 2);

        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.Controls.Add(_progress, 0, 0);
        footer.Controls.Add(_convert, 1, 0);
        footer.Controls.Add(_cancel, 2, 0);

        root.Controls.Add(top, 0, 0);
        root.Controls.Add(_itemsLabel, 0, 1);
        root.Controls.Add(_items, 0, 2);
        root.Controls.Add(_settingsPanel, 0, 3);
        root.Controls.Add(_logLabel, 0, 4);
        root.Controls.Add(_log, 0, 5);
        root.Controls.Add(footer, 0, 6);
        Controls.Add(root);
        _interfaceLanguage.Items.AddRange(["Español", "English"]);
    }

    private void ConnectEvents()
    {
        _addFiles.Click += (_, _) => AddFiles();
        _addFolder.Click += (_, _) => AddFolder();
        _remove.Click += (_, _) => RemoveSelected();
        _items.SelectedIndexChanged += (_, _) => UpdateControls();
        _items.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && _running is null)
                RemoveSelected();
        };
        _format.SelectedIndexChanged += (_, _) => UpdateControls();
        // A line cannot be so narrow that a word with its signs does not fit.
        _cells.Validated += (_, _) => _cells.Value = _cells.Value is > 0 and < BrailleOptions.MinimumCellsPerLine ? BrailleOptions.MinimumCellsPerLine : _cells.Value;
        _browse.Click += (_, _) => BrowseOutput();
        _interfaceLanguage.SelectedIndexChanged += (_, _) =>
        {
            UseChosenLanguage();
            ApplyTexts();
        };
        _support.Click += (_, _) => ShowSupport();
        _convert.Click += async (_, _) => await ConvertAsync().ConfigureAwait(true);
        _cancel.Click += (_, _) => _running?.Cancel();
        DragEnter += (_, e) => e.Effect = _running is null && e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
                AddInputs(paths);
        };
        FormClosing += (_, e) =>
        {
            if (_running is null)
            {
                ReadSettings().TrySave(_settingsPath);
                return;
            }

            // The current document is stopped first, and then the window closes.
            e.Cancel = true;
            _closeWhenDone = true;
            _running.Cancel();
        };
    }

    private void ApplyTexts()
    {
        _addFiles.Text = Local.T("&Añadir archivos…", "&Add files…");
        _addFolder.Text = Local.T("Añadir &carpeta…", "Add &folder…");
        _remove.Text = Local.T("&Quitar", "&Remove");
        _support.Text = Local.T("&Informar de un problema", "Report a &problem");
        _interfaceLabel.Text = Local.T("Idioma:", "Language:");
        _itemsLabel.Text = Local.T("Documentos, carpetas y listas (también puedes arrastrarlos aquí):", "Documents, folders and lists (you can also drag them here):");
        _languageLabel.Text = Local.T("Idioma de los documentos:", "Language of the documents:");
        _formatLabel.Text = Local.T("Archivo que se crea:", "File to create:");
        _cellsLabel.Text = Local.T("Celdas por línea (0, sin ajustar):", "Cells in a line (0 does not fit it):");
        _linesLabel.Text = Local.T("Líneas por página (0, sin páginas):", "Lines in a page (0, no pages):");
        _outputLabel.Text = Local.T("Guardar en:", "Save to:");
        _output.PlaceholderText = Local.T("Junto a cada documento", "Beside each document");
        _browse.Text = Local.T("&Examinar…", "&Browse…");
        _overwrite.Text = Local.T("&Reemplazar los archivos que ya existen", "Replace files that already e&xist");
        _recursive.Text = Local.T("Entrar en las &subcarpetas", "Go into &subfolders");
        _logLabel.Text = Local.T("Resultado:", "Result:");
        _convert.Text = Local.T("Con&vertir", "&Convert");
        _cancel.Text = Local.T("Cancelar", "Cancel");
        SetChoices(_language, Local.T("Español", "Spanish"), Local.T("Inglés", "English"));
        SetChoices(_format, Local.T("BRF, para impresoras y líneas braille", "BRF, for embossers and Braille displays"), Local.T("Texto con caracteres braille Unicode", "Text with Unicode Braille characters"));
        _items.AccessibleName = _itemsLabel.Text;
        _log.AccessibleName = _logLabel.Text;
        _progress.AccessibleName = Local.T("Progreso", "Progress");
    }

    private static void SetChoices(ComboBox list, params object[] choices)
    {
        var selected = Math.Max(0, list.SelectedIndex);
        list.Items.Clear();
        list.Items.AddRange(choices);
        list.SelectedIndex = selected;
    }

    private void LoadSettings(WindowSettings settings)
    {
        _interfaceLanguage.SelectedIndex = Local.IsSpanish ? 0 : 1;
        _language.SelectedIndex = settings.DocumentLanguage.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        _format.SelectedIndex = settings.Format == BrailleFormat.Unicode ? 1 : 0;
        _cells.Value = Math.Clamp(settings.CellsPerLine, 0, (int)_cells.Maximum);
        _lines.Value = Math.Clamp(settings.LinesPerPage, 0, (int)_lines.Maximum);
        _output.Text = settings.OutputDirectory;
        _overwrite.Checked = settings.Overwrite;
        _recursive.Checked = settings.Recursive;
    }

    private WindowSettings ReadSettings() => new()
    {
        InterfaceLanguage = _interfaceLanguage.SelectedIndex == 0 ? "es" : "en",
        DocumentLanguage = _language.SelectedIndex == 0 ? "es" : "en",
        Format = _format.SelectedIndex == 0 ? BrailleFormat.Brf : BrailleFormat.Unicode,
        CellsPerLine = (int)_cells.Value,
        LinesPerPage = (int)_lines.Value,
        OutputDirectory = _output.Text.Trim(),
        Overwrite = _overwrite.Checked,
        Recursive = _recursive.Checked
    };

    private void UpdateControls()
    {
        var isIdle = _running is null;
        _addFiles.Enabled = _addFolder.Enabled = _interfaceLanguage.Enabled = isIdle;
        if (_settingsPanel is not null)
            _settingsPanel.Enabled = isIdle;
        _remove.Enabled = isIdle && _items.SelectedIndices.Count > 0;
        _convert.Enabled = isIdle && _items.Items.Count > 0;
        _cancel.Enabled = !isIdle;
        // The page only matters to an embosser.
        _cells.Enabled = _lines.Enabled = _format.SelectedIndex == 0;
    }

    private void AddFiles()
    {
        using var dialog = new OpenFileDialog { Multiselect = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            AddInputs(dialog.FileNames);
    }

    private void AddFolder()
    {
        using var dialog = new FolderBrowserDialog();
        if (dialog.ShowDialog(this) == DialogResult.OK)
            AddInputs([dialog.SelectedPath]);
    }

    private void RemoveSelected()
    {
        foreach (var item in _items.SelectedItems.Cast<object>().ToArray())
            _items.Items.Remove(item);
        UpdateControls();
    }

    private void BrowseOutput()
    {
        using var dialog = new FolderBrowserDialog { InitialDirectory = Directory.Exists(_output.Text) ? _output.Text : string.Empty };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _output.Text = dialog.SelectedPath;
    }

    private void ShowSupport()
    {
        try
        {
            OpenPage(SupportUrl);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, SupportUrl, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async Task ConvertAsync()
    {
        var settings = ReadSettings();
        var options = new BrailleConversionOptions
        {
            Language = settings.DocumentLanguage,
            Format = settings.Format,
            CellsPerLine = settings.CellsPerLine,
            LinesPerPage = settings.LinesPerPage,
            OutputDirectory = settings.OutputDirectory.Length == 0 ? null : settings.OutputDirectory,
            Overwrite = settings.Overwrite,
            Recursive = settings.Recursive
        };
        var inputs = _items.Items.Cast<string>().ToArray();
        using var running = new CancellationTokenSource();
        _running = running;
        _log.Clear();
        _progress.Value = 0;
        UpdateControls();
        // The window goes on answering, and the results arrive in order.
        var progress = new Progress<(BrailleConversionResult Result, int Total)>(Show);
        try
        {
            var results = await Task.Run(() => _converter.ConvertAsync(inputs, options, progress, running.Token)).ConfigureAwait(true);
            var failed = results.Count(static result => !result.Succeeded);
            AddToLog(results.Count == 0
                ? Translate("No hay documentos que convertir ahí.", "There are no documents to convert there.")
                : Translate($"Convertidos: {results.Count - failed}. Con error: {failed}.", $"Converted: {results.Count - failed}. With errors: {failed}."));
        }
        catch (OperationCanceledException)
        {
            AddToLog(Translate("Cancelado. Lo ya convertido se conserva.", "Cancelled. What was already converted is kept."));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            AddToLog("Error: " + exception.Message);
        }
        finally
        {
            _running = null;
            if (!IsDisposed)
                UpdateControls();
        }

        if (_closeWhenDone)
            Close();
    }

    private void Show((BrailleConversionResult Result, int Total) update)
    {
        if (IsDisposed)
            return;
        _progress.Maximum = update.Total;
        _progress.Value = Math.Min(update.Total, _progress.Value + 1);
        var result = update.Result;
        AddToLog(result.Succeeded ? $"{result.Input} → {result.Output}" : $"Error: {result.Input}: {result.Error}");
        if (result.PagesWithoutText > 0)
            AddToLog(Translate("  Aviso: páginas que son solo imagen (escaneadas) y no están en el resultado: ", "  Warning: pages that are only an image (scanned) and are not in the result: ") + result.PagesWithoutText.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (result.InexactCharacters.Count > 0)
            AddToLog(Translate("  Aviso: sin signo propio en braille: ", "  Warning: without a Braille sign of their own: ") + string.Join(' ', result.InexactCharacters));
    }

    private void UseChosenLanguage() => Local.TryUse(_interfaceLanguage.SelectedIndex == 0 ? "es" : "en");

    /// <summary>Gives a text after an await, which brings back the language that was in use when it began.</summary>
    private string Translate(string spanish, string english)
    {
        UseChosenLanguage();
        return Local.T(spanish, english);
    }

    private void AddToLog(string text) => _log.AppendText(text + Environment.NewLine);
}