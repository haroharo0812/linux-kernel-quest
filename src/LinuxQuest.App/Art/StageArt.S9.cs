using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Live;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Art;

/// <summary>ステージ 9: ディストリの大陸。</summary>
public static partial class StageArt
{
    private static void S9Layers(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Name, string Ex, int Color)[] layers =
        [
            ("Linux カーネル", "uname -r", Yellow),
            ("C ライブラリ", "glibc / musl", Sky),
            ("init", "systemd / OpenRC", Green),
            ("パッケージ管理", "apt / dnf / zypper / pacman / apk", Orange),
            ("アプリと設定", "シェル・coreutils・既定の設定", Pink),
        ];
        for (var i = 0; i < layers.Length; i++)
        {
            var p = Ease(P(t, i * 0.4, 0.5));
            if (p <= 0) continue;
            var y = L(-20, 118 - i * 22, p);
            Block(c, 30, y, 150, 18, layers[i].Name, layers[i].Color, Black);
            if (p >= 1) c.Text(layers[i].Ex, 190, y + 4, White, FontSize.Small);
        }
        Penguin(c, 330, 90, t);
        c.Text("= ディストリ", 300, 120, Yellow, FontSize.Small);
    }

    private static void S9Shared(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var ds = x.Distros;
        var shared = x.Lab.SharedKernel;
        Block(c, 20, 110, 344, 22, $"カーネル {x.P("kernel")} ({(shared ? "全部同じ" : "別々")})", Yellow, Black, Black, FontSize.Normal);
        for (var i = 0; i < ds.Count && i < 5; i++)
        {
            var bx = 20 + i * 70;
            var p = Ease(P(t, i * 0.3, 0.5));
            var by = L(-40, 30, p);
            Block(c, bx, by, 64, 60, "", Sky, Black);
            c.TextCenter(PixelCanvas.Ellipsis(Short(ds[i]), 62, FontSize.Small), bx + 32, by + 6, Black, FontSize.Small);
            c.TextCenter(ds[i].PackageCount.Tool, bx + 32, by + 22, Navy, FontSize.Small);
            c.TextCenter(ds[i].Libc.Name + " " + ds[i].Libc.Version, bx + 32, by + 36, Navy, FontSize.Small);
            if (p >= 1) c.Line(bx + 32, by + 60, bx + 32, 109, Yellow, 2, -(int)(t * 8));
        }
        Tag(c, "実測", 342, 18, true);
    }

    private static void S9Kernels(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        // 6.10 〜 7.4 を横軸に (6.x は 6.10〜6.19、7.x は 7.0〜)
        double Pos(string v)
        {
            var parts = v.Split('.', '-', ' ');
            if (parts.Length < 2 || !int.TryParse(parts[0], out var a) || !int.TryParse(parts[1], out var b)) return -1;
            var idx = a == 6 ? b - 10 : a == 7 ? 10 + b : -1;
            return idx;
        }
        int X(double idx) => 20 + (int)(idx * 24);
        c.Fill(20, 100, 344, 2, Silver);
        for (var i = 0; i <= 14; i++)
        {
            var label = i < 10 ? $"6.{i + 10}" : $"7.{i - 10}";
            c.Fill(X(i), 96, 1, 8, Silver);
            if (i % 2 == 0 || i == 10) c.Text(label, X(i) - 8, 106, i == 10 ? Yellow : Silver, FontSize.Small);
        }
        (string Name, string Kernel, int Color)[] flags =
        [
            ("Debian 13", "6.12", Pink), ("RHEL 10", "6.12", Red), ("Leap 16", "6.12", Green), ("WSL", x.P("kernel"), Lavender),
            ("Alpine 3.24", "6.18", Sky), ("Fedora 44", "6.19", Sky), ("Ubuntu 26.04", "7.0", Orange),
        ];
        var stacks = new Dictionary<int, int>();
        for (var i = 0; i < flags.Length; i++)
        {
            var idx = Pos(flags[i].Kernel);
            if (idx < 0 || t < i * 0.25) continue;
            var px = X(idx);
            var n = stacks.GetValueOrDefault(px);
            stacks[px] = n + 1;
            var py = 22 + i * 11;
            c.Line(px, py + 10, px, 96, flags[i].Color);
            c.Label(flags[i].Name, px + 2, py, Black, flags[i].Color);
        }
        var live = x.Facts.Live;
        if (live.Stable is { } st && Pos(st.Version) >= 0 && t > 2)
        {
            var px = X(Pos(st.Version));
            c.Fill(px, 22, 2, 76, Yellow);
            c.Label($"最新の安定版 {st.Version}", Math.Min(px + 4, 290), 117, Black, Yellow);
        }
        c.Text(live.FromNetwork ? $"最新情報: {live.FetchedAt:MM/dd HH:mm} 取得" : $"最新情報: 控え ({live.FetchedAt:yyyy-MM-dd})", 20, 130, Silver, FontSize.Small);
    }

    private static void S9Userland(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var ds = x.Distros.Take(4).ToList();
        string[] rows = ["PID 1", "systemd", "libc", "パッケージ", "coreutils", "/bin/sh"];
        c.Fill(6, 18, 372, 12, Slate);
        c.Text("(実測)", 10, 19, Green, FontSize.Small);
        var colW = ds.Count == 0 ? 0 : 300 / ds.Count;
        for (var j = 0; j < ds.Count; j++)
            c.Text(PixelCanvas.Ellipsis(Short(ds[j]), colW - 4, FontSize.Small), 80 + j * colW, 19, Yellow, FontSize.Small);
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 36 + i * 17;
            if (t < i * 0.25) break;
            c.Text(rows[i], 10, y, Sky, FontSize.Small);
            for (var j = 0; j < ds.Count; j++)
            {
                var r = ds[j];
                var v = i switch
                {
                    0 => r.Pid1IsSystemd ? "systemd" : r.Pid1.Split('(')[0],
                    1 => r.SystemdVersion.Length > 0 ? r.SystemdVersion : "-",
                    2 => $"{r.Libc.Name} {r.Libc.Version}",
                    3 => $"{r.PackageCount.Tool} {r.PackageCount.Count}",
                    4 => r.RustCoreutils ? "Rust (uutils)" : "GNU",
                    _ => r["shell"].Split('/').Last(),
                };
                var hot = (i == 4 && r.RustCoreutils) || (i == 0 && !r.Pid1IsSystemd);
                c.Text(PixelCanvas.Ellipsis(v, colW - 4, FontSize.Small), 80 + j * colW, y, hot ? Orange : White, FontSize.Small);
            }
        }
        if (ds.Count == 0) c.TextCenter("(未取得)", 192, 80, Orange);
    }

    private static void S9Rust(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var ds = x.Distros;
        c.Text("ls の実体 (readlink -f $(command -v ls))", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < ds.Count && i < 4; i++)
        {
            var y = 34 + i * 22;
            var r = ds[i];
            c.Text(PixelCanvas.Ellipsis(Short(r), 100, FontSize.Small), 8, y + 3, White, FontSize.Small);
            Block(c, 112, y, 230, 16, r["coreutils"], r.RustCoreutils ? Orange : Slate, r.RustCoreutils ? Black : White);
            if (r.RustCoreutils) Gear(c, 348, y, t, 1, "59");
        }
        c.Text("オレンジ = Rust 製 coreutils (uutils)", 8, 126, Orange, FontSize.Small);
        Tag(c, "実測", 342, 126, true);
    }

    private static void S9Families(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Root, string[] Kids, string Tool, int Color)[] fam =
        [
            ("Debian", ["Ubuntu", "Mint"], "deb / apt", Pink),
            ("Fedora", ["RHEL", "Alma", "Rocky", "Oracle"], "rpm / dnf", Red),
            ("SUSE", ["Leap", "Tumbleweed"], "rpm / zypper", Green),
            ("Arch", [], "pacman", Sky),
            ("Alpine", [], "apk", Lavender),
        ];
        for (var i = 0; i < fam.Length; i++)
        {
            var y = 20 + i * 25;
            if (t < i * 0.4) break;
            if (fam[i].Kids.Length > 0) c.Line(68, y + 8, 74 + (fam[i].Kids.Length - 1) * 56, y + 8, Silver);
            Block(c, 8, y, 60, 16, fam[i].Root, fam[i].Color, Black);
            for (var k = 0; k < fam[i].Kids.Length; k++)
                Block(c, 74 + k * 56, y, 52, 16, fam[i].Kids[k], Navy, White, fam[i].Color);
            c.Label(fam[i].Tool, 310, y + 3, Black, fam[i].Color);
        }
    }

    private static void S9Alpine(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var picks = new[] { "ubuntu", "rhel", "leap", "alpine" }.Select(DistroCatalog.Get).ToList();
        (string Field, string Label)[] fields = [("Libc", "libc"), ("Init", "init"), ("Package", "パッケージ"), ("Mac", "強制アクセス制御"), ("RootFs", "既定の FS")];
        c.Fill(6, 18, 372, 12, Slate);
        for (var j = 0; j < picks.Count; j++) c.Text(picks[j].Name, 100 + j * 70, 19, Yellow, FontSize.Small);
        for (var i = 0; i < fields.Length; i++)
        {
            var y = 36 + i * 17;
            c.Text(fields[i].Label, 10, y, Sky, FontSize.Small);
            for (var j = 0; j < picks.Count; j++)
            {
                var d = picks[j];
                var v = DistroCatalog.Value(d, fields[i].Field) + (d.IsVerified(fields[i].Field) ? "" : "?");
                var hot = d.Key == "alpine" && fields[i].Field is "Libc" or "Init";
                c.Text(PixelCanvas.Ellipsis(v, 68, FontSize.Small), 100 + j * 70, y, hot ? Orange : White, FontSize.Small);
            }
        }
        c.Text("? = 出典未確認 (一般的な既定値)  出典はディストリ図鑑で", 10, 126, Slate, FontSize.Small);
    }

    private static void S9Release(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var live = x.Facts.Live;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var y0 = new DateOnly(2024, 1, 1);
        var y1 = new DateOnly(2036, 1, 1);
        int X(DateOnly d) => 96 + (int)(270 * (d.DayNumber - y0.DayNumber) / (double)(y1.DayNumber - y0.DayNumber));
        for (var yr = 2024; yr <= 2036; yr += 2)
        {
            var px = X(new DateOnly(yr, 1, 1));
            c.Fill(px, 30, 1, 96, Slate);
            c.Text(yr.ToString(), px - 10, 128, Silver, FontSize.Small);
        }
        (string Label, string Product, int Color)[] rows =
        [
            ("Ubuntu LTS", "ubuntu", Orange), ("Debian", "debian", Pink), ("Fedora", "fedora", Sky), ("RHEL", "rhel", Red),
            ("Alma", "almalinux", Red), ("Leap", "opensuse", Green), ("Alpine", "alpine-linux", Lavender),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 32 + i * 13;
            c.Text(rows[i].Label, 8, y, White, FontSize.Small);
            var cur = live.CurrentOf(rows[i].Product, today);
            if (cur is null || !DateOnly.TryParse(cur.ReleaseDate, out var rel)) { c.Text("-", 100, y, Slate, FontSize.Small); continue; }
            var end = DateOnly.TryParse(cur.Eol, out var e) ? e : y1;
            var p = Ease(P(t, 0.2 + i * 0.2, 0.6));
            var x0 = Math.Max(96, X(rel));
            var w = (int)((Math.Min(X(end), 366) - x0) * p);
            c.Fill(x0, y + 1, Math.Max(2, w), 8, rows[i].Color);
            if (p >= 1) c.Text(cur.Cycle, x0 + 2, y, Black, FontSize.Small);
        }
        var tx = X(today);
        c.Fill(tx, 26, 1, 102, Yellow);
        c.Text("今日", tx - 8, 18, Yellow, FontSize.Small);
        c.Text("Arch・Tumbleweed はローリング", 230, 18, Silver, FontSize.Small);
    }
}
