using LinuxQuest.Core.Content;
using LinuxQuest.Core.Game;
using LinuxQuest.Core.Knowledge;
using LinuxQuest.Core.Lab;
using LinuxQuest.Core.Live;
using LinuxQuest.Core.Pixel;

namespace LinuxQuest.Tests;

public static class CatalogTests
{
    [Test]
    public static void ステージは1から9まで連番()
    {
        Assert.Equal(9, StageCatalog.All.Count);
        for (var i = 0; i < 9; i++) Assert.Equal(i + 1, StageCatalog.All[i].No);
    }

    [Test]
    public static void 地方は起動から順に進む()
    {
        var phases = StageCatalog.All.Select(s => (int)s.Phase).ToList();
        for (var i = 1; i < phases.Count; i++) Assert.True(phases[i] >= phases[i - 1], $"STAGE {i + 1} の地方が戻っています");
    }

    [Test]
    public static void 各ステージに5コマ以上とクイズ3問と用語がある()
    {
        foreach (var s in StageCatalog.All)
        {
            Assert.True(s.Beats.Count >= 5, $"STAGE {s.No}");
            Assert.Equal(3, s.Quiz.Count);
            Assert.True(s.Terms.Count >= 4, $"STAGE {s.No}");
            Assert.True(s.Terms.All(t => t.Stage == s.No));
        }
    }

    [Test]
    public static void クイズの正解番号と選択肢()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(q.Answer >= 0 && q.Answer < q.Choices.Length, q.Question);
            Assert.Equal(q.Choices.Length, q.Choices.Distinct().Count());
        }
    }

    [Test]
    public static void 用語は重複しない()
    {
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
    }

    [Test]
    public static void 話し手は決まった顔ぶれ()
    {
        string[] speakers = ["ペン先生", "カーネル", "スケジューラ", "MMU", "systemd"];
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            Assert.True(speakers.Contains(b.Speaker), b.Speaker);
    }

    [Test]
    public static void 控えでも空のラボでも差し込みがすべて解決される()
    {
        foreach (var facts in new[] { new LabFacts(LabSnapshot.Bundled(), LiveFetcher.Offline()), new LabFacts(new LabSnapshot(), new LiveSnapshot()) })
            foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            {
                var text = facts.Fill(b.Text);
                Assert.False(text.Contains('{') || text.Contains('}'), text);
            }
    }

    [Test]
    public static void 空のラボでは未取得と出る()
    {
        var f = new LabFacts(new LabSnapshot(), new LiveSnapshot());
        Assert.Equal(LabFacts.Missing, f.Placeholders()["kernel"]);
        Assert.Equal(LabFacts.Missing, f.Placeholders()["nice.share"]);
        Assert.Equal("90.3", f.Placeholders()["nice.expect"]);
    }
}

public static class LabSnapshotTests
{
    [Test]
    public static void 控えに4つのディストリの実測がある()
    {
        var lab = LabSnapshot.Bundled();
        Assert.True(lab.IsBundled);
        Assert.True(lab.Results.Count >= 3);
        Assert.True(lab.Results.All(r => r.IsComplete));
        Assert.True(lab.SharedKernel, "WSL ではカーネルを共有しているはず");
        Assert.NotNull(lab.Results.FirstOrDefault(r => r.OsId == "ubuntu"));
    }

