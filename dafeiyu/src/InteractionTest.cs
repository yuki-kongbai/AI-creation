using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace Dafeiyu;

static class InteractionTest
{
    public static async Task<int> Run(PetWindow pet)
    {
        var log = new List<string>(); string directory = Path.Combine(AppContext.BaseDirectory, "screenshots", "final-interactions"); Directory.CreateDirectory(directory);
        Point originalCursor = PetWindow.CursorPosition(); bool passed = false;
        void Check(bool condition, string name)
        { if (!condition) throw new Exception(name); log.Add("PASS " + name); }
        void Snapshot(string name) => pet.Rig.Export(Path.Combine(directory, name + ".png"));
        try
        {
            var area = SystemParameters.WorkArea;
            var dpi = VisualTreeHelper.GetDpi(pet);
            pet.Topmost = true; pet.Left = area.Left + Math.Max(30, (area.Width - pet.Width) * .55); pet.Top = area.Bottom - pet.Height;
            pet.Motion.Command(PetInstruction.Stay); pet.Show(); pet.Activate();
            var handle = new WindowInteropHelper(pet).Handle; ShowWindow(handle, 5); SetForegroundWindow(handle); await Task.Delay(400);
            Check(!pet.BubbleVisible && !pet.ChatVisible, "启动后只显示桌宠，没有常驻气泡和聊天窗口");
            PetWindow.Capture(pet, Path.Combine(directory, "00-quiet-desktop.png"));
            Snapshot("01-standing"); await Task.Delay(180); double originalX = pet.Left, originalY = pet.Top;
            Point start = pet.Rig.PointToScreen(new Point(130, 45));
            var hit = WindowFromPoint(new NativePoint { X = (int)start.X, Y = (int)start.Y }); GetWindowThreadProcessId(hit, out uint pid);
            if (pid != (uint)Environment.ProcessId) throw new InvalidOperationException("鼠标测试目标未显示在交互桌面上，已停止点击。");
            await Click(pet.Rig.PointToScreen(new Point(95, 122))); await Task.Delay((int)GetDoubleClickTime() + 150);
            Check(pet.BubbleVisible && !pet.ChatVisible && ClickLines.All.Contains(pet.BubbleText), "真实单击只显示用户已确认的台词气泡");
            PetWindow.Capture(pet, Path.Combine(directory, "00-click-bubble.png"));
            await Task.Delay(5100); Check(!pet.BubbleVisible && !pet.ChatVisible, "台词气泡自动消失并恢复安静桌面");
            Move(pet.Rig.PointToScreen(new Point(95, 122))); await Task.Delay(80);
            Mouse(2); Mouse(4); await Task.Delay(80); Mouse(2); Mouse(4); await Task.Delay(180);
            Check(pet.ChatVisible && !pet.BubbleVisible, "真实双击打开聊天且不误弹单击台词");
            var chatWindow = Application.Current.Windows.OfType<ChatWindow>().Single();
            var hideButton = FindButtons(chatWindow).Single(x => (string?)x.Content == "收起");
            ((IInvokeProvider)new ButtonAutomationPeer(hideButton).GetPattern(PatternInterface.Invoke)).Invoke(); await Task.Delay(180);
            Check(!pet.ChatVisible, "收起按钮关闭聊天显示且保留桌宠");
            await Drag(start, start + new Vector(-190, -40));
            Check(!pet.Rig.HatAttached && pet.DetachedHat?.IsVisible == true, "真实鼠标拖动能摘下盆并创建独立盆窗口");
            Check(Math.Abs(pet.Left - originalX) < 2 && Math.Abs(pet.Top - originalY) < 2, "拖盆时角色身体保持原位");
            Snapshot("02-no-hat"); await Task.Delay(1600);
            var hat = pet.DetachedHat!;
            Check(Math.Abs(hat.Top + hat.Height - area.Bottom) < 2, "盆松手后落到工作区底部");
            PetWindow.Capture(hat, Path.Combine(directory, "03-hat-ground.png"));

            Point head = pet.Rig.PointToScreen(new Point(130, 55));
            Move(head); await Task.Delay(80); Mouse(2); await Task.Delay(80);
            for (int i = 0; i < 6; i++) { Move(head + new Vector(i % 2 == 0 ? 15 : -15, 0)); await Task.Delay(60); }
            Check(pet.Rig.Petting, "摘盆后按住头部来回移动触发摸头"); Snapshot("04-head-pat");
            Mouse(4); await Task.Delay(150); Check(!pet.Rig.Petting, "松开鼠标后结束持续摸头");

            await Click(pet.Rig.PointToScreen(new Point(95, 122)));
            Check(Math.Abs(pet.Motion.Squash.Value) > .003, "戳脸产生实际弹性形变"); Snapshot("05-cheek-poke"); await Task.Delay(500);
            await Click(pet.Rig.PointToScreen(new Point(130, 186)));
            Check(Math.Abs(pet.Motion.Squash.Value) > .003, "触碰身体产生轻缩反馈"); await Task.Delay(500);

            double ground = pet.Top;
            start = pet.Rig.PointToScreen(new Point(130, 185)); await Drag(start, start + new Vector(55 * dpi.DpiScaleX, -120 * dpi.DpiScaleY), false);
            Check(pet.Rig.Held && pet.Top < ground - 90, "拖动身体提起角色并进入提起状态"); Snapshot("06-lifted");
            Mouse(4); await Task.Delay(1350);
            Check(!pet.Rig.Held && Math.Abs(pet.Top + pet.Height - area.Bottom) < 2, "身体松手后落地且退出拖起状态"); Snapshot("07-landed");

            start = hat.PointToScreen(new Point(hat.Width / 2, hat.Height / 2)); var hb = pet.Rig.HatBounds; Point crown = pet.Rig.PointToScreen(new Point(hb.X + hb.Width / 2, hb.Y + hb.Height / 2));
            await Drag(start, crown);
            Check(pet.Rig.HatAttached && !hat.IsVisible, "把盆拖回头顶附近会吸附戴好且隐藏独立盆"); Snapshot("08-wearing-again");

            await Menu(pet, "坐下"); await Task.Delay(500);
            Check(pet.Motion.Mode == PetMode.Sitting && pet.Motion.Sit.Value > .8, "真实右键菜单的坐下指令改变姿势"); Snapshot("09-sitting");
            await Menu(pet, "站起来"); await Task.Delay(550);
            Check(pet.Motion.Mode == PetMode.Stay && pet.Motion.Sit.Value < .1, "站起来指令恢复站立");
            start = pet.Rig.PointToScreen(new Point(130, 45)); await Drag(start, start + new Vector(-180, -30));
            await Menu(pet, "戴好盆");
            Check(pet.Rig.HatAttached && !hat.IsVisible, "右键戴好盆可以找回掉落的盆");

            pet.Motion.Command(PetInstruction.ComeHere, Math.Max(area.Left, pet.Left - 150));
            double walkStart = pet.Left; await Task.Delay(1400);
            Check(pet.Left < walkStart - 30 && pet.Motion.WalkBlend > .5, "连续骨骼步态实际驱动角色行走"); Snapshot("10-walking");
            pet.Execute(PetInstruction.Stay); passed = true;
        }
        catch (Exception e) { log.Add("FAIL " + e); }
        finally
        {
            Mouse(4);
            try { Move(originalCursor); } catch (Exception e) { log.Add("INFO 恢复鼠标位置未成功：" + e.Message); }
            log.Add($"RESULT {log.Count(x => x.StartsWith("PASS "))} passed, {log.Count(x => x.StartsWith("FAIL "))} failed");
            File.WriteAllLines(Path.Combine(directory, "results.txt"), log);
        }
        return passed ? 0 : 1;
    }
    static async Task Menu(PetWindow pet, string title)
    {
        Move(pet.Rig.PointToScreen(new Point(130, 185))); await Task.Delay(80);
        Mouse(8); Mouse(16); await Task.Delay(200);
        var menu = pet.Rig.ContextMenu!;
        if (!menu.IsOpen) throw new Exception("真实右键没有打开菜单。");
        var item = menu.Items.OfType<MenuItem>().Single(x => (string)x.Header == title);
        var peer = new MenuItemAutomationPeer(item);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke(); await Task.Delay(180);
    }
    static System.Collections.Generic.IEnumerable<Button> FindButtons(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i); if (child is Button button) yield return button;
            foreach (var nested in FindButtons(child)) yield return nested;
        }
    }
    static async Task Click(Point point)
    { Move(point); await Task.Delay(70); Mouse(2); await Task.Delay(70); Mouse(4); await Task.Delay(85); }
    static async Task Drag(Point start, Point end, bool release = true)
    {
        Move(start); await Task.Delay(80); Mouse(2); await Task.Delay(100);
        for (int i = 1; i <= 10; i++) { Move(start + (end - start) * (i / 10d)); await Task.Delay(30); }
        if (release) { Mouse(4); await Task.Delay(180); }
    }
    static void Move(Point point) { if (!SetCursorPos((int)point.X, (int)point.Y)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "测试进程无法访问交互桌面鼠标。"); }
    static void Mouse(uint flags) => mouse_event(flags, 0, 0, 0, UIntPtr.Zero);
    [StructLayout(LayoutKind.Sequential)] struct NativePoint { public int X, Y; }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(NativePoint point);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int show);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetDoubleClickTime();
    [DllImport("user32.dll", SetLastError = true)] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
}
