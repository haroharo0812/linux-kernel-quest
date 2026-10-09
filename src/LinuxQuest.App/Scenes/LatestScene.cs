using LinuxQuest.App.Engine;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Live;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Scenes;

/// <summary>
/// 最新情報。kernel.org (releases.json) と endoflife.date を取りに行き、
/// 調査時 (2026-10-09) の値と比べて見せる。取れなければ控えのまま。
/// </summary>
public sealed class LatestScene : Scene
{
    private Task<LiveSnapshot>? _job;
    private string _status;

    public LatestScene(Game game) : base(game)
    {
        _status = game.Live.FromNetwork
            ? $"{game.Live.FetchedAt:MM/dd HH:mm} に取得した値を表示中。Enter で取り直します。"
            : "いまは控え (2026-10-09 の調査時点) を表示中。Enter で最新を取りに行きます。";
    }

    public bool Busy => _job is { IsCompleted: false };

    public override void Update(double dt)
    {
        base.Update(dt);
        if (_job is { IsCompleted: true } j)
        {
            _job = null;
            if (j.IsCompletedSuccessfully)
            {
                var live = j.Result;
                Game.UpdateLive(live);
                _status = live.Errors.Count == 0
                    ? $"{live.FetchedAt:HH:mm:ss} に kernel.org と endoflife.date から取得しました。"
                    : $"一部取れませんでした ({live.Errors.Count} 件)。取れなかった分は控えのまま: {live.Errors[0]}";
                Game.Sfx.Play(live.Errors.Count == 0 ? Sound.Correct : Sound.Wrong);
            }
            else
            {
                _status = "取得に失敗しました: " + j.Exception?.GetBaseException().Message;
                Game.Sfx.Play(Sound.Wrong);
            }
        }
    }

    private void Fetch()
    {
        if (Busy || Game.Headless) return;
        _status = "取得中…";
        Game.Sfx.Play(Sound.Confirm);
        _job = Task.Run(async () =>
        {
            using var http = LiveFetcher.CreateClient();
            return await LiveFetcher.FetchAsync(http);
        });
    }

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        var live = Game.Live;
        Ui.Hud(c, "最新情報", live.FromNetwork ? $"取得 {live.FetchedAt:MM/dd HH:mm}" : "控え 2026-10-09", Sky);

        // 左: カーネル (kernel.org)
        c.Window(2, 16, 160, 132, Black, Yellow);
        c.Text("kernel.org", 8, 20, Yellow, FontSize.Small);
        var ks = live.Kernels;
        for (var i = 0; i < ks.Count && i < 10; i++)
        {
            var k = ks[i];
            var y = 34 + i * 11;
            var col = k.Moniker switch { "mainline" => Pink, "stable" => Green, "longterm" => Sky, _ => Slate };
            c.Text(k.Moniker == "linux-next" ? "next" : k.Moniker, 8, y, col, FontSize.Small);
            c.Text(k.Version, 60, y, White, FontSize.Small);
            if (k.Moniker != "linux-next") c.Text(k.Date.Length >= 10 ? k.Date[5..] : k.Date, 120, y, Silver, FontSize.Small);
        }

        // 右: ディストリの現行版 (endoflife.date) と調査時の値
        c.Window(164, 16, 218, 132, Black, Sky);
        c.Text("endoflife.date の現行版", 170, 20, Sky, FontSize.Small);
        c.Text("サポート終了", 300, 20, Silver, FontSize.Small);
        var today = DateOnly.FromDateTime(DateTime.Today);
        (string Label, string Product, string CatalogKey)[] rows =
        [
            ("Ubuntu", "ubuntu", "ubuntu"), ("Debian", "debian", "debian"), ("Fedora", "fedora", "fedora"), ("RHEL", "rhel", "rhel"),
            ("AlmaLinux", "almalinux", "almalinux"), ("Rocky", "rocky-linux", "rocky"), ("openSUSE Leap", "opensuse", "leap"), ("Alpine", "alpine-linux", "alpine"),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 34 + i * 12;
            var cur = live.CurrentOf(rows[i].Product, today);
            c.Text(rows[i].Label, 170, y, White, FontSize.Small);
            if (cur is null)
            {
                c.Text("-", 246, y, Slate, FontSize.Small);
                continue;
            }
            var cat = DistroCatalog.Get(rows[i].CatalogKey);
            var changed = !cat.Current.StartsWith(cur.Cycle, StringComparison.Ordinal) && !cur.Latest.StartsWith(cat.Current.Split(' ')[0], StringComparison.Ordinal);
            c.Text(PixelCanvas.Ellipsis(cur.Latest.Length > 0 ? cur.Latest : cur.Cycle, 50, FontSize.Small), 246, y, changed ? Orange : Green, FontSize.Small);
            c.Text(cur.Eol == "false" ? "未定" : cur.Eol, 300, y, Silver, FontSize.Small);
        }
        c.Text("橙 = 調査時 (2026-10-09) から版が変わった", 170, 134, Orange, FontSize.Small);

        c.Window(2, 150, 380, 64, Navy, Sky);
        var st = PixelCanvas.Wrap(_status, 364, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 156 + i * 11, Busy ? Yellow : White, FontSize.Small);
        c.Text("出典: kernel.org/releases.json ・ endoflife.date/api/<製品>.json", 10, 182, Silver, FontSize.Small);
        c.Text("Enter 取得   Esc もどる", 10, 196, Silver, FontSize.Small);
        if (Busy) c.Sprite((int)(Time * 6) % 2 == 0 ? "penguin2" : "penguin", 340, 176, 2);
    }

    public override void Key(Keys key)
    {
        if (key is Keys.Enter or Keys.Space) Fetch();
        else if (key == Keys.Escape) Game.Go(new TitleScene(Game));
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right) Game.Go(new TitleScene(Game));
        else Fetch();
    }
}
