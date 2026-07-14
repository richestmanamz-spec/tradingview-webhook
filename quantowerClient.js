import axios from "axios";

export async function sendToQuantower(payload) {
  const res = await axios.post(
    "http://localhost:6001/",
    payload,
    { timeout: 2000 }
  );

  return res.data;
}
