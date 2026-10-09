using System.Collections.Concurrent;
using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Lab;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Scenes;

/// <summary>
/// 実機ラボ。この PC の WSL のディストリビューションで診断スクリプトと実験を本当に動かし、結果を見せる。
/// スクリプトは読むだけ (実験も一時的な名前空間と CPU 負荷だけ) で、ディストリの中身は変えない。
/// </summary>
public sealed class LabScene : Scene
{
    public static readonly string[] Tabs = ["概要", "カーネル", "プロセス", "メモリ", "隔離", "実験", "比較"];

    private readonly Func<Scene> _back;
    private List<string> _distros = [];
    private bool _listing;
    private int _sel;
    private int _scroll;
    private string _status = "";
    private Task? _job;
    private readonly ConcurrentQueue<Action> _done = new();
    private readonly ConcurrentQueue<string> _progress = new();

    public int Tab { get; set; }

    /// <summary>WSL を使わず、手元の結果だけで描く (テスト・自動撮影用)。</summary>
    public bool Offline { get; init; }

    public bool Busy => _job is { IsCompleted: false };

    public LabScene(Game game, Func<Scene> back, bool offline = false) : base(game)
    {
        _back = back;
        Offline = offline || game.Headless;
        _distros = game.Lab.Results.Select(r => r.Distro).ToList();
        if (!Offline) ListDistros();
        _status = Game.Lab.IsBundled ? "いまは作者の PC の控えを表示中。Enter でこの PC の WSL を調べます。" : "この PC で取った結果を表示中。";
    }

    private void ListDistros()
    {
        _listing = true;
        Task.Run(() =>
        {
            var list = WslRunner.ListDistros().ToList();
            _done.Enqueue(() =>
            {
                _listing = false;
                if (list.Count > 0)
                {
                    var cur = Selected;
                    _distros = list;
                    _sel = Math.Max(0, list.IndexOf(cur ?? ""));
                }
                else if (_distros.Count == 0 || Game.Lab.IsBundled)
                    _status = "WSL のディストリが見つからないので、作者の PC の控えを表示しています。";
            });
        });
    }

    public string? Selected => _sel < _distros.Count ? _distros[_sel] : null;

    public ProbeResult? Current => Selected is null ? null : Game.Lab.Find(Selected);

    public void SelectDistro(int i) => _sel = Math.Clamp(i, 0, Math.Max(0, _distros.Count - 1));

    public override void Update(double dt)
    {
        base.Update(dt);
        while (_done.TryDequeue(out var a)) a();
        while (_progress.TryDequeue(out var p)) _status = p;
    }

    private void RunProbe(IReadOnlyList<string> targets)
    {
        if (Busy || Offline || targets.Count == 0) return;
        Game.Sfx.Play(Sound.Confirm);
        _job = Task.Run(() =>
        {
            foreach (var d in targets)
            {
                var r = LabSnapshot.Capture(d, withExperiments: false, s => _progress.Enqueue(s));
                _done.Enqueue(() =>
                {
                    if (r.IsComplete)
                    {
                        Game.UpdateLab(r);
                        _status = $"{d}: 診断しました ({DateTime.Now:HH:mm:ss})";
                    }
                    else _status = $"{d}: 結果が不完全でした (起動に失敗した可能性)";
                });
            }
            _done.Enqueue(() => Game.Sfx.Play(Sound.Correct));
        });
    }

