using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Dafeiyu;

public sealed class ChatClient
{
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(3) };
    const string Personality = "你是桌宠「大肥鱼」，蓝色长发、穿女仆装、头顶一口锅的Q版小伙伴。性格呆萌可爱、温柔，有一点小迷糊。用自然简短的中文聊天，通常1到3句话；用户需要详细解释时可以展开。偶尔卖萌即可，不要堆叠颜文字或语气词。不编造用户经历，不声称能看到屏幕、执行操作或已完成提醒；你只提供文字聊天陪伴。";
    public static Uri Endpoint(string address)
    {
        if (!Uri.TryCreate(address.Trim().TrimEnd('/'), UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
            throw new ArgumentException("请填写有效的 HTTP 或 HTTPS API 地址。");
        if (uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0)
            throw new ArgumentException("API 地址不能包含账号、查询参数或片段。");
        if (uri.Scheme == "http" && !uri.IsLoopback) throw new ArgumentException("远程 API 请使用 HTTPS，本机服务可使用 HTTP。");
        return new Uri(uri.AbsoluteUri.TrimEnd('/').EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase) ? uri.AbsoluteUri : uri.AbsoluteUri.TrimEnd('/') + "/chat/completions");
    }
    public async Task<string> Reply(Settings settings, IReadOnlyList<Message> history, Action<string> changed, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(settings.Model)) throw new ArgumentException("先在设置中填写模型名称。 ");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(3)); token = deadline.Token;
        var messages = new[] { new Message("system", Personality) }.Concat(history.TakeLast(40)).Select(x => new { role = x.Role, content = x.Content });
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint(settings.BaseUrl));
        var key = settings.GetKey();
        if (key.Length > 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Content = new StringContent(JsonSerializer.Serialize(new { model = settings.Model.Trim(), messages, stream = true }), Encoding.UTF8, "application/json");
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        if (!response.IsSuccessStatusCode)
            throw new IOException($"模型服务返回 {(int)response.StatusCode}。" + ((int)response.StatusCode switch { 401 or 403 => "请检查密钥和访问权限。", 402 => "API 余额不足，请检查服务商账户。", 404 => "请检查 API 地址和模型名称。", 429 => "请求过多，请稍后重试。", _ => "请检查服务状态后重试。" }));
        if (response.Content.Headers.ContentType?.MediaType == "application/json")
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
            string text = json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
            if (string.IsNullOrWhiteSpace(text)) throw new IOException("模型没有返回文字，请检查模型是否支持文字聊天。");
            changed(text); return text;
        }
        using var stream = await response.Content.ReadAsStreamAsync(token);
        using var reader = new StreamReader(stream);
        var answer = new StringBuilder();
        while (await reader.ReadLineAsync(token) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
            string data = line[5..].Trim();
            if (data == "[DONE]") break;
            if (data.Length == 0) continue;
            using var json = JsonDocument.Parse(data);
            if (json.RootElement.TryGetProperty("error", out _)) throw new IOException("模型服务返回错误，请检查模型和服务状态。");
            if (!json.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0) continue;
            if (choices[0].TryGetProperty("delta", out var delta) && delta.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
            { answer.Append(content.GetString()); changed(answer.ToString()); }
        }
        if (answer.Length == 0) throw new IOException("模型没有返回文字。请确认服务支持 OpenAI 兼容的聊天接口。");
        return answer.ToString();
    }
}
