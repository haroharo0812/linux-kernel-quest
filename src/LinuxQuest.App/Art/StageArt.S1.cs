using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Art;

/// <summary>ステージ 1: 電源オン (ブート)。</summary>
public static partial class StageArt
{
    /// <summary>浜辺 (空・海・砂浜)。</summary>
    private static void Beach(PixelCanvas c, double t)
    {
        c.Fill(0, Top, PixelCanvas.W, 64, Sky);
        c.Dither(0, Top + 50, PixelCanvas.W, 14, White, 1);
        for (var i = 0; i < 3; i++) c.Sprite("cloud", (int)((t * 6 + i * 150) % 440) - 40, Top + 6 + i * 8, 2);
        c.Fill(0, Top + 64, PixelCanvas.W, 26, Navy);
        for (var i = 0; i < 18; i++) c.Fill((int)((i * 41 + t * 12) % 400) - 10, Top + 68 + (i * 7) % 20, 8, 1, Sky);
        c.Fill(0, Top + 90, PixelCanvas.W, AreaH - 90, Peach);
        c.Dither(0, Top + 90, PixelCanvas.W, AreaH - 90, Orange, 1);
    }

    private static void S1Power(PixelCanvas c, double t, ArtContext x)
    {
        Beach(c, t);
        // 大きな電源ボタン
        var on = t > 2.0;
        c.Circle(192, 70, 22, Black, true);
        c.Circle(192, 70, 20, on ? Green : Slate, true);
        c.Circle(192, 72, 9, on ? White : Silver);
        c.Fill(191, 58, 3, 12, on ? White : Silver);
        if (on && Blink(t, 1.5)) c.TextCenter("POWER ON", 192, 98, Yellow, FontSize.Normal, true);

        var px = L(-20, 150, Ease(P(t, 0, 1.8)));
        Penguin(c, px, 104, t, t < 1.8);
        if (t > 2.2) Bubble(c, 240, 112, "Linux の国へ\nようこそ!", 236, 126);
    }

