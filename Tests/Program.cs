using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WordFlow;
using WordFlow.Models;
using WordFlow.Services;
using WordFlow.ViewModels;
using WordFlow.Views;

static class Program
{
    [STAThread]
    static int Main()
    {
        // Share the real window styles without starting the production tray app.
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources = new ResourceDictionary { Source = new Uri("pack://application:,,,/WordFlow;component/Theme.xaml") };
        var directory = Path.Combine(Path.GetTempPath(), "WordFlowTests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Check(HotkeyService.TryParse(new AppSettings().Hotkey, out var mods, out var vk) && mods == 1 && vk == 0x33, "Alt+3 default shortcut");
            Check(Marshal.SizeOf<NativeMethods.Input>() == 40, "Win64 input layout");
            foreach (var bad in new[] { "Ctrl+C", "Ctrl+V", "A", "0", "Ctrl+Fake+W", "Ctrl+Alt", "Ctrl+Ctrl+Z" })
                Check(!HotkeyService.TryParse(bad, out _, out _), "rejected " + bad);
            Check(!AiClientService.TryEndpoint("http://example.org", out _) &&
                AiClientService.TryEndpoint("http://127.0.0.1:8080/v1/", out var url) &&
                url == "http://127.0.0.1:8080/v1/chat/completions", "endpoint policy");
            var storage = new SettingsService(directory);
            storage.Save(new AppSettings { ApiKeyProtected = new ProtectedSecretService().Protect("demo-secret"), HistoryLimit = 2 });
            var fake = new FakeHandler();
            using var services = AppServices.Create(directory, fake);
            var settings = new SettingsViewModel(services);
            Check(settings.ApiKey == "demo-secret", "old key migration");
            settings.SelectedProvider = settings.Presets[1];
            Check(settings.ApiKey == "" && settings.ModelOptions.Count > 1, "provider isolation");
            settings.ApiKey = "second-key";
            settings.SelectedProvider = settings.Presets[0];
            Check(settings.ApiKey == "demo-secret", "switch back");
            services.Settings.Save(services.Settings.Current);
            Check(!File.ReadAllText(storage.SettingsPath).Contains("demo-secret"), "no plaintext API key");
            var model = new MainViewModel(services);
            model.LoadText("old");
            var previous = model.RunAsync(AiOperation.Translate);
            Check(model.IsBusy, "pending");
            model.LoadText("fresh");
            model.RunAsync(AiOperation.Explain).GetAwaiter().GetResult();
            fake.Release();
            previous.GetAwaiter().GetResult();
            Check(model.ResultText == "answer" && services.History.Items.Single().SourceText == "fresh" && !model.IsBusy, "discard stale response");
            model.LoadText("failure");
            model.RunAsync(AiOperation.Polish).GetAwaiter().GetResult();
            Check(model.StatusText.Contains("API Key") && !model.IsBusy && services.History.Items.Count == 1, "HTTP failure");
            model.LoadText(new string('x', 12001));
            Check(!model.TranslateCommand.CanExecute(null), "length limit");
            model.LoadText("");
            Check(!model.PolishCommand.CanExecute(null), "empty input");
            services.History.Add(new HistoryItem { SourceText = "two" });
            services.History.Add(new HistoryItem { SourceText = "three", ResultText = "newest" });
            services.History.Load();
            Check(services.History.Items.Count == 2, "retention after reload");
            services.Settings.Save(services.Settings.Current with { SaveHistory = false });
            services.History.Add(new HistoryItem { SourceText = "private" });
            Check(!File.ReadAllText(services.History.HistoryPath).Contains("private"), "history opt out");
            var history = new HistoryViewModel(services.History) { Query = "NEWEST" };
            Check(history.Selected?.SourceText == "three", "history search");
            if (Environment.GetCommandLineArgs().Contains("--ui")) TestUi(services, model, settings, history);
            services.History.Clear();
            services.History.Load();
            Check(services.History.Items.Count == 0, "clear history");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    static void TestUi(AppServices services, MainViewModel model, SettingsViewModel settings, HistoryViewModel history)
    {
        using var tray = new TrayIconService(services);
        tray.Start();
        Console.WriteLine("OK tray initialization");
        var panel = new MainWindow { DataContext = model };
        services.SetMainWindow(panel, model);
        using var first = new HotkeyService(() => { });
        using var second = new HotkeyService(() => { });
        first.Attach(panel);
        var blocker = new Window();
        second.Attach(blocker);
        const string hotkey = "Ctrl+Alt+Shift+F11";
        Check(first.TrySet(hotkey) && !second.TrySet(hotkey) && first.TrySet(null) && second.TrySet(hotkey), "hotkey conflict and release");
        Check(first.TryActivate(hotkey) && first.ActiveShortcut is not null && first.ActiveShortcut != hotkey, "automatic fallback to " + first.ActiveShortcut);
        var fallback = first.ActiveShortcut;
        Check(!first.TrySet(hotkey) && first.LastError == 1409 && first.ActiveShortcut == fallback, "occupied edit keeps working hotkey");
        first.TrySet(null);
        var original = services.Settings.Current;
        services.Apply(original with { IsPaused = true, Hotkey = hotkey }, updateStartup: false);
        services.Apply(services.Settings.Current with { IsPaused = false }, updateStartup: false);
        Check(services.ActiveShortcut == fallback && services.Settings.Current.Hotkey == hotkey, "resume fallback preserves preference");
        Check(new SettingsViewModel(services).Hotkey == fallback, "settings show actual shortcut");
        services.Apply(services.Settings.Current with { IsPaused = true }, updateStartup: false);
        Check(services.ActiveShortcut == null && first.TrySet(fallback), "pause releases fallback");
        first.TrySet(null);
        second.TrySet(null);
        services.Apply(services.Settings.Current with { IsPaused = false }, updateStartup: false);
        Check(services.ActiveShortcut == hotkey, "resume restores preferred shortcut when free");
        services.Apply(original with { IsPaused = true }, updateStartup: false);
        second.Dispose();
        blocker.Close();
        var shell = (FrameworkElement)panel.FindName("Shell");
        Check(!shell.IsVisible, "hidden host");
        model.LoadText("The quietest way to get a point across is sometimes the clearest.");
        panel.ShowNearRightEdge();
        Pump(450);
        var left = panel.Left;
        panel.ShowNearRightEdge();
        Check(shell.IsVisible && panel.Left == left && Math.Abs(((TranslateTransform)shell.RenderTransform).X) < .1, "stationary open panel");
        Snapshot(panel, "panel");
        var source = (System.Windows.Controls.TextBox)panel.FindName("SourceBox");
        source.Focus();
        source.Select(4, 8);
        Pump(100);
        var handle = new System.Windows.Interop.WindowInteropHelper(panel).Handle;
        var read = Task.Run(() =>
        {
            var element = AutomationElement.FromHandle(handle).FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "SourceBox"));
            return SelectionReaderService.ReadElement(element);
        });
        for (var i = 0; i < 80 && !read.IsCompleted; i++) Pump(25);
        Check(read.IsCompleted && read.Result == "quietest", "UI Automation reads selected text");
        var reader = new SelectionReaderService();
        var changed = reader.ReadAsync(nint.MaxValue);
        for (var i = 0; i < 40 && !changed.IsCompleted; i++) Pump(25);
        Check(changed.IsCompleted && changed.Result == "", "reject changed foreground");
        if (NativeMethods.GetForegroundWindow() == handle)
        {
            var focused = reader.ReadAsync(handle);
            for (var i = 0; i < 40 && !focused.IsCompleted; i++) Pump(25);
            Check(focused.IsCompleted && focused.Result == "quietest", "foreground capture");
        }
        else Console.WriteLine("SKIP foreground capture: test window is not foreground");
        if (Environment.GetCommandLineArgs().Contains("--capture"))
        {
            TestCapture(services, model, panel);
            panel.ShowNearRightEdge();
            Pump(360);
        }
        panel.Dismiss();
        Pump(60);
        panel.ShowNearRightEdge();
        Pump(370);
        Check(shell.IsVisible, "reverse close");
        source.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(source), 0, Key.Escape)
            { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Check(!panel.IsOpen, "Esc dismisses from text box");
        Pump(300);
        Check(!shell.IsVisible, "dismiss");
        var lastOpacity = shell.Opacity;
        var options = new SettingsWindow { DataContext = settings };
        options.Show();
        Pump(100);
        var slider = (System.Windows.Controls.Slider)options.FindName("OpacitySlider");
        slider.Value = .7135;
        Pump(50);
        Check(Math.Abs(shell.Opacity - .7135) < .0001 && Math.Abs(settings.WindowOpacity - shell.Opacity) < .0001
            && Math.Abs(((FrameworkElement)options.Content).Opacity - shell.Opacity) < .0001, "continuous opacity preview");
        slider.Value = lastOpacity;
        Pump(50);
        Snapshot(options, "settings");
        var provider = (System.Windows.Controls.ComboBox)options.FindName("ProviderBox");
        var modelBox = (System.Windows.Controls.ComboBox)options.FindName("ModelBox");
        var password = (System.Windows.Controls.PasswordBox)options.FindName("ApiKeyBox");
        provider.IsDropDownOpen = true;
        Pump(60);
        provider.SelectedIndex = 1;
        provider.IsDropDownOpen = false;
        Pump(50);
        Check(modelBox.Text == "deepseek-v4-flash" && password.Password == "second-key", "provider UI updates model and key");
        modelBox.SelectedIndex = 1;
        Check(settings.Model == "deepseek-v4-pro", "model dropdown");
        slider.Value = .612;
        options.Close();
        Check(Math.Abs(shell.Opacity - lastOpacity) < .0001, "cancel restores opacity");
        var prefs = services.Settings.Current;
        services.Apply(prefs with { WindowOpacity = .734 }, updateStartup: false);
        var verify = new SettingsService(services.Settings.AppDirectory);
        verify.Load();
        Check(verify.Current.WindowOpacity == .734 && shell.Opacity == .734, "opacity persists after reload");
        var log = new HistoryWindow { DataContext = history };
        log.Show();
        Pump(100);
        Snapshot(log, "history");
        log.Close();
    }