    private void RunExperiment(int index)
    {
        if (Busy || Offline || Selected is not { } d || index >= ProbeScript.Experiments.Count) return;
        var e = ProbeScript.Experiments[index];
        Game.Sfx.Play(Sound.Confirm);
        _status = $"{d}: {e.Title} を実行中…";
        var needProbe = Game.Lab.IsBundled || Game.Lab.Find(d) is null;
        _job = Task.Run(() =>
        {
            // まだこの PC で診断していないなら、先に診断してから実験結果を付ける
            var fresh = needProbe ? LabSnapshot.Capture(d, false, s => _progress.Enqueue(s)) : null;
            _progress.Enqueue($"{d}: {e.Title} を実行中…");
            var lines = LabSnapshot.RunExperiment(d, e);
            _done.Enqueue(() =>
            {
                var r = fresh ?? Game.Lab.Find(d) ?? new ProbeResult { Distro = d };
                r.Experiments[e.Id] = lines;
                Game.UpdateLab(r);
                _status = $"{d}: {e.Title} が終わりました";
                Game.Sfx.Play(Sound.Correct);
            });
        });
    }

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "実機ラボ (WSL)", Game.Lab.IsBundled ? "控えを表示中" : $"この PC {Game.Lab.CapturedAt:MM/dd HH:mm}", Green);

        // 左: ディストリ一覧
        c.Window(2, 16, 104, 132, Black, Silver);
        c.Text(_listing ? "WSL を確認中…" : "ディストリ", 8, 20, Yellow, FontSize.Small);
        for (var i = 0; i < _distros.Count && i < 10; i++)
        {
            var y = 34 + i * 11;
            var name = _distros[i];
            var r = Game.Lab.Find(name);
            if (i == _sel) c.Fill(5, y - 1, 98, 11, Plum);
            c.Fill(8, y + 2, 5, 5, r is { IsComplete: true } ? Green : Slate);
            c.Text(PixelCanvas.Ellipsis(name, 84, FontSize.Small), 16, y, i == _sel ? Yellow : White, FontSize.Small);
        }
        c.Sprite(Busy && (int)(Time * 6) % 2 == 0 ? "penguin2" : "penguin", 40, 110 + (Busy ? (int)(Math.Sin(Time * 10) * 2) : 0), 2, false, "05");

        // 右: タブ
        var tx = 110;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 8;
            c.Fill(tx, 16, w, 12, i == Tab ? Yellow : Slate);
            c.Text(Tabs[i], tx + 4, 17, Black, FontSize.Small);
            tx += w + 2;
        }
        c.Window(108, 29, 274, 119, Black, Yellow);
        if (Tab == 6)
        {
            DrawCompare(c);
        }
        else
        {
        var lines = Body();
        var max = 10;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, lines.Count - max));
        for (var i = 0; i < max && _scroll + i < lines.Count; i++)
        {
            var (text, col) = lines[_scroll + i];
            var tab = text.IndexOf('\t');
            if (tab >= 0)
            {
                c.Text(text[..tab], 114, 34 + i * 11, Sky, FontSize.Small);
                c.Text(PixelCanvas.Ellipsis(text[(tab + 1)..], 200, FontSize.Small), 172, 34 + i * 11, col, FontSize.Small);
            }
            else c.Text(PixelCanvas.Ellipsis(text, 262, FontSize.Small), 114, 34 + i * 11, col, FontSize.Small);
        }
        if (lines.Count > max)
        {
            c.Fill(376, 34, 2, 108, Slate);
            c.Fill(375, 34 + (int)(98 * _scroll / (double)Math.Max(1, lines.Count - max)), 4, 10, Silver);
        }
        }

        // 下: 状態と操作
        c.Window(2, 150, 380, 64, Navy, Green);
        var st = PixelCanvas.Wrap(_status, 360, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 156 + i * 11, Busy ? Yellow : White, FontSize.Small);
        c.Text("↑↓ ディストリ  ←→ タブ  Enter 診断  A 全部診断  PgUp/PgDn スクロール", 10, 182, Silver, FontSize.Small);
        c.Text(Tab == 5 ? "1〜8 で実験を実行 (選んだディストリで)   Esc もどる" : "読むだけのスクリプトを root で実行 (中身は変えない)   Esc もどる", 10, 196, Silver, FontSize.Small);
    }

    /// <summary>今のタブの本文 (行と色)。</summary>
    public List<(string Text, int Color)> Body()
    {
        var r = Current;
        var list = new List<(string, int)>();
        void Add(string s, int col = White) => list.Add((s, col));
        void Kv(string k, string v) => list.Add(($"{k}\t{(v.Length == 0 ? "-" : v)}", White));

        if (r is null)
        {
            Add("まだ診断していません。Enter で診断します。", Orange);
            if (Offline) Add("(この画面では WSL を使いません)", Slate);
            return list;
        }

        switch (Tab)
        {
            case 0:
                Add($"{r.OsName}", Yellow);
                Kv("ID", $"{r.OsId}  (ID_LIKE: {r["os.like"]})");
                Kv("系統", DistroCatalog.FamilyOf(r.OsId, r["os.like"]));
                Kv("カーネル", r.KernelRelease + (r.IsWslKernel ? "  (WSL 用)" : ""));
                Kv("PID 1", r.Pid1IsSystemd ? $"systemd {r.SystemdVersion}" : r.Pid1);
                Kv("libc", $"{r.Libc.Name} {r.Libc.Version}");
                Kv("パッケージ", $"{r.PackageCount.Tool} {r.PackageCount.Count:N0} 個 ({string.Join(" ", r.PackageManagers)})");
                Kv("coreutils", r["coreutils"] + (r.RustCoreutils ? "  ← Rust 製" : ""));
                Kv("/bin/sh", r["shell"]);
                Kv("起動", r["boot.time"]);
                Kv("稼働", $"{r["uptime"]} 秒 / プロセス {r["procs"]} 個");
                Kv("取得", $"{r.CapturedAt:yyyy-MM-dd HH:mm:ss}");
                break;
            case 1:
                Add($"カーネル {r.KernelRelease}", Yellow);
                Add(r["kernel.version"], Silver);
                Add("コマンドライン:", Sky);
                foreach (var l in PixelCanvas.Wrap(r["kernel.cmdline"], 258, FontSize.Small)) Add("  " + l, Silver);
                Add($"=y の設定 {r["cfg.count"]} 個 / モジュール {r.Modules.Count} 個", Sky);
                foreach (var (k, v) in r.KernelConfig) Add($"  {k}={v}", v == "y" ? Green : White);
                Add($"モジュール: {string.Join(" ", r.Modules)}", Silver);
                Add("起動ログ (dmesg):", Sky);
                foreach (var (ts, text) in r.BootLog) Add($"  [{ts:0.000}] {text}", Silver);
                break;
            case 2:
                Add("プロセスの状態", Yellow);
                foreach (var (k, v) in r.ProcessStates.OrderByDescending(kv => kv.Value))
                    Add($"  {k} {v,4} 個  {KernelFacts.ProcessStates.GetValueOrDefault(k, "")}");
                Add($"PID 1 = {r.Pid1}  PID 2 = {r["pid2"]}", Sky);
                Add("/proc/self/status (この診断を読んだ grep 自身):", Sky);
                foreach (var (k, v) in r.Status) Add($"  {k}: {v}", Silver);
                Add("/proc/self/sched:", Sky);
                foreach (var (k, v) in r.Sched) Add($"  {k}: {v}", Silver);
                if (r.CurrentSyscall is { } sc) Add($"/proc/self/syscall の先頭 = {sc} ({Syscalls.Name(sc)})", Green);
                break;
            case 3:
                Add($"ページ {r["pagesize"]} バイト / swappiness {r["swappiness"]} / overcommit {r["overcommit"]}", Yellow);
                Add($"THP: {r["thp"]}", Silver);
                foreach (var name in new[] { "MemTotal", "MemAvailable", "Cached", "AnonPages", "PageTables", "SwapTotal" })
                    Add($"  {name,-13} {r.MemKb(name) / 1024,8:N0} MiB");
                Add($"メモリ地図 ({r["maps.count"]} 区画):", Sky);
                foreach (var m in r.Maps) Add($"  {m.Start:x12} {m.Perms} {m.Kind} {m.Name}", Silver);
                break;
            case 4:
                Add($"名前空間: {string.Join(" ", r.Namespaces)}", Yellow);
                Add($"cgroup ({r["cgroup.fs"]}): {string.Join(" ", r.CgroupControllers)}");
                Add($"自分の cgroup: {r["cgroup.self"]}");
                Add($"LSM: {(r["lsm"].Length == 0 ? "なし" : r["lsm"])}  SELinux: {r["selinux"]}  AppArmor: {r["apparmor"]}");
                var caps = r.EffectiveCapabilities;
                Add($"実効ケーパビリティ {caps.Count} 個:", Sky);
                foreach (var chunk in caps.Chunk(3)) Add("  " + string.Join(" ", chunk.Select(n => n.Replace("CAP_", ""))), Silver);
                Add($"OOM (score adj): {r["oom"]}");
                Add($"ネットワーク: {string.Join(" ", r.NetInterfaces)} / {r["net.cc"]} / LISTEN {r["net.listen"]}");
                break;
            case 5:
                for (var i = 0; i < ProbeScript.Experiments.Count; i++)
                {
                    var e = ProbeScript.Experiments[i];
                    var has = r.Experiments.TryGetValue(e.Id, out var res);
                    Add($"{i + 1}. {e.Title}{(e.NeedsRoot ? " (root)" : "")}", has ? Green : White);
                    Add($"   {Summary(e.Id, res ?? [])}", has ? Silver : Slate);
                }
                break;
        }
        return list;
    }

    /// <summary>実験の結果を 1 行で。</summary>
    public static string Summary(string id, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0) return "まだ実行していません";
        if (ExperimentReader.Error(lines) is { Length: > 0 } err) return "エラー: " + err;
        switch (id)
        {
            case "fork":
                var f = ExperimentReader.Fork(lines);
                return $"親 {f.Parent} → 子 {string.Join(",", f.Children.Select(ch => ch.Pid))}";
            case "syscall":
                var s = ExperimentReader.Syscall(lines);
                return $"読む本人 {string.Join(",", s.Self.Select(Syscalls.Name))} / 待つ親 {(s.WaitingParent is { } w ? Syscalls.Name(w) : "?")} / sleep {(s.Sleeping is { } z ? Syscalls.Name(z) : "?")}";
            case "nice":
                var n = ExperimentReader.Nice(lines);
                return n is null ? "結果を読めません" : $"nice0 {n.MeasuredShare0 * 100:0.0}% (理論 {n.ExpectedShare0 * 100:0.0}%)";
            case "pidns":
                var p = ExperimentReader.PidNs(lines);
                return p is null ? "結果を読めません" : $"外 {p.Value.OuterProcs} 個 / 中は PID {p.Value.InnerPid}・{p.Value.InnerProcs} 個";
            case "uts":
                return $"中のホスト名 = {ExperimentReader.Get(lines, "inner")} (外は変わらず)";
            case "caps":
                var c = ExperimentReader.Caps(lines);
                return $"root {c.Root.Count} 個 / nobody {c.Nobody.Count} 個";
            case "maps":
                var m = ExperimentReader.Maps(lines);
                return $"{m.Count} 区画 (ヒープ {m.Count(x => x.Kind == "ヒープ")}・ライブラリ {m.Count(x => x.Kind == "共有ライブラリ")})";
            case "oom":
                return string.Join(" / ", ExperimentReader.Oom(lines).Select(o => $"{o.Name}:{o.Score}"));
            default:
                return string.Join(" ", lines);
        }
    }

    /// <summary>比較タブの表 (行見出し, 各ディストリの値)。</summary>
    public (IReadOnlyList<string> Columns, IReadOnlyList<(string Label, IReadOnlyList<string> Values)> Rows) CompareTable()
    {
        var rs = Game.Lab.Results.Where(r => r.IsComplete).Take(4).ToList();
        (string Label, Func<ProbeResult, string> Get)[] rows =
        [
            ("カーネル", r => r.KernelRelease.Split('-')[0]),
            ("PID 1", r => r.Pid1IsSystemd ? "systemd" : r.Pid1.Split('(')[0]),
            ("systemd", r => r.SystemdVersion),
            ("libc 版", r => r.Libc.Name == "glibc" ? r.Libc.Version : $"{r.Libc.Name} {r.Libc.Version}"),
            ("パッケージ", r => $"{r.PackageCount.Tool} {r.PackageCount.Count}"),
            ("coreutils", r => r.RustCoreutils ? "Rust" : "GNU"),
            ("/bin/sh", r => r["shell"].Split('/').Last()),
            ("プロセス数", r => r["procs"]),
            ("nice0 実測", r => ExperimentReader.Nice(r.Experiments.GetValueOrDefault("nice") ?? []) is { } n ? $"{n.MeasuredShare0 * 100:0.0}%" : "-"),
        ];
        return (rs.Select(r => r.Distro).ToList(),
            rows.Select(row => (row.Label, (IReadOnlyList<string>)rs.Select(r => row.Get(r) is { Length: > 0 } v ? v : "-").ToList())).ToList());
    }

    private void DrawCompare(PixelCanvas c)
    {
        var (cols, rows) = CompareTable();
        if (cols.Count == 0)
        {
            c.Text("比べる結果がありません", 114, 36, Orange, FontSize.Small);
            return;
        }
        var colW = 210 / cols.Count;
        for (var j = 0; j < cols.Count; j++)
            c.Text(PixelCanvas.Ellipsis(cols[j], colW - 4, FontSize.Small), 168 + j * colW, 34, Yellow, FontSize.Small);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = 45 + i * 9;
            c.Text(rows[i].Label, 114, y, Sky, FontSize.Small);
            for (var j = 0; j < cols.Count; j++)
            {
                var v = rows[i].Values[j];
                var differs = rows[i].Values.Distinct().Count() > 1;
                c.Text(PixelCanvas.Ellipsis(v, colW - 4, FontSize.Small), 168 + j * colW, y, differs ? Orange : White, FontSize.Small);
            }
        }
        c.Text(Game.Lab.SharedKernel ? "カーネルは全部同じ (WSL の共有カーネル)・橙 = 違う所" : "橙 = ディストリで違う所", 114, 134, Green, FontSize.Small);
    }
    /*================================================================ 操作 */

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                SelectDistro(_sel - 1);
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                SelectDistro(_sel + 1);
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.PageDown:
                _scroll += 8;
                break;
            case Keys.PageUp:
                _scroll = Math.Max(0, _scroll - 8);
                break;
            case Keys.Enter:
            case Keys.Space:
                if (Selected is { } d) RunProbe([d]);
                break;
            case Keys.A:
                RunProbe(_distros);
                break;
            case >= Keys.D1 and <= Keys.D8:
                if (Tab == 5) RunExperiment(key - Keys.D1);
                break;
            case >= Keys.NumPad1 and <= Keys.NumPad8:
                if (Tab == 5) RunExperiment(key - Keys.NumPad1);
                break;
            case Keys.Escape:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (x < 106 && y >= 34 && y < 34 + 110)
        {
            SelectDistro((y - 34) / 11);
            _scroll = 0;
            return;
        }
        if (y >= 16 && y < 28)
        {
            var tx = 110;
            for (var i = 0; i < Tabs.Length; i++)
            {
                var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 8;
                if (x >= tx && x < tx + w)
                {
                    Tab = i;
                    _scroll = 0;
                    return;
                }
                tx += w + 2;
            }
        }
        if (button == MouseButtons.Right) Game.Go(_back());
    }
}