    private static void S1Chain(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Name, string Sub, int Color)[] chain =
        [
            ("電源", "ボタン", Silver),
            ("UEFI", "ファームウェア", Lavender),
            ("ブートローダー", "GRUB2 など", Orange),
            ("カーネル", "+ initramfs", Yellow),
            ("PID 1", "init", Green),
        ];
        for (var i = 0; i < chain.Length; i++)
        {
            var bx = 8 + i * 75;
            var lit = t > 0.3 + i * 0.6;
            Block(c, bx, 46, 68, 22, chain[i].Name, lit ? chain[i].Color : Slate, Black);
            if (lit) c.TextCenter(chain[i].Sub, bx + 34, 72, White, FontSize.Small);
            if (i < chain.Length - 1)
            {
                c.Arrow(bx + 68, 57, bx + 75, 57, lit ? Yellow : Slate);
                if (lit && t < 0.9 + i * 0.6) Packet(c, bx + 66, 57, bx + 77, 57, P(t, 0.3 + i * 0.6, 0.6), Yellow, 3);
            }
        }
        if (t > 3.4)
        {
            c.Sprite("ram", 238, 98, 3);
            c.Text("メモリにカーネルと initramfs を置く", 120, 126, White, FontSize.Small);
        }
    }

    private static void S1Wsl(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Block(c, 8, 22, 120, 22, "Windows", Sky, Black);
        Block(c, 8, 52, 120, 22, "Hyper-V (軽量 VM)", Lavender, Black);
        Block(c, 8, 82, 120, 22, "Linux カーネル", Yellow, Black);
        c.Arrow(68, 44, 68, 51, White);
        c.Arrow(68, 74, 68, 81, White);
        c.Text("UEFI → GRUB2", 150, 30, Slate, FontSize.Small);
        c.Line(148, 35, 214, 35, Red);

        var cmd = x.V("kernel.cmdline");
        c.AppWindow(140, 50, 238, 92, "/proc/cmdline (実測)", Slate, Black);
        var lines = PixelCanvas.Wrap(cmd, 226, FontSize.Small);
        for (var i = 0; i < lines.Count && i < 7; i++)
        {
            var ln = lines[i];
            var hot = ln.Contains("initrd=");
            if (hot && Blink(t, 1.5)) c.Fill(144, 64 + i * 10, PixelCanvas.Measure(ln, FontSize.Small) + 2, 10, Plum);
            c.Text(ln, 145, 65 + i * 10, hot ? Yellow : Silver, FontSize.Small);
        }
        c.Text("UEFI と GRUB は通らない", 8, 112, Orange, FontSize.Small);
    }


    private static void S1Dmesg(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var log = x.Main?.BootLog ?? [];
        var shown = Math.Min(log.Count, (int)(t / 0.35) + 1);
        c.AppWindow(4, 16, 376, 106, $"dmesg - {x.P("kernel")} (実測)", Slate, Black);
        var first = Math.Max(0, shown - 9);
        for (var i = first; i < shown; i++)
        {
            var (ts, text) = log[i];
            var y = 31 + (i - first) * 10;
            c.Text(ts >= 0 ? $"[{ts,8:0.000000}]" : "", 9, y, Green, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(text, 280, FontSize.Small), 90, y, White, FontSize.Small);
        }
        // 時間軸
        var maxT = Math.Max(1.0, log.Where(l => l.Time >= 0).Select(l => l.Time).DefaultIfEmpty(1).Max());
        c.Fill(10, 124, 364, 2, Slate);
        for (var i = 0; i < shown; i++)
        {
            if (log[i].Time < 0) continue;
            var px = 10 + (int)(364 * log[i].Time / maxT);
            c.Fill(px, 120, 1, 9, Yellow);
        }
        c.Text("0 秒", 100, 128, Silver, FontSize.Small);
        c.Text($"{maxT:0.00} 秒", 334, 128, Silver, FontSize.Small);
        if (log.Count == 0) c.TextCenter("(ログ未取得: 実機ラボで取り直せます)", 192, 70, Orange);
    }

    private static void S1Rest(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 20, 22, 120, 18, "start_kernel()", Yellow, Black);
        c.Text("…たくさんの初期化…", 26, 46, Silver, FontSize.Small);
        if (t > 0.8)
        {
            c.Arrow(80, 40, 80, 58, White);
            Block(c, 20, 60, 120, 18, "rest_init()", Orange, Black);
        }
        if (t > 1.6)
        {
            c.Arrow(140, 69, 196, 44, White);
            Block(c, 200, 30, 170, 22, "kernel_clone(kernel_init)", Green, Black);
            c.Label("PID 1", 330, 56, Black, Green);
        }
        if (t > 2.4)
        {
            c.Arrow(140, 69, 196, 96, White);
            Block(c, 200, 84, 170, 22, "kernel_thread(kthreadd)", Sky, Black);
            c.Label("PID 2", 330, 110, Black, Sky);
        }
        if (t > 3.0) c.Text("init/main.c", 20, 120, Silver, FontSize.Small);
    }

    private static void S1Init(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("PID 1 にするプログラムを探す順番 (init/main.c)", 10, 20, Yellow, FontSize.Small);
        var cand = KernelFacts.InitCandidates;
        var k = Loop(t, 8);
        var failAll = k > 4;
        var cursor = failAll ? Math.Min(cand.Count, (int)((k - 4) / 0.45)) : 0;
        for (var i = 0; i < cand.Count; i++)
        {
            var y = 36 + i * 14;
            var done = failAll && i < cursor;
            c.Text($"{i + 1}. {cand[i]}", 30, y, done ? Slate : White);
            if (!failAll && i == 0 && k > 0.6) { Check(c, 14, y + 2); c.Text("見つかった → 実行", 210, y, Green, FontSize.Small); }
            if (done) Cross(c, 14, y + 2, 6);
        }
        if (failAll && cursor >= cand.Count && Blink(t, 2))
            c.Label("Kernel panic: No working init found.", 120, 126, White, Red);
        c.Text(failAll ? "(もし全部が無かったら)" : "(ふつうは 1 番目で決まる)", 250, 20, Silver, FontSize.Small);
    }

    private static void S1Pid1(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("各ディストリの PID 1 (この PC の WSL で実測)", 10, 20, Yellow, FontSize.Small);
        var ds = x.Distros;
        for (var i = 0; i < ds.Count && i < 5; i++)
        {
            var r = ds[i];
            var cx = 12 + i * 74;
            var p = Ease(P(t, i * 0.3, 0.5));
            if (p <= 0) continue;
            Penguin(c, cx + 24, 40, t + i, false, false, 2);
            var sysd = r.Pid1IsSystemd;
            Block(c, cx, 76, 70, 18, sysd ? "systemd" : r.Pid1.Split('(')[0], sysd ? Green : Orange, Black);
            c.TextCenter(PixelCanvas.Ellipsis(Short(r), 72, FontSize.Small), cx + 35, 98, White, FontSize.Small);
            c.TextCenter(PixelCanvas.Ellipsis(r["pid1.exe"], 72, FontSize.Small), cx + 35, 110, Silver, FontSize.Small);
        }
        if (ds.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 340, 20, true);
    }

    private static void S1Systemd(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 10, 22, 86, 20, "systemd (PID 1)", Green, Black);
        string[] units = ["journald", "udevd", "dbus", "networkd", "resolved", "logind", "cron", "sshd"];
        for (var i = 0; i < units.Length; i++)
        {
            var y = 50 + i * 11;
            var start = 0.2 + (i % 3) * 0.3;
            var len = 0.6 + (i * 37 % 5) * 0.25;
            var p = P(Loop(t, 5.5), start, len);
            c.Text(units[i], 10, y, Silver, FontSize.Small);
            c.Bar(64, y + 2, 180, 5, p, p >= 1 ? Green : Yellow);
        }
        c.Line(52, 44, 52, 48, White);
        c.Text("並べて同時に起動", 250, 50, White, FontSize.Small);
        c.Window(248, 70, 130, 56, Black, Green);
        c.Text("systemd-analyze", 254, 76, Green, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(x.P("ubuntu.boot").Replace("Startup finished in ", ""), 122, FontSize.Small), 254, 90, White, FontSize.Small);
        c.Text($"動作中のサービス {x.V("services")} 個", 254, 104, Silver, FontSize.Small);
        Tag(c, "実測", 342, 112, true);
    }
}
