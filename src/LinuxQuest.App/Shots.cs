using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using LinuxQuest.App.Engine;
using LinuxQuest.App.Scenes;
using LinuxQuest.Core.Content;
using LinuxQuest.Core.Game;
using LinuxQuest.Core.Lab;
using LinuxQuest.Core.Live;

namespace LinuxQuest.App;

/// <summary>
/// 画面を自動で描いて PNG に保存する (--shots &lt;フォルダ&gt;)。窓は開かず、WSL もネットワークも使わない。
/// 全ステージの全コマ + タイトル・マップ・クイズ・結果・図鑑・実機ラボ全タブ・最新情報。
/// </summary>
public static class Shots
{
    public static void SaveScaled(Bitmap src, string path, int scale)
    {
        using var big = new Bitmap(src.Width * scale, src.Height * scale, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(big))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(src, 0, 0, big.Width, big.Height);
        }
        big.Save(path, ImageFormat.Png);
    }

    public static int Run(string dir, LabSnapshot lab, LiveSnapshot live, int scale = 2)
    {
        Directory.CreateDirectory(dir);
        var progress = new GameProgress();
        progress.Record(1, 450, 3);
        progress.Record(2, 350, 2);
        progress.Record(3, 300, 2);
        progress.Record(4, 450, 3);
        using var game = new Game(progress, Path.Combine(dir, "progress.json"), lab, Path.Combine(dir, "lab.json"), live, headless: true);
        using var canvas = new PixelCanvas();
        var n = 0;

        void Shot(string name, Scene scene, double time = 1.0)
        {
            scene.Time = time;
            game.Go(scene, fade: false);
            game.Draw(canvas);
            SaveScaled(canvas.Buffer, Path.Combine(dir, name + ".png"), scale);
            n++;
        }

        Shot("00_title", new TitleScene(game));
        Shot("01_map", new MapScene(game, 5), 0.5);

        foreach (var stage in StageCatalog.All)
        {
            for (var b = 0; b < stage.Beats.Count; b++)
            {
                var s = new StageScene(game, stage, b) { ArtTime = 4.5 };
                s.CompleteText();
                Shot($"s{stage.No}_{b + 1:00}_{stage.Beats[b].Scene}", s, 4.5);
            }
        }

        var quiz = new QuizScene(game, StageCatalog.Get(4));
        Shot("90_quiz", quiz, 0.4);
        quiz.Choose(quiz.CorrectShownIndex);
        quiz.Update(3);
        Shot("91_quiz_correct", quiz, 1.0);
        Shot("92_result", new ResultScene(game, StageCatalog.Get(4), [1, 1, 2]), 3.0);

        var glossary = new GlossaryScene(game, () => new TitleScene(game));
        glossary.Select(14);
        Shot("93_glossary", glossary);
        var book = new DistroBookScene(game, () => new TitleScene(game));
        book.Select(9);
        Shot("94_distro_book", book);

        var labScene = new LabScene(game, () => new TitleScene(game), offline: true);
        labScene.SelectDistro(Math.Max(0, lab.Results.FindIndex(r => r.OsId == "ubuntu")));
        for (var i = 0; i < LabScene.Tabs.Length; i++)
        {
            labScene.Tab = i;
            Shot($"95_lab_{i}_{LabScene.Tabs[i]}", labScene);
        }
        Shot("96_latest", new LatestScene(game));
        return n;
    }
}
