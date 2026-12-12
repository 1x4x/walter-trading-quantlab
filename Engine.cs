using System.IO;
using System.Text.Json;

record Bar(DateTime Date, double Open, double Close);
record Market(string Name, string Symbol, double Start, double Volatility)
{
    public Bar[] Sample()
    {
        Random random = new((int)Start + 13);
        double p = Start;
        return Enumerable.Range(0, 365).Select(i =>
        {
            double open = p;
            p *= 1 + Volatility * (random.NextDouble() - .5 + .13 * Math.Sin(i / 13.0));
            return new Bar(new DateTime(2025, 1, 1).AddDays(i), open, p);
        }).ToArray();
    }
}
record Trade(DateTime Entry, DateTime Exit, double Net);
record Report(List<double> Equity, List<Trade> Journal, double Drawdown);
static class Engine
{
    public static Report Run(Bar[] bars, int fast, int slow, double fee, int count)
    {
        double a = bars[0].Close, b = a, cash = 100, units = 0, peak = 100, dd = 0, basis = 0;
        DateTime entry = default;
        List<double> curve = [100];
        List<Trade> trades = [];
        void Sell(double price, DateTime date)
        {
            cash = units * price * (1 - fee);
            trades.Add(new(entry, date, cash - basis));
            units = 0;
        }
        for (int i = 0; i < count; i++)
        {
            var bar = bars[i];
            // Only completed bars inform an order at this open.
            if (i >= slow && a > b && units == 0)
            {
                entry = bar.Date;
                basis = cash;
                units = cash / (bar.Open * (1 + fee));
                cash = 0;
            }
            else if (units > 0 && a <= b) Sell(bar.Open, bar.Date);
            a += 2 * (bar.Close - a) / (fast + 1);
            b += 2 * (bar.Close - b) / (slow + 1);
            if (i == count - 1 && units > 0) Sell(bar.Close, bar.Date);
            double value = cash + units * bar.Close;
            curve.Add(value);
            peak = Math.Max(peak, value);
            dd = Math.Max(dd, 1 - value / peak);
        }
        return new(curve, trades, dd);
    }
}
static class Storage
{
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuantLab");
    public static void Save(string name, object value)
    {
        Directory.CreateDirectory(Root);
        string file = Path.Combine(Root, name + ".json"), temp = file + Guid.NewGuid() + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, file, true);
    }
    public static Bar[] Read(string path)
    {
        var data = JsonSerializer.Deserialize<Bar[]>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (data == null || data.Length < 3 || data.Length > 100000 || data.Where((x, i) => x == null || x.Date == default || x.Open < 1e-10 || x.Close < 1e-10 || x.Open > 1e12 || x.Close > 1e12 || i > 0 && x.Date <= data[i - 1].Date).Any())
            throw new Exception("Use 3–100,000 ascending, unique dates with positive Open and Close prices.");
        return data;
    }
}
