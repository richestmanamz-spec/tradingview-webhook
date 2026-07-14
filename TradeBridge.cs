using System.Collections.Concurrent; 
 
namespace NinjaTrader.NinjaScript 
{ 
    public static class TradeBridge 
    { 
        public static ConcurrentQueue<string> Queue = new ConcurrentQueue<string>(); 
        public static void Receive(string json) { Queue.Enqueue(json); } 
    } 
}