    [Test]
    public static void 控えにホスト名を残さない()
    {
        var lab = LabSnapshot.Bundled();
        var json = lab.ToJson();
        Assert.False(json.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase), "PC 名が控えに入っている");
        Assert.True(lab.Results.All(r => r["hostname"] == "(省略)"));
    }

    [Test]
    public static void 控えの実験はすべてそろっている()
    {
        foreach (var r in LabSnapshot.Bundled().Results)
            foreach (var e in ProbeScript.Experiments)
                Assert.True(r.Experiments.TryGetValue(e.Id, out var l) && l.Count > 0, $"{r.Distro} {e.Id}");
    }

    [Test]
    public static void 控えの実験結果は理屈どおり()
    {
        foreach (var r in LabSnapshot.Bundled().Results)
        {
            var n = ExperimentReader.Nice(r.Experiments["nice"]);
            Assert.NotNull(n);
            Assert.True(n!.Gap < 5, $"{r.Distro}: nice の取り分が理論値から {n.Gap:0.0} ポイント離れている");
            var sc = ExperimentReader.Syscall(r.Experiments["syscall"]);
            Assert.True(sc.Self.All(x => x == 0), $"{r.Distro}: /proc/self/syscall を読む本人は read のはず");
            Assert.Equal(230, sc.Sleeping);
            Assert.Equal(61, sc.WaitingParent);
            var p = ExperimentReader.PidNs(r.Experiments["pidns"]);
            Assert.Equal(1, p!.Value.InnerPid);
            Assert.True(p.Value.InnerProcs < p.Value.OuterProcs || p.Value.OuterProcs < 10);
            Assert.Equal("linux-quest", ExperimentReader.Get(r.Experiments["uts"], "inner"));
            var caps = ExperimentReader.Caps(r.Experiments["caps"]);
            Assert.Equal(41, caps.Root.Count);
            Assert.Equal(0, caps.Nobody.Count);
            var f = ExperimentReader.Fork(r.Experiments["fork"]);
            Assert.Equal(5, f.Children.Count);
            Assert.True(f.Children.All(ch => ch.PPid == f.Parent));
        }
    }

    [Test]
    public static void 結果を重ねると実験は残る()
    {
        var lab = new LabSnapshot();
        var a = new ProbeResult { Distro = "X" };
        a.Experiments["fork"] = ["parent=1"];
        lab.Upsert(a);
        var b = ProbeResult.Parse("X", "os.id=ubuntu\nend=ok\nkernel.release=7.0.0-1\n", DateTime.Now);
        lab.Upsert(b);
        Assert.Equal(1, lab.Results.Count);
        Assert.True(lab.Find("X")!.Experiments.ContainsKey("fork"));
        Assert.Equal("7.0.0-1", lab.WslKernel);
    }

    [Test]
    public static void 保存して読み戻せる()
    {
        var dir = Directory.CreateTempSubdirectory("lq_").FullName;
        var path = Path.Combine(dir, "a", "lab.json");
        var lab = new LabSnapshot();
        lab.Upsert(ProbeResult.Parse("D", "os.id=debian\nend=ok\n", DateTime.Now));
        lab.Save(path);
        var back = LabSnapshot.LoadOrBundled(path);
        Assert.False(back.IsBundled);
        Assert.Equal("debian", back.Find("D")!.OsId);
        File.WriteAllText(path, "{ 壊れた");
        Assert.True(LabSnapshot.LoadOrBundled(path).IsBundled);
        Directory.Delete(dir, true);
    }
}

public static class ProbeParseTests
{
    private const string Sample = """
        os.id=ubuntu
        os.like=debian
        os.name=Ubuntu 26.04.1 LTS
        kernel.release=6.18.33.2-microsoft-standard-WSL2
        pid1=systemd
        pid1.exe=/usr/lib/systemd/systemd
        systemd=systemd 259 (259.5-0ubuntu3.4)
        libc=ldd (Ubuntu GLIBC 2.43-2ubuntu2.4) 2.43
        pkg=apt rpm dpkg
        pkg.count=754 dpkg
        coreutils=/usr/lib/cargo/bin/coreutils/ls
        states=S:40 R:2 D:1
        mounts=tmpfs:18 overlay:4 ext4:2
        cfg=CONFIG_HZ=250 CONFIG_IO_URING=y CONFIG_PREEMPT_RT=n
        status=Name: grep|State: R (running)|Pid: 851|CapEff: 000001ffffffffff|
        sched=se.vruntime : 25635.9|prio : 120|
        syscall.self=0 0x3 0x7ffee6b9d6d8 0x10000 0x0 0x0 0x0
        maps=632ee7790000-632ee7882000 r--p /usr/bin/head|5b13c13e5000-5b13c13e6000 rw-p [heap]|7ffd00000000-7ffd00021000 rw-p [stack]|
        mem=MemTotal: 8018540 kB|Cached: 634880 kB|
        dmesg=[    0.000000] Linux version 6.18|[    1.441391] Memory: 8001916K|
        ns=cgroup ipc mnt net pid pid_for_children time time_for_children user uts
        end=ok
        壊れた行
        """;

    private static ProbeResult R => ProbeResult.Parse("Ubuntu-26.04", Sample, new DateTime(2026, 10, 9));

