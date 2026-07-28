using System;
using System.Linq;
using System.Collections.Generic;
using cAlgo.API;
using cAlgo.API.Internals;

namespace cAlgo.Robots
{
    // A simple time-based bot: executes trades at configured times (HH:mm).
    // Parameters allow choosing Buy, Sell or Both, volume in lots, SL/TP (in USD) and max spread.
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class TimeTradeBot : Robot
    {
        [Parameter("Trade Times (HH:mm, comma separated)", DefaultValue = "09:30")]
        public string TradeTimes { get; set; }

        [Parameter("Action (Buy / Sell / Both)", DefaultValue = "Both")]
        public string Action { get; set; }

        [Parameter("Volume (lots)", DefaultValue = 0.01)]
        public double VolumeLots { get; set; }

        [Parameter("Stop Loss (USD)", DefaultValue = 20.0)]
        public double StopLossUSD { get; set; }

        [Parameter("Take Profit (USD)", DefaultValue = 50.0)]
        public double TakeProfitUSD { get; set; }

        [Parameter("Max Spread (pips)", DefaultValue = 5)]
        public double MaxSpreadPips { get; set; }

        private List<TimeSpan> times;
        private HashSet<string> executedKeys;
        private DateTime lastExecutionDate = DateTime.MinValue.Date;

        protected override void OnStart()
        {
            times = ParseTimes(TradeTimes);
            executedKeys = new HashSet<string>();
            Print("TimeTradeBot started. Scheduled times (UTC): {0}", string.Join(", ", times.Select(t => t.ToString(@"hh\:mm"))));
        }

        protected override void OnTick()
        {
            // Use server time if available; fall back to UTC now
            DateTime now = Server.Time;

            // Reset executed keys on a new day
            if (now.Date > lastExecutionDate)
            {
                executedKeys.Clear();
                lastExecutionDate = now.Date;
            }

            foreach (var ts in times)
            {
                if (now.Hour == ts.Hours && now.Minute == ts.Minutes)
                {
                    var key = now.ToString("yyyyMMdd") + "_" + ts.ToString(@"hh\:mm");
                    if (executedKeys.Contains(key))
                        continue; // already executed for this minute

                    ExecuteScheduledTrades(ts, now, key);
                }
            }
        }

        private void ExecuteScheduledTrades(TimeSpan scheduledTime, DateTime now, string key)
        {
            // Validate volume in lots
            if (VolumeLots <= 0)
            {
                Print("[{0}] Invalid VolumeLots={1}. Must be > 0. Skipping.", now, VolumeLots);
                executedKeys.Add(key);
                return;
            }

            // Spread check (in pips)
            double spreadInPips = Symbol.Spread / Symbol.PipSize;
            if (spreadInPips > MaxSpreadPips)
            {
                Print("[{0}] Skipping trades at {1} because spread {2} pips > max {3} pips", now, scheduledTime, spreadInPips, MaxSpreadPips);
                executedKeys.Add(key); // avoid re-checking many times during same minute
                return;
            }

            // Compute order volume in units based on lots and symbol lot size
            // Note: depending on broker and cTrader settings, "lot" definitions differ. Symbol.LotSize is used here as units per 1 lot.
            double units = VolumeLots * Symbol.LotSize;

            // Some APIs accept volume in units (double). Use units directly for ExecuteMarketOrder.
            double volumeForOrder = units;

            // Compute pip value for the configured lots. Symbol.PipValue is typically the pip value for 1 lot.
            double pipValuePerLot = Symbol.PipValue;
            double pipValueForVolume = pipValuePerLot * VolumeLots;

            if (pipValueForVolume <= 0)
            {
                Print("[{0}] Cannot compute pip value for volume {1} lots (pipValuePerLot={2}). Aborting trade.", now, VolumeLots, pipValuePerLot);
                executedKeys.Add(key);
                return;
            }

            int stopLossPips = Math.Max(1, (int)Math.Round(StopLossUSD / pipValueForVolume));
            int takeProfitPips = Math.Max(1, (int)Math.Round(TakeProfitUSD / pipValueForVolume));

            Print("[{0}] Executing scheduled trades for {1} - Action={2} Lots={3} Units={4} SL={5} USD -> {6} pips, TP={7} USD -> {8} pips", now, scheduledTime, Action, VolumeLots, volumeForOrder, StopLossUSD, stopLossPips, TakeProfitUSD, takeProfitPips);

            if (Action.Equals("Buy", StringComparison.InvariantCultureIgnoreCase) || Action.Equals("Both", StringComparison.InvariantCultureIgnoreCase))
            {
                var result = ExecuteMarketOrder(TradeType.Buy, SymbolName, volumeForOrder, "TimeTrade_Buy", stopLossPips, takeProfitPips);
                if (result.IsSuccessful)
                    Print("Buy order executed: Id={0} Price={1} Volume={2}", result.Position.Id, result.Position.EntryPrice, result.Position.Volume);
                else
                    Print("Buy order failed: {0}", result.Error);
            }

            if (Action.Equals("Sell", StringComparison.InvariantCultureIgnoreCase) || Action.Equals("Both", StringComparison.InvariantCultureIgnoreCase))
            {
                var result = ExecuteMarketOrder(TradeType.Sell, SymbolName, volumeForOrder, "TimeTrade_Sell", stopLossPips, takeProfitPips);
                if (result.IsSuccessful)
                    Print("Sell order executed: Id={0} Price={1} Volume={2}", result.Position.Id, result.Position.EntryPrice, result.Position.Volume);
                else
                    Print("Sell order failed: {0}", result.Error);
            }

            executedKeys.Add(key);
        }

        private List<TimeSpan> ParseTimes(string timesText)
        {
            var list = new List<TimeSpan>();
            if (string.IsNullOrWhiteSpace(timesText))
                return list;

            var parts = timesText.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                var t = p.Trim();
                if (TimeSpan.TryParseExact(t, new[] { "hh\:mm", "H\:mm", "hh\:mm\:ss" }, null, out var ts))
                {
                    list.Add(ts);
                }
                else
                {
                    Print("Could not parse time '{0}', expected formats HH:mm or H:mm", t);
                }
            }
            return list.Distinct().ToList();
        }

        protected override void OnStop()
        {
            Print("TimeTradeBot stopped.");
        }
    }
}
