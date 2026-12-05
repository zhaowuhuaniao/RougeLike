#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using Rougelike.Core.Diagnostics;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;
using Rougelike.Core.Platform;

namespace Rougelike.Core.Unity.Diagnostics
{
    /// <summary>
    /// 仅监听回环地址的调试端点，供工具与 Agent 使用，代替点击窗口。
    /// 端点：GET /state、POST /action、GET /shot、POST /quit、GET /pid、GET /。
    /// 请求在后台线程上应答；任何涉及游戏的操作都通过 Pump() 编组到
    /// 主线程，宿主每帧调用一次 Pump()。
    /// 上面的 #if 会把本类排除在发行构建之外。
    /// </summary>
    public sealed class DebugHttpServer : IDisposable
    {
        private const int FirstPort = 8787;
        private const int LastPort = 8836;

        private readonly IDebugSurface _surface;
        private readonly IPlatform _platform;
        private readonly int _desiredPort;
        private readonly ConcurrentQueue<Call> _calls = new ConcurrentQueue<Call>();

        private HttpListener _listener;
        private Thread _thread;
        private volatile bool _running;

        public DebugHttpServer(IDebugSurface surface, IPlatform platform, int port = 0)
        {
            _surface = surface ?? throw new ArgumentNullException(nameof(surface));
            _platform = platform ?? throw new ArgumentNullException(nameof(platform));
            _desiredPort = port;
        }

        public int Port { get; private set; }
        public string Endpoint => $"http://127.0.0.1:{Port}/";
        public bool IsRunning => _running;
        public string LastError { get; private set; }

        public bool Start()
        {
            if (_running) return true;

            var explicitPort = _desiredPort;
            if (explicitPort <= 0 &&
                int.TryParse(Environment.GetEnvironmentVariable("PROJECT01_DEBUG_PORT"), out var fromEnvironment) &&
                fromEnvironment > 0)
            {
                explicitPort = fromEnvironment;
            }

            var candidates = explicitPort > 0 ? new[] { explicitPort } : BuildRange();
            foreach (var port in candidates)
            {
                var listener = new HttpListener();
                listener.Prefixes.Add($"http://127.0.0.1:{port}/");
                try
                {
                    listener.Start();
                }
                catch (Exception ex)
                {
                    LastError = $"port {port}: {ex.Message}";
                    try { listener.Close(); } catch { /* 已经关闭 */ }
                    continue;
                }

                _listener = listener;
                Port = port;
                _running = true;
                _thread = new Thread(AcceptLoop) { IsBackground = true, Name = "Rougelike.DebugHttpServer" };
                _thread.Start();
                LastError = null;
                return true;
            }

            return false;
        }

        public void Stop()
        {
            _running = false;
            try { _listener?.Stop(); } catch { /* 正在关闭 */ }
            try { _listener?.Close(); } catch { /* 正在关闭 */ }
            _listener = null;
        }

        /// <summary>在主线程上排空排队的调试调用。每帧调用一次。</summary>
        public void Pump()
        {
            while (_calls.TryDequeue(out var call))
                call.Execute();
        }

