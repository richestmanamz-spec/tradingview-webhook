import express from "express";
import { sendToNinjaTrader, getNinjaAccount } from "./ninjaClient.js";

const app = express();
app.use(express.json());

// ===============================
// ⚙️ Daily Risk Settings
// ===============================
const DAILY_PROFIT_TARGET = 800; // دولار – عدل الهدف هنا
let tradingEnabled = true;

let startOfDayBalance = null;
let currentDay = new Date().toDateString();

// ===============================
// 🔁 Helpers
// ===============================
async function resetIfNewDay() {
  const today = new Date().toDateString();

  if (today !== currentDay) {
    currentDay = today;
    tradingEnabled = true;

    const acc = await getNinjaAccount();
    startOfDayBalance = acc.balance;

    console.log("🔄 New trading day");
    console.log("📌 Start balance:", startOfDayBalance);
  }
}

async function checkDailyPnL() {
  await resetIfNewDay();

  const acc = await getNinjaAccount();
  const dailyPnL = acc.balance - startOfDayBalance;

  console.log(
    `📊 Balance: ${acc.balance} | Daily PnL: ${dailyPnL}`
  );

  if (dailyPnL >= DAILY_PROFIT_TARGET) {
    tradingEnabled = false;
    console.log("🛑 Daily profit target reached. Trading stopped.");
  }

  return dailyPnL;
}

// ===============================
// 📩 TradingView Webhook
// ===============================
app.post("/tradingview", async (req, res) => {
  try {
    const data = req.body;
    console.log("📩 TradingView Alert:", data);

    await resetIfNewDay();

    if (!tradingEnabled) {
      console.log("⛔ Signal ignored: trading disabled");
      return res.send("Trading disabled (daily target reached)");
    }

    if (!data.side) {
      return res.status(400).send("Missing side");
    }

    const side = data.side.toLowerCase();
    const qty = data.contracts ? Number(data.contracts) : 1;

    if (!["buy", "sell"].includes(side)) {
      return res.status(400).send("Invalid side");
    }

    // 🔍 Check PnL BEFORE trade
    await checkDailyPnL();
    if (!tradingEnabled) {
      return res.send("Trading disabled (daily target reached)");
    }

    await sendToNinjaTrader({
      side,
      qty,
      sl_ticks: data.sl_ticks || 500,
      tp_ticks: data.tp_ticks || 30,
      trail_ticks: data.trail_ticks || 20
    });

    console.log("✅ Sent to NinjaTrader");
    res.send("OK");
  } catch (err) {
    console.error("❌ ERROR:", err.message);
    res.status(500).send(err.message);
  }
});

// ===============================
// 🚀 Start Server
// ===============================
app.listen(5000, async () => {
  console.log("🚀 Node server running on port 5000");

  // Initial balance load
  const acc = await getNinjaAccount();
  startOfDayBalance = acc.balance;

  console.log("📌 Initial balance:", startOfDayBalance);
});