    static void TestCapture(AppServices services, MainViewModel model, MainWindow panel)
    {
        var prefs = services.Settings.Current;
        services.Apply(prefs with { IsPaused = false, Hotkey = "Alt+3" }, updateStartup: false);
        Check(services.ActiveShortcut == "Alt+3", "Alt+3 registered");
        var sample = new System.Windows.Controls.TextBox { Text = "Start 选中示例 end" };
        var editor = new Window { Title = "WordFlow test", Width = 310, Height = 120, Content = sample, Topmost = true };
        editor.Show();
        editor.Activate();
        sample.Focus();
        sample.Select(6, 4);
        Pump(160);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(editor).Handle;
        for (var i = 0; i < 20 && NativeMethods.GetForegroundWindow() != hwnd; i++) Pump(80);
        sample.Focus();
        sample.Select(6, 4);
        if (NativeMethods.GetForegroundWindow() != hwnd || !sample.IsKeyboardFocused)
        {
            Console.WriteLine("SKIP keyboard injection: no foreground permission for sample editor");
            services.Apply(prefs, updateStartup: false);
            editor.Close();
            return;
        }
        var before = NativeMethods.GetClipboardSequenceNumber();
        NativeMethods.Input[] keys = [NativeMethods.Input.Key(0x12), NativeMethods.Input.Key(0x33),
            NativeMethods.Input.Key(0x33, true), NativeMethods.Input.Key(0x12, true)];
        Check(NativeMethods.SendInput(4, keys, Marshal.SizeOf<NativeMethods.Input>()) == 4, "Alt+3 input delivered");
        for (int i = 0; i < 80 && model.SourceText != "选中示例"; i++) Pump(25);
        Check(panel.IsOpen && model.SourceText == "选中示例", "selection filled original text");
        Check(NativeMethods.GetClipboardSequenceNumber() == before, "direct capture leaves clipboard untouched");
        Pump(360);
        var box = (System.Windows.Controls.TextBox)panel.FindName("SourceBox");
        Check(box.Text == "选中示例", "selected text visible in panel");
        box.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(box), 0, Key.Escape)
            { RoutedEvent = Keyboard.PreviewKeyDownEvent });
        Pump(280);
        Check(!panel.IsOpen && services.ActiveShortcut == "Alt+3", "Esc dismisses without unregistering shortcut");
        services.Apply(prefs, updateStartup: false);
        editor.Close();
    }

    static void Pump(int ms)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    static void Snapshot(Window window, string name)
    {
        var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory("artifacts");
        using var stream = File.Create($"artifacts/{name}.png");
        encoder.Save(stream);
        Check(stream.Length > 4096, name + " render");
    }

    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception("FAILED " + label);
        Console.WriteLine("OK " + label);
    }
}

sealed class FakeHandler : HttpMessageHandler
{
    private readonly TaskCompletionSource<HttpResponseMessage> _pending = new();
    private int _count;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.Headers.Authorization?.Parameter != "demo-secret") throw new Exception("wrong key");
        return ++_count switch
        {
            1 => _pending.Task,
            2 => Task.FromResult(Response("answer")),
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))
        };
    }

    public void Release() => _pending.SetResult(Response("stale"));

    private static HttpResponseMessage Response(string content) => new(HttpStatusCode.OK)
    {
        Content = new StringContent($$$"""{"choices":[{"message":{"content":"{{{content}}}"}}]}""")
    };
}
