#region Using declarations
using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.NinjaScript;
#endregion

namespace NinjaTrader.NinjaScript.Strategies
{
    public class WebhookStrategy : Strategy
    {
        private string atmStrategyId = string.Empty;
        private string currentSide = "";

        private const string ATM_TEMPLATE = "asss";

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "WebhookStrategy";
                Calculate = Calculate.OnEachTick;
                EntriesPerDirection = 1;
                EntryHandling = EntryHandling.AllEntries;
                IsExitOnSessionCloseStrategy = true;
            }

            if (State == State.Terminated)
            {
                atmStrategyId = string.Empty;
                currentSide = "";
            }
        }

        protected override void OnBarUpdate()
        {
            while (TradeBridge.Queue.TryDequeue(out string json))
            {
                if (!string.IsNullOrWhiteSpace(json))
                    Execute(json);
            }
        }

        private void Execute(string json)
        {
            try
            {
                Print("📩 Processing Webhook: " + json);

                var serializer = new JavaScriptSerializer();
                var data = serializer.Deserialize<Dictionary<string, object>>(json);
                if (data == null) return;

                // =========================
                // 🔥 POSITION SYNC MODE
                // =========================
                if (data.ContainsKey("position_size"))
                {
                    int desiredPosition = 0;
                    int.TryParse(data["position_size"].ToString(), out desiredPosition);

                    // ✅ تحديد الكمية
                    int qty = 1;

                    if (data.ContainsKey("qty"))
                        int.TryParse(data["qty"].ToString(), out qty);

                    if (qty <= 0)
                        qty = Math.Abs(desiredPosition);

                    if (qty <= 0)
                        qty = 1;

                    MarketPosition currentMarketPosition = MarketPosition.Flat;

                    if (!string.IsNullOrEmpty(atmStrategyId))
                    {
                        currentMarketPosition = GetAtmStrategyMarketPosition(atmStrategyId);

                        if (currentMarketPosition == MarketPosition.Flat)
                        {
                            atmStrategyId = string.Empty;
                            currentSide = "";
                        }
                    }

                    // ====== TV says Flat ======
                    if (desiredPosition == 0)
                    {
                        if (!string.IsNullOrEmpty(atmStrategyId))
                        {
                            Print("🛑 Closing position (TV says Flat)");
                            AtmStrategyClose(atmStrategyId);
                            atmStrategyId = string.Empty;
                            currentSide = "";
                        }
                        return;
                    }

                    OrderAction action = (desiredPosition > 0)
                        ? OrderAction.Buy
                        : OrderAction.Sell;

                    string newSide = (desiredPosition > 0)
                        ? "buy"
                        : "sell";

                    if (!string.IsNullOrEmpty(atmStrategyId))
                    {
                        if ((desiredPosition > 0 && currentMarketPosition == MarketPosition.Long) ||
                            (desiredPosition < 0 && currentMarketPosition == MarketPosition.Short))
                        {
                            Print("⛔ Already in correct position");
                            return;
                        }

                        Print("🔁 Reversing position");
                        AtmStrategyClose(atmStrategyId);
                        atmStrategyId = string.Empty;
                        currentSide = "";
                    }

                    string newAtmId = GetAtmStrategyUniqueId();
                    string newOrderId = GetAtmStrategyUniqueId();

                    AtmStrategyCreate(
                        action,
                        OrderType.Market,
                        qty,   // ✅ FIXED QTY HERE
                        0,
                        TimeInForce.Gtc,
                        newOrderId,
                        ATM_TEMPLATE,
                        newAtmId,
                        (code, comment) =>
                        {
                            if (code == ErrorCode.NoError)
                            {
                                atmStrategyId = newAtmId;
                                currentSide = newSide;
                                Print($"✅ Synced Position: {newSide} | Qty: {qty}");
                            }
                            else
                                Print($"❌ Error: {code} {comment}");
                        });

                    return;
                }

                // =========================
                // 🟡 OLD MODE (Fallback)
                // =========================

                string side = data.ContainsKey("side")
                    ? data["side"].ToString().ToLower()
                    : "";

                if (side == "close" || side == "exit")
                {
                    if (!string.IsNullOrEmpty(atmStrategyId))
                    {
                        AtmStrategyClose(atmStrategyId);
                        atmStrategyId = string.Empty;
                        currentSide = "";
                        Print("🛑 ATM Closed by signal");
                    }
                    return;
                }

                if (side != "buy" && side != "sell") return;

                int oldQty = 1;
                if (data.ContainsKey("qty"))
                    int.TryParse(data["qty"].ToString(), out oldQty);

                if (oldQty <= 0)
                    oldQty = 1;

                if (!string.IsNullOrEmpty(atmStrategyId))
                {
                    if (GetAtmStrategyMarketPosition(atmStrategyId) == MarketPosition.Flat)
                    {
                        atmStrategyId = string.Empty;
                        currentSide = "";
                    }
                }

                if (!string.IsNullOrEmpty(atmStrategyId))
                {
                    if (currentSide != side)
                    {
                        Print("🔁 Opposite signal -> Closing and Reversing");
                        AtmStrategyClose(atmStrategyId);
                        atmStrategyId = string.Empty;
                        currentSide = "";
                    }
                    else
                    {
                        Print("⛔ Signal ignored: Already in position");
                        return;
                    }
                }

                string oldAtmId = GetAtmStrategyUniqueId();
                string oldOrderId = GetAtmStrategyUniqueId();
                OrderAction oldAction = (side == "buy")
                    ? OrderAction.Buy
                    : OrderAction.Sell;

                AtmStrategyCreate(
                    oldAction,
                    OrderType.Market,
                    oldQty,   // ✅ FIXED QTY HERE
                    0,
                    TimeInForce.Gtc,
                    oldOrderId,
                    ATM_TEMPLATE,
                    oldAtmId,
                    (code, comment) =>
                    {
                        if (code == ErrorCode.NoError)
                        {
                            atmStrategyId = oldAtmId;
                            currentSide = side;
                            Print($"✅ {side.ToUpper()} Success | Qty: {oldQty}");
                        }
                        else
                            Print($"❌ Error: {code} {comment}");
                    });
            }
            catch (Exception ex)
            {
                Print("❌ Webhook Error: " + ex.Message);
            }
        }
    }
}
