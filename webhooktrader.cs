#region Using declarations 
using System; 
using System.IO; 
using System.Net; 
using System.Text; 
using System.Threading; 
using NinjaTrader.Cbi; 
using NinjaTrader.NinjaScript; 
#endregion 
 
namespace NinjaTrader.NinjaScript.AddOns 
{ 
    public class WebhookTrader : AddOnBase 
    { 
        private HttpListener listener; 
        private Thread serverThread; 
        private const string TARGET_ACCOUNT_NAME = "Sim101"; 
 
        protected override void OnStateChange() 
        { 
            if (State == State.Active) StartServer(); 
            if (State == State.Terminated) StopServer(); 
        } 
 
        private void StartServer() 
        { 
            try 
            { 
                listener = new HttpListener(); 
                listener.Prefixes.Add("http://localhost:5001/"); 
                listener.Start(); 
                serverThread = new Thread(ServerLoop) { IsBackground = true }; 
                serverThread.Start(); 
                Print("✅ WebhookTrader started on port 5001"); 
            } 
            catch (Exception ex) { Print("❌ Start error: " + ex.Message); } 
        } 
 
        private void StopServer() 
        { 
            try { listener?.Stop(); serverThread?.Abort(); } catch { } 
        } 
 
        private void ServerLoop() 
        { 
            while (listener != null && listener.IsListening) 
            { 
                try 
                { 
                    HttpListenerContext ctx = listener.GetContext(); 
                    string body = ""; 
                    using (StreamReader r = new StreamReader(ctx.Request.InputStream)) 
                        body = r.ReadToEnd(); 
 
                    if (!string.IsNullOrEmpty(body)) 
                        TradeBridge.Receive(body); 
 
                    byte[] res = Encoding.UTF8.GetBytes("OK"); 
                    ctx.Response.OutputStream.Write(res, 0, res.Length); 
                    ctx.Response.Close(); 
                } 
                catch { } 
            } 
        } 
    } 
}