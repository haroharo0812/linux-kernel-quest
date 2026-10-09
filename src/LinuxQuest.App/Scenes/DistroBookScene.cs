using System.Diagnostics;
using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Scenes;

/// <summary>ディストリ図鑑。調べた内容と出典 URL を 1 件ずつ見せる。出典を確かめられなかった項目には ？ を付ける。</summary>
public sealed class DistroBookScene : Scene
{
    private readonly Func<Scene> _back;
    private int _sel;

    public DistroBookScene(Game game, Func<Scene> back) : base(game) => _back = back;

    public void Select(int i) => _sel = Math.Clamp(i, 0, DistroCatalog.All.Count - 1);

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "ディストリ図鑑", "2026-10-09 調査", Yellow);
        c.Window(2, 16, 104, 198, Black, Silver);
        for (var i = 0; i < DistroCatalog.All.Count; i++)
        {
            var y = 24 + i * 15;
            if (i == _sel) c.Fill(5, y - 2, 98, 14, Plum);
            c.Text(PixelCanvas.Ellipsis(DistroCatalog.All[i].Name, 92, FontSize.Small), 10, y, i == _sel ? Yellow : White, FontSize.Small);
        }
        c.Text("Tab 用語へ", 10, 200, Slate, FontSize.Small);

        var d = DistroCatalog.All[_sel];
        c.Window(108, 16, 274, 198, Navy, Yellow);
        c.Text(d.Name, 116, 22, Yellow);
        c.Text($"os-release ID = {d.OsReleaseId}{(d.IsVerified("OsReleaseId") ? "" : "?")}", 230, 24, Silver, FontSize.Small);
        var y0 = 40;
        foreach (var (field, label) in DistroCatalog.Fields)
        {
            var v = DistroCatalog.Value(d, field);
            var ok = d.IsVerified(field);
            c.Text(label, 116, y0, Sky, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(v + (ok ? "" : " ?"), 170, FontSize.Small), 206, y0, ok ? White : Orange, FontSize.Small);
            y0 += 10;
        }
        c.Text("出典:", 116, y0 + 4, Sky, FontSize.Small);
        for (var i = 0; i < d.Sources.Count && i < 2; i++)
            c.Text(PixelCanvas.Ellipsis(d.Sources[i], 256, FontSize.Small), 116, y0 + 16 + i * 11, Green, FontSize.Small);
        c.Text("橙の ? = 出典未確認の一般的な既定値   ↑↓ O:出典を開く", 116, 200, Orange, FontSize.Small);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                Select(_sel - 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                Select(_sel + 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.O:
                var url = DistroCatalog.All[_sel].Sources.FirstOrDefault();
                if (url is not null && !Game.Headless)
                {
                    try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                    catch { Game.Sfx.Play(Sound.Wrong); }
                }
                break;
            case Keys.Tab:
                Game.Go(new GlossaryScene(Game, _back), fade: false);
                break;
            case Keys.Escape:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right) { Game.Go(_back()); return; }
        if (x < 106 && y >= 22) Select((y - 22) / 15);
    }
}
