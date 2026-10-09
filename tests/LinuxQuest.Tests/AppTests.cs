using LinuxQuest.App;
using LinuxQuest.App.Art;
using LinuxQuest.App.Engine;
using LinuxQuest.App.Scenes;
using LinuxQuest.Core.Content;
using LinuxQuest.Core.Game;
using LinuxQuest.Core.Lab;
using LinuxQuest.Core.Live;

namespace LinuxQuest.Tests;

internal static class TestGame
{
    public static Game Create(GameProgress? progress = null, LabSnapshot? lab = null) =>
        new(progress ?? new GameProgress(), Path.Combine(Path.GetTempPath(), "lq_never.json"),
            lab ?? LabSnapshot.Bundled(), Path.Combine(Path.GetTempPath(), "lq_lab_never.json"), LiveFetcher.Offline(), headless: true);
}

public static class TextFitTests
{
    [Test]
    public static void すべての台詞が会話窓3行に収まる_控え()
    {
        using var game = TestGame.Create();
        foreach (var s in StageCatalog.All)
            foreach (var b in s.Beats)
            {
                var text = game.Facts.Fill(b.Text);
                var n = PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count;
                Assert.True(n <= Ui.DialogMaxLines, $"STAGE {s.No} {b.Scene}: {n} 行「{text}」");
            }
    }

    [Test]
    public static void すべての台詞が会話窓3行に収まる_空のラボ()
    {
        using var game = TestGame.Create(lab: new LabSnapshot());
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
        {
            var text = game.Facts.Fill(b.Text);
            Assert.True(PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, text);
        }
    }

    [Test]
    public static void クイズと用語が枠に収まる()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(PixelCanvas.Wrap(q.Question, 320).Count <= 2, q.Question);
            Assert.True(q.Choices.All(c => PixelCanvas.Measure(c) <= 300), q.Question);
            Assert.True(PixelCanvas.Wrap("せいかい!  " + q.Explanation, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, q.Explanation);
        }
        foreach (var t in StageCatalog.All.SelectMany(s => s.Terms))
        {
            var wl = PixelCanvas.Wrap(t.Word, 184).Count;
            Assert.True(wl <= 2, t.Word);
            Assert.True(PixelCanvas.Wrap(t.Description, 184).Count <= 9 - wl, t.Word);
        }
        foreach (var s in StageCatalog.All)
        {
            Assert.True(PixelCanvas.Measure(s.Goal) <= 350, s.Goal);
            Assert.True(PixelCanvas.Measure($"STAGE {s.No}  {s.Title}") <= 290, s.Title);
        }
    }
}

public static class ArtTests
{
    [Test]
    public static void 台本の場面と描画関数が一対一()
    {
        var used = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToHashSet();
        foreach (var u in used) Assert.True(StageArt.Has(u), $"描画関数がない: {u}");
        foreach (var n in StageArt.SceneNames) Assert.True(used.Contains(n), $"使われていない: {n}");
    }

    private static void DrawAll(LabSnapshot lab, LiveSnapshot live)
    {
        using var c = new PixelCanvas();
        var ctx = new ArtContext(new LabFacts(lab, live));
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 0.0, 0.4, 1.9, 3.3, 5.2, 13.7 })
            {
                c.Clear(0);
                StageArt.Draw(name, c, t, ctx);
                var colors = new HashSet<int>();
                for (var y = StageArt.Top; y < StageArt.Bottom; y += 7)
                    for (var x = 0; x < PixelCanvas.W; x += 7)
                        colors.Add(c.Buffer.GetPixel(x, y).ToArgb());
                Assert.True(colors.Count >= 3, $"{name} t={t} がほぼ無地");
                for (var y = StageArt.Bottom + 4; y < PixelCanvas.H; y += 3)
                    for (var x = 0; x < PixelCanvas.W; x += 3)
                        Assert.Equal(System.Drawing.Color.Black.ToArgb(), c.Buffer.GetPixel(x, y).ToArgb(), $"{name} t={t} が会話窓 ({x},{y}) に描いた");
            }
    }

    [Test]
    public static void 控えのデータで全場面を描ける() => DrawAll(LabSnapshot.Bundled(), LiveFetcher.Offline());

    [Test]
    public static void データが空でも全場面を描ける() => DrawAll(new LabSnapshot(), new LiveSnapshot());
}