    [Test]
    public static void 基本の値()
    {
        var r = R;
        Assert.True(r.IsComplete);
        Assert.True(r.IsWslKernel);
        Assert.Equal((6, 18), r.KernelVersion);
        Assert.True(r.Pid1IsSystemd);
        Assert.Equal("259", r.SystemdVersion);
        Assert.Equal(("glibc", "2.43"), r.Libc);
        Assert.Equal((754, "dpkg"), r.PackageCount);
        Assert.True(r.RustCoreutils);
    }

    [Test]
    public static void 状態とマウントと設定()
    {
        var r = R;
        Assert.Equal(40, r.ProcessStates['S']);
        Assert.Equal(1, r.ProcessStates['D']);
        Assert.Equal(18, r.MountTypes["tmpfs"]);
        Assert.Equal("250", r.KernelConfig["CONFIG_HZ"]);
        Assert.True(r.ConfigOn("CONFIG_IO_URING"));
        Assert.False(r.ConfigOn("CONFIG_PREEMPT_RT"));
        Assert.Equal(8, r.Namespaces.Count(n => !n.EndsWith("_for_children")));
    }

    [Test]
    public static void statusとschedとsyscall()
    {
        var r = R;
        Assert.Equal("grep", r.Status["Name"]);
        Assert.Equal("120", r.Sched["prio"]);
        Assert.Equal(0, r.CurrentSyscall);
        Assert.Equal(41, r.EffectiveCapabilities.Count);
    }

    [Test]
    public static void メモリ地図と起動ログとメモリ量()
    {
        var r = R;
        Assert.Equal(3, r.Maps.Count);
        Assert.Equal("ヒープ", r.Maps[1].Kind);
        Assert.Equal("スタック", r.Maps[2].Kind);
        Assert.Equal(0x1000UL, r.Maps[1].Size);
        Assert.Equal(2, r.BootLog.Count);
        Assert.Equal(1.441391, r.BootLog[1].Time);
        Assert.Equal(8018540L, r.MemKb("MemTotal"));
        Assert.Equal(0L, r.MemKb("SwapTotal"));
    }

    [Test]
    public static void musl_と_systemd_でない場合()
    {
        var r = ProbeResult.Parse("alpine", "libc=musl libc (x86_64)\nVersion 1.2.5\npid1=init(OracleLinu\npid1.exe=/init\n", DateTime.Now);
        Assert.Equal("musl", r.Libc.Name);
        Assert.False(r.Pid1IsSystemd);
        Assert.False(r.IsComplete);
    }

    [Test]
    public static void メモリ地図の種類()
    {
        Assert.Equal("共有ライブラリ", MemoryMap.Parse("7f00-7f10 r-xp /usr/lib/libc.so.6")!.Kind);
        Assert.Equal("プログラム本体 (コード)", MemoryMap.Parse("5000-6000 r-xp /usr/bin/cat")!.Kind);
        Assert.Equal("無名 (mmap)", MemoryMap.Parse("5000-6000 rw-p (無名)")!.Kind);
        Assert.Null(MemoryMap.Parse("こわれた"));
    }

    [Test]
    public static void wslの一覧はUTF16の空白とdockerを除く()
    {
        var list = WslRunner.ParseList("﻿Ubuntu-26.04\r\n\0AlmaLinux-9\r\ndocker-desktop\r\n\r\nUbuntu-26.04\r\n");
        Assert.Equal("Ubuntu-26.04|AlmaLinux-9", string.Join("|", list));
    }

    [Test]
    public static void スクリプトはLF改行にそろえる()
    {
        Assert.Equal("a\nb\n", WslRunner.Normalize("a\r\nb\r\n\r\n"));
        Assert.False(WslRunner.Normalize(ProbeScript.Probe).Contains('\r'));
    }

    [Test]
    public static void 診断スクリプトは書き込みをしない()
    {
        // リダイレクトでファイルに書くのは /dev/null だけ (実験の oom は自分自身の oom_score_adj、uts は名前空間の中だけ)
        foreach (var line in ProbeScript.Probe.Split('\n'))
        {
            var t = line.Replace("2>/dev/null", "").Replace(">/dev/null", "").Replace("2>&1", "");
            Assert.False(t.Contains(" > ") || t.Contains(">>"), "書き込みの疑い: " + line);
            Assert.False(t.Contains(" rm ") || t.Contains("mkfs") || t.Contains(" dd "), line);
        }
    }
}

