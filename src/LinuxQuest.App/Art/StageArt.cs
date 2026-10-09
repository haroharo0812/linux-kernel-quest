using LinuxQuest.App.Engine;
using LinuxQuest.Core.Content;
using LinuxQuest.Core.Lab;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Art;

/// <summary>アニメーションが参照するもの (実機ラボの結果と最新情報)。</summary>
public sealed record ArtContext(LabFacts Facts)
{
    public LabSnapshot Lab => Facts.Lab;
    public ProbeResult? Main => Facts.Main;
    public string P(string key) => Facts.Placeholders().TryGetValue(key, out var v) ? v : LabFacts.Missing;
    public string V(string key) => Main?[key] is { Length: > 0 } v ? v : LabFacts.Missing;
    public IReadOnlyList<ProbeResult> Distros => Lab.Results.Where(r => r.IsComplete).ToList();
}

/// <summary>
/// ステージの各コマのアニメーション。Scene 名ごとに 1 つの描画関数を持ち、
/// t (その場面に入ってからの秒数) だけで絵が決まる (= 何度描いても同じ絵になる)。
/// 描いてよい範囲は y = <see cref="Top"/>〜<see cref="Bottom"/> (上は見出し帯、下は会話窓)。
/// 実機ラボの値が無いときは「(未取得)」を描き、例外にしない。
/// </summary>
public static partial class StageArt
{
    public const int Top = 14;
    public const int Bottom = 146;
    public const int AreaH = Bottom - Top;

    private delegate void Painter(PixelCanvas c, double t, ArtContext x);

    private static readonly Dictionary<string, Painter> Painters = new()
    {
        ["s1_power"] = S1Power, ["s1_chain"] = S1Chain, ["s1_wsl"] = S1Wsl, ["s1_dmesg"] = S1Dmesg,
        ["s1_rest"] = S1Rest, ["s1_init"] = S1Init, ["s1_pid1"] = S1Pid1, ["s1_systemd"] = S1Systemd,

        ["s2_rings"] = S2Rings, ["s2_entry"] = S2Entry, ["s2_table"] = S2Table, ["s2_live"] = S2Live,
        ["s2_wait"] = S2Wait, ["s2_modules"] = S2Modules,

        ["s3_fork"] = S3Fork, ["s3_exec"] = S3Exec, ["s3_task"] = S3Task, ["s3_states"] = S3States,
        ["s3_tree"] = S3Tree, ["s3_zombie"] = S3Zombie,

        ["s4_cpu"] = S4Cpu, ["s4_eevdf"] = S4Eevdf, ["s4_weight"] = S4Weight, ["s4_experiment"] = S4Experiment,
        ["s4_preempt"] = S4Preempt, ["s4_ext"] = S4Ext,

        ["s5_virtual"] = S5Virtual, ["s5_maps"] = S5Maps, ["s5_pagetable"] = S5PageTable, ["s5_walk"] = S5Walk,
        ["s5_cache"] = S5Cache, ["s5_oom"] = S5Oom,

        ["s6_vfs"] = S6Vfs, ["s6_fs"] = S6Fs, ["s6_proc"] = S6Proc, ["s6_mounts"] = S6Mounts, ["s6_write"] = S6Write,

        ["s7_socket"] = S7Socket, ["s7_netfilter"] = S7Netfilter, ["s7_napi"] = S7Napi, ["s7_cc"] = S7Cc, ["s7_listen"] = S7Listen,

        ["s8_ns"] = S8Ns, ["s8_pidns"] = S8PidNs, ["s8_uts"] = S8Uts, ["s8_cgroup"] = S8Cgroup, ["s8_caps"] = S8Caps,
        ["s8_lsm"] = S8Lsm, ["s8_container"] = S8Container,

        ["s9_layers"] = S9Layers, ["s9_shared"] = S9Shared, ["s9_kernels"] = S9Kernels, ["s9_userland"] = S9Userland,
        ["s9_rust"] = S9Rust, ["s9_families"] = S9Families, ["s9_alpine"] = S9Alpine, ["s9_release"] = S9Release,
    };

    public static bool Has(string scene) => Painters.ContainsKey(scene);

    public static IEnumerable<string> SceneNames => Painters.Keys;

    public static void Draw(string scene, PixelCanvas c, double t, ArtContext x)
    {
        if (Painters.TryGetValue(scene, out var p)) p(c, t, x);
        else
        {
            Bg(c, Black);
            c.TextCenter($"(未定義の場面 {scene})", 192, 70, Red);
        }
    }

    /*================================================================ 共通の小道具 */

    private static double P(double t, double start, double dur) => Math.Clamp((t - start) / dur, 0, 1);

    private static int L(int a, int b, double p) => a + (int)Math.Round((b - a) * p);

    private static double Ease(double p) => p < 0.5 ? 2 * p * p : 1 - Math.Pow(-2 * p + 2, 2) / 2;

    private static bool Blink(double t, double hz = 2) => (int)(t * hz * 2) % 2 == 0;

