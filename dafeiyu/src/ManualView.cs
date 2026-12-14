using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Dafeiyu;

static class ManualView
{
    public static UIElement Create(Action fillDeepSeek)
    {
        var body = new StackPanel { Margin = new Thickness(22, 18, 22, 22) };
        Section(body, "先认识大肥鱼", "平时只有桌宠，不会自动打开聊天或设置。单击一下会冒出一句台词，约 5 秒后消失；双击打开聊天，关闭聊天会收起窗口。右键桌宠或托盘图标可以打开菜单。");
        Section(body, "触摸与动作", "摘盆：按住盆拖动，松手后它会落下。戴盆：拖回头顶附近，或从右键菜单选“戴好盆”。\n摸头：摘盆后，按住头顶轻轻来回移动。戳脸、碰身体会有轻微回弹；拖动身体可以提起，松手后落地。\n行为指令：过来、坐下、站起来、别动、自由活动、戴好盆。可以在聊天框输入完整指令，也可以点击快捷按钮，不需要接入 AI。");
        Section(body, "调节大小", "打开“设置 → 桌宠设置”，拖动“桌宠大小”滑块可在 50%–200% 之间实时预览。角色和盆一起缩放，气泡文字保持清晰。点击“保存设置”保留大小，取消会恢复；“恢复 100%”回到默认尺寸。");
        Section(body, "接入 AI，需要准备什么？", "准备服务商提供的三项信息：API 地址、API 密钥、模型名称。本程序使用 OpenAI 兼容的文字聊天接口。先在服务商平台创建 API 密钥，再到“模型连接”填写；使用你自己的密钥，不要把它发到聊天记录里。");
        Section(body, "以 DeepSeek 为例", "1. 打开 DeepSeek 开放平台，登录后进入 API keys（API 密钥）页面，创建并复制密钥。\n2. 在“模型连接”填写以下示例；密钥栏粘贴你刚创建的密钥。\n\nAPI 地址：https://api.deepseek.com\n模型名称：deepseek-flash\n\n3. 点击“测试连接”。成功后点击“保存设置”，再打开聊天发送“你好”。\n4. 模型名称以官方当前列表和你的账号权限为准；也可使用其他提供 OpenAI 兼容接口的服务。");
        body.Children.Add(Ui.Button("填写 DeepSeek 示例", fillDeepSeek));
        body.Children.Add(Link("打开 DeepSeek 开放平台", "https://platform.deepseek.com"));
        body.Children.Add(Link("查看 DeepSeek 官方接入文档", "https://api-docs.deepseek.com/"));
        Section(body, "其他服务怎么填？", "从服务商的接入文档复制 API 地址和模型名称。地址可以是基础路径（例如 https://api.example.com/v1），也可以是完整的 /chat/completions 路径；程序会处理聊天路径。远程接口使用 HTTPS，本机接口可使用 HTTP。填写完成后先测试，再保存。");
        Section(body, "连不上时怎么排查？", "401：检查密钥是否复制完整、是否属于当前服务商。\n402：检查服务商账户的 API 余额。\n404：检查 API 地址与模型名称。\n429：请求太频繁，稍后重试。\n500 / 503：服务商暂时异常或繁忙，稍后重试。\n网络连接失败：检查接口域名、网络或代理；确认填写的是服务商提供的 API 接口地址。\n测试成功但无法聊天：确认点过“保存设置”，并检查模型是否支持文字聊天。");
        Section(body, "聊天记录与退出", "记录保存在这台电脑，重启后可以继续聊。发送消息时会把近期对话交给你配置的模型服务。密钥通过 Windows 当前用户加密保存。聊天窗口里的“清空记录”会删除本机记录。\n关闭聊天窗口会收起聊天；彻底退出请使用托盘菜单“退出”。隐藏后可双击托盘图标找回桌宠。卸载保留本机聊天数据。");
        body.Children.Add(Ui.Text("DeepSeek 接入示例核对于 2026-12-10；最新参数请查看官方文档。", 12, Ui.Muted));
        return new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }
    static void Section(StackPanel body, string heading, string text)
    {
        body.Children.Add(new TextBlock { Text = heading, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Ui.Blue, Margin = new Thickness(0, 14, 0, 8) });
        var paragraph = Ui.Text(text); paragraph.LineHeight = 24; paragraph.Margin = new Thickness(0, 0, 0, 12); body.Children.Add(paragraph);
    }
    static TextBlock Link(string title, string url)
    {
        var text = new TextBlock { Margin = new Thickness(0, 12, 0, 0), FontSize = 14 };
        var link = new Hyperlink(new Run(title)) { NavigateUri = new Uri(url), Foreground = Ui.Blue };
        link.RequestNavigate += (_, e) =>
        {
            try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
            catch (Exception) { MessageBox.Show("暂时无法打开浏览器，请手动访问：\n" + e.Uri.AbsoluteUri, "大肥鱼 · 使用说明"); }
            e.Handled = true;
        };
        text.Inlines.Add(link); return text;
    }
}