public static class KnowledgeTests
{
    [Test]
    public static void ケーパビリティは41個で番号どおりに読める()
    {
        Assert.Equal(41, Capabilities.Names.Count);
        Assert.Equal(41, Capabilities.Decode("000001ffffffffff").Count);
        Assert.Equal("CAP_CHOWN", Capabilities.Decode("1")[0]);
        Assert.Equal("CAP_SYS_ADMIN", Capabilities.Decode((1UL << 21).ToString("x"))[0]);
        Assert.Equal("CAP_CHECKPOINT_RESTORE", Capabilities.Names[40]);
        Assert.Equal(0, Capabilities.Decode("0000000000000000").Count);
        Assert.Equal(0, Capabilities.Decode("zz").Count);
    }

    [Test]
    public static void システムコール番号()
    {
        Assert.Equal("read", Syscalls.Name(0));
        Assert.Equal("execve", Syscalls.Name(59));
        Assert.Equal("wait4", Syscalls.Name(61));
        Assert.Equal("clock_nanosleep", Syscalls.Name(230));
        Assert.Equal("openat", Syscalls.Name(257));
        Assert.Equal("#9999", Syscalls.Name(9999));
    }

    [Test]
    public static void nice値の重みと取り分()
    {
        Assert.Equal(1024, KernelFacts.Weight(0));
        Assert.Equal(110, KernelFacts.Weight(10));
        Assert.Equal(88761, KernelFacts.Weight(-20));
        Assert.Equal(15, KernelFacts.Weight(19));
        Assert.Equal(15, KernelFacts.Weight(99));
        Assert.Equal(40, KernelFacts.NiceWeights.Count);
        Assert.True(Math.Abs(KernelFacts.Share(0, [0, 10]) - 1024.0 / 1134) < 1e-9);
        // 隣り合う nice の重みはおよそ 1.25 倍
        for (var n = -20; n < 19; n++)
        {
            var ratio = KernelFacts.Weight(n) / (double)KernelFacts.Weight(n + 1);
            Assert.True(ratio > 1.15 && ratio < 1.35, $"nice {n}: {ratio:0.00}");
        }
    }

    [Test]
    public static void ページテーブルの分解と組み立て()
    {
        var s = PageTable.Decompose(0x5b13c13e6234UL);
        Assert.Equal(0x234, s.Offset);
        Assert.Equal(0x5b13c13e6234UL, PageTable.Compose(s));
        Assert.True(s.Pgd < 512 && s.Pud < 512 && s.Pmd < 512 && s.Pte < 512);
        Assert.Equal(new PageTable.Split(0, 0, 0, 1, 0), PageTable.Decompose(0x1000));
        Assert.Equal(new PageTable.Split(1, 0, 0, 0, 0), PageTable.Decompose(1UL << 39));
        Assert.Equal(2UL, PageTable.Pages(4097));
        Assert.Equal(1UL, PageTable.Pages(4096));
    }

    [Test]
    public static void 名前空間は8種類()
    {
        Assert.Equal(8, KernelFacts.Namespaces.Count);
        Assert.Equal("5.6", KernelFacts.Namespaces.Single(n => n.Proc == "time").Since);
    }

    [Test]
    public static void ディストリ図鑑の整合()
    {
        Assert.True(DistroCatalog.All.Count >= 10);
        foreach (var d in DistroCatalog.All)
        {
            Assert.True(d.Sources.Count > 0, d.Name);
            Assert.True(d.Sources.All(s => s.StartsWith("https://")), d.Name);
            foreach (var u in d.Unverified)
                Assert.NotNull(typeof(Distro).GetProperty(u), $"{d.Name}: 項目名 {u} がない");
            foreach (var (field, _) in DistroCatalog.Fields)
                Assert.True(DistroCatalog.Value(d, field).Length > 0, $"{d.Name}.{field}");
        }
        Assert.Equal("musl", DistroCatalog.Get("alpine").Libc);
        Assert.Equal("OpenRC", DistroCatalog.Get("alpine").Init);
    }

    [Test]
    public static void os_release_から系統を推定()
    {
        Assert.Equal("Debian 系", DistroCatalog.FamilyOf("ubuntu", "debian"));
        Assert.Equal("Red Hat 系", DistroCatalog.FamilyOf("ol", "fedora"));
        Assert.Equal("RHEL 互換", DistroCatalog.FamilyOf("almalinux", "rhel centos fedora"));
        Assert.Equal("SUSE 系", DistroCatalog.FamilyOf("x", "suse opensuse"));
        Assert.Equal("不明", DistroCatalog.FamilyOf("x", ""));
    }