    private static double Loop(double t, double period) => t % period;

    private static void Bg(PixelCanvas c, int color) => c.Fill(0, Top, PixelCanvas.W, AreaH, color);

    private static void Grid(PixelCanvas c, int bg, int line, int step = 12)
    {
        Bg(c, bg);
        for (var x = 0; x < PixelCanvas.W; x += step) c.Fill(x, Top, 1, AreaH, line);
        for (var y = Top; y < Bottom; y += step) c.Fill(0, y, PixelCanvas.W, 1, line);
    }

    private static int Bob(double t, double speed = 3) => (int)(Math.Sin(t * speed * Math.PI) * 1.5);

    /// <summary>案内役のペンギン。</summary>
    private static void Penguin(PixelCanvas c, int x, int y, double t, bool walking = false, bool flip = false, int scale = 2) =>
        c.Sprite(walking && (int)(t * 6) % 2 == 1 ? "penguin2" : "penguin", x, y + (walking ? 0 : Bob(t, 1)), scale, flip);

    private static void Gear(PixelCanvas c, int x, int y, double t, int scale = 2, string? remap = null) =>
        c.Sprite("gear", x, y, scale, (int)(t * 6) % 2 == 1, remap);

    private static void Packet(PixelCanvas c, int x0, int y0, int x1, int y1, double p, int color, int size = 4)
    {
        var x = L(x0, x1, p);
        var y = L(y0, y1, p);
        c.Fill(x - size / 2, y - size / 2, size, size, color);
        c.Rect(x - size / 2 - 1, y - size / 2 - 1, size + 2, size + 2, Black);
    }

    private static void Check(PixelCanvas c, int x, int y, int color = Green)
    {
        c.Line(x, y + 3, x + 2, y + 5, color);
        c.Line(x + 2, y + 5, x + 7, y, color);
        c.Line(x, y + 4, x + 2, y + 6, color);
        c.Line(x + 2, y + 6, x + 7, y + 1, color);
    }

    private static void Cross(PixelCanvas c, int x, int y, int size = 7, int color = Red)
    {
        c.Line(x, y, x + size, y + size, color);
        c.Line(x + 1, y, x + size + 1, y + size, color);
        c.Line(x + size, y, x, y + size, color);
        c.Line(x + size + 1, y, x + 1, y + size, color);
    }

    private static void Bubble(PixelCanvas c, int x, int y, string text, int tailX, int tailY, FontSize size = FontSize.Small)
    {
        var lines = text.Split('\n');
        var w = lines.Max(l => PixelCanvas.Measure(l, size)) + 8;
        var lh = PixelCanvas.LineHeight(size);
        var h = lines.Length * lh + 6;
        c.Line(tailX, tailY, x + w / 2 - 3, y + h - 1, Black);
        c.Line(tailX + 1, tailY, x + w / 2 + 3, y + h - 1, Black);
        c.Fill(x, y, w, h, White);
        c.Rect(x, y, w, h, Black);
        for (var i = 0; i < lines.Length; i++) c.Text(lines[i], x + 4, y + 3 + i * lh, Black, size);
    }

    /// <summary>名前付きの箱。</summary>
    private static void Block(PixelCanvas c, int x, int y, int w, int h, string text, int bg, int fg = White, int border = Black, FontSize size = FontSize.Small)
    {
        c.Fill(x, y, w, h, bg);
        c.Rect(x, y, w, h, border);
        c.Fill(x + 1, y + h - 2, w - 2, 1, Black);
        if (text.Length > 0)
            c.TextCenter(PixelCanvas.Ellipsis(text, w - 4, size), x + w / 2, y + (h - PixelCanvas.LineHeight(size)) / 2 + 1, fg, size);
    }

    /// <summary>端末風の黒い窓に、行を上から並べる (はみ出す分は … で切る)。</summary>
    private static void Terminal(PixelCanvas c, int x0, int y0, int w, int h, string title, IReadOnlyList<(string Text, int Color)> lines, int shown = int.MaxValue)
    {
        c.AppWindow(x0, y0, w, h, title, Slate, Black);
        var max = (h - 16) / 10;
        var visible = lines.Take(Math.Min(shown, lines.Count)).ToList();
        var first = Math.Max(0, visible.Count - max);
        for (var i = first; i < visible.Count; i++)
            c.Text(PixelCanvas.Ellipsis(visible[i].Text, w - 10, FontSize.Small), x0 + 5, y0 + 15 + (i - first) * 10, visible[i].Color, FontSize.Small);
    }

    /// <summary>「実測」「イメージ」などの小さな札。</summary>
    private static void Tag(PixelCanvas c, string text, int x, int y, bool measured)
    {
        c.Label(text, x, y, Black, measured ? Green : Lavender);
    }

    /// <summary>ディストリ名を短く (Ubuntu-26.04 → Ubuntu 26.04)。</summary>
    private static string Short(ProbeResult r) => r.Distro;
}