public static class SceneTests
{
    [Test]
    public static void 台詞は1回目で全文2回目で次へ()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(1));
        game.Go(s, fade: false);
        s.Update(0.05);
        Assert.False(s.TextDone);
        s.Next();
        Assert.True(s.TextDone);
        s.Next();
        Assert.Equal(1, s.BeatIndex);
        s.Prev();
        Assert.Equal(0, s.BeatIndex);
    }

    [Test]
    public static void 最後のコマの次はクイズ_クイズの後は結果()
    {
        using var game = TestGame.Create();
        var st = StageCatalog.Get(9);
        var s = new StageScene(game, st, st.Beats.Count - 1);
        game.Go(s, fade: false);
        s.CompleteText();
        s.Next();
        var q = (QuizScene)game.Current;
        for (var i = 0; i < st.Quiz.Count; i++)
        {
            q.Choose(q.CorrectShownIndex);
            q.NextQuestion();
        }
        Assert.True(game.Current is ResultScene);
        Assert.True(game.Progress.Of(9).Cleared);
    }

    [Test]
    public static void マップは9ステージで鍵のかかった所には入れない()
    {
        using var game = TestGame.Create();
        Assert.Equal(9, MapScene.Nodes.Length);
        var m = new MapScene(game, 5);
        game.Go(m, fade: false);
        m.Key(Keys.Enter);
        Assert.True(game.Current is MapScene);
        game.Go(new MapScene(game, 1), fade: false);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is StageScene);
    }

    [Test]
    public static void タイトルから各画面へ()
    {
        using var game = TestGame.Create();
        void Pick(int index, Type expected)
        {
            var t = new TitleScene(game);
            game.Go(t, fade: false);
            for (var i = 0; i < index; i++) t.Key(Keys.Down);
            t.Key(Keys.Enter);
            Assert.Equal(expected, game.Current.GetType());
        }
        Pick(0, typeof(MapScene));
        Pick(1, typeof(LabScene));
        Pick(2, typeof(LatestScene));
        Pick(3, typeof(GlossaryScene));
    }

    [Test]
    public static void 図鑑とディストリ図鑑を行き来できる()
    {
        using var game = TestGame.Create();
        var g = new GlossaryScene(game, () => new TitleScene(game));
        game.Go(g, fade: false);
        g.Key(Keys.Tab);
        Assert.True(game.Current is DistroBookScene);
        using var c = new PixelCanvas();
        var book = (DistroBookScene)game.Current;
        for (var i = 0; i < 12; i++)
        {
            book.Select(i);
            book.Draw(c);
        }
        book.Key(Keys.Tab);
        Assert.True(game.Current is GlossaryScene);
    }

    [Test]
    public static void ラボの全タブを描ける_控えでも空でも()
    {
        foreach (var lab in new[] { LabSnapshot.Bundled(), new LabSnapshot() })
        {
            using var game = TestGame.Create(lab: lab);
            var l = new LabScene(game, () => new TitleScene(game), offline: true);
            using var c = new PixelCanvas();
            for (var i = 0; i < LabScene.Tabs.Length; i++)
            {
                l.Tab = i;
                l.Draw(c);
                if (lab.Results.Count > 0 && i < 6) Assert.True(l.Body().Count > 3, $"タブ {LabScene.Tabs[i]} が空");
            }
            l.Key(Keys.Right);
            l.Key(Keys.Down);
            l.Key(Keys.PageDown);
        }
    }

    [Test]
    public static void ラボの比較表は控えの全ディストリを並べる()
    {
        using var game = TestGame.Create();
        var l = new LabScene(game, () => new TitleScene(game), offline: true);
        var (cols, rows) = l.CompareTable();
        Assert.Equal(Math.Min(4, game.Lab.Results.Count), cols.Count);
        Assert.True(rows.All(r => r.Values.Count == cols.Count));
        Assert.Equal(1, rows.Single(r => r.Label == "カーネル").Values.Distinct().Count());
    }

    [Test]
    public static void 実験の要約()
    {
        foreach (var r in LabSnapshot.Bundled().Results)
            foreach (var e in ProbeScript.Experiments)
            {
                var s = LabScene.Summary(e.Id, r.Experiments[e.Id]);
                Assert.False(s.StartsWith("エラー") || s.Contains("読めません"), $"{r.Distro} {e.Id}: {s}");
            }
        Assert.Equal("まだ実行していません", LabScene.Summary("fork", []));
        Assert.True(LabScene.Summary("pidns", ["error=unshare: 失敗"]).StartsWith("エラー"));
    }

    [Test]
    public static void ラボの結果を反映すると控えから切り替わる()
    {
        using var game = TestGame.Create();
        Assert.True(game.Lab.IsBundled);
        game.UpdateLab(ProbeResult.Parse("Test-1", "os.id=debian\nos.name=Debian 13\nkernel.release=6.12.0\nend=ok\n", DateTime.Now));
        Assert.False(game.Lab.IsBundled);
        Assert.Equal(1, game.Lab.Results.Count);
        Assert.Equal("6.12.0", game.Facts.Placeholders()["kernel"]);
    }

    [Test]
    public static void 最新情報の画面を描ける()
    {
        using var game = TestGame.Create();
        var s = new LatestScene(game);
        using var c = new PixelCanvas();
        s.Draw(c);
        s.Update(0.1);
        game.UpdateLive(new LiveSnapshot());
        s.Draw(c);
    }
}

