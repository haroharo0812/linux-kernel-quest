using LinuxQuest.Core.Knowledge;

namespace LinuxQuest.Core.Lab;

/// <summary>実験の出力 (key=value の行) を読み解く。</summary>
public static class ExperimentReader
{
    public static string Get(IReadOnlyList<string> lines, string key) =>
        lines.Where(l => l.StartsWith(key + "=", StringComparison.Ordinal)).Select(l => l[(key.Length + 1)..]).FirstOrDefault() ?? "";

    public static IReadOnlyList<string> All(IReadOnlyList<string> lines, string key) =>
        lines.Where(l => l.StartsWith(key + "=", StringComparison.Ordinal)).Select(l => l[(key.Length + 1)..]).ToList();

    public static string Error(IReadOnlyList<string> lines) => Get(lines, "error");

    /// <summary>fork: 親 PID と、子の (PID, 親 PID)。</summary>
    public static (int Parent, IReadOnlyList<(int Pid, int PPid)> Children) Fork(IReadOnlyList<string> lines)
    {
        _ = int.TryParse(Get(lines, "parent"), out var parent);
        var children = new List<(int, int)>();
        foreach (var l in All(lines, "child"))
        {
            // "123 ppid=45"
            var parts = l.Split(' ');
            if (parts.Length == 2 && int.TryParse(parts[0], out var pid) && int.TryParse(parts[1].Replace("ppid=", ""), out var pp))
                children.Add((pid, pp));
        }
        return (parent, children);
    }

    /// <summary>syscall: 自分 (read のはず)・子を待つ親 (wait4)・眠っているプロセスの番号。</summary>
    public static (IReadOnlyList<int> Self, int? WaitingParent, int? Sleeping) Syscall(IReadOnlyList<string> lines)
    {
        static int? N(string s) => int.TryParse(s, out var n) ? n : null;
        return (All(lines, "self").Select(N).OfType<int>().ToList(), N(Get(lines, "waiting_parent")), N(Get(lines, "sleeping")));
    }

    /// <summary>nice: 実測の CPU 時間 (ナノ秒) と、理論上の取り分。</summary>
    public sealed record NiceResult(long Nice0Ns, long Nice10Ns, double MeasuredShare0, double ExpectedShare0)
    {
        /// <summary>理論値との差 (ポイント)。</summary>
        public double Gap => Math.Abs(MeasuredShare0 - ExpectedShare0) * 100;
    }

    public static NiceResult? Nice(IReadOnlyList<string> lines)
    {
        if (!long.TryParse(Get(lines, "nice0_ns"), out var a) || !long.TryParse(Get(lines, "nice10_ns"), out var b) || a + b == 0) return null;
        return new NiceResult(a, b, a / (double)(a + b), KernelFacts.Share(0, [0, 10]));
    }

    /// <summary>pidns: 外と中の PID・プロセス数。</summary>
    public static (int OuterPid, int OuterProcs, int InnerPid, int InnerProcs)? PidNs(IReadOnlyList<string> lines)
    {
        var outer = Get(lines, "outer_pid").Split(' ');
        var inner = Get(lines, "inner_pid").Split(' ');
        if (outer.Length < 2 || inner.Length < 2) return null;
        return int.TryParse(outer[0], out var op) && int.TryParse(outer[1].Replace("outer_procs=", ""), out var oc)
            && int.TryParse(inner[0], out var ip) && int.TryParse(inner[1].Replace("inner_procs=", ""), out var ic)
            ? (op, oc, ip, ic) : null;
    }

    /// <summary>caps: root と nobody の実効ケーパビリティ。</summary>
    public static (IReadOnlyList<string> Root, IReadOnlyList<string> Nobody, string RootHex, string NobodyHex) Caps(IReadOnlyList<string> lines)
    {
        var r = Get(lines, "root");
        var n = Get(lines, "nobody");
        return (Capabilities.Decode(r), Capabilities.Decode(n), r, n);
    }

    public static IReadOnlyList<MemoryMap> Maps(IReadOnlyList<string> lines) => MemoryMap.ParseMany(All(lines, "map"));

    /// <summary>oom: (PID, 名前, oom_score, oom_score_adj)。</summary>
    public static IReadOnlyList<(string Pid, string Name, int Score, int Adj)> Oom(IReadOnlyList<string> lines) =>
        All(lines, "oom").Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(a => a.Length == 4 && int.TryParse(a[2], out _) && int.TryParse(a[3], out _))
            .Select(a => (a[0], a[1], int.Parse(a[2]), int.Parse(a[3]))).ToList();
}
