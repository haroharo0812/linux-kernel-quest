using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Lab;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Art;

/// <summary>ステージ 6: ファイル / 7: ネットワーク / 8: 隔離。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 6 */

    private static void S6Vfs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        string[] apps = ["cat", "ls", "vim"];
        for (var i = 0; i < apps.Length; i++)
        {
            c.Sprite("app", 60 + i * 100, 20, 1);
            c.Text(apps[i], 76 + i * 100, 22, White, FontSize.Small);
        }
        c.Text("open / read / write", 140, 40, Yellow, FontSize.Small);
        Block(c, 20, 54, 344, 20, "VFS (仮想ファイルシステム層)", Yellow, Black, Black, FontSize.Normal);
        (string Name, int Color)[] fs = [("ext4", Green), ("xfs", Sky), ("proc", Orange), ("sysfs", Lavender), ("tmpfs", Pink)];
        for (var i = 0; i < fs.Length; i++)
        {
            var bx = 20 + i * 70;
            Block(c, bx, 96, 64, 18, fs[i].Name, fs[i].Color, Black);
            c.Line(bx + 32, 74, bx + 32, 95, Silver, 2, -(int)(t * 8));
        }
        var k = Loop(t, 3) / 3;
        Packet(c, 112, 30, 112, 104, k, Yellow, 4);
        c.Sprite("disk", 32, 120, 1);
        c.Text("ディスク", 46, 122, Silver, FontSize.Small);
        c.Text("メモリ上だけ (ディスク無し)", 160, 122, Silver, FontSize.Small);
    }

    private static void S6Fs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var fs = x.Main?.Filesystems ?? [];
        var root = x.V("root.fs");
        c.Text("このカーネルが扱えるディスク用 FS (/proc/filesystems, 実測)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < fs.Count && i < 10; i++)
        {
            var p = Ease(P(t, i * 0.15, 0.4));
            var bx = 10 + (i % 5) * 74;
            var by = L(-20, 34 + i / 5 * 22, p);
            Block(c, bx, by, 68, 16, fs[i], fs[i] == root ? Green : Sky, Black);
        }
        c.Text($"ルート (/) は {root}", 10, 84, Green);
        c.Text("ディストリの既定:", 10, 104, White, FontSize.Small);
        var defaults = DistroCatalog.All.Where(d => d.Key is "ubuntu" or "fedora" or "rhel" or "leap").ToList();
        for (var i = 0; i < defaults.Count; i++)
            c.Text($"{defaults[i].Name} {defaults[i].RootFs}{(defaults[i].IsVerified("RootFs") ? "" : "?")}", 104 + (i % 2) * 140, 104 + i / 2 * 12, Silver, FontSize.Small);
        c.Text("? = 出典未確認 (一般的な既定値)", 228, 132, Slate, FontSize.Small);
    }

    private static void S6Proc(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        string[] entries = ["/proc/self/status", "/proc/self/maps", "/proc/self/syscall", "/proc/meminfo", "/proc/cmdline", "/sys/fs/cgroup/", "/sys/kernel/security/lsm"];
        for (var i = 0; i < entries.Length; i++)
        {
            var y = 24 + i * 15;
            var lit = (int)(t / 0.6) % entries.Length == i;
            c.Sprite("file", 14, y, 1);
            c.Text(entries[i], 28, y, lit ? Yellow : White, FontSize.Small);
            if (lit)
            {
                c.Arrow(160, y + 4, 230, 60, Yellow, 2, -(int)(t * 10));
            }
        }
        Block(c, 234, 46, 130, 30, "カーネル", Yellow, Black, Black, FontSize.Normal);
        c.Text("読まれた瞬間に", 240, 84, White, FontSize.Small);
        c.Text("中身を作って返す", 240, 96, White, FontSize.Small);
        c.Text("ディスクには無い", 240, 116, Orange, FontSize.Small);
    }

    private static void S6Mounts(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var types = x.Main?.MountTypes ?? new Dictionary<string, int>();
        Block(c, 160, 22, 64, 18, "/", Green, Black, Black, FontSize.Normal);
        var list = types.Take(8).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var p = Ease(P(t, 0.3 + i * 0.25, 0.5));
            var bx = 8 + (i % 4) * 94;
            var by = 64 + i / 4 * 34;
            if (p <= 0) continue;
            c.Line(192, 40, bx + 44, by, Silver);
            Block(c, bx, L(40, by, p), 88, 18, $"{list[i].Key} ×{list[i].Value}", Sky, Black);
        }
        Tag(c, "実測", 342, 20, true);
        if (list.Count == 0) c.TextCenter("(未取得)", 192, 90, Orange);
    }

    private static void S6Write(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Sprite("app", 20, 30, 2);
        c.Text("write()", 50, 36, White);
        c.Sprite("ram", 130, 40, 4);
        c.Text("ページキャッシュ", 136, 66, White, FontSize.Small);
        var k = Loop(t, 6);
        var dirty = Math.Min(6, (int)(k / 0.5));
        var flushed = k > 4;
        for (var i = 0; i < 6; i++)
            c.Fill(136 + i * 9, 80, 7, 10, i < dirty ? (flushed ? Green : Red) : Slate);
        c.Text(flushed ? "書き出し済み" : "まだディスクに無い (dirty)", 136, 94, flushed ? Green : Red, FontSize.Small);
        c.Arrow(96, 44, 126, 48, Yellow);
        c.Sprite("disk", 300, 40, 3);
        if (flushed) Packet(c, 196, 84, 310, 60, P(k, 4, 1.2), Green, 4);
        c.Text("あとでまとめて", 296, 76, White, FontSize.Small);
    }

    /*================================================================ ステージ 7 */

    private static void S7Socket(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        string[] layers = ["アプリ", "ソケット", "TCP / UDP", "IP", "netfilter", "qdisc (待ち行列)", "ドライバー", "NIC"];
        for (var i = 0; i < layers.Length; i++)
        {
            var y = 18 + i * 15;
            Block(c, 20, y, 150, 13, layers[i], i == 0 ? Green : i == layers.Length - 1 ? Slate : Sky, Black);
        }
        var k = Loop(t, 3) / 3;
        Packet(c, 180, 24, 180, 128, k, Yellow, 5);
        c.Text("送る ↓", 188, 70, Yellow, FontSize.Small);
        c.Text($"この qdisc の既定: {x.V("net.qdisc")}", 220, 104, White, FontSize.Small);
        c.Text($"NIC: {x.P("net.ifaces")}", 220, 118, White, FontSize.Small);
        Tag(c, "実測", 342, 132, true);
    }

    private static void S7Netfilter(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 8, 60, 70, 18, "届いた", Slate, White);
        Block(c, 90, 60, 80, 18, "prerouting", Sky, Black);
        Block(c, 186, 60, 60, 18, "経路判断", Yellow, Black);
        Block(c, 262, 30, 60, 18, "input", Green, Black);
        Block(c, 262, 90, 60, 18, "forward", Orange, Black);
        Block(c, 330, 30, 48, 18, "アプリ", Green, Black);
        Block(c, 186, 116, 80, 18, "postrouting", Pink, Black);
        Block(c, 100, 20, 60, 18, "output", Lavender, Black);
        c.Arrow(78, 69, 89, 69, White);
        c.Arrow(170, 69, 185, 69, White);
        c.Arrow(246, 66, 261, 40, White);
        c.Arrow(246, 72, 261, 98, White);
        c.Arrow(322, 39, 329, 39, White);
        c.Arrow(292, 108, 266, 120, White);
        c.Arrow(160, 30, 200, 115, Lavender, 2, -(int)(t * 8));
        var k = (int)(t / 2.5) % 2;
        var p = Loop(t, 2.5) / 2.5;
        if (k == 0) Packet(c, 40, 69, 350, 39, p, Yellow, 4);
        else Packet(c, 40, 69, 226, 125, p, Orange, 4);
        c.Text("nftables は各フックに規則を置く", 8, 132, Silver, FontSize.Small);
    }

    private static void S7Napi(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Sprite("chip", 20, 40, 3);
        c.Text("NIC", 30, 76, White, FontSize.Small);
        var k = Loop(t, 5);
        for (var i = 0; i < 10; i++)
        {
            var qx = 70 + i * 12 - (int)(k * 40) % 12;
            c.Fill(qx, 52, 8, 8, Yellow);
        }
        if (k < 0.6 && Blink(t, 4)) c.Label("割り込み!", 60, 30, White, Red);
        if (k > 0.6)
        {
            c.Label("割り込みを止めて、まとめて回収 (poll)", 60, 30, Black, Green);
            var batch = (int)((k - 0.6) / 0.5) % 4;
            for (var i = 0; i < 4; i++) c.Fill(220 + i * 12, 52, 8, 8, i <= batch ? Green : Slate);
            c.Text($"予算 (budget) まで", 220, 66, White, FontSize.Small);
        }
        if (k > 4) c.Label("終わったら割り込みを戻す", 60, 96, Black, Sky);
    }

    private static void S7Cc(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("送る量の変わり方 (イメージ)", 8, 18, Yellow, FontSize.Small);
        c.Fill(20, 120, 340, 1, Silver);
        c.Fill(20, 34, 1, 86, Silver);
        var span = Math.Min(340, (int)(t * 120));
        for (var px = 0; px < span; px++)
        {
            var phase = px % 110 / 110.0;
            var cubic = 60 + (int)(Math.Pow(phase - 0.5, 3) * 160) + 20;
            var reno = 40 + (int)(phase * 70);
            c.Pixel(20 + px, 120 - Math.Clamp(cubic, 0, 84), Green);
            c.Pixel(20 + px, 120 - Math.Clamp(reno, 0, 84), Orange);
        }
        c.Text("cubic", 300, 34, Green, FontSize.Small);
        c.Text("reno", 300, 46, Orange, FontSize.Small);
        c.Text($"使用中: {x.V("net.cc")} / 選べる: {x.V("net.cc.avail")}", 24, 126, White, FontSize.Small);
        Tag(c, "イメージ", 240, 18, false);
    }

    private static void S7Listen(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var n = int.TryParse(x.V("net.listen"), out var v) ? v : 0;
        c.Text("待ち受け中のソケット (/proc/net/tcp と tcp6 の状態 0A を数えた)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < 24; i++)
        {
            var bx = 20 + (i % 12) * 28;
            var by = 40 + i / 12 * 30;
            var on = i < n;
            c.Fill(bx, by, 22, 20, on ? Green : Slate);
            c.Rect(bx, by, 22, 20, Black);
            if (on && Blink(t + i * 0.1, 1)) c.Fill(bx + 9, by + 7, 4, 4, Yellow);
        }
        c.Text($"{n} 個が LISTEN", 20, 110, Green);
        Tag(c, "実測", 342, 110, true);
    }

    /*================================================================ ステージ 8 */

    private static void S8Ns(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var have = x.Main?.Namespaces ?? [];
        var kinds = KernelFacts.Namespaces;
        for (var i = 0; i < kinds.Count; i++)
        {
            var bx = 8 + (i % 4) * 93;
            var by = 22 + i / 4 * 56;
            var p = Ease(P(t, i * 0.15, 0.4));
            if (p <= 0) continue;
            var ok = have.Contains(kinds[i].Proc);
            Block(c, bx, by, 88, 18, $"{kinds[i].Name} ({kinds[i].Proc})", ok ? Pink : Slate, Black);
            c.Text(kinds[i].Isolates, bx + 2, by + 22, White, FontSize.Small);
            c.Text($"{kinds[i].Since} から", bx + 2, by + 34, Silver, FontSize.Small);
            if (ok) Check(c, bx + 76, by + 34);
        }
        Tag(c, "✓ = この WSL で確認", 250, 132, true);
    }

    private static void S8PidNs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var r = ExperimentReader.PidNs(x.Facts.Exp("pidns"));
        var outer = r?.OuterProcs ?? 0;
        var inner = r?.InnerProcs ?? 0;
        c.Window(8, 20, 368, 120, Black, Silver);
        c.Text($"外の世界: プロセス {outer} 個", 16, 26, Silver, FontSize.Small);
        for (var i = 0; i < Math.Min(outer, 120); i++)
            c.Fill(16 + (i % 30) * 6, 40 + i / 30 * 6, 4, 4, Slate);
        var p = Ease(P(t, 0.5, 0.8));
        var bw = L(10, 160, p);
        c.Window(200, 60, bw, 70, Navy, Pink);
        if (p >= 1)
        {
            c.Text("新しい PID 名前空間", 208, 66, Pink, FontSize.Small);
            for (var i = 0; i < inner; i++)
            {
                c.Fill(212 + i * 30, 86, 22, 22, i == 0 ? Yellow : Sky);
                c.TextCenter(i == 0 ? (r?.InnerPid ?? 1).ToString() : "", 223 + i * 30, 92, Black);
            }
            c.Text($"中から見えるのは {inner} 個", 208, 114, White, FontSize.Small);
        }
        Tag(c, "実測", 300, 26, true);
    }

    private static void S8Uts(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var lines = x.Facts.Exp("uts");
        var inner = ExperimentReader.Get(lines, "inner");
        c.Window(10, 30, 170, 80, Black, Silver);
        c.Text("外 (ホスト)", 18, 36, Silver, FontSize.Small);
        c.Text("hostname = (このPCの名前)", 18, 56, White, FontSize.Small);
        c.Text("変わらない", 18, 80, Green);
        c.Window(200, 30, 174, 80, Navy, Pink);
        c.Text("UTS 名前空間の中", 208, 36, Pink, FontSize.Small);
        var typed = (int)(Math.Max(0, t - 0.8) * 10);
        var show = inner.Length > 0 ? inner[..Math.Min(inner.Length, typed)] : "(未取得)";
        c.Text($"hostname = {show}", 208, 56, Yellow, FontSize.Small);
        Tag(c, "実測", 208, 90, true);
    }

    private static void S8Cgroup(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var ctrls = x.Main?.CgroupControllers ?? [];
        c.Text($"cgroup v2 (/sys/fs/cgroup は {x.V("cgroup.fs")})", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < ctrls.Count && i < 8; i++)
        {
            var y = 34 + i * 12;
            var level = 0.3 + 0.6 * Math.Abs(Math.Sin(t * (0.6 + i * 0.13) + i));
            c.Text(ctrls[i], 10, y, White, FontSize.Small);
            c.Bar(70, y + 2, 160, 6, level, level > 0.8 ? Red : Green);
            c.Fill(70 + 128, y, 1, 10, Yellow);
        }
        c.Text("黄色の線 = 上限", 240, 40, Yellow, FontSize.Small);
        Tag(c, "量はイメージ・種類は実測", 240, 80, false);
        c.Text($"自分の cgroup: {x.V("cgroup.self")}", 240, 60, Silver, FontSize.Small);
        Tag(c, "実測", 342, 126, true);
    }

    private static void S8Caps(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var (root, nobody, _, _) = ExperimentReader.Caps(x.Facts.Exp("caps"));
        Row(c, 22, "root", root, t);
        Row(c, 60, "nobody", nobody, t);
        var cur = Capabilities.Names[(int)(t / 0.3) % Capabilities.Names.Count];
        c.Label(cur, 10, 100, Black, Yellow);
        c.Text("41 個に分かれた root の力 (capabilities(7))", 10, 120, Silver, FontSize.Small);
        Tag(c, "実測", 342, 120, true);

        static void Row(PixelCanvas c, int y, string who, IReadOnlyList<string> have, double t)
        {
            c.Text($"{who} : {have.Count} 個", 10, y, White, FontSize.Small);
            for (var i = 0; i < Capabilities.Names.Count; i++)
            {
                var on = have.Contains(Capabilities.Names[i]);
                c.Fill(10 + i * 9, y + 12, 7, 12, on ? Green : Slate);
            }
        }
    }

    private static void S8Lsm(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Name, string Cfg)[] lsms = [("SELinux", "CONFIG_SECURITY_SELINUX"), ("AppArmor", "CONFIG_SECURITY_APPARMOR"), ("Landlock", "CONFIG_SECURITY_LANDLOCK"), ("BPF LSM", "CONFIG_BPF_LSM")];
        for (var i = 0; i < lsms.Length; i++)
        {
            var bx = 12 + i * 92;
            c.Sprite("shield", bx + 30, 26, 2);
            c.TextCenter(lsms[i].Name, bx + 40, 54, White, FontSize.Small);
            var built = x.Main?.ConfigOn(lsms[i].Cfg) == true;
            c.TextCenter(built ? "組み込み: あり" : "組み込み: ?", bx + 40, 66, built ? Green : Silver, FontSize.Small);
        }
        c.Window(12, 84, 360, 40, Black, Pink);
        c.Text($"動いている LSM (/sys/kernel/security/lsm): {x.P("lsm")}", 20, 90, White, FontSize.Small);
        c.Text($"SELinux の状態: {(x.V("selinux") is { Length: > 0 } s && s != LinuxQuest.Core.Content.LabFacts.Missing ? s : "-")}", 20, 104, Silver, FontSize.Small);
        Tag(c, "実測", 342, 130, true);
    }

    private static void S8Container(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("コンテナ", 60, 18, Pink);
        for (var i = 0; i < 3; i++) c.Sprite("cube", 20 + i * 52, 40, 4);
        Block(c, 16, 70, 156, 16, "名前空間 + cgroup + 権限", Pink, Black);
        Block(c, 16, 92, 156, 22, "カーネル (1 つを共有)", Yellow, Black, Black, FontSize.Normal);
        c.Text("仮想マシン", 250, 18, Sky);
        for (var i = 0; i < 2; i++)
        {
            var bx = 210 + i * 84;
            Block(c, bx, 40, 76, 16, "アプリ", Green, Black);
            Block(c, bx, 58, 76, 16, "カーネル", Yellow, Black);
        }
        Block(c, 210, 92, 160, 22, "ハイパーバイザー", Lavender, Black, Black, FontSize.Normal);
        c.Text("軽い・速い", 50, 122, Green, FontSize.Small);
        c.Text("カーネルごと分かれる", 230, 122, Silver, FontSize.Small);
    }
}
