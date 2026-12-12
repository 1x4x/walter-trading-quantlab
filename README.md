# 📈 Walter Trading · QuantLab

**Windows desktop app for testing a moving-average strategy against local price data.** Change the trading costs, replay a sample market, and inspect each trade behind the equity curve.

**C# · .NET 10 · WPF · Local JSON**   |   [Quick start](#quick-start) · [Import prices](#import-prices) · [Run checks](#run-checks)

![QuantLab showing a full year of synthetic BTC-USD prices with the equity curve and four closed trades](docs/dashboard.svg)

*Both screenshots use synthetic prices. QuantLab runs offline and never places orders.*

## Quick start

On Windows, install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10). Open PowerShell and run the following commands.

```powershell
git clone https://github.com/1x4x/walter-trading-quantlab.git
cd walter-trading-quantlab
dotnet run -c Release
```

### 🧪 Try a cost comparison

1. Select **Crypto**. Leave the fast and slow exponential moving averages (EMAs) at 20 and 50.
2. Set **Cost / side** to 0 and click **Run test**. Record the ending equity.
3. Change the cost to 5 and run again. Five basis points means a 0.05% charge on each buy and each sell.
4. Compare the results. **Save report** writes the current settings, prices, equity curve and complete trade journal to `%LOCALAPPDATA%\QuantLab`.

| Market preset | Crypto | Forex | Stocks | ETFs | Futures |
| --- | --- | --- | --- | --- | --- |
| Synthetic series | BTC-USD | EUR-USD | AAPL | SPY | ES |

Each preset generates 365 daily bars including weekends. Switching markets replaces the current series and resets the controls. Save any results you want to keep first.

### ⏯️ Replay a test

Choose **Forex**, enter 8 and 24 for the EMA periods, then select **Replay**. Use **Pause / resume** to inspect a point on the curve. Each snapshot assumes the position closes at the latest visible price, so its last trade may change as replay continues.

![Paused EUR-USD replay at bar 215 of 365, showing three closed trades and the equity curve](docs/replay.svg)

## Import prices

📂 Choose a market, then use **Import JSON** to open a file containing one instrument. Supply 3 to 100,000 bars in ascending time order with unique ISO timestamps, a consistent time zone and positive prices. Importing resets the EMA and cost controls.

```json
[
  {"Date":"2025-01-06","Open":100,"Close":101},
  {"Date":"2025-01-07","Open":101,"Close":102},
  {"Date":"2025-01-08","Open":102,"Close":100}
]
```

This small example exercises the importer. For a longer test, keep the fast period below the slow period and the slow period below the number of bars. To reuse a saved report, extract its `Bars` array first.

## 🔍 How the simulation works

- Start with 100 units of cash. Both EMAs start at the first closing price.
- After the slow EMA warms up, buy at the next open when the fast EMA is above the slow EMA. Otherwise exit at the next open. Close any remaining position at the final close.
- Measure drawdown from the highest equity reached at a bar close. The journal displays the latest 250 closed trades.

All presets use the same long-only model with fractional positions. It omits contract multipliers, margin, rollover, financing, dividends, currency conversion and exchange calendars. Backtests cannot establish reliable daily income.

## Run checks

```powershell
dotnet build -c Release
dotnet bin/Release/net10.0-windows/QuantLab.dll --test
dotnet bin/Release/net10.0-windows/QuantLab.dll --screenshots
```

The smoke test checks all five presets, reconciles the journal with ending equity and round-trips a JSON sample. Exit code 0 means success. The optional last command regenerates both screenshots in `docs/`.

[Lab.cs](Lab.cs) builds the WPF interface. [Engine.cs](Engine.cs) contains the sample markets, backtest and JSON storage.
