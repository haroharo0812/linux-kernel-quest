using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Lab;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Art;

/// <summary>ステージ 2: カーネルの門 (システムコール) と、ステージ 3: プロセス。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 2 */

    private static void S2Rings(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var cx = 120;
        var cy = 80;
        c.Circle(cx, cy, 60, Slate, true);
        c.Circle(cx, cy, 38, Plum, true);
        c.Circle(cx, cy, 16, Black, true);
        c.TextCenter("ユーザー空間", cx, cy - 56, White, FontSize.Small);
        c.TextCenter("カーネル空間", cx, cy - 32, Yellow, FontSize.Small);
        c.Sprite("chip", cx - 6, cy - 6, 1);
        c.TextCenter("HW", cx, cy + 18, Silver, FontSize.Small);

        // アプリがハードに直接さわろうとして弾かれ、門 (syscall) を通る
        var k = Loop(t, 5);
        if (k < 2)
        {
            var px = L(cx + 54, cx + 28, P(k, 0, 1));
            c.Sprite("app", px, cy - 40, 1);
            if (k > 1) { Cross(c, cx + 20, cy - 36, 8); c.Text("直接は ×", 200, 40, Red); }
        }
        else
        {
            var p = P(k, 2, 2);
            var px = L(cx + 60, cx + 4, p);
            c.Sprite("app", px, cy - 4, 1);
            c.Label("syscall の門", 200, 72, Black, Yellow);
            if (p >= 1) { Check(c, 200, 92); c.Text("カーネルが代わりに実行", 212, 92, Green, FontSize.Small); }
        }
        c.Fill(cx + 36, cy - 3, 6, 6, Yellow);
    }

    private static void S2Entry(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        // /proc/self/syscall の値: 番号 引数1..6 スタック PC
        var raw = x.V("syscall.self").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string A(int i) => i < raw.Length ? raw[i] : "?";
        (string Reg, string Val, string Note)[] regs =
        [
            ("rax", A(0), $"番号 = {Syscalls.Name(int.TryParse(A(0), out var n) ? n : -1)}"),
            ("rdi", A(1), "第 1 引数 (fd)"),
            ("rsi", A(2), "第 2 引数 (バッファ)"),
            ("rdx", A(3), "第 3 引数 (長さ)"),
            ("r10", A(4), "第 4 引数"),
        ];
        c.Text("いま読んでいる本人のレジスタ (/proc/self/syscall)", 8, 20, Yellow, FontSize.Small);
        for (var i = 0; i < regs.Length; i++)
        {
            var y = 36 + i * 14;
            if (t < i * 0.3) break;
            c.Label(regs[i].Reg, 10, y, Black, Sky);
            c.Text(regs[i].Val, 40, y, White, FontSize.Small);
            c.Text(regs[i].Note, 150, y, Silver, FontSize.Small);
        }
        string[] path = ["syscall 命令", "entry_SYSCALL_64", "do_syscall_64", "sys_read"];
        for (var i = 0; i < path.Length; i++)
        {
            var bx = 6 + i * 94;
            var lit = t > 1.6 + i * 0.4;
            Block(c, bx, 112, 88, 18, path[i], lit ? (i == 0 ? Orange : Yellow) : Slate, Black);
            if (i < path.Length - 1) c.Arrow(bx + 88, 121, bx + 94, 121, lit ? White : Slate);
        }
        Tag(c, "実測", 342, 20, true);
    }

    private static void S2Table(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.AppWindow(6, 17, 250, 128, "syscall_64.tbl (x86_64 の一部)", Orange, Black);
        var list = Syscalls.X86_64.OrderBy(kv => kv.Key).ToList();
        int[] hot = [0, 1, 59, 257];
        var scroll = (int)(Loop(t, list.Count * 0.4 + 2) / 0.4);
        var first = Math.Clamp(scroll - 10, 0, Math.Max(0, list.Count - 11));
        for (var i = 0; i < 11 && first + i < list.Count; i++)
        {
            var (nr, name) = list[first + i];
            var y = 32 + i * 10;
            var h = hot.Contains(nr);
            if (h) c.Fill(9, y - 1, 244, 10, Plum);
            c.Text(nr.ToString().PadLeft(3), 14, y, h ? Yellow : Silver, FontSize.Small);
            c.Text("common/64", 40, y, Slate, FontSize.Small);
            c.Text(name, 100, y, h ? Yellow : White, FontSize.Small);
        }
        c.Text("番号で呼び分ける", 266, 40, White, FontSize.Small);
        c.Sprite("penguin", 290, 70, 3);
    }

    private static void S2Live(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Sprite("app", 30, 40, 3);
        c.TextCenter("cat", 48, 80, White);
        var off = (int)(t * 10);
        c.Arrow(70, 58, 160, 58, Yellow, 2, -off);
        c.Label("/proc/self/syscall を読む", 80, 44, Black, Yellow);
        c.Sprite("file", 166, 48, 2);
        var nr = x.Main?.CurrentSyscall;
        if (t > 1.2)
        {
            c.Window(210, 36, 166, 50, Black, Green);
            c.Text(PixelCanvas.Ellipsis(x.V("syscall.self"), 156, FontSize.Small), 216, 42, Silver, FontSize.Small);
            c.Text(nr is { } v ? $"先頭 {v} = {Syscalls.Name(v)}" : "(未取得)", 216, 58, Yellow);
        }
        if (t > 2.2) Bubble(c, 120, 92, "読んでいる最中だから\n read (0) の中にいる", 60, 82);
        Tag(c, "実測", 342, 20, true);
    }

    private static void S2Wait(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var sc = ExperimentReader.Syscall(x.Facts.Exp("syscall"));
        (string Who, int? Nr, string Note, int Color)[] rows =
        [
            ("cat (読んでいる)", sc.Self.Count > 0 ? sc.Self[0] : null, "データを読んでいる", Green),
            ("sh (子を待つ親)", sc.WaitingParent, "子が終わるのを待つ", Sky),
            ("sleep 1", sc.Sleeping, "時間が過ぎるのを待つ", Lavender),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 26 + i * 38;
            c.Sprite("app", 12, y, 2);
            c.Text(rows[i].Who, 44, y + 2, White);
            var nr = rows[i].Nr;
            Block(c, 44, y + 16, 150, 16, nr is { } n ? $"{n} = {Syscalls.Name(n)}" : "(未取得)", rows[i].Color, Black);
            c.Text(rows[i].Note, 204, y + 19, Silver, FontSize.Small);
            if (i > 0 && Blink(t + i, 0.8)) c.Text("Zz", 320, y + 4 - (int)(Loop(t, 1) * 6), White);
        }
        Tag(c, "実測", 342, 20, true);
    }

    private static void S2Modules(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Fill(20, 40, 150, 70, Yellow);
        c.Rect(20, 40, 150, 70, Black);
        c.TextCenter("カーネル本体", 95, 50, Black);
        c.TextCenter($"組み込み (=y) {x.P("cfgcount")} 個", 95, 70, Navy, FontSize.Small);
        c.TextCenter(x.P("kernel").Split('-')[0], 95, 90, Navy, FontSize.Small);
        var mods = x.Main?.Modules ?? [];
        for (var i = 0; i < mods.Count && i < 14; i++)
        {
            var p = Ease(P(t, 0.3 + i * 0.2, 0.5));
            var col = i % 2;
            var row = i / 2;
            var tx = 200 + col * 92;
            var ty = 22 + row * 17;
            var sx = L(400, tx, p);
            Block(c, sx, ty, 88, 15, mods[i], Orange, Black);
            if (p >= 1 && col == 0) c.Line(170, 75, tx - 2, ty + 6, Slate, 2, (int)(t * 6));
        }
        c.Text($"読み込み中のモジュール {mods.Count} 個", 20, 120, White, FontSize.Small);
        Tag(c, "実測", 20, 24, true);
    }

    /*================================================================ ステージ 3 */

    private static void S3Fork(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var (parent, children) = ExperimentReader.Fork(x.Facts.Exp("fork"));
        Block(c, 150, 22, 84, 22, parent > 0 ? $"親 PID {parent}" : "親 (未取得)", Sky, Black);
        for (var i = 0; i < children.Count && i < 5; i++)
        {
            var p = Ease(P(t, 0.4 + i * 0.4, 0.5));
            if (p <= 0) continue;
            var tx = 10 + i * 74;
            var ty = 90;
            var bx = L(170, tx, p);
            var by = L(30, ty, p);
            c.Line(192, 44, bx + 34, by, Silver);
            Block(c, bx, by, 68, 30, "", Green, Black);
            c.TextCenter($"PID {children[i].Pid}", bx + 34, by + 4, Black, FontSize.Small);
            c.TextCenter($"親 {children[i].PPid}", bx + 34, by + 16, Navy, FontSize.Small);
        }
        c.Text("fork (clone) で親を複製", 250, 52, White, FontSize.Small);
        Tag(c, "実測", 342, 20, true);
    }

    private static void S3Exec(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var k = Loop(t, 6);
        var p = P(k, 1.5, 1.2);
        c.Window(40, 30, 140, 90, Black, Green);
        c.Text("子プロセス", 50, 36, Green, FontSize.Small);
        c.Text("PID はそのまま", 50, 50, White, FontSize.Small);
        var name = p < 0.5 ? "sh (親の複製)" : "ls (新しいプログラム)";
        var col = p < 0.5 ? Sky : Orange;
        c.Fill(50, 66, 120, 40, col);
        c.Dither(50, 66 + (int)(40 * (1 - Math.Abs(p - 0.5) * 2)), 120, (int)(40 * Math.Abs(p - 0.5) * 2), Black, 2);
        c.TextCenter(name, 110, 80, Black, FontSize.Small);
        c.Arrow(190, 75, 230, 75, Yellow);
        Block(c, 236, 64, 130, 22, "execve(\"/usr/bin/ls\")", Yellow, Black);
        c.Text("中身 (コード・データ) だけ入れ替わる", 120, 128, White, FontSize.Small);
    }

    private static void S3Task(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.AppWindow(8, 18, 230, 126, "task_struct (/proc/self/status, 実測)", Orange, Black);
        var st = x.Main?.Status ?? new Dictionary<string, string>();
        string[] keys = ["Name", "State", "Pid", "PPid", "Threads", "VmRSS", "voluntary_ctxt_switches", "nonvoluntary_ctxt_switches", "CapEff"];
        for (var i = 0; i < keys.Length; i++)
        {
            if (t < i * 0.25) break;
            var y = 34 + i * 11;
            c.Text(keys[i].Replace("_ctxt_switches", " 切替"), 14, y, Sky, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(st.GetValueOrDefault(keys[i], "-"), 100, FontSize.Small), 132, y, White, FontSize.Small);
        }
        c.Text("カーネルの中の", 252, 40, White, FontSize.Small);
        c.Text("プロセス 1 つ分の記録", 252, 52, White, FontSize.Small);
        c.Sprite("penguin", 280, 74, 3);
    }

    private static void S3States(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var ds = x.Distros;
        c.Text("プロセスの状態 (全プロセスを数えた)", 8, 18, Yellow, FontSize.Small);
        var max = Math.Max(1, ds.SelectMany(d => d.ProcessStates.Values).DefaultIfEmpty(1).Max());
        for (var i = 0; i < ds.Count && i < 4; i++)
        {
            var y = 34 + i * 22;
            c.Text(PixelCanvas.Ellipsis(Short(ds[i]), 96, FontSize.Small), 8, y + 2, White, FontSize.Small);
            var bx = 108;
            foreach (var (st, n) in ds[i].ProcessStates.OrderBy(kv => kv.Key))
            {
                var w = Math.Max(4, (int)(150 * n / (double)max * Ease(P(t, 0.3, 1.2))));
                var col = st switch { 'R' => Green, 'S' => Sky, 'D' => Orange, 'Z' => Red, _ => Lavender };
                c.Fill(bx, y, w, 12, col);
                c.Text($"{st}{n}", bx + 2, y + 1, Black, FontSize.Small);
                bx += w + 2;
            }
        }
        var lx = 300;
        foreach (var (k, i) in new[] { 'R', 'S', 'D', 'Z' }.Select((k, i) => (k, i)))
        {
            var col = k switch { 'R' => Green, 'S' => Sky, 'D' => Orange, _ => Red };
            c.Fill(lx, 36 + i * 13, 8, 8, col);
            c.Text($"{k} {k switch { 'R' => "実行", 'S' => "眠り", 'D' => "I/O 待ち", _ => "ゾンビ" }}", lx + 10, 35 + i * 13, Silver, FontSize.Small);
        }
        Tag(c, "実測", 342, 126, true);
    }

    private static void S3Tree(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 150, 22, 84, 18, "PID 1", Green, Black);
        Block(c, 40, 64, 84, 18, "親 (bash)", Sky, Black);
        Block(c, 260, 64, 84, 18, "サービス", Sky, Black);
        c.Line(192, 40, 82, 64, Silver);
        c.Line(192, 40, 302, 64, Silver);
        var k = Loop(t, 6);
        var parentGone = k > 2;
        var p = P(k, 2.4, 1.2);
        if (parentGone) { c.Fill(40, 64, 84, 18, Navy); Cross(c, 76, 66, 10); }
        var cx = L(60, 150, Ease(p));
        var cy = L(108, 100, Ease(p));
        Block(c, cx, cy, 64, 16, "子", Orange, Black);
        if (!parentGone) c.Line(82, 82, cx + 32, cy, Silver);
        else if (p >= 1) c.Line(192, 40, cx + 32, cy, Yellow);
        c.Text(parentGone ? (p >= 1 ? "PID 1 が引き取った" : "親が先に終わった…") : "親子でつながる", 230, 110, White, FontSize.Small);
    }

    private static void S3Zombie(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var k = Loop(t, 6);
        Block(c, 40, 40, 90, 22, "親", Sky, Black);
        if (k < 1.5)
        {
            Block(c, 220, 40, 90, 22, "子 (R)", Green, Black);
        }
        else if (k < 4)
        {
            c.Sprite("ghost", 250 + (int)(Math.Sin(t * 3) * 3), 36, 3);
            c.Text("Z (ゾンビ)", 240, 64, White, FontSize.Small);
            c.Text("終わったが、結果を", 220, 78, Silver, FontSize.Small);
            c.Text("まだ受け取られていない", 220, 90, Silver, FontSize.Small);
        }
        if (k > 3)
        {
            c.Arrow(130, 51, 214, 51, Yellow);
            c.Label("wait() で受け取る", 140, 30, Black, Yellow);
        }
        if (k > 4) { Check(c, 250, 50); c.Text("片付いた", 262, 50, Green, FontSize.Small); }
    }
}
