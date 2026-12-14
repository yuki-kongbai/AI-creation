using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Dafeiyu;

static class SelfTest
{
    public static int Run()
    {
        var log = new List<string>(); int failures = 0;
        void Test(string name, Action action)
        { try { action(); log.Add("PASS " + name); } catch (Exception e) { failures++; log.Add("FAIL " + name + ": " + e.Message); } }
        string dir = Path.Combine(Path.GetTempPath(), "DafeiyuTests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Test("聊天内容写入后关闭数据库，重新打开仍可读取中文、引号与换行", () =>
            {
                var expected = new Message("user", "你好，大肥鱼\n今天吃 '鱼' 吗？ 🐟");
                using (var store = new Store(dir)) store.Add(expected);
                using var reopened = new Store(dir); Assert(reopened.ReadAll().Single() == expected);
                reopened.Clear(); Assert(reopened.ReadAll().Count == 0);
            });
            Test("设置重启恢复，密钥以加密形式存储并能解密", () =>
            {
                using var store = new Store(dir);
                var settings = new Settings { Model = "test-model", Proactive = false, PetScale = 1.5 }; settings.SetKey("dummy-test-key"); store.SaveSettings(settings);
                var restored = store.LoadSettings(); Assert(restored.Model == "test-model" && !restored.Proactive && restored.GetKey() == "dummy-test-key" && restored.PetScale == 1.5);
                Assert(!File.ReadAllText(Path.Combine(dir, "settings.json")).Contains("dummy-test-key"));
            });
            Test("API 地址规范化，拒绝无效地址及不安全远程 HTTP", () =>
            {
                Assert(ChatClient.Endpoint("https://example.com/v1/").AbsoluteUri == "https://example.com/v1/chat/completions");
                Assert(ChatClient.Endpoint("https://example.com/v1/chat/completions").AbsoluteUri == "https://example.com/v1/chat/completions");
                foreach (string value in new[] { "file:///etc/passwd", "broken", "http://example.com/v1", "https://example.com/v1?key=secret" })
                { bool rejected = false; try { ChatClient.Endpoint(value); } catch (ArgumentException) { rejected = true; } Assert(rejected); }
            });
            Test("真实 HTTP 连接解析流式回复、忽略 usage 帧并发送对话", () => HttpTest(true).GetAwaiter().GetResult());
            Test("真实 HTTP 连接兼容非流式 JSON 回复", () => HttpTest(false).GetAwaiter().GetResult());
            Test("已取消请求不会继续等待模型", () =>
            {
                using var cts = new CancellationTokenSource(); cts.Cancel(); bool canceled = false;
                try { new ChatClient().Reply(new Settings { BaseUrl = "http://127.0.0.1:1/v1", Model = "test" }, Array.Empty<Message>(), _ => { }, cts.Token).GetAwaiter().GetResult(); }
                catch (OperationCanceledException) { canceled = true; } Assert(canceled);
            });
            Test("本地指令支持六种动作，不误执行否定句或普通聊天", () =>
            {
                foreach (string text in new[] { "过来", "坐下", "站起来", "别动", "自由活动", "戴好盆", "/坐下", "大肥鱼，坐下！" }) Assert(PetCommands.TryParse(text, out _));
                foreach (string text in new[] { "不要坐下", "你为什么要坐下", "我想戴好盆再出门", "坐下然后删文件", "", "今天心情怎么样" }) Assert(!PetCommands.TryParse(text, out _));
            });
            Test("过来指令在聊天打开时仍能走到目标，随后停住", () =>
            {
                var motion = new PetMotion(); motion.Command(PetInstruction.ComeHere, 180); double x = 40;
                x = motion.Step(.05, x, 0, 400, true, false, false, 0, false, interactionPause: true); Assert(x == 40);
                for (int i = 0; i < 360; i++) x = motion.Step(1d / 60, x, 0, 400, true, false, false, 0, false);
                Assert(Math.Abs(x - 180) < 3 && motion.Mode == PetMode.Stay);
                double previous = x; for (int i = 0; i < 60; i++) x = motion.Step(1d / 60, x, 0, 400, false, false, false, 0, false);
                Assert(Math.Abs(x - previous) < .01);
            });
            Test("坐下平滑过渡、站起恢复，别动阻止位移", () =>
            {
                var motion = new PetMotion(); motion.Command(PetInstruction.Sit); double x = 40;
                for (int i = 0; i < 120; i++) x = motion.Step(1d / 60, x, 0, 400, false, false, false, 0, false);
                Assert(Math.Abs(motion.Sit.Value - 1) < .01 && x == 40);
                motion.Command(PetInstruction.Stand);
                for (int i = 0; i < 120; i++) x = motion.Step(1d / 60, x, 0, 400, false, false, false, 0, false);
                Assert(Math.Abs(motion.Sit.Value) < .01);
                motion.Command(PetInstruction.ComeHere, 300); x = motion.Step(.05, x, 0, 400, false, false, false, 0, false);
                motion.Command(PetInstruction.Stay); double stopped = x;
                for (int i = 0; i < 60; i++) x = motion.Step(1d / 60, x, 0, 400, false, false, false, 0, false);
                Assert(x == stopped);
            });
            Test("盆下落后发生回弹，最终停在桌面且没有越界", () =>
            {
                var prop = new FallingProp { X = 50, Y = 0 }; prop.Release(350, 0); bool bounced = false;
                for (int i = 0; i < 600; i++)
                {
                    prop.Step(1d / 60, 0, 300, 400); bounced |= prop.Vy < -10;
                    Assert(double.IsFinite(prop.X) && double.IsFinite(prop.Y) && prop.Y <= 400 && prop.X >= 0 && prop.X <= 300);
                }
                Assert(bounced && prop.Resting && Math.Abs(prop.Y - 400) < .01 && Math.Abs(prop.Angle) < .1);
            });
            Test("点击与落地形变先产生反馈再自然收敛，不残留缩放", () =>
            {
                var motion = new PetMotion(); motion.Touch(); motion.Squash.Step(.04); Assert(motion.Squash.Value < -.01);
                for (int i = 0; i < 240; i++) motion.Step(1d / 60, 100, 0, 400, true, false, false, 0, false);
                Assert(Math.Abs(motion.Squash.Value) < .001);
                motion.Land(); motion.Squash.Step(.04); Assert(motion.Squash.Value < -.02);
                for (int i = 0; i < 240; i++) motion.Step(1d / 60, 100, 0, 400, true, false, false, 0, false);
                Assert(Math.Abs(motion.Squash.Value) < .001 && Math.Abs(motion.Pot.Value) < .1);
            });
            Test("去除白底时保留封闭轮廓内的白色围裙材质", () =>
            {
                byte[] data = Enumerable.Repeat((byte)255, 16 * 16 * 4).ToArray();
                for (int y = 4; y <= 11; y++) for (int x = 4; x <= 11; x++) if (x == 4 || x == 11 || y == 4 || y == 11)
                { int p = (y * 16 + x) * 4; data[p] = data[p + 1] = data[p + 2] = 0; }
                var image = System.Windows.Media.Imaging.BitmapSource.Create(16, 16, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, data, 64);
                var png = new System.Windows.Media.Imaging.PngBitmapEncoder(); png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
                string path = Path.Combine(dir, "white-cloth.png"); using (var file = File.Create(path)) png.Save(file);
                var transparent = SpriteAtlas.Load(path, white: true); var actual = new byte[data.Length]; transparent.CopyPixels(actual, 64, 0);
                Assert(actual[3] == 0 && actual[(8 * 16 + 8) * 4 + 3] == 255 && actual[(8 * 16 + 8) * 4] == 255);
            });
        }
        finally
        {
            if (Directory.Exists(dir)) foreach (var file in Directory.GetFiles(dir)) File.Delete(file);
            if (Directory.Exists(dir)) Directory.Delete(dir);
        }
        log.Add($"RESULT {log.Count - failures} passed, {failures} failed");
        File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "self-test-results.txt"), log); foreach (string line in log) Console.WriteLine(line);
        return failures == 0 ? 0 : 1;
    }
    static void Assert(bool condition) { if (!condition) throw new Exception("行为断言失败"); }
    static async Task HttpTest(bool streaming)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var server = Task.Run(async () =>
        {
            using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
            using var stream = connection.GetStream();
            var headerBytes = new List<byte>(); byte[] one = new byte[1];
            while (await stream.ReadAsync(one, timeout.Token) > 0)
            {
                headerBytes.Add(one[0]);
                if (headerBytes.Count >= 4 && Encoding.ASCII.GetString(headerBytes.TakeLast(4).ToArray()) == "\r\n\r\n") break;
            }
            string headers = Encoding.ASCII.GetString(headerBytes.ToArray()); Assert(headers.StartsWith("POST /v1/chat/completions HTTP/1.1"));
            int length = int.Parse(headers.Split("\r\n").First(x => x.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)).Split(':')[1].Trim());
            byte[] request = new byte[length]; await stream.ReadExactlyAsync(request, timeout.Token);
            using var json = System.Text.Json.JsonDocument.Parse(request);
            Assert(json.RootElement.GetProperty("messages")[1].GetProperty("content").GetString() == "你好");
            string body = streaming ? "data: {\"choices\":[{\"delta\":{\"content\":\"你好，\"}}]}\n\ndata: {\"choices\":[],\"usage\":{}}\n\ndata: {\"choices\":[{\"delta\":{\"content\":\"我在呢。\"}}]}\n\ndata: [DONE]\n\n" : "{\"choices\":[{\"message\":{\"content\":\"你好，我在呢。\"}}]}";
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            string responseHeader = $"HTTP/1.1 200 OK\r\nContent-Type: {(streaming ? "text/event-stream" : "application/json")}\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(responseHeader), timeout.Token); await stream.WriteAsync(bytes, timeout.Token);
        }, timeout.Token);
        try
        {
            string displayed = "";
            var answer = await new ChatClient().Reply(new Settings { BaseUrl = $"http://127.0.0.1:{port}/v1", Model = "fixture" }, new[] { new Message("user", "你好") }, value => displayed = value, timeout.Token);
            Assert(answer == "你好，我在呢。" && displayed == answer); await server;
        }
        finally { listener.Stop(); }
    }
}
