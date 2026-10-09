using System.Text.Json;

namespace LinuxQuest.Core.Live;

/// <summary>kernel.org の releases.json の 1 件。</summary>
public sealed record KernelRelease(string Moniker, string Version, bool IsEol, string Date);

/// <summary>endoflife.date の 1 サイクル。eol などは日付か true/false。</summary>
public sealed record EolCycle(string Product, string Cycle, string Codename, string ReleaseDate, string Eol, string Latest, bool Lts);

/// <summary>最新情報 (取得時刻と、どこから来たか)。</summary>
public sealed class LiveSnapshot
{
    public DateTime FetchedAt { get; set; }
    public bool FromNetwork { get; set; }
    public List<KernelRelease> Kernels { get; set; } = [];
    public List<EolCycle> Cycles { get; set; } = [];
    public List<string> Errors { get; set; } = [];

    public KernelRelease? Stable => Kernels.FirstOrDefault(k => k.Moniker == "stable");
    public KernelRelease? Mainline => Kernels.FirstOrDefault(k => k.Moniker == "mainline");
    public IEnumerable<KernelRelease> LongTerm => Kernels.Where(k => k.Moniker == "longterm");

    /// <summary>そのディストリビューションの、今サポート中で一番新しいサイクル。</summary>
    public EolCycle? CurrentOf(string product, DateOnly today) =>
        Cycles.Where(c => c.Product == product && LiveParser.IsSupported(c, today)).OrderByDescending(c => c.ReleaseDate, StringComparer.Ordinal).FirstOrDefault();
}

/// <summary>JSON の読み取り (ネットワークとは切り離してテストできるようにしてある)。</summary>
public static class LiveParser
{
    public const string KernelOrgUrl = "https://www.kernel.org/releases.json";
    public const string EolBase = "https://endoflife.date/api/";

    /// <summary>取りに行く endoflife.date の製品名 (alpine は alpine-linux に転送されるので最初から新しい名前)。</summary>
    public static readonly IReadOnlyList<string> Products =
        ["ubuntu", "debian", "fedora", "rhel", "almalinux", "rocky-linux", "opensuse", "alpine-linux"];

    public static List<KernelRelease> ParseKernelOrg(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<KernelRelease>();
        foreach (var r in doc.RootElement.GetProperty("releases").EnumerateArray())
        {
            var date = r.TryGetProperty("released", out var rel) && rel.ValueKind == JsonValueKind.Object && rel.TryGetProperty("isodate", out var iso)
                ? iso.GetString() ?? "" : "";
            list.Add(new KernelRelease(
                Str(r, "moniker"), Str(r, "version"),
                r.TryGetProperty("iseol", out var e) && e.ValueKind == JsonValueKind.True,
                date));
        }
        return list;
    }

    public static List<EolCycle> ParseEndOfLife(string product, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<EolCycle>();
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            list.Add(new EolCycle(product, Str(c, "cycle"), Str(c, "codename"), Str(c, "releaseDate"), Str(c, "eol"), Str(c, "latest"),
                c.TryGetProperty("lts", out var lts) && (lts.ValueKind == JsonValueKind.True || lts.ValueKind == JsonValueKind.String)));
        }
        return list;
    }

    /// <summary>文字列・数値・真偽値をそのまま文字列に (eol は日付のことも true/false のこともある)。</summary>
    private static string Str(JsonElement e, string name) =>
        !e.TryGetProperty(name, out var v) ? "" : v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.Number => v.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => "",
        };

    /// <summary>eol が "false" か、今日より後の日付ならサポート中。</summary>
    public static bool IsSupported(EolCycle c, DateOnly today) =>
        c.Eol == "false" || (DateOnly.TryParse(c.Eol, out var d) && d >= today);
}

/// <summary>ネットワークから取ってくる。失敗した分は Errors に積み、控えで補う。</summary>
public static class LiveFetcher
{
    public static async Task<LiveSnapshot> FetchAsync(HttpClient http, CancellationToken ct = default)
    {
        var snap = new LiveSnapshot { FetchedAt = DateTime.Now, FromNetwork = true };
        try
        {
            snap.Kernels = LiveParser.ParseKernelOrg(await http.GetStringAsync(LiveParser.KernelOrgUrl, ct));
        }
        catch (Exception ex)
        {
            snap.Errors.Add($"kernel.org: {ex.Message}");
            snap.Kernels = [.. LiveSnapshotData.Kernels];
        }

        var tasks = LiveParser.Products.Select(async p =>
        {
            try
            {
                return (p, LiveParser.ParseEndOfLife(p, await http.GetStringAsync(LiveParser.EolBase + p + ".json", ct)), (string?)null);
            }
            catch (Exception ex)
            {
                return (p, LiveSnapshotData.Cycles.Where(c => c.Product == p).ToList(), $"endoflife.date/{p}: {ex.Message}");
            }
        }).ToList();
        foreach (var (_, cycles, err) in await Task.WhenAll(tasks))
        {
            snap.Cycles.AddRange(cycles);
            if (err is not null) snap.Errors.Add(err);
        }
        return snap;
    }

    public static HttpClient CreateClient()
    {
        var h = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = TimeSpan.FromSeconds(15) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("LinuxQuest/1.0 (learning app)");
        return h;
    }

    /// <summary>取りに行かずに使う控え。</summary>
    public static LiveSnapshot Offline() => new()
    {
        FetchedAt = LiveSnapshotData.CapturedAt,
        FromNetwork = false,
        Kernels = [.. LiveSnapshotData.Kernels],
        Cycles = [.. LiveSnapshotData.Cycles],
    };
}
