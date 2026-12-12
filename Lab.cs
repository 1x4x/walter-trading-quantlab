using Path = System.IO.Path;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.IO;
using System.Globalization;
using Microsoft.Win32;

class Lab : Window
{
    static Market[] markets = [new("Crypto", "BTC-USD", 60000, .065), new("Forex", "EUR-USD", 1.08, .012), new("Stocks", "AAPL", 220, .04), new("ETFs", "SPY", 580, .025), new("Futures", "ES", 5900, .032)];
    static Brush Ink(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
    const string mint = "61E3C5", dim = "9AAEC5", panel = "152235";
    static TextBlock Label(string s, int size = 14, string color = "EDF5FF") => new() { Text = s, Foreground = Ink(color), FontSize = size, VerticalAlignment = VerticalAlignment.Center, Margin = new(6) };
    static StackPanel Row() => new() { Orientation = Orientation.Horizontal };
    static Button Btn(string s, Action click, bool primary = false)
    {
        var b = new Button { Content = s, Foreground = Ink(primary ? "0B1722" : "EDF5FF"), Background = Ink(primary ? mint : "23364D"), BorderThickness = new(0), Padding = new(15, 9, 15, 9), Margin = new(4), FontWeight = FontWeights.SemiBold };
        b.Click += (_, _) => { try { click(); } catch (Exception e) { MessageBox.Show(e.Message, "QuantLab"); } };
        return b;
    }
    static TextBox Field(string s) => new() { Text = s, Width = 52, Background = Ink(panel), Foreground = Brushes.White, BorderBrush = Ink("39516B"), VerticalContentAlignment = VerticalAlignment.Center, Padding = new(6), Margin = new(3) };
    TextBox fast = Field("20"), slow = Field("50"), cost = Field("5");
    TextBlock source = Label("", 14, mint), status = Label("", 13, dim), journal = Label("", 14);
    Canvas plot = new() { Height = 205, Background = Ink(panel), ClipToBounds = true };
    System.Windows.Controls.Primitives.UniformGrid cards = new() { Rows = 1, Margin = new(0, 14, 0, 12) };
    DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(75) };
    Market market;
    Bar[] bars;
    string origin;
    int n, f, l;
    double fee;
    Report result;
    public Lab()
    {
        Title = "QuantLab   /   Research workspace"; Background = Ink("0B1321"); Width = 1060; Height = 830; MinWidth = 940; MinHeight = 600;
        FontFamily = new("Segoe UI"); FontSize = 14;
        var body = new StackPanel { Margin = new(26, 16, 26, 22) };
        Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var head = Row(); body.Children.Add(head);
        head.Children.Add(Label("QuantLab", 29)); head.Children.Add(Label("  /   MULTI-MARKET RESEARCH      •      PAPER ONLY", 13, mint));
        var nav = Row(); body.Children.Add(nav);
        foreach (var m in markets) nav.Children.Add(Btn(m.Name, () => Select(m)));
        nav.Children.Add(Btn("Import JSON", Import));
        nav.Children.Add(Btn("Save report", Save));
        body.Children.Add(source);
        var settings = Row(); body.Children.Add(settings);
        foreach (var child in new UIElement[] { Label("Fast EMA"), fast, Label("Slow EMA"), slow, Label("Cost / side (bps)"), cost, Btn("Run test", () => Run(false), true), Btn("Replay", () => Run(true)), Btn("Pause / resume", () => { if (timer.IsEnabled) timer.Stop(); else if (n < bars.Length) timer.Start(); }) }) settings.Children.Add(child);
        body.Children.Add(cards);
        body.Children.Add(Label("Equity   /   100 starting units", 17));
        body.Children.Add(plot); body.Children.Add(status);
        body.Children.Add(Label("Closed trades   /   newest first", 17));
        journal.FontFamily = new("Consolas");
        body.Children.Add(new ScrollViewer { Height = 132, Content = journal, Background = Ink(panel) });
        body.Children.Add(Label("Long only   •   Fractional exposure   •   Final close liquidated   •   Simplified price returns across all markets", 13, dim));
        plot.SizeChanged += (_, _) => Draw();
        timer.Tick += (_, _) => AdvanceReplay();
        Select(markets[0]);
    }
    void AdvanceReplay()
    {
        n = Math.Min(n + Math.Max(1, bars.Length / 200), bars.Length);
        if (n == bars.Length) timer.Stop();
        Refresh();
    }
    void Select(Market m)
    {
        timer.Stop(); market = m; bars = m.Sample(); origin = "Synthetic sample"; Defaults();
    }
    void Defaults()
    {
        fast.Text = "20"; slow.Text = "50"; cost.Text = "5";
        if (bars.Length <= 50) { fast.Text = "1"; slow.Text = "2"; }
        Run(false);
    }
    void Import()
    {
        timer.Stop();
        var dialog = new OpenFileDialog { Filter = "Price series|*.json" };
        if (dialog.ShowDialog() != true) return;
        var data = Storage.Read(dialog.FileName);
        bars = data; origin = Path.GetFileName(dialog.FileName); Defaults();
    }
    void Run(bool replay)
    {
        timer.Stop();
        if (!int.TryParse(fast.Text, out int x) || !int.TryParse(slow.Text, out int y) || x < 1 || y <= x || y >= bars.Length ||
            !double.TryParse(cost.Text.Trim().Replace(',','.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double z) ||
            !double.IsFinite(z) || z < 0 || z > 1000)
            throw new ArgumentException("Use 1 ≤ fast < slow < bar count and 0–1000 bps. Use a decimal point or comma, without thousands separators.");
        f = x; l = y; fee = z / 10000; n = replay ? 1 : bars.Length; Refresh(); if (replay) timer.Start();
    }
    void Refresh()
    {
        result = Engine.Run(bars, f, l, fee, n);
        var t = result.Journal;
        source.Text = $"{market.Name}    /    {(origin == "Synthetic sample" ? market.Symbol : "Imported")}    •    {origin}    /    {n:N0} of {bars.Length:N0} bars";
        cards.Children.Clear();
        void Card(string title, string value, string color = "EDF5FF")
        {
            var box = new StackPanel(); box.Children.Add(Label(title, 13, dim)); box.Children.Add(Label(value, 24, color));
            cards.Children.Add(new Border { Child = box, Background = Ink(panel), CornerRadius = new(9), Margin = new(4), Padding = new(9) });
        }
        double end = result.Equity[^1];
        Card("Ending equity", end.ToString("N2")); Card("Net return", $"{end / 100 - 1:P2}", end >= 100 ? mint : "FF928E"); Card("Max drawdown", $"{result.Drawdown:P2}"); Card("Trades", t.Count.ToString()); Card("Win rate", t.Count == 0 ? "—" : $"{(double)t.Count(a => a.Net > 0) / t.Count:P1}");
        status.Text = $"{bars[0].Date:yyyy-MM-dd HH:mm}    →    {bars[n - 1].Date:yyyy-MM-dd HH:mm}         EMA {f} / {l}      •      {fee * 10000:G5} bps per side      •      Each replay snapshot closes at its last bar";
        journal.Text = "  ENTRY                 EXIT                     NET UNITS\n" + string.Join("\n", t.AsEnumerable().Reverse().Take(250).Select(a => $"  {a.Entry:yyyy-MM-dd HH:mm}      {a.Exit:yyyy-MM-dd HH:mm}      {a.Net,12:F4}"));
        Draw();
    }
    void Draw()
    {
        double w = plot.ActualWidth - 105; if (w < 1 || result == null) return;
        plot.Children.Clear(); var eq = result.Equity; double min = eq.Min(), max = eq.Max(); if (max == min) { max++; min--; }
        for (int i = 0; i < 5; i++)
        {
            int y = 16 + i * 43;
            plot.Children.Add(new Line { X1 = 12, X2 = w + 12, Y1 = y, Y2 = y, Stroke = Ink("2B3C52") });
            var label = Label((max - i * (max - min) / 4).ToString("F2"), 12, dim);
            Canvas.SetLeft(label, w + 17); Canvas.SetTop(label, y - 14); plot.Children.Add(label);
        }
        var line = new Polyline { Stroke = Ink(mint), StrokeThickness = 2 };
        for (int i = 0; i < eq.Count; i++) line.Points.Add(new(12 + w * i / (eq.Count - 1), 16 + 172 * (max - eq[i]) / (max - min)));
        plot.Children.Add(line);
    }
    void Save()
    {
        timer.Stop();
        string id = "Test-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        Storage.Save(id, new { market.Name, origin, Fast = f, Slow = l, CostBps = fee * 10000, Bars = bars.Take(n), result });
        MessageBox.Show(Path.Combine(Storage.Root, id + ".json"), "Report saved");
    }
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--screenshots"))
        {
            Directory.CreateDirectory("docs");
            var app = new Application();
            var lab = new Lab();
            lab.ShowInTaskbar = false;
            lab.Left = -10000;
            lab.Top = -10000;
            lab.Show();
            void Capture(string name)
            {
                lab.UpdateLayout();
                lab.Draw();
                lab.UpdateLayout();
                var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)((FrameworkElement)lab.Content).ActualWidth, (int)((FrameworkElement)lab.Content).ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(lab);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using var output = new MemoryStream();
                encoder.Save(output);
                string png = Convert.ToBase64String(output.ToArray());
                File.WriteAllText($"docs/{name}.svg", $"""
                    <svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="{bmp.PixelWidth}" height="{bmp.PixelHeight}" viewBox="0 0 {bmp.PixelWidth} {bmp.PixelHeight}">
                      <image width="{bmp.PixelWidth}" height="{bmp.PixelHeight}" xlink:href="data:image/png;base64,{png}"/>
                    </svg>
                    """);
            }
            Capture("dashboard");
            lab.Select(markets[1]);
            lab.fast.Text = "8";
            lab.slow.Text = "24";
            lab.Run(true);
            lab.timer.Stop();
            lab.n = 215;
            lab.Refresh();
            Capture("replay");
            lab.Close();
            return 0;
        }
        if (args.Contains("--test"))
        {
            var lab = new Lab();
            foreach (var m in markets)
            {
                lab.Select(m); lab.Measure(new Size(1050, 820)); lab.Arrange(new Rect(0, 0, 1050, 820)); lab.Draw();
                if (lab.result.Equity.Count != 366 || Math.Abs(lab.result.Journal.Sum(t => t.Net) + 100 - lab.result.Equity[^1]) > 1e-7) return 1;
            }
            foreach (string input in new[] { "0.5", "0,5", " 0,5 " })
            {
                lab.cost.Text = input;
                lab.Run(false);
                if (lab.fee != 0.00005) return 3;
            }
            foreach (string input in new[] { "NaN", "Infinity", "-1", "1001", "1,2.3", "" })
            {
                lab.cost.Text = input;
                try { lab.Run(false); return 4; }
                catch (ArgumentException) { }
            }
            lab.Select(markets[0]);
            var full = lab.result.Equity.ToArray();
            lab.Run(true);
            lab.timer.Stop();
            if (lab.n != 1 || lab.result.Equity.Count != 2) return 5;
            while (lab.n < lab.bars.Length) lab.AdvanceReplay();
            if (!full.SequenceEqual(lab.result.Equity)) return 6;
            var sample = System.IO.Path.GetTempFileName(); try
            {
                File.WriteAllText(sample, JsonSerializer.Serialize(markets[0].Sample(), new JsonSerializerOptions { WriteIndented = true }));
                return Storage.Read(sample).Length == 365 ? 0 : 2;
            }
            finally { File.Delete(sample); }
        }
        return new Application().Run(new Lab());
    }
}
