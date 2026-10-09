using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Lab;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Art;

/// <summary>ステージ 4: スケジューラ と ステージ 5: メモリ。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 4 */

    private static void S4Cpu(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var cpus = int.TryParse(x.V("cpu.count"), out var n) ? Math.Clamp(n, 1, 8) : 4;
        int[] colors = [Green, Sky, Orange, Pink, Lavender, Yellow];
        for (var i = 0; i < cpus; i++)
        {
            var cx = 20 + i * (340 / cpus);
            c.Sprite("chip", cx, 28, 3);
            c.TextCenter($"CPU{i}", cx + 18, 64, White, FontSize.Small);
            var task = ((int)(t * 2) + i) % 6;
            c.Fill(cx + 6, 76, 24, 10, colors[task]);
        }
        c.Text("実行待ちの列", 10, 98, Silver, FontSize.Small);
        for (var i = 0; i < 12; i++)
        {
            var qx = 80 + i * 22 - (int)(Loop(t, 0.5) * 44);
            if (qx < 76) continue;
            c.Fill(qx, 98, 18, 10, colors[(i + (int)(t * 2)) % 6]);
        }
        c.Text($"{x.V("cpu.model")} × {x.V("cpu.count")}", 10, 120, White, FontSize.Small);
        Tag(c, "実測", 342, 120, true);
    }

    private static void S4Eevdf(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("EEVDF のイメージ (簡略化)", 8, 18, Yellow, FontSize.Small);
        // 3 つのタスク: lag (受け取るべき時間との差) と 締め切り
        (string Name, int Color, double Phase)[] tasks = [("A", Green, 0.0), ("B", Sky, 0.33), ("C", Orange, 0.66)];
        var turn = (int)(t / 1.2) % 3;
        for (var i = 0; i < tasks.Length; i++)
        {
            var y = 36 + i * 28;
            var lag = Math.Sin(t * 1.4 + tasks[i].Phase * 6.28) * 40;
            var deadline = 200 + (int)(Math.Cos(t * 1.1 + tasks[i].Phase * 6.28) * 60);
            c.Text($"タスク {tasks[i].Name}", 8, y + 2, White, FontSize.Small);
            c.Fill(110, y + 4, 1, 10, Silver);
            if (lag >= 0) c.Fill(111, y + 6, (int)lag, 6, tasks[i].Color);
            else c.Fill(110 + (int)lag, y + 6, -(int)lag, 6, Slate);
            c.Fill(deadline, y, 2, 16, Red);
            c.Text("締切", deadline + 4, y + 4, Red, FontSize.Small);
            if (i == turn) { c.Rect(4, y - 2, 370, 20, Yellow); c.Text("← 実行中", 330, y + 4, Yellow, FontSize.Small); }
        }
        c.Text("lag ≥ 0 (権利あり) の中で締め切りが一番早いものを選ぶ", 8, 124, Silver, FontSize.Small);
        Tag(c, "イメージ", 330, 18, false);
    }

    private static void S4Weight(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("nice 値と重み (sched_prio_to_weight)", 8, 18, Yellow, FontSize.Small);
        int[] nices = [-10, -5, 0, 5, 10, 15, 19];
        for (var i = 0; i < nices.Length; i++)
        {
            var y = 32 + i * 14;
            var w = KernelFacts.Weight(nices[i]);
            var len = (int)(Math.Log10(w) / Math.Log10(10000) * 250 * Ease(P(t, 0.2 + i * 0.1, 0.6)));
            var hot = nices[i] is 0 or 10;
            c.Text($"nice {nices[i],3}", 8, y, hot ? Yellow : White, FontSize.Small);
            c.Fill(64, y + 1, Math.Max(1, len), 8, hot ? Orange : Sky);
            c.Text(w.ToString("N0"), 70 + len, y, hot ? Yellow : Silver, FontSize.Small);
        }
        c.Text("※ 棒は対数目盛", 300, 126, Slate, FontSize.Small);
    }

    private static void S4Experiment(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("同じ CPU で 2 秒 : nice 0 対 nice 10 (各ディストリで実測)", 8, 18, Yellow, FontSize.Small);
        var expect = KernelFacts.Share(0, [0, 10]);
        var rows = x.Distros.Select(d => (d, n: ExperimentReader.Nice(d.Experiments.GetValueOrDefault("nice") ?? []))).Where(r => r.n is not null).ToList();
        for (var i = 0; i < rows.Count && i < 4; i++)
        {
            var y = 36 + i * 20;
            var (d, n) = rows[i];
            var grow = Ease(P(t, 0.3 + i * 0.3, 0.8));
            var w0 = (int)(220 * n!.MeasuredShare0 * grow);
            c.Text(PixelCanvas.Ellipsis(Short(d), 92, FontSize.Small), 8, y + 2, White, FontSize.Small);
            c.Fill(104, y, 220, 14, Slate);
            c.Fill(104, y, w0, 14, Green);
            c.Fill(104 + w0, y, (int)(220 * (1 - n.MeasuredShare0) * grow), 14, Orange);
            if (grow >= 1) c.Text($"{n.MeasuredShare0 * 100:0.0}%", 330, y + 2, White, FontSize.Small);
        }
        var ex = 104 + (int)(220 * expect);
        c.Fill(ex, 32, 1, 84, Yellow);
        c.Text($"重みの比 {expect * 100:0.0}%", ex - 40, 118, Yellow, FontSize.Small);
        c.Fill(104, 132, 8, 6, Green);
        c.Text("nice 0", 114, 131, Silver, FontSize.Small);
        c.Fill(160, 132, 8, 6, Orange);
        c.Text("nice 10", 170, 131, Silver, FontSize.Small);
        if (rows.Count == 0) c.TextCenter("(実験の結果がありません)", 192, 70, Orange);
        Tag(c, "実測", 342, 130, true);
    }

    private static void S4Preempt(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("時間 →", 8, 20, Silver, FontSize.Small);
        var k = Loop(t, 4) / 4;
        var cut = 80 + (int)(k * 260);
        c.Fill(60, 34, Math.Min(cut, 200) - 60, 14, Green);
        c.Text("A", 64, 36, Black, FontSize.Small);
        if (cut > 200)
        {
            c.Fill(200, 34, cut - 200, 14, Sky);
            c.Text("B", 204, 36, Black, FontSize.Small);
            c.Arrow(200, 26, 200, 33, Red);
            c.Text("割り込みで切り替え", 206, 18, Red, FontSize.Small);
        }
        var cfg = x.Main?.KernelConfig ?? new Dictionary<string, string>();
        string[] keys = ["CONFIG_PREEMPT_DYNAMIC", "CONFIG_PREEMPT_NONE", "CONFIG_PREEMPT", "CONFIG_PREEMPT_LAZY", "CONFIG_PREEMPT_RT", "CONFIG_HZ"];
        c.AppWindow(8, 58, 250, 82, $"/proc/config.gz ({x.P("kernel")})", Slate, Black);
        for (var i = 0; i < keys.Length; i++)
        {
            var v = cfg.GetValueOrDefault(keys[i], "(無し)");
            c.Text(keys[i], 14, 73 + i * 10, Sky, FontSize.Small);
            c.Text(v, 180, 73 + i * 10, v == "y" ? Green : White, FontSize.Small);
        }
        c.Text("7.0 では主な CPU で", 266, 70, White, FontSize.Small);
        c.Text("full と lazy に整理", 266, 82, White, FontSize.Small);
        Tag(c, "実測", 266, 110, true);
    }

    private static void S4Ext(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Fill(30, 40, 160, 60, Yellow);
        c.Rect(30, 40, 160, 60, Black);
        c.TextCenter("カーネルのスケジューラ枠", 110, 46, Black, FontSize.Small);
        var slot = P(Loop(t, 4), 0.5, 1.5);
        var cy = L(10, 62, Ease(slot));
        Block(c, 70, cy, 80, 30, "BPF の\nスケジューラ".Replace("\n", " "), Lavender, Black);
        c.Text("sched_ext", 156, cy + 10, Lavender, FontSize.Small);
        (string V, string Name)[] tl = [("6.6", "EEVDF"), ("6.12", "sched_ext"), ("7.2", "キャッシュを意識")];
        for (var i = 0; i < tl.Length; i++)
        {
            var y = 40 + i * 26;
            c.Label(tl[i].V, 220, y, Black, Orange);
            c.Text(tl[i].Name, 252, y, White);
        }
    }

    /*================================================================ ステージ 5 */

    private static void S5Virtual(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Name, int X, int Color)[] procs = [("プロセス A", 20, Green), ("プロセス B", 110, Sky)];
        foreach (var (name, px, col) in procs)
        {
            c.Text(name, px, 20, col, FontSize.Small);
            for (var i = 0; i < 6; i++)
            {
                c.Fill(px, 34 + i * 16, 60, 14, i is 1 or 4 ? col : Slate);
                c.Text($"0x{i}000", px + 4, 36 + i * 16, Black, FontSize.Small);
            }
        }
        c.Sprite("ram", 260, 30, 5);
        c.Text("物理メモリ", 270, 62, White, FontSize.Small);
        for (var i = 0; i < 8; i++) c.Fill(260 + i * 10, 80, 8, 40, i is 2 or 6 ? Green : i is 1 or 5 ? Sky : Slate);
        var off = (int)(t * 8);
        c.Line(80, 57, 285, 90, Green, 2, -off);
        c.Line(80, 105, 325, 90, Green, 2, -off);
        c.Line(170, 57, 275, 100, Sky, 2, -off);
        c.Line(170, 105, 315, 100, Sky, 2, -off);
        c.Text("同じ番地 0x1000 でも行き先は別", 20, 132, Yellow, FontSize.Small);
    }

    private static void S5Maps(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var maps = x.Main?.Maps ?? [];
        c.AppWindow(6, 17, 372, 128, $"/proc/self/maps ({x.P("maps.count")} 区画, 実測)", Sky, Black);
        var groups = new List<(string Kind, int Color)>();
        var shown = Math.Min(maps.Count, (int)(t / 0.12) + 1);
        var first = Math.Max(0, shown - 11);
        for (var i = first; i < shown; i++)
        {
            var m = maps[i];
            var y = 32 + (i - first) * 10;
            var col = m.Kind switch
            {
                "ヒープ" => Orange,
                "スタック" => Pink,
                "共有ライブラリ" => Sky,
                "vDSO" or "vvar" or "vsyscall" => Lavender,
                "無名 (mmap)" => Slate,
                _ => Green,
            };
            c.Fill(10, y + 1, 6, 7, col);
            c.Text($"{m.Start:x12}", 20, y, Silver, FontSize.Small);
            c.Text(m.Perms, 86, y, m.Perms.Contains('x') ? Yellow : White, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(m.Kind, 80, FontSize.Small), 112, y, col, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(m.Name, 180, FontSize.Small), 196, y, White, FontSize.Small);
        }
        if (maps.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
    }

    private static void BitField(PixelCanvas c, int y, ulong addr, double t, bool showValues)
    {
        var sp = PageTable.Decompose(addr);
        (string Name, int Bits, int Value, int Color)[] parts =
        [
            ("PGD", 9, sp.Pgd, Green), ("PUD", 9, sp.Pud, Sky), ("PMD", 9, sp.Pmd, Orange), ("PTE", 9, sp.Pte, Pink), ("ページ内", 12, sp.Offset, Lavender),
        ];
        var x0 = 14;
        for (var i = 0; i < parts.Length; i++)
        {
            var w = parts[i].Bits * 7;
            var p = P(t, 0.3 + i * 0.3, 0.3);
            c.Fill(x0, y, w - 2, 18, p > 0 ? parts[i].Color : Slate);
            c.TextCenter(parts[i].Name, x0 + w / 2, y + 4, Black, FontSize.Small);
            c.TextCenter($"{parts[i].Bits} bit", x0 + w / 2, y + 22, Silver, FontSize.Small);
            if (showValues && p >= 1) c.TextCenter(parts[i].Name == "ページ内" ? $"0x{parts[i].Value:x}" : parts[i].Value.ToString(), x0 + w / 2, y + 34, White);
            x0 += w;
        }
    }

    private static void S5PageTable(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("x86_64 の仮想アドレス (下位 48 ビット) の分け方", 10, 20, Yellow, FontSize.Small);
        BitField(c, 44, 0, t, false);
        c.Text($"ページの大きさ {x.P("pagesize")} バイト = 2^12 (実測)", 10, 100, White, FontSize.Small);
        c.Text("9 ビット = 512 個の入口を持つ表を 4 段たどる", 10, 114, White, FontSize.Small);
    }

    private static void S5Walk(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var addrText = x.P("heap.addr");
        var ok = addrText.StartsWith("0x") && ulong.TryParse(addrText[2..], System.Globalization.NumberStyles.HexNumber, null, out _);
        var addr = ok ? ulong.Parse(addrText[2..], System.Globalization.NumberStyles.HexNumber) : 0x55554000_1234UL;
        c.Text($"ヒープの番地 {addrText} を分解 (ヒープ先頭 + 0x1234)", 10, 18, Yellow, FontSize.Small);
        BitField(c, 34, addr, t, true);
        string[] steps = ["CR3", "PGD", "PUD", "PMD", "PTE", "物理ページ"];
        for (var i = 0; i < steps.Length; i++)
        {
            var bx = 8 + i * 62;
            var lit = t > 1.8 + i * 0.35;
            Block(c, bx, 108, 56, 18, steps[i], lit ? (i == 5 ? Green : Sky) : Slate, Black);
            if (i < steps.Length - 1) c.Arrow(bx + 56, 117, bx + 62, 117, lit ? Yellow : Slate);
        }
        Tag(c, ok ? "実測の番地" : "例", 300, 18, ok);
    }

    private static void S5Cache(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var m = x.Main;
        var total = m?.MemKb("MemTotal") ?? 0;
        var avail = m?.MemKb("MemAvailable") ?? 0;
        var cached = m?.MemKb("Cached") ?? 0;
        var anon = m?.MemKb("AnonPages") ?? 0;
        c.Text($"メモリ {total / 1024:N0} MiB の内訳 (/proc/meminfo, 実測)", 10, 20, Yellow, FontSize.Small);
        if (total > 0)
        {
            var g = Ease(P(t, 0.3, 1.2));
            var wAnon = (int)(360 * anon / (double)total * g);
            var wCache = (int)(360 * cached / (double)total * g);
            c.Fill(12, 40, 360, 24, Slate);
            c.Fill(12, 40, wAnon, 24, Orange);
            c.Fill(12 + wAnon, 40, wCache, 24, Sky);
            (string Label, long Kb, int Color)[] legend =
            [
                ("プロセスのデータ (AnonPages)", anon, Orange),
                ("ページキャッシュ (Cached)", cached, Sky),
                ("すぐ使える量 (MemAvailable)", avail, Green),
            ];
            for (var i = 0; i < legend.Length; i++)
            {
                c.Fill(14, 76 + i * 14, 8, 8, legend[i].Color);
                c.Text($"{legend[i].Label}  {legend[i].Kb / 1024:N0} MiB", 26, 75 + i * 14, White, FontSize.Small);
            }
        }
        else c.TextCenter("(未取得)", 192, 70, Orange);
        c.Text("キャッシュは要るときに捨てて空けられる", 10, 122, Silver, FontSize.Small);
    }

    private static void S5Oom(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var rows = ExperimentReader.Oom(x.Facts.Exp("oom"));
        c.Text("oom_score (0〜1000) と oom_score_adj (実測)", 10, 18, Yellow, FontSize.Small);
        for (var i = 0; i < rows.Count && i < 4; i++)
        {
            var y = 36 + i * 22;
            var (pid, name, score, adj) = rows[i];
            var label = name == "adj500" ? "adj を +500 した sh" : $"{name} (PID {pid})";
            c.Text(PixelCanvas.Ellipsis(label, 120, FontSize.Small), 10, y + 2, White, FontSize.Small);
            var w = (int)(200 * score / 1000.0 * Ease(P(t, 0.3 + i * 0.3, 0.6)));
            c.Fill(132, y, 200, 12, Slate);
            c.Fill(132, y, w, 12, adj > 0 ? Red : Orange);
            c.Text($"{score}", 338, y + 1, White, FontSize.Small);
        }
        if (rows.Count > 0 && t > 2)
        {
            c.Text("← 選ばれやすい", 300, 36 + (rows.Count - 1) * 22 + 14, Red, FontSize.Small);
        }
        c.Text("-1000 にすると OOM キラーの対象外", 10, 128, Silver, FontSize.Small);
        Tag(c, "実測", 342, 126, true);
    }
}