    [Test]
    public static void 機能の版はすべて出典つき()
    {
        foreach (var f in KernelFacts.Features)
        {
            Assert.True(f.Source.StartsWith("https://"), f.Name);
            Assert.True(f.Version.Contains('.'), f.Name);
        }
        Assert.Equal("6.6", KernelFacts.Features.Single(f => f.Name.StartsWith("EEVDF")).Version);
    }
}

public static class LiveTests
{
    [Test]
    public static void kernelorg_のJSONを読む()
    {
        const string json = """
            {"latest_stable":{"version":"7.2.9"},"releases":[
             {"iseol":false,"version":"7.3-rc6","moniker":"mainline","source":null,"pgp":null,"released":{"timestamp":1,"isodate":"2026-10-04"},"patch":{"full":null}},
             {"iseol":false,"version":"7.2.9","moniker":"stable","released":{"timestamp":1,"isodate":"2026-10-03"}},
             {"iseol":true,"version":"6.6.1","moniker":"longterm","released":null},
             {"iseol":false,"version":"next-20261008","moniker":"linux-next","source":null}]}
            """;
        var list = LiveParser.ParseKernelOrg(json);
        Assert.Equal(4, list.Count);
        var snap = new LiveSnapshot { Kernels = list };
        Assert.Equal("7.2.9", snap.Stable!.Version);
        Assert.Equal("7.3-rc6", snap.Mainline!.Version);
        Assert.True(list[2].IsEol);
        Assert.Equal("", list[2].Date);
        Assert.Equal(1, snap.LongTerm.Count());
    }

    [Test]
    public static void endoflife_のJSONを読む_eolは日付でも真偽値でも()
    {
        const string json = """
            [{"cycle":"26.04","codename":"Resolute Raccoon","lts":true,"releaseDate":"2026-04-23","eol":"2031-05-29","latest":"26.04.1"},
             {"cycle":"25.10","releaseDate":"2025-10-09","eol":"2026-07-01","latest":"25.10","lts":false,"extendedSupport":false},
             {"cycle":"10","releaseDate":"2025-05-20","eol":false,"lts":"2035-05-31","latest":10.2}]
            """;
        var c = LiveParser.ParseEndOfLife("x", json);
        Assert.Equal(3, c.Count);
        Assert.True(c[0].Lts);
        Assert.False(c[1].Lts);
        Assert.True(c[2].Lts);
        Assert.Equal("false", c[2].Eol);
        Assert.Equal("10.2", c[2].Latest);
        var snap = new LiveSnapshot { Cycles = c };
        var today = new DateOnly(2026, 10, 9);
        Assert.Equal("26.04", snap.CurrentOf("x", today)!.Cycle);
        Assert.False(LiveParser.IsSupported(c[1], today));
        Assert.True(LiveParser.IsSupported(c[2], today));
    }

    [Test]
    public static void 控えの最新情報()
    {
        var off = LiveFetcher.Offline();
        Assert.False(off.FromNetwork);
        Assert.NotNull(off.Stable);
        Assert.True(off.LongTerm.Count() >= 4);
        foreach (var p in LiveParser.Products)
            Assert.NotNull(off.CurrentOf(p, new DateOnly(2026, 10, 9)), p);
    }

    [Test]
    public static void 控えのCSharp書き出し()
    {
        var cs = LiveSnapshotWriter.ToCSharp(LiveFetcher.Offline());
        Assert.True(cs.Contains("internal static class LiveSnapshotData"));
        Assert.Equal("\"a\\\"b\"", LiveSnapshotWriter.Q("a\"b"));
    }
}

public static class ProgressTests
{
    [Test]
    public static void 採点と星と解放()
    {
        Assert.Equal(450, GameProgress.Score([1, 1, 1]));
        Assert.Equal(3, GameProgress.Stars(3, 3));
        var p = new GameProgress();
        Assert.False(p.IsUnlocked(2));
        p.Record(1, 300, 2);
        Assert.True(p.IsUnlocked(2));
    }

    [Test]
    public static void ドット絵はすべて読める()
    {
        foreach (var name in new[] { "penguin", "penguin2", "chip", "ram", "disk", "shield", "cube", "ghost" })
            Assert.True(SpriteBank.All.ContainsKey(name), name);
        foreach (var s in SpriteBank.All.Values)
            Assert.True(s.Pixels.Any(p => p >= 0), s.Name);
    }
}
