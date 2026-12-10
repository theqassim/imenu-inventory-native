using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using IMenu.Inventory.Core;

namespace IMenu.Inventory.App
{
    /// <summary>
    /// The laptop side of the phone sync, exactly as the protocol note describes it:
    /// a UDP responder on 41235 for discovery, a plain-socket HTTP listener on 41235 for
    /// /api/inventory/ping and /api/inventory/stocktake, and a Bluetooth SPP serial reader
    /// for when there is no network.
    /// </summary>
    public class SyncServer
    {
        public const string AppTag = "imenu-inventory";
        public const int Port = 41235;
        private const string DiscoverRequest = "INV_DISCOVER";

        private UdpClient _udp;
        private TcpListener _tcp;
        private Thread _udpThread, _tcpThread, _btThread;
        private volatile bool _running;
        private SerialPort _bt;

        public string DisplayName { get; set; } = "LAB-PC";
        public string PairKey { get; set; } = "";
        public string BtComPort { get; set; } = "";
        public bool IsRunning => _running;
        public string LastError { get; private set; } = "";
        public Action<string> Log { get; set; }

        /// <summary>Called on a background thread for every accepted document.</summary>
        public Func<SyncPayload, string, SyncReply> Handler { get; set; }
        public Func<ShiftDay, string, SyncReply> ShiftHandler { get; set; }

        public void Start()
        {
            if (_running) return;
            _running = true;
            try
            {
                _udp = new UdpClient();
                _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _udp.EnableBroadcast = true;
                _udp.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
                _udpThread = new Thread(UdpLoop) { IsBackground = true, Name = "inv-udp" };
                _udpThread.Start();
            }
            catch (Exception ex) { LastError = "UDP: " + ex.Message; }

            try
            {
                _tcp = new TcpListener(IPAddress.Any, Port);
                _tcp.Start();
                _tcpThread = new Thread(TcpLoop) { IsBackground = true, Name = "inv-tcp" };
                _tcpThread.Start();
            }
            catch (Exception ex) { LastError = "TCP: " + ex.Message; }

            StartBluetooth();
        }

        public void Stop()
        {
            _running = false;
            try { if (_udp != null) _udp.Close(); } catch { }
            try { if (_tcp != null) _tcp.Stop(); } catch { }
            try { if (_bt != null && _bt.IsOpen) _bt.Close(); } catch { }
            _udp = null; _tcp = null;
        }

        /* ---------------- discovery ---------------- */
        private void UdpLoop()
        {
            while (_running)
            {
                try
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var data = _udp.Receive(ref from);
                    var text = Encoding.ASCII.GetString(data).Trim();
                    if (text != DiscoverRequest) continue;
                    var reply = Encoding.ASCII.GetBytes("INV_HERE|" + Port + "|" + DisplayName);
                    _udp.Send(reply, reply.Length, from);   // reply to the sender only
                    Log?.Invoke("discovery from " + from);
                }
                catch (Exception)
                {
                    if (!_running) return;
                    Thread.Sleep(200);
                }
            }
        }