        private static int[] BuildRange()
        {
            var ports = new int[LastPort - FirstPort + 1];
            for (var i = 0; i < ports.Length; i++) ports[i] = FirstPort + i;
            return ports;
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                HttpListenerContext context;
                try
                {
                    context = _listener.GetContext();
                }
                catch
                {
                    if (!_running) return;
                    continue;
                }

                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        Handle(context);
                    }
                    catch (Exception ex)
                    {
                        TryWrite(context, 500, "application/json",
                            J.Stringify(new JsonObject { ["error"] = ex.Message }));
                    }
                });
            }
        }

        private void Handle(HttpListenerContext context)
        {
            var request = context.Request;
            var remote = request.RemoteEndPoint?.Address;
            if (remote == null || !IPAddress.IsLoopback(remote))
            {
                TryWrite(context, 403, "text/plain", "loopback clients only");
                return;
            }

            // 浏览器页面永远不是合法客户端；拒绝任何携带 Origin 头的请求。
            if (request.Headers["Origin"] != null)
            {
                TryWrite(context, 403, "text/plain", "browser clients are not allowed");
                return;
            }

            var path = (request.Url?.AbsolutePath ?? "/").TrimEnd('/').ToLowerInvariant();
            if (path.Length == 0) path = "/";

            switch (path)
            {
                case "/":
                    TryWrite(context, 200, "application/json", Describe());
                    break;

                case "/pid":
                    TryWrite(context, 200, "application/json",
                        J.Stringify(new JsonObject { ["pid"] = CurrentPid(), ["endpoint"] = Endpoint }));
                    break;

                case "/state":
                    TryWrite(context, 200, "application/json", OnMainThread(() => _surface.GetStateJson(), 15000));
                    break;

                case "/action":
                    HandleAction(context);
                    break;

                case "/shot":
                    HandleShot(context);
                    break;

                case "/quit":
                    TryWrite(context, 200, "application/json", "{\"ok\":true,\"quitting\":true}");
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try { OnMainThread<object>(() => { _platform.Quit(0); return null; }, 5000); }
                        catch { /* 进程即将退出 */ }
                    });
                    break;

                default:
                    TryWrite(context, 404, "application/json",
                        J.Stringify(new JsonObject { ["error"] = "unknown endpoint", ["path"] = path }));
                    break;
            }
        }

        private void HandleAction(HttpListenerContext context)
        {
            if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                TryWrite(context, 405, "text/plain", "POST required");
                return;
            }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                body = reader.ReadToEnd();

            JsonObject payload;
            try
            {
                payload = string.IsNullOrWhiteSpace(body) ? new JsonObject() : Json.Json.ParseObject(body);
            }
            catch (Exception ex)
            {
                TryWrite(context, 400, "application/json",
                    J.Stringify(new JsonObject { ["error"] = $"invalid JSON: {ex.Message}" }));
                return;
            }

            var action = payload.GetString("action");
            if (string.IsNullOrEmpty(action))
            {
                TryWrite(context, 400, "application/json",
                    J.Stringify(new JsonObject { ["error"] = "missing 'action'" }));
                return;
            }

            var args = payload.GetObject("args") ?? new JsonObject();
            var result = OnMainThread(() => _surface.ExecuteAction(action, args), 30000);
            TryWrite(context, 200, "application/json", result);
        }

        private void HandleShot(HttpListenerContext context)
        {
            var query = context.Request.QueryString;
            var width = int.TryParse(query["width"], out var w) ? w : 960;
            var height = int.TryParse(query["height"], out var h) ? h : 720;
            var png = OnMainThread(() => _surface.CapturePng(width, height), 30000);
            if (png == null || png.Length == 0)
            {
                TryWrite(context, 500, "application/json", "{\"error\":\"screenshot failed\"}");
                return;
            }

            context.Response.StatusCode = 200;
            context.Response.ContentType = "image/png";
            context.Response.ContentLength64 = png.Length;
            context.Response.OutputStream.Write(png, 0, png.Length);
            context.Response.OutputStream.Close();
        }

        private T OnMainThread<T>(Func<T> func, int timeoutMs)
        {
            var call = new Call(() => func());
            _calls.Enqueue(call);
            if (!call.Done.Wait(timeoutMs))
                throw new TimeoutException($"debug call timed out after {timeoutMs} ms (is Pump() being called?)");
            if (call.Error != null) throw call.Error;
            return (T)call.Result;
        }

        private string Describe()
        {
            JsonObject info;
            try
            {
                info = Json.Json.ParseObject(_platform.Describe());
            }
            catch
            {
                info = new JsonObject();
            }
            info["endpoint"] = Endpoint;
            info["routes"] = new JsonArray { "/state", "/action", "/shot", "/quit", "/pid" };
            return J.Stringify(info);
        }

        private static int CurrentPid() => System.Diagnostics.Process.GetCurrentProcess().Id;

        private static void TryWrite(HttpListenerContext context, int status, string contentType, string body)
        {
            try
            {
                var bytes = Encoding.UTF8.GetBytes(body ?? string.Empty);
                context.Response.StatusCode = status;
                context.Response.ContentType = contentType + "; charset=utf-8";
                context.Response.ContentLength64 = bytes.Length;
                context.Response.OutputStream.Write(bytes, 0, bytes.Length);
                context.Response.OutputStream.Close();
            }
            catch
            {
                // 客户端已断开，无事可做。
            }
        }

        public void Dispose() => Stop();

        private sealed class Call
        {
            private readonly Func<object> _func;
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public object Result;
            public Exception Error;

            public Call(Func<object> func) { _func = func; }

            public void Execute()
            {
                try { Result = _func(); }
                catch (Exception ex) { Error = ex; }
                finally { Done.Set(); }
            }
        }
    }
}
#endif
