using System.Globalization;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Lab;
using LinuxQuest.Core.Live;

namespace LinuxQuest.Core.Content;

/// <summary>
/// 台詞の {key} に入れる値。実機ラボの結果 (WSL) と最新情報 (kernel.org / endoflife.date) から作る。
/// 値が取れなかった項目は「(未取得)」にして、台詞が崩れないようにする。
/// </summary>
public sealed class LabFacts
{
    public const string Missing = "(未取得)";

    public LabSnapshot Lab { get; }
    public LiveSnapshot Live { get; }

    public LabFacts(LabSnapshot lab, LiveSnapshot live)
    {
        Lab = lab;
        Live = live;
    }

    /// <summary>説明の代表 (Ubuntu があれば Ubuntu)。</summary>
    public ProbeResult? Main => Lab.Primary;

    public ProbeResult? ById(string osId) => Lab.Results.FirstOrDefault(r => r.OsId == osId && r.IsComplete);

    public IReadOnlyList<string> Exp(string id) =>
        Main?.Experiments.TryGetValue(id, out var l) == true ? l : Lab.Results.Select(r => r.Experiments.GetValueOrDefault(id)).FirstOrDefault(l => l is { Count: > 0 }) ?? [];

    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? Missing : s;

    private IReadOnlyDictionary<string, string>? _cache;

    /// <summary>台詞は毎フレーム描くので、値は 1 回だけ計算して覚えておく。ラボを取り直したら Invalidate。</summary>
    public IReadOnlyDictionary<string, string> Placeholders() => _cache ??= Build();

    public void Invalidate() => _cache = null;

