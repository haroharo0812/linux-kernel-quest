using System.Text;

namespace LinuxQuest.Core.Live;

/// <summary>取ってきた最新情報を LiveSnapshotData.cs として書き出す (控えの作り直し用)。</summary>
public static class LiveSnapshotWriter
{
    public static string ToCSharp(LiveSnapshot s)
    {
        var sb = new StringBuilder();
        sb.AppendLine("namespace LinuxQuest.Core.Live;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// ネットワークに出られないときの控え。{s.FetchedAt:yyyy-MM-dd} に kernel.org と endoflife.date から取った値。");
        sb.AppendLine("/// 手で直さず、tests の --capture で作り直す。");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("internal static class LiveSnapshotData");
        sb.AppendLine("{");
        sb.AppendLine($"    public static readonly DateTime CapturedAt = new({s.FetchedAt.Year}, {s.FetchedAt.Month}, {s.FetchedAt.Day});");
        sb.AppendLine();
        sb.AppendLine("    public static readonly IReadOnlyList<KernelRelease> Kernels =");
        sb.AppendLine("    [");
        foreach (var k in s.Kernels)
            sb.AppendLine($"        new({Q(k.Moniker)}, {Q(k.Version)}, {(k.IsEol ? "true" : "false")}, {Q(k.Date)}),");
        sb.AppendLine("    ];");
        sb.AppendLine();
        sb.AppendLine("    public static readonly IReadOnlyList<EolCycle> Cycles =");
        sb.AppendLine("    [");
        foreach (var c in s.Cycles)
            sb.AppendLine($"        new({Q(c.Product)}, {Q(c.Cycle)}, {Q(c.Codename)}, {Q(c.ReleaseDate)}, {Q(c.Eol)}, {Q(c.Latest)}, {(c.Lts ? "true" : "false")}),");
        sb.AppendLine("    ];");
        sb.AppendLine("}");
        return sb.ToString();
    }

    public static string Q(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
