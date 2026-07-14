import axios from "axios";

const NINJA_BASE_URL = "http://localhost:5001";

// ===============================
// 🚀 Send trade to NinjaTrader
// ===============================
export async function sendToNinjaTrader({
  symbol,
  side,
  qty,
  sl_ticks,
  tp_ticks,
  trail_ticks
}) {
  const res = await axios.post(`${NINJA_BASE_URL}/`, {
    symbol,
    side,
    qty,
    sl_ticks,
    tp_ticks,
    trail_ticks
  });

  return res.data;
}

// ===============================
// 📊 Get account balance from NinjaTrader
// ===============================
export async function getNinjaAccount() {
  const res = await axios.get(`${NINJA_BASE_URL}/account`);

  /*
    Expected response from NinjaTrader:
    {
      "balance": 50320.50
    }
  */

  return {
    balance: Number(res.data.balance)
  };
}
