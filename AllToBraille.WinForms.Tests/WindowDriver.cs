using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using AllToBraille.WinForms;

// All the windows of a process share the language and the list of open forms.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace AllToBraille.WinForms.Tests;

/// <summary>Opens the program and uses it as a person would: every click is a mouse message for its control.</summary>
internal sealed partial class WindowDriver : IDisposable
{
    private const uint MouseMove = 0x200, ButtonDown = 0x201, ButtonUp = 0x202, DoubleClick = 0x203, Close = 0x10, Command = 0x111, SetText = 0xC;
    private const uint KeyDown = 0x100, KeyUp = 0x101, KeepPlaceAndFocus = 0x13;
    private const nint AlwaysOnTop = -1, NotAlwaysOnTop = -2;
    private const int MessageText = 0xFFFF, FileNameBox = 0x47C, FolderNameBox = 0x480, RedBox = 706, FontNameBox = 0x470;
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly Thread _thread;
    private readonly TaskCompletionSource _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly int _processId = Environment.ProcessId;

    public WindowDriver(Func<MainForm> create)
    {
        _thread = new Thread(() =>
        {
#pragma warning disable CA1031 // Any failure of the program must reach the test.
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                using var form = create();
                Application.Run(form);
                _finished.SetResult();
            }
            catch (Exception exception)
            {
                _finished.SetException(exception);
            }
#pragma warning restore CA1031
        });
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        MainForm? main = null;
        Until(() => (main = Application.OpenForms.OfType<MainForm>().FirstOrDefault(static form => form.IsHandleCreated && form.Visible)) is not null, "the main window");
        Main = main!;
    }

    public MainForm Main { get; }

    public T Read<T>(Func<T> read) => (T)Main.Invoke(read);

    public static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, searchAllChildren: true).OfType<T>().Single();

    public void Until(Func<bool> condition, string what, int seconds = 20)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < seconds)
        {
            if (_finished.Task.IsFaulted)
                _finished.Task.GetAwaiter().GetResult();
            try
            {
                if (condition())
                    return;
            }
            catch (InvalidOperationException) { /* The windows changed while they were being read. */ }
            Thread.Sleep(50);
        }

        throw new TimeoutException($"Waited in vain for: {what}.");
    }

    public void Press(Form form, string button)
    {
        var control = Find<Control>(form, button);
        Until(() => Read(() => control.Visible && control.Enabled), button);
        PostClick(Read(() => control.Handle), Read(() => Middle(control.ClientRectangle)));
    }

    public void Write(Form form, string box, string text) => Read(() =>
    {
        var control = Find<TextBox>(form, box);
        Assert.True(control.Enabled, box);
        control.Focus();
        control.Text = text;
        return true;
    });

    public void Choose(Form form, string combo, string option) => Read(() =>
    {
        var control = Find<ComboBox>(form, combo);
        control.SelectedIndex = control.FindStringExact(option);
        Assert.Equal(option, control.Text);
        return true;
    });

    /// <summary>Waits for a message of Windows, closes it and gives its text.</summary>
    public string CloseMessage()
    {
        var dialog = Dialog(MessageText);
        var texts = new StringBuilder();
        NativeMethods.EnumChildWindows(dialog, (child, _) => { texts.AppendLine(TextOf(child)); return true; }, 0);
        NativeMethods.PostMessage(dialog, Close, 0, 0);
        Until(() => !NativeMethods.IsWindow(dialog), "the message to close");
        return texts.ToString();
    }

    public void ChooseFiles(Form form, string button, params string[] paths)
    {
        Press(form, button);
        Accept(Dialog(FileNameBox), (FileNameBox, string.Join(' ', paths.Select(static path => $"\"{path}\""))));
    }

    public void ChooseFolder(Form form, string button, string path)
    {
        Press(form, button);
        Accept(Dialog(FolderNameBox), (FolderNameBox, path));
    }

    public void ChooseColour(Form form, string button, Color colour)
    {
        Press(form, button);
        Accept(Dialog(RedBox), (RedBox, $"{colour.R}"), (RedBox + 1, $"{colour.G}"), (RedBox + 2, $"{colour.B}"));
    }

    public void ChooseFont(Form form, string button, string font)
    {
        Press(form, button);
        Accept(Dialog(FontNameBox), (FontNameBox, font));
    }

    /// <summary>Presses a key in a control.</summary>
    public void Type(Form form, string control, Keys key)
    {
        var handle = Read(() =>
        {
            var found = Find<Control>(form, control);
            found.Focus();
            return found.Handle;
        });
        NativeMethods.PostMessage(handle, KeyDown, (int)key, 1);
        NativeMethods.PostMessage(handle, KeyUp, (int)key, unchecked((int)0xC0000001));
        Thread.Sleep(200);
    }

    public void PressTab(Form form, string tabs, int index)
    {
        var control = Find<TabControl>(form, tabs);
        PostClick(Read(() => control.Handle), Read(() => Middle(control.GetTabRect(index))));
        Until(() => Read(() => control.SelectedIndex) == index, "the tab");
    }

    private void Accept(nint dialog, params (int Box, string Text)[] texts)
    {
        // Some versions of Windows go into the folder with the first press and accept it with the second one.
        // The text is written only once: writing it again would go into the folder again.
        var written = false;
        var next = Stopwatch.StartNew();
        var wait = TimeSpan.FromMilliseconds(500);
        Until(
            () =>
            {
                if (!NativeMethods.IsWindow(dialog))
                    return true;
                if (next.Elapsed < wait)
                    return false;
                foreach (var (box, text) in written ? [] : texts)
                    _ = NativeMethods.SendMessage(NativeMethods.GetDlgItem(dialog, box), SetText, 0, text);
                written = true;
                Thread.Sleep(200);
                NativeMethods.PostMessage(dialog, Command, 1, 0);
                (next, wait) = (Stopwatch.StartNew(), TimeSpan.FromSeconds(3));
                return false;
            },
            "the dialog to close",
            seconds: 40);
    }

    public void Drop(params string[] paths) => Read(() =>
    {
        var data = new DragEventArgs(new DataObject(DataFormats.FileDrop, paths), 0, 0, 0, DragDropEffects.Copy, DragDropEffects.None);
        Raise("OnDragEnter", data);
        Assert.Equal(DragDropEffects.Copy, data.Effect);
        Raise("OnDragDrop", data);
        return true;
    });

    /// <summary>Saves a picture of a window if the variable ALLTOBRAILLE_PICTURES names a folder.</summary>
    public void Picture(Form form, string name)
    {
        if (Environment.GetEnvironmentVariable("ALLTOBRAILLE_PICTURES") is not { Length: > 0 } folder)
            return;
        Thread.Sleep(300);
        Read(() =>
        {
            form.Refresh();
            using var picture = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.Size));
            picture.Save(Path.Combine(folder, name + ".png"), ImageFormat.Png);
            return true;
        });
    }

    public void WaitForExit()
    {
        Assert.True(_finished.Task.Wait(Patience), "The program did not end.");
        Assert.True(_thread.Join(Patience));
    }

    public void Dispose()
    {
        if (!_thread.IsAlive || !Main.IsHandleCreated)
            return;
        Main.BeginInvoke(() =>
        {
            foreach (var form in Application.OpenForms.Cast<Form>().Where(form => form != Main).ToArray())
                form.Close();
            Main.Close();
        });
        _thread.Join(Patience);
    }

    private void Raise(string method, DragEventArgs data) =>
        typeof(Control).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(Main, [data]);

    /// <summary>Waits for a dialog of Windows that has a control.</summary>
    private nint Dialog(int control)
    {
        nint found = 0;
        Until(() =>
        {
            NativeMethods.EnumWindows((window, _) =>
            {
                _ = NativeMethods.GetWindowThreadProcessId(window, out var owner);
                var name = new char[16];
                var length = NativeMethods.GetClassName(window, name, name.Length);
                if (owner == _processId && NativeMethods.IsWindowVisible(window) && name.AsSpan(0, length).SequenceEqual("#32770") && NativeMethods.GetDlgItem(window, control) != 0)
                    found = window;
                return true;
            }, 0);
            return found != 0;
        }, "a dialog");
        return found;
    }

    private static string TextOf(nint window)
    {
        var text = new char[1024];
        return new string(text, 0, NativeMethods.GetWindowText(window, text, text.Length));
    }

    private static Point Middle(Rectangle bounds) => new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);

    /// <summary>Windows Forms ignores a click where another window covers the control, so the form goes to the front first.</summary>
    private void Uncover(nint window, Point point)
    {
        var onScreen = Read(() => Control.FromHandle(window)!.PointToScreen(point));
        nint At() => NativeMethods.WindowFromPoint(onScreen);
        if (At() == window)
            return;

        // First above everything and then above the other normal windows, so that it does not cover its own dialogs.
        var form = Read(() => Control.FromHandle(window)!.FindForm()?.Handle ?? window);
        NativeMethods.SetWindowPos(form, AlwaysOnTop, 0, 0, 0, 0, KeepPlaceAndFocus);
        NativeMethods.SetWindowPos(form, NotAlwaysOnTop, 0, 0, 0, 0, KeepPlaceAndFocus);
        Until(() => At() == window, $"a control to be uncovered at {onScreen}. It is under: {TextOf(At())}", 5);
    }

    private void PostClick(nint window, Point point, bool twice = false)
    {
        Uncover(window, point);
        nint position = (point.Y << 16) | (point.X & 0xFFFF);
        NativeMethods.PostMessage(window, MouseMove, 0, position);
        NativeMethods.PostMessage(window, ButtonDown, 1, position);
        NativeMethods.PostMessage(window, ButtonUp, 0, position);
        if (twice)
        {
            NativeMethods.PostMessage(window, DoubleClick, 1, position);
            NativeMethods.PostMessage(window, ButtonUp, 0, position);
        }

        Thread.Sleep(200);
    }

    private static partial class NativeMethods
    {
        internal delegate bool Each(nint window, nint data);

        [DllImport("user32.dll")] internal static extern bool EnumWindows(Each each, nint data);
        [DllImport("user32.dll")] internal static extern bool EnumChildWindows(nint parent, Each each, nint data);
        [DllImport("user32.dll")] internal static extern int GetWindowThreadProcessId(nint window, out int processId);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint window);
        [DllImport("user32.dll")] internal static extern bool IsWindow(nint window);
        [DllImport("user32.dll")] internal static extern nint GetDlgItem(nint dialog, int id);
        [DllImport("user32.dll", EntryPoint = "PostMessageW")] internal static extern bool PostMessage(nint window, uint message, nint first, nint second);
        [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)] internal static extern nint SendMessage(nint window, uint message, nint first, string second);
        [DllImport("user32.dll")] internal static extern nint WindowFromPoint(Point point);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint options);
        [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)] internal static extern int GetClassName(nint window, [Out] char[] name, int length);
        [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(nint window, [Out] char[] text, int length);
    }
}