using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Kênh chat Thế giới ở màn hình chính (WebSocket /v1/chat — Server/worker/src/do/chatDO.ts). User chốt 29/11/2026:
    /// ai đang mở màn hình chính đều thấy; vào là nhận 20 tin gần nhất; 1 tin / 3 giây, tối đa 100 ký tự; từ cấm thành ***.
    /// Rớt mạng thì tự nối lại (1 → 2 → 4 … 30 s); nối lại nhận lại 20 tin gần nhất.
    /// </summary>
    public sealed class NetWorldChat : IDisposable
    {
        public const int MaxChars = 100;
        public const float MinGapSeconds = 3f;

        /// <summary>Nối được (cả lần nối lại): 20 tin gần nhất, cũ trước mới sau.</summary>
        public event Action<List<ChatLine>> History;
        public event Action<ChatLine> Line;
        /// <summary>Máy chủ chê gửi nhanh quá (số giây còn phải chờ).</summary>
        public event Action<float> TooFast;

        private ServerSocket socket;
        private bool disposed;
        private float retry = 1f;

        public bool Connected => socket != null && socket.IsOpen;

        public NetWorldChat() => Connect();

        private void Connect()
        {
            socket?.Dispose();
            socket = new ServerSocket();
            socket.Opened += () => retry = 1f;
            socket.Message += OnMessage;
            socket.Closed += OnClosed;
            socket.Open("/v1/chat");
        }

        private void OnClosed(int code, string reason)
        {
            if (disposed) return;
            float wait = retry;
            retry = Mathf.Min(30f, retry * 2f);
            OnlineRunner.After(wait, () => { if (!disposed) Connect(); });
        }

        private void OnMessage(string text)
        {
            var m = NetJson.Parse(text);
            if (m == null) return;
            switch ((string)m["t"])
            {
                case "history":
                {
                    var list = new List<ChatLine>();
                    if (m["lines"] is JArray a) foreach (var l in a) list.Add(Read(l));
                    History?.Invoke(list);
                    return;
                }
                case "chat":
                    Line?.Invoke(Read(m["line"]));
                    return;
                case "chatError":
                    if ((string)m["error"] == "tooFast") TooFast?.Invoke(NetJson.Int(m["waitMs"]) / 1000f);
                    return;
            }
        }

        private static ChatLine Read(JToken t) => new ChatLine
        {
            whoId = (string)t?["whoId"], who = (string)t?["who"], text = (string)t?["text"], system = false,
        };

        /// <summary>Gửi một tin. false = chưa nối được kênh (tin không đi).</summary>
        public bool Send(string text)
        {
            if (!Connected) return false;
            socket.Send(new { t = "chat", text });
            return true;
        }

        public void Dispose()
        {
            disposed = true;
            socket?.Dispose();
            socket = null;
        }
    }
}