        /* ---------------- http over a plain socket ---------------- */
        private void TcpLoop()
        {
            while (_running)
            {
                try
                {
                    var client = _tcp.AcceptTcpClient();
                    var t = new Thread(() => HandleClient(client)) { IsBackground = true };
                    t.Start();
                }
                catch (Exception)
                {
                    if (!_running) return;
                    Thread.Sleep(200);
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            try
            {
                client.ReceiveTimeout = 15000;
                client.SendTimeout = 15000;
                using (client)
                using (var ns = client.GetStream())
                {
                    var header = ReadHeader(ns);
                    if (header == null) return;
                    var lines = header.Split(new[] { "\r\n" }, StringSplitOptions.None);
                    var requestLine = lines.Length > 0 ? lines[0] : "";
                    var parts = requestLine.Split(' ');
                    if (parts.Length < 2) { Write(ns, 400, "{\"ok\":false,\"error\":\"bad request\"}"); return; }
                    var method = parts[0];
                    var path = parts[1];
                    var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 1; i < lines.Length; i++)
                    {
                        var idx = lines[i].IndexOf(':');
                        if (idx > 0) headers[lines[i].Substring(0, idx).Trim()] = lines[i].Substring(idx + 1).Trim();
                    }

                    if (method == "GET" && path.StartsWith("/api/inventory/ping"))
                    {
                        var body = "{\"app\":\"" + AppTag + "\",\"name\":" + Json(DisplayName) + ",\"schema\":1}";
                        Write(ns, 200, body);
                        return;
                    }

                    if (method == "POST" && path.StartsWith("/api/inventory/stocktake"))
                    {
                        if (!string.IsNullOrEmpty(PairKey))
                        {
                            string key;
                            headers.TryGetValue("X-Pair-Key", out key);
                            if (key != PairKey)
                            {
                                Write(ns, 401, "{\"ok\":false,\"error\":\"pair_key\"}");
                                return;
                            }
                        }
                        int len = 0;
                        string cl;
                        if (headers.TryGetValue("Content-Length", out cl)) int.TryParse(cl, out len);
                        var body = ReadBody(ns, len);
                        SyncReply reply;
                        try
                        {
                            var payload = SyncPayload.Parse(body);
                            if (payload.Type != "inventory.daily_stocktake" && !string.IsNullOrEmpty(payload.Type))
                            {
                                Write(ns, 400, "{\"ok\":false,\"error\":\"نوع غير معروف\"}");
                                return;
                            }
                            reply = Handler != null ? Handler(payload, "wifi") : new SyncReply { Ok = false, Error = "no handler" };
                        }
                        catch (Exception ex)
                        {
                            Write(ns, 400, "{\"ok\":false,\"error\":" + Json("مش قادر أقرا الجرد: " + ex.Message) + "}");
                            return;
                        }
                        Write(ns, reply.Status, reply.ToJson());
                        Log?.Invoke("stocktake " + reply.DayKey + (reply.Duplicate ? " (duplicate)" : " stored"));
                        return;
                    }

                    if (method == "POST" && path.StartsWith("/api/inventory/shift"))
                    {
                        if (!string.IsNullOrEmpty(PairKey))
                        {
                            string k2;
                            headers.TryGetValue("X-Pair-Key", out k2);
                            if (k2 != PairKey) { Write(ns, 401, "{\"ok\":false,\"error\":\"pair_key\"}"); return; }
                        }
                        int len2 = 0; string cl2;
                        if (headers.TryGetValue("Content-Length", out cl2)) int.TryParse(cl2, out len2);
                        var body2 = ReadBody(ns, len2);
                        SyncReply r2;
                        try
                        {
                            var shift = ShiftStore.Parse(body2);
                            r2 = ShiftHandler != null ? ShiftHandler(shift, "wifi") : new SyncReply { Ok = false, Error = "no handler" };
                        }
                        catch (Exception ex)
                        {
                            Write(ns, 400, "{\"ok\":false,\"error\":" + Json("مش قادر أقرا الوردية: " + ex.Message) + "}");
                            return;
                        }
                        Write(ns, r2.Status, r2.ToJson().Replace("\"day_key\"", "\"shift_id\""));
                        Log?.Invoke("shift " + r2.DayKey + (r2.Duplicate ? " (duplicate)" : " stored"));
                        return;
                    }

                    Write(ns, 404, "{\"ok\":false,\"error\":\"not found\"}");
                }
            }
            catch (Exception ex)
            {
                Log?.Invoke("http error: " + ex.Message);
            }
        }

        private static string ReadHeader(Stream ns)
        {
            var sb = new StringBuilder();
            var buf = new byte[1];
            while (sb.Length < 16384)
            {
                int n = ns.Read(buf, 0, 1);
                if (n <= 0) return sb.Length > 0 ? sb.ToString() : null;
                sb.Append((char)buf[0]);
                if (sb.Length >= 4 && sb[sb.Length - 4] == '\r' && sb[sb.Length - 3] == '\n' && sb[sb.Length - 2] == '\r' && sb[sb.Length - 1] == '\n')
                    return sb.ToString();
            }
            return null;
        }

        private static string ReadBody(Stream ns, int length)
        {
            if (length <= 0) return "{}";
            var buf = new byte[length];
            int read = 0;
            while (read < length)
            {
                int n = ns.Read(buf, read, length - read);
                if (n <= 0) break;
                read += n;
            }
            return Encoding.UTF8.GetString(buf, 0, read);
        }

        private static void Write(Stream ns, int status, string json)
        {
            var body = Encoding.UTF8.GetBytes(json);
            var head = "HTTP/1.1 " + status + " " + (status == 200 ? "OK" : status == 401 ? "Unauthorized" : status == 404 ? "Not Found" : "Bad Request") + "\r\n" +
                       "Content-Type: application/json; charset=utf-8\r\n" +
                       "Content-Length: " + body.Length + "\r\n" +
                       "Connection: close\r\n\r\n";
            var hb = Encoding.ASCII.GetBytes(head);
            ns.Write(hb, 0, hb.Length);
            ns.Write(body, 0, body.Length);
            ns.Flush();
        }

        private static readonly System.Text.Json.JsonSerializerOptions Utf8 =
            new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private static string Json(string s)
        {
            return System.Text.Json.JsonSerializer.Serialize(s ?? "", Utf8);
        }

        /* ---------------- bluetooth (SPP over a paired COM port) ---------------- */
        private void StartBluetooth()
        {
            if (string.IsNullOrWhiteSpace(BtComPort)) return;
            _btThread = new Thread(BtLoop) { IsBackground = true, Name = "inv-bt" };
            _btThread.Start();
        }

        private void BtLoop()
        {
            while (_running)
            {
                try
                {
                    using (var port = new SerialPort(BtComPort, 9600, Parity.None, 8, StopBits.One))
                    {
                        port.Open();
                        Log?.Invoke("bluetooth listening on " + BtComPort);
                        while (_running && port.IsOpen)
                        {
                            var lenBytes = ReadExact(port.BaseStream, 4);
                            if (lenBytes == null) break;
                            int len = (lenBytes[0] << 24) | (lenBytes[1] << 16) | (lenBytes[2] << 8) | lenBytes[3];
                            if (len <= 0 || len > 8 * 1024 * 1024) break;
                            var body = ReadExact(port.BaseStream, len);
                            if (body == null) break;
                            var json = Encoding.UTF8.GetString(body);
                            SyncReply reply;
                            try
                            {
                                var payload = SyncPayload.Parse(json);
                                reply = Handler != null ? Handler(payload, "bluetooth") : new SyncReply { Ok = false, Error = "no handler" };
                            }
                            catch (Exception ex)
                            {
                                reply = new SyncReply { Ok = false, Error = "مش قادر أقرا الجرد: " + ex.Message };
                            }
                            var outBytes = Encoding.UTF8.GetBytes(reply.ToJson());
                            var frame = new byte[4 + outBytes.Length];
                            frame[0] = (byte)((outBytes.Length >> 24) & 0xFF);
                            frame[1] = (byte)((outBytes.Length >> 16) & 0xFF);
                            frame[2] = (byte)((outBytes.Length >> 8) & 0xFF);
                            frame[3] = (byte)(outBytes.Length & 0xFF);
                            Buffer.BlockCopy(outBytes, 0, frame, 4, outBytes.Length);
                            port.BaseStream.Write(frame, 0, frame.Length);
                            port.BaseStream.Flush();
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log?.Invoke("bluetooth: " + ex.Message);
                    Thread.Sleep(5000);
                }
            }
        }

        private static byte[] ReadExact(Stream s, int count)
        {
            var buf = new byte[count];
            int read = 0;
            while (read < count)
            {
                int n = s.Read(buf, read, count - read);
                if (n <= 0) return null;
                read += n;
            }
            return buf;
        }
    }
}
