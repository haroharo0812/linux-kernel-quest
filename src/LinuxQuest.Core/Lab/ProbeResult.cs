using System.Globalization;
using System.Text.Json.Serialization;
using LinuxQuest.Core.Knowledge;

namespace LinuxQuest.Core.Lab;

/// <summary>1 つのディストリビューションで診断スクリプトを流した結果 (key=value の集まり)。</summary>
public sealed class ProbeResult
{
    public string Distro { get; set; } = "";
    public DateTime CapturedAt { get; set; }
    public Dictionary<string, string> Values { get; set; } = [];

    /// <summary>実験 ID → 実験の出力 (key=value の行の並び)。</summary>
    public Dictionary<string, List<string>> Experiments { get; set; } = [];

    public static ProbeResult Parse(string distro, string output, DateTime capturedAt)
    {
        var r = new ProbeResult { Distro = distro, CapturedAt = capturedAt };
        foreach (var line in output.Replace("\r", "").Split('\n'))
        {
            var eq = line.IndexOf('=');
            if (eq <= 0) continue;
            var key = line[..eq].Trim();
            if (key.Contains(' ')) continue;
            r.Values[key] = line[(eq + 1)..].Trim();
        }
        return r;
    }

    /// <summary>実験の出力から key=value の行だけを取り出す。</summary>
    public static List<string> ParseExperiment(string output) =>
        output.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Contains('=')).ToList();

    public string this[string key] => Values.TryGetValue(key, out var v) ? v : "";

    [JsonIgnore] public bool IsComplete => this["end"] == "ok";

    [JsonIgnore] public string OsId => this["os.id"];
    [JsonIgnore] public string OsName => this["os.name"];
    [JsonIgnore] public string KernelRelease => this["kernel.release"];

    /// <summary>WSL の Microsoft 製カーネルで動いているか。</summary>
    [JsonIgnore] public bool IsWslKernel => KernelRelease.Contains("microsoft", StringComparison.OrdinalIgnoreCase);

    /// <summary>"6.18.33.2-microsoft-standard-WSL2" → (6, 18)。</summary>
    [JsonIgnore]
    public (int Major, int Minor) KernelVersion
    {
        get
        {
            var parts = KernelRelease.Split('.', '-');
            return parts.Length >= 2 && int.TryParse(parts[0], out var a) && int.TryParse(parts[1], out var b) ? (a, b) : (0, 0);
        }
    }

    [JsonIgnore] public string Pid1 => this["pid1"];

    /// <summary>PID 1 が systemd か (WSL で systemd を有効にしていないと WSL 独自の init になる)。</summary>
    [JsonIgnore] public bool Pid1IsSystemd => Pid1 == "systemd" || this["pid1.exe"].EndsWith("/systemd");

    /// <summary>"ldd (Ubuntu GLIBC 2.43-2ubuntu2.4) 2.43" → ("glibc", "2.43")。musl なら ("musl", 版)。</summary>
    [JsonIgnore]
    public (string Name, string Version) Libc
    {
        get
        {
            var s = this["libc"];
            if (s.Contains("musl", StringComparison.OrdinalIgnoreCase))
                return ("musl", s.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault(t => char.IsDigit(t[0])) ?? "");
            if (s.Length == 0) return ("", "");
            var last = s.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
            return ("glibc", last);
        }
    }

    /// <summary>"systemd 259 (259.5-0ubuntu3.4)" → "259"。</summary>
    [JsonIgnore]
    public string SystemdVersion
    {
        get
        {
            var parts = this["systemd"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 && parts[0] == "systemd" ? parts[1] : "";
        }
    }

    [JsonIgnore] public IReadOnlyList<string> PackageManagers => this["pkg"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>"754 dpkg" → (754, "dpkg")。</summary>
    [JsonIgnore]
    public (int Count, string Tool) PackageCount
    {
        get
        {
            var parts = this["pkg.count"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2 && int.TryParse(parts[0], out var n) ? (n, parts[1]) : (0, "");
        }
    }

    /// <summary>coreutils が Rust 製 (uutils) か。Ubuntu 25.10 以降は /usr/lib/cargo/bin/coreutils。</summary>
    [JsonIgnore] public bool RustCoreutils => this["coreutils"].Contains("/cargo/", StringComparison.Ordinal);

    [JsonIgnore] public IReadOnlyList<string> Namespaces => this["ns"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [JsonIgnore] public IReadOnlyList<string> CgroupControllers => this["cgroup.controllers"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [JsonIgnore] public IReadOnlyList<string> Modules => this["modules"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [JsonIgnore] public IReadOnlyList<string> NetInterfaces => this["net.ifaces"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [JsonIgnore] public IReadOnlyList<string> Filesystems => this["filesystems"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>"S:40 R:2" → { S:40, R:2 }。</summary>
    [JsonIgnore] public IReadOnlyDictionary<char, int> ProcessStates => CountPairs(this["states"]).ToDictionary(kv => kv.Key[0], kv => kv.Value);

    /// <summary>"ext4:3 proc:2" のような「名前:数」の並び。</summary>
    [JsonIgnore] public IReadOnlyDictionary<string, int> MountTypes => CountPairs(this["mounts"]);

    private static Dictionary<string, int> CountPairs(string s)
    {
        var d = new Dictionary<string, int>();
        foreach (var t in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var c = t.LastIndexOf(':');
            if (c > 0 && int.TryParse(t[(c + 1)..], out var n)) d[t[..c]] = n;
        }
        return d;
    }

    /// <summary>"CONFIG_HZ=250 CONFIG_IO_URING=y" → 辞書。</summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, string> KernelConfig =>
        this["cfg"].Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Split('=', 2))
            .Where(a => a.Length == 2)
            .GroupBy(a => a[0])
            .ToDictionary(g => g.Key, g => g.First()[1]);

    public bool ConfigOn(string name) => KernelConfig.TryGetValue(name, out var v) && v == "y";

    /// <summary>"| " 区切りの複数行項目。</summary>
    public IReadOnlyList<string> Lines(string key) => this[key].Split('|').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

    /// <summary>/proc/self/status の "Name: grep" などを辞書に。</summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, string> Status =>
        Lines("status").Select(l => l.Split(':', 2)).Where(a => a.Length == 2)
            .GroupBy(a => a[0].Trim()).ToDictionary(g => g.Key, g => g.First()[1].Trim());

    /// <summary>/proc/self/sched の "se.vruntime : 25635.9" などを辞書に。</summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, string> Sched =>
        Lines("sched").Select(l => l.Split(':', 2)).Where(a => a.Length == 2)
            .GroupBy(a => a[0].Trim()).ToDictionary(g => g.Key, g => g.First()[1].Trim());

    /// <summary>/proc/self/syscall の先頭 = いま入っているシステムコールの番号。</summary>
    [JsonIgnore] public int? CurrentSyscall => int.TryParse(this["syscall.self"].Split(' ').FirstOrDefault(), out var n) ? n : null;

    /// <summary>メモリ地図 (開始-終了, 権限, 名前)。</summary>
    [JsonIgnore]
    public IReadOnlyList<MemoryMap> Maps => MemoryMap.ParseMany(Lines("maps"));

    /// <summary>dmesg の起動ログ (時刻, 本文)。</summary>
    [JsonIgnore]
    public IReadOnlyList<(double Time, string Text)> BootLog =>
        Lines("dmesg").Select(l =>
        {
            var close = l.IndexOf(']');
            if (l.StartsWith('[') && close > 0 && double.TryParse(l[1..close].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ts))
                return (ts, l[(close + 1)..].Trim());
            return (-1.0, l);
        }).ToList();

    /// <summary>"MemTotal: 8018540 kB" などから kB の値。</summary>
    public long MemKb(string name)
    {
        foreach (var l in Lines("mem"))
        {
            var parts = l.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts[0].TrimEnd(':') == name && long.TryParse(parts[1], out var v)) return v;
        }
        return 0;
    }

    /// <summary>CapEff (16 進) を能力名の一覧に。</summary>
    [JsonIgnore]
    public IReadOnlyList<string> EffectiveCapabilities =>
        Status.TryGetValue("CapEff", out var hex) ? Capabilities.Decode(hex) : [];
}

/// <summary>/proc/PID/maps の 1 行。</summary>
public sealed record MemoryMap(ulong Start, ulong End, string Perms, string Name)
{
    public ulong Size => End - Start;

    /// <summary>何の領域か (日本語)。</summary>
    public string Kind => Name switch
    {
        "[heap]" => "ヒープ",
        "[stack]" => "スタック",
        "[vdso]" => "vDSO",
        "[vvar]" or "[vvar_vclock]" => "vvar",
        "[vsyscall]" => "vsyscall",
        "(無名)" => "無名 (mmap)",
        _ when Name.Contains(".so") || Name.Contains("ld-linux") => "共有ライブラリ",
        _ when Perms.Contains('x') => "プログラム本体 (コード)",
        _ => "プログラム本体 (データ)",
    };

    public static MemoryMap? Parse(string line)
    {
        var parts = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return null;
        var range = parts[0].Split('-');
        if (range.Length != 2) return null;
        if (!ulong.TryParse(range[0], NumberStyles.HexNumber, null, out var s) ||
            !ulong.TryParse(range[1], NumberStyles.HexNumber, null, out var e)) return null;
        return new MemoryMap(s, e, parts[1], parts.Length > 2 ? parts[2] : "(無名)");
    }

    public static IReadOnlyList<MemoryMap> ParseMany(IEnumerable<string> lines) =>
        lines.Select(Parse).OfType<MemoryMap>().ToList();
}