/// <summary>この PC の WSL を本当に使う結合テスト (WSL が無ければ省略)。</summary>
public static class WslIntegrationTests
{
    private static string? FirstDistro()
    {
        var list = WslRunner.ListDistros();
        return list.FirstOrDefault(d => d.StartsWith("Ubuntu", StringComparison.OrdinalIgnoreCase)) ?? list.FirstOrDefault();
    }

    [Test]
    public static void 実機で診断スクリプトが最後まで流れる()
    {
        var d = FirstDistro();
        if (d is null)
        {
            Console.WriteLine("       (WSL なし: 省略)");
            return;
        }
        var r = LabSnapshot.Capture(d, withExperiments: false);
        Assert.True(r.IsComplete, $"{d}: end=ok まで届かなかった");
        Assert.True(r.KernelRelease.Length > 0);
        Assert.True(r.Namespaces.Contains("pid"));
        Assert.Equal(0, r.CurrentSyscall);
        Assert.True(r.Maps.Count > 5);
    }

    [Test]
    public static void 実機でniceの取り分が重みの比に近い()
    {
        var d = FirstDistro();
        if (d is null)
        {
            Console.WriteLine("       (WSL なし: 省略)");
            return;
        }
        var lines = LabSnapshot.RunExperiment(d, ProbeScript.Experiments.Single(e => e.Id == "nice"));
        var n = ExperimentReader.Nice(lines);
        Assert.NotNull(n, string.Join(" ", lines));
        Assert.True(n!.Gap < 6, $"実測 {n.MeasuredShare0 * 100:0.0}% / 理論 {n.ExpectedShare0 * 100:0.0}%");
    }

    [Test]
    public static void 実機でPID名前空間の中はPID1()
    {
        var d = FirstDistro();
        if (d is null)
        {
            Console.WriteLine("       (WSL なし: 省略)");
            return;
        }
        var lines = LabSnapshot.RunExperiment(d, ProbeScript.Experiments.Single(e => e.Id == "pidns"));
        Assert.Equal(1, ExperimentReader.PidNs(lines)?.InnerPid);
    }
}

public static class ShotTests
{
    [Test]
    public static void 自動撮影で全画面を保存する()
    {
        var dir = Path.Combine(Path.GetTempPath(), "lq_shots_" + Guid.NewGuid().ToString("N")[..8]);
        var n = Shots.Run(dir, LabSnapshot.Bundled(), LiveFetcher.Offline(), 1);
        var beats = StageCatalog.All.Sum(s => s.Beats.Count);
        Assert.Equal(2 + beats + 5 + LabScene.Tabs.Length + 1, n);
        Assert.Equal(n, Directory.GetFiles(dir, "*.png").Length);
        Assert.False(File.Exists(Path.Combine(dir, "lab.json")), "撮影中に保存してはいけない");
        Directory.Delete(dir, true);
    }
}
