let dailyPnL = 0;
let tradingEnabled = true;

const DAILY_TARGET = 100; // عدل الهدف هنا (دولار)
let currentDay = new Date().toDateString();

export function updatePnL(pnl) {
  resetIfNewDay();
  dailyPnL += pnl;

  if (dailyPnL >= DAILY_TARGET) {
    tradingEnabled = false;
    console.log("🛑 Daily target reached. Trading stopped.");
  }
}

export function canTrade() {
  resetIfNewDay();
  return tradingEnabled;
}

function resetIfNewDay() {
  const today = new Date().toDateString();
  if (today !== currentDay) {
    currentDay = today;
    dailyPnL = 0;
    tradingEnabled = true;
    console.log("🔄 New trading day. Counters reset.");
  }
}
