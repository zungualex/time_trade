TimeTrade cTrader Robot

This folder contains a simple cTrader (cAlgo) robot that executes market orders at configured times.

Files:
- cAlgo/TimeTradeBot/TimeTradeBot.cs : The C# robot source file.

How it works:
- Configure one or more trade times using the "Trade Times" parameter in format HH:mm (UTC). Separate multiple times with commas. Example: 09:30,13:45,21:00
- Choose the Action parameter: "Buy", "Sell" or "Both".
- Volume is specified in lots (e.g., 0.01). Adjust to your broker/instrument requirements.
- Stop Loss and Take Profit are specified in USD amounts. The robot converts the USD value to pips based on the instrument's pip value for the configured lot size before placing the order.
- Max Spread (pips) prevents opening trades when the spread is too wide.

Usage:
1. Copy the folder into your cTrader Automate (cAlgo) project area or add the file to a new robot project.
2. Compile inside cTrader.
3. Attach the robot to a chart for the instrument you want to trade.
4. Set the parameters (Trade Times, Action, Volume (lots), Stop Loss (USD), Take Profit (USD), Max Spread). Times are interpreted in UTC (robot attribute uses TimeZones.UTC).

Conversion details & notes:
- The robot computes the number of pips for the configured USD amounts using the instrument's pip value multiplied by the configured lots. Formula: pips = round(USD_amount / (Symbol.PipValue * lots)).
- "Volume (lots)" is converted to units by multiplying by Symbol.LotSize. Depending on your broker, a "lot" may represent a different number of base currency units — confirm with your broker.
- If the robot cannot compute a pip value (e.g., pip value is zero), it will skip the trade and log a message.

Safety:
- Test thoroughly on a demo account before running with real capital.
- Volume/lots and allowed order sizes depend on your broker and instrument — adjust accordingly.
- The robot prevents duplicate executions within the same minute and resets executed times daily.

If you want alternative behavior (for example: use percentage of account balance, risk-based position sizing, or show estimated pip conversion before placing orders), tell me what to add and I'll update the robot.