using LinuxQuest.App.Engine;
using static LinuxQuest.Core.Pixel.Palette;

namespace LinuxQuest.App.Scenes;

/// <summary>タイトル画面。</summary>
public sealed class TitleScene : Scene
{
    private static readonly string[] Items = ["ぼうけんを はじめる", "実機ラボ (WSL)", "最新情報", "用語・ディストリ図鑑", "おわる"];
    private int _cursor;

    /// <summary>背景に流す、本物の /proc の行。</summary>
    private static readonly string[] Rain =
    [
        "/proc/self/syscall", "/proc/self/maps", "/proc/meminfo", "/sys/fs/cgroup", "start_kernel", "rest_init",
        "kernel_init", "entry_SYSCALL_64", "do_syscall_64", "sched_prio_to_weight", "CLONE_NEWPID", "unshare",
        "execve", "clone3", "wait4", "systemd", "initramfs", "nftables", "EEVDF", "sched_ext",
    ];

    public TitleScene(Game game) : base(game)
    {
    }

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Black);
        for (var col = 0; col < 12; col++)
        {
            var y = (int)((Time * (10 + col % 4 * 4) + col * 37) % 260) - 40;
            for (var i = 0; i < 5; i++)
            {
                var s = Rain[(col * 3 + i) % Rain.Length];
                c.Text(s.Length > 12 ? s[..12] : s, 4 + col * 32, y - i * 11, i == 0 ? Forest : Navy, FontSize.Small);
            }
        }
        c.Dither(0, 10, PixelCanvas.W, 56, Black, 3);
        c.Fill(0, 186, PixelCanvas.W, 30, Navy);
        c.Dither(0, 186, PixelCanvas.W, 4, Sky, 2);

        var tw = PixelCanvas.Measure("リナックスクエスト") * 2;
        var bob = (int)(Math.Sin(Time * 2) * 2);
        c.BigText("リナックスクエスト", (PixelCanvas.W - tw) / 2, 16 + bob, Yellow, 2, Plum);
        c.TextCenter("～ カーネルとディストリの中をのぞく ～", 192, 50, White, FontSize.Normal, true);

        c.Sprite("penguin", 30, 128, 4, false, "05");
        c.Sprite("penguin", 314, 128, 4, true, "05");

        c.Window(110, 70, 164, 86, Navy, White);
        for (var i = 0; i < Items.Length; i++)
        {
            var y = 78 + i * 15;
            c.Text(Items[i], 132, y, i == _cursor ? Yellow : White);
            if (i == _cursor) Ui.Pointer(c, 120, y + 2, Time);
        }

        var lab = Game.Lab;
        var src = lab.IsBundled
            ? $"実機ラボ: 作者の PC の控え ({lab.Results.Count} ディストリ)"
            : $"実機ラボ: この PC ({lab.Results.Count} ディストリ・{lab.CapturedAt:MM/dd HH:mm})";
        c.TextCenter(src, 192, 192, White, FontSize.Small, true);
        c.TextCenter($"F1 操作説明   M 音 {(Game.Progress.Muted ? "OFF" : "ON")}   総得点 {Game.Progress.TotalScore:N0}", 192, 204, Silver, FontSize.Small, true);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                _cursor = (_cursor + Items.Length - 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                _cursor = (_cursor + 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Z:
                Choose();
                break;
            case Keys.L:
                Game.Go(new LabScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.Escape:
                Game.Exit();
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        for (var i = 0; i < Items.Length; i++)
        {
            var iy = 78 + i * 15;
            if (x >= 116 && x <= 270 && y >= iy - 2 && y < iy + 13)
            {
                _cursor = i;
                Choose();
                return;
            }
        }
    }

    private void Choose()
    {
        Game.Sfx.Play(Sound.Confirm);
        switch (_cursor)
        {
            case 0:
                Game.Go(new MapScene(Game));
                break;
            case 1:
                Game.Go(new LabScene(Game, () => new TitleScene(Game)));
                break;
            case 2:
                Game.Go(new LatestScene(Game));
                break;
            case 3:
                Game.Go(new GlossaryScene(Game, () => new TitleScene(Game)));
                break;
            default:
                Game.Exit();
                break;
        }
    }
}
