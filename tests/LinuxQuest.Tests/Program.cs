using System.Text;
using LinuxQuest.Core.Lab;
using LinuxQuest.Core.Live;

namespace LinuxQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                    … 全テストを実行
    /// dotnet run -- --filter Lab    … 名前に Lab を含むものだけ
    /// dotnet run -- --capture &lt;リポジトリのルート&gt;
    ///                               … この PC の WSL を全部調べ、kernel.org / endoflife.date を取って控えを作り直す
    /// dotnet run -- --make-icon &lt;パス&gt;
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        var cap = Array.IndexOf(args, "--capture");
        if (cap >= 0 && cap + 1 < args.Length)
        {
            Capture(args[cap + 1]);
            return 0;
        }

        var icon = Array.IndexOf(args, "--make-icon");
        if (icon >= 0 && icon + 1 < args.Length)
        {
            IconMaker.Write(args[icon + 1]);
            Console.WriteLine($"アイコンを書き出しました: {args[icon + 1]}");
            return 0;
        }

        var fi = Array.IndexOf(args, "--filter");
        return TestRunner.Run(fi >= 0 && fi + 1 < args.Length ? args[fi + 1] : null);
    }

    private static void Capture(string root)
    {
        var lab = new LabSnapshot { Machine = Environment.MachineName.Length > 0 ? "作者の PC (Intel N95 / WSL2)" : "" };
        foreach (var d in WslRunner.ListDistros())
        {
            var r = LabSnapshot.Capture(d, withExperiments: true, Console.WriteLine);
            if (!r.IsComplete)
            {
                Console.WriteLine($"  {d}: 不完全なので控えに入れません");
                continue;
            }
            // 控えにホスト名を残さない
            r.Values["hostname"] = "(省略)";
            foreach (var key in r.Experiments.Keys.ToList())
                r.Experiments[key] = r.Experiments[key].Select(l => l.StartsWith("outer_before=") || l.StartsWith("outer_after=") ? l.Split('=')[0] + "=(ホスト名)" : l).ToList();
            lab.Upsert(r);
        }
        File.WriteAllText(Path.Combine(root, "src", "LinuxQuest.Core", "Data", "lab-snapshot.json"), lab.ToJson(), new UTF8Encoding(false));
        Console.WriteLine($"ラボの控え: {lab.Results.Count} ディストリビューション");

        using var http = LiveFetcher.CreateClient();
        var live = LiveFetcher.FetchAsync(http).GetAwaiter().GetResult();
        foreach (var e in live.Errors) Console.WriteLine("  取得失敗: " + e);
        File.WriteAllText(Path.Combine(root, "src", "LinuxQuest.Core", "Live", "LiveSnapshotData.cs"), LiveSnapshotWriter.ToCSharp(live), new UTF8Encoding(true));
        Console.WriteLine($"最新情報の控え: カーネル {live.Kernels.Count} 件 / サイクル {live.Cycles.Count} 件");
    }
}
