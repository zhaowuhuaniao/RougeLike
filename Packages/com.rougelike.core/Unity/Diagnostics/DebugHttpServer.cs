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

        /// <summary>
        /// 创建服务器但不监听；port 为 0 时依次尝试环境变量与默认端口段。
        /// surface 提供游戏状态/动作/截图，platform 提供退出能力。
        /// </summary>
        public DebugHttpServer(IDebugSurface surface, IPlatform platform, int port = 0)
        {
            _surface = surface ?? throw new ArgumentNullException(nameof(surface));
            _platform = platform ?? throw new ArgumentNullException(nameof(platform));
            _desiredPort = port;
        }

        /// <summary>实际监听端口；Start 成功前为 0。</summary>
        public int Port { get; private set; }
        /// <summary>写进日志与 /pid 的完整地址，始终是 127.0.0.1 加实际端口。</summary>
        public string Endpoint => $"http://127.0.0.1:{Port}/";
        /// <summary>监听线程是否处于运行状态。</summary>
        public bool IsRunning => _running;
        /// <summary>最近一次绑定失败的原因；全部端口失败时保留最后一条，便于日志定位。</summary>
        public string LastError { get; private set; }

        /// <summary>
        /// 开始监听：显式端口优先，其次读环境变量 PROJECT01_DEBUG_PORT，
        /// 都没有就按 8787..8836 逐个尝试。只绑 127.0.0.1，多个游戏实例可同时各占一个端口。
        /// 全部端口都绑定失败时返回 false，调用方决定是否继续无调试运行。
        /// </summary>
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
                // 后台线程：进程退出时不被监听线程拖住。
                _thread = new Thread(AcceptLoop) { IsBackground = true, Name = "Rougelike.DebugHttpServer" };
                _thread.Start();
                LastError = null;
                return true;
            }

            return false;
        }

        /// <summary>停止监听并释放监听器；GetContext 会因此抛错，由 AcceptLoop 正常退出。</summary>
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

        /// <summary>生成默认端口段 8787..8836（闭区间）的候选列表，供逐个尝试绑定。</summary>
        private static int[] BuildRange()
        {
            var ports = new int[LastPort - FirstPort + 1];
            for (var i = 0; i < ports.Length; i++) ports[i] = FirstPort + i;
            return ports;
        }

        /// <summary>
        /// 后台接收循环：阻塞等待下一个请求，再丢给线程池处理，避免一个慢请求卡住后续连接。
        /// Stop 时 GetContext 抛异常，这里靠 _running 区分“正常关闭”和“可继续”。
        /// </summary>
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

        /// <summary>
        /// 路由分发：先做两层准入（只允许回环地址、拒绝带 Origin 的请求），
        /// 再把 URL 规范化后按路径分派。未知路径统一 404。
        /// </summary>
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

            // 统一成小写、去掉尾部斜杠，让 /state 与 /state/ 走同一分支。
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
                    // 读游戏状态必须回主线程；15 秒足以覆盖一次卡顿，又不会让请求线程永久挂住。
                    TryWrite(context, 200, "application/json", OnMainThread(() => _surface.GetStateJson(), 15000));
                    break;

                case "/action":
                    HandleAction(context);
                    break;

                case "/shot":
                    HandleShot(context);
                    break;

                case "/quit":
                    // 先回响应再排队退出：反过来的话进程可能来不及写出 200 就被关掉。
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

        /// <summary>
        /// 处理 POST /action：校验方法，按 UTF-8 读 body，空 body 当空对象；
        /// JSON 非法或缺少 action 返回 400，其余交给主线程执行并原样回传结果。
        /// </summary>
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
                // 把解析错误回给调用方，便于工具打印出到底哪段 JSON 坏了。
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

            // args 可选；缺省给空对象，游戏侧就不用到处判 null。
            var args = payload.GetObject("args") ?? new JsonObject();
            var result = OnMainThread(() => _surface.ExecuteAction(action, args), 30000);
            TryWrite(context, 200, "application/json", result);
        }

        /// <summary>
        /// 处理 GET /shot：宽高取查询参数（缺省 960x720），在主线程离屏渲染后直接回 PNG 字节；
        /// 截图失败（线程超时或拿到空数据）返回 500。
        /// </summary>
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

        /// <summary>
        /// 把委托排进主线程队列并等待完成，从而让请求线程安全调用 Unity API。
        /// 超时说明宿主没有每帧调用 Pump()，这里抛 TimeoutException 而不是无限等。
        /// </summary>
        private T OnMainThread<T>(Func<T> func, int timeoutMs)
        {
            var call = new Call(() => func());
            _calls.Enqueue(call);
            if (!call.Done.Wait(timeoutMs))
                throw new TimeoutException($"debug call timed out after {timeoutMs} ms (is Pump() being called?)");
            if (call.Error != null) throw call.Error;
            return (T)call.Result;
        }

        /// <summary>
        /// 组装 GET / 的说明：平台描述 + 实际端点 + 路由清单。
        /// 平台描述解析失败时退化成空对象，保证这个自检入口永远能回应。
        /// </summary>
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

        /// <summary>当前进程号，供外部在重启游戏后确认连到的是新进程。</summary>
        private static int CurrentPid() => System.Diagnostics.Process.GetCurrentProcess().Id;

        /// <summary>
        /// 写响应并关闭输出流；客户端提前断开时忽略异常——此时没有可补救的动作。
        /// </summary>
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

        /// <summary>释放服务器，等价于 Stop。</summary>
        public void Dispose() => Stop();

        /// <summary>一次跨线程调用：请求线程等 Done，主线程执行并回填 Result / Error。</summary>
        private sealed class Call
        {
            // 主线程上要执行的动作
            private readonly Func<object> _func;
            /// <summary>执行完成信号；请求线程用 Wait 阻塞到这一步。</summary>
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
            /// <summary>动作返回值，由 OnMainThread 转型后交回调用方。</summary>
            public object Result;
            /// <summary>动作抛出的异常，原样带回请求线程重新抛出。</summary>
            public Exception Error;

            /// <summary>包装一个无参委托；调用方负责把它投递到主线程。</summary>
            public Call(Func<object> func) { _func = func; }

            /// <summary>
            /// 在主线程执行：异常只记录不外抛（否则会打断本帧其余调用），
            /// 无论如何都置位 Done，避免请求线程一直等到超时。
            /// </summary>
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