    private Dictionary<string, string> Build()
    {
        var m = Main;
        var d = new Dictionary<string, string>
        {
            ["kernel"] = Or(m?.KernelRelease),
            ["distros"] = Lab.Results.Count(r => r.IsComplete).ToString(),
            ["stable"] = Or(Live.Stable?.Version),
            ["mainline"] = Or(Live.Mainline?.Version),
            ["cmdline.initrd"] = m?["kernel.cmdline"].Contains("initrd=") == true ? "initrd=\\initrd.img" : Missing,
            ["cfgcount"] = Or(m?["cfg.count"]),
            ["modcount"] = m is null ? Missing : m.Modules.Count.ToString(),
            ["cpus"] = Or(m?["cpu.count"]),
            ["hz"] = m?.KernelConfig.GetValueOrDefault("CONFIG_HZ") ?? Missing,
            ["pagesize"] = Or(m?["pagesize"]),
            ["rootfs"] = Or(m?["root.fs"]),
            ["fs.list"] = m is null ? Missing : string.Join("・", m.Filesystems.Take(6)),
            ["net.cc"] = Or(m?["net.cc"]),
            ["net.ccavail"] = Or(m?["net.cc.avail"]),
            ["net.ifaces"] = m is null ? Missing : string.Join("・", m.NetInterfaces),
            ["net.listen"] = Or(m?["net.listen"]),
            ["ns.count"] = m is null ? Missing : m.Namespaces.Count(n => !n.EndsWith("_for_children")).ToString(),
            ["cg.ctrl"] = m is null ? Missing : string.Join("・", m.CgroupControllers),
            ["lsm"] = m is null ? Missing : (m["lsm"].Length == 0 ? "なし" : m["lsm"]),
            ["mounts"] = m is null ? Missing : string.Join("・", m.MountTypes.Take(4).Select(kv => $"{kv.Key} {kv.Value}")),
            ["mem.cached"] = m is null ? Missing : (m.MemKb("Cached") / 1024).ToString("N0"),
            ["maps.count"] = Or(m?["maps.count"]),
        };

        // 状態 (例: S 44・R 2)
        d["states"] = m is null || m.ProcessStates.Count == 0 ? Missing
            : string.Join("・", m.ProcessStates.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} が {kv.Value}"));

        // PID 1 の違い
        var non = Lab.NonSystemdPid1;
        d["pid1note"] = non is null
            ? "この PC で調べたディストリは、どれも systemd が PID 1 だった。"
            : $"WSL で systemd を有効にしていない {non.Distro} では、WSL 独自の init が PID 1 だった。";

        var ubuntu = ById("ubuntu");
        var alma = ById("almalinux") ?? Lab.Results.FirstOrDefault(r => r.IsComplete && r.OsId != "ubuntu" && r.PackageCount.Tool == "rpm");
        d["ubuntu.boot"] = ubuntu?["boot.time"] is { Length: > 0 } bt ? bt : Missing;
        d["ubuntu.systemd"] = Or(ubuntu?.SystemdVersion);
        d["ubuntu.glibc"] = Or(ubuntu?.Libc.Version);
        d["ubuntu.pkg"] = ubuntu is null ? Missing : ubuntu.PackageCount.Count.ToString("N0");
        d["alma.name"] = alma is null ? Missing : alma.OsName;
        d["alma.systemd"] = Or(alma?.SystemdVersion);
        d["alma.glibc"] = Or(alma?.Libc.Version);
        d["alma.pkg"] = alma is null ? Missing : alma.PackageCount.Count.ToString("N0");
        d["rustnote"] = ubuntu?.RustCoreutils == true
            ? $"{ubuntu.OsName} の ls は /usr/lib/cargo/bin/coreutils にあった。Rust で書き直された coreutils じゃ。"
            : "Ubuntu 25.10 以降は coreutils が Rust 製 (uutils) に替わっておる。この PC では確かめられなかった。";

        // 実験
        var sc = ExperimentReader.Syscall(Exp("syscall"));
        d["sc.self"] = sc.Self.Count > 0 ? $"{sc.Self[0]} ({Syscalls.Name(sc.Self[0])})" : Missing;
        d["sc.sleep"] = sc.Sleeping is { } s ? $"{s} ({Syscalls.Name(s)})" : Missing;
        d["sc.wait"] = sc.WaitingParent is { } w ? $"{w} ({Syscalls.Name(w)})" : Missing;

        var fork = ExperimentReader.Fork(Exp("fork"));
        d["fork.parent"] = fork.Parent > 0 ? fork.Parent.ToString() : Missing;
        d["fork.first"] = fork.Children.Count > 0 ? fork.Children[0].Pid.ToString() : Missing;

        var nice = ExperimentReader.Nice(Exp("nice"));
        d["nice.share"] = nice is null ? Missing : (nice.MeasuredShare0 * 100).ToString("0.0", CultureInfo.InvariantCulture);
        d["nice.other"] = nice is null ? Missing : ((1 - nice.MeasuredShare0) * 100).ToString("0.0", CultureInfo.InvariantCulture);
        d["nice.expect"] = (KernelFacts.Share(0, [0, 10]) * 100).ToString("0.0", CultureInfo.InvariantCulture);

        var pid = ExperimentReader.PidNs(Exp("pidns"));
        d["pidns.inner"] = pid is null ? Missing : pid.Value.InnerPid.ToString();
        d["pidns.innerprocs"] = pid is null ? Missing : pid.Value.InnerProcs.ToString();
        d["pidns.outerprocs"] = pid is null ? Missing : pid.Value.OuterProcs.ToString();

        var caps = ExperimentReader.Caps(Exp("caps"));
        d["caps.root"] = caps.RootHex.Length == 0 ? Missing : caps.Root.Count.ToString();
        d["caps.nobody"] = caps.NobodyHex.Length == 0 ? Missing : caps.Nobody.Count.ToString();

        var oom = ExperimentReader.Oom(Exp("oom"));
        d["oom.high"] = oom.FirstOrDefault(o => o.Name == "adj500") is { Pid.Length: > 0 } hi ? hi.Score.ToString() : Missing;

        var heap = (m?.Maps ?? []).FirstOrDefault(x => x.Name == "[heap]") ?? (m?.Maps ?? []).FirstOrDefault();
        if (heap is not null)
        {
            var addr = heap.Start + 0x1234;
            var sp = PageTable.Decompose(addr);
            d["heap.addr"] = $"0x{addr:x}";
            d["heap.split"] = $"{sp.Pgd}・{sp.Pud}・{sp.Pmd}・{sp.Pte}";
            d["heap.off"] = $"0x{sp.Offset:x}";
        }
        else
        {
            d["heap.addr"] = d["heap.split"] = d["heap.off"] = Missing;
        }
        return d;
    }

    public string Fill(string text)
    {
        if (!text.Contains('{')) return text;
        foreach (var (k, v) in Placeholders())
            text = text.Replace("{" + k + "}", v);
        return text;
    }
}
