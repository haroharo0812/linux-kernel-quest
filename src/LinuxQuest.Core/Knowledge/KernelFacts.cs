using System.Globalization;

namespace LinuxQuest.Core.Knowledge;

/// <summary>出典付きの事実 1 件。Verified=false は「一般的な既定値だが今回出典を確認できていない」もの。</summary>
public sealed record Fact(string Text, string Source, bool Verified = true);

/// <summary>Linux ケーパビリティ (capabilities(7) の番号順、全 41 個)。</summary>
public static class Capabilities
{
    public static readonly IReadOnlyList<string> Names =
    [
        "CAP_CHOWN", "CAP_DAC_OVERRIDE", "CAP_DAC_READ_SEARCH", "CAP_FOWNER", "CAP_FSETID", "CAP_KILL",
        "CAP_SETGID", "CAP_SETUID", "CAP_SETPCAP", "CAP_LINUX_IMMUTABLE", "CAP_NET_BIND_SERVICE",
        "CAP_NET_BROADCAST", "CAP_NET_ADMIN", "CAP_NET_RAW", "CAP_IPC_LOCK", "CAP_IPC_OWNER", "CAP_SYS_MODULE",
        "CAP_SYS_RAWIO", "CAP_SYS_CHROOT", "CAP_SYS_PTRACE", "CAP_SYS_PACCT", "CAP_SYS_ADMIN", "CAP_SYS_BOOT",
        "CAP_SYS_NICE", "CAP_SYS_RESOURCE", "CAP_SYS_TIME", "CAP_SYS_TTY_CONFIG", "CAP_MKNOD", "CAP_LEASE",
        "CAP_AUDIT_WRITE", "CAP_AUDIT_CONTROL", "CAP_SETFCAP", "CAP_MAC_OVERRIDE", "CAP_MAC_ADMIN", "CAP_SYSLOG",
        "CAP_WAKE_ALARM", "CAP_BLOCK_SUSPEND", "CAP_AUDIT_READ", "CAP_PERFMON", "CAP_BPF", "CAP_CHECKPOINT_RESTORE",
    ];

    public const string Source = "https://man7.org/linux/man-pages/man7/capabilities.7.html";

    /// <summary>"000001ffffffffff" → 立っているビットの能力名。</summary>
    public static IReadOnlyList<string> Decode(string hex)
    {
        if (!ulong.TryParse(hex.Trim(), NumberStyles.HexNumber, null, out var bits)) return [];
        var list = new List<string>();
        for (var i = 0; i < 64; i++)
            if ((bits & (1UL << i)) != 0) list.Add(i < Names.Count ? Names[i] : $"(不明な番号 {i})");
        return list;
    }
}

/// <summary>x86_64 のシステムコール番号 (arch/x86/entry/syscalls/syscall_64.tbl)。</summary>
public static class Syscalls
{
    public const string Source = "https://raw.githubusercontent.com/torvalds/linux/master/arch/x86/entry/syscalls/syscall_64.tbl";

    public static readonly IReadOnlyDictionary<int, string> X86_64 = new Dictionary<int, string>
    {
        [0] = "read", [1] = "write", [2] = "open", [3] = "close", [9] = "mmap", [39] = "getpid",
        [56] = "clone", [57] = "fork", [58] = "vfork", [59] = "execve", [60] = "exit", [61] = "wait4",
        [62] = "kill", [230] = "clock_nanosleep", [231] = "exit_group", [257] = "openat", [322] = "execveat", [435] = "clone3",
    };

    /// <summary>番号から名前。表に無い番号は「#番号」。</summary>
    public static string Name(int nr) => X86_64.TryGetValue(nr, out var n) ? n : $"#{nr}";
}

/// <summary>カーネルの機能と、入った版。</summary>
public sealed record KernelFeature(string Version, string Name, string Note, string Source);

/// <summary>名前空間の種類 (namespaces(7))。</summary>
public sealed record NamespaceKind(string Proc, string Name, string Flag, string Since, string Isolates);

public static class KernelFacts
{
    public static readonly IReadOnlyList<KernelFeature> Features =
    [
        new("3.13", "nftables", "iptables の後継となるパケットフィルター", "https://kernelnewbies.org/Linux_3.13"),
        new("3.18", "eBPF (bpf システムコール)", "カーネル内で安全に小さなプログラムを動かす", "https://kernelnewbies.org/Linux_3.18"),
        new("4.5", "cgroup v2", "資源管理の統一階層が安定版に", "https://kernelnewbies.org/Linux_4.5"),
        new("5.1", "io_uring", "共有リングで非同期 I/O", "https://kernelnewbies.org/Linux_5.1"),
        new("5.7", "BPF LSM", "eBPF でセキュリティ方針を書ける", "https://kernelnewbies.org/Linux_5.7"),
        new("5.13", "Landlock", "一般ユーザーでも自分を閉じ込められる LSM", "https://kernelnewbies.org/Linux_5.13"),
        new("6.1", "Rust の初期対応 / MGLRU", "Rust でドライバーを書く土台、新しいページ回収", "https://kernelnewbies.org/Linux_6.1"),
        new("6.6", "EEVDF スケジューラ", "CFS を置き換え、締め切り (deadline) で次を選ぶ", "https://kernelnewbies.org/Linux_6.6"),
        new("6.12", "PREEMPT_RT / sched_ext", "リアルタイム化が本流入り、BPF でスケジューラを差し替え", "https://kernelnewbies.org/Linux_6.12"),
        new("6.18", "bcachefs を本流から削除", "6.7 で入ったが外部管理 (DKMS) に移った", "https://lwn.net/Articles/1040120"),
        new("7.0", "版番号が 7 に", "技術的な節目ではなく、小さな番号が大きくなりすぎたため", "https://kernelnewbies.org/Linux_7.0"),
        new("7.2", "キャッシュを意識したスケジューリング", "LLC (最終段キャッシュ) を考えて CPU を選ぶ", "https://kernelnewbies.org/Linux_7.2"),
    ];

    public static readonly IReadOnlyList<NamespaceKind> Namespaces =
    [
        new("mnt", "マウント", "CLONE_NEWNS", "2.4.19", "マウントの一覧"),
        new("uts", "UTS", "CLONE_NEWUTS", "2.6.19", "ホスト名"),
        new("ipc", "IPC", "CLONE_NEWIPC", "2.6.19", "共有メモリなど"),
        new("pid", "PID", "CLONE_NEWPID", "2.6.24", "プロセス番号"),
        new("net", "ネットワーク", "CLONE_NEWNET", "2.6.24", "NIC・経路"),
        new("user", "ユーザー", "CLONE_NEWUSER", "3.8", "UID の対応"),
        new("cgroup", "cgroup", "CLONE_NEWCGROUP", "4.6", "cgroup の見え方"),
        new("time", "時刻", "CLONE_NEWTIME", "5.6", "起動時刻"),
    ];

    public const string NamespacesSource = "https://man7.org/linux/man-pages/man7/namespaces.7.html";

    /// <summary>プロセスの状態文字 (proc_pid_stat(5))。</summary>
    public static readonly IReadOnlyDictionary<char, string> ProcessStates = new Dictionary<char, string>
    {
        ['R'] = "実行中 / 実行待ち",
        ['S'] = "眠り (起こせる)",
        ['D'] = "眠り (I/O 待ちで起こせない)",
        ['Z'] = "ゾンビ (親の回収待ち)",
        ['T'] = "停止",
        ['t'] = "トレースで停止",
        ['X'] = "終了",
        ['I'] = "アイドル (カーネルスレッド)",
    };

    public const string ProcessStatesSource = "https://man7.org/linux/man-pages/man5/proc_pid_stat.5.html";

    /// <summary>nice 値 → 重み (kernel/sched/core.c の sched_prio_to_weight)。nice 0 = 1024。</summary>
    public static readonly IReadOnlyList<int> NiceWeights =
    [
        88761, 71755, 56483, 46273, 36291,
        29154, 23254, 18705, 14949, 11916,
        9548, 7620, 6100, 4904, 3906,
        3121, 2501, 1991, 1586, 1277,
        1024, 820, 655, 526, 423,
        335, 272, 215, 172, 137,
        110, 87, 70, 56, 45,
        36, 29, 23, 18, 15,
    ];

    public const string NiceWeightsSource = "https://github.com/torvalds/linux/blob/master/kernel/sched/core.c";

    public static int Weight(int nice) => NiceWeights[Math.Clamp(nice, -20, 19) + 20];

    /// <summary>同じ CPU で競ったときの取り分 (重みの比)。</summary>
    public static double Share(int nice, IEnumerable<int> all) => Weight(nice) / (double)all.Sum(Weight);

    /// <summary>LTS (長期サポート) の一覧 (kernel.org/category/releases.html、2026-10-09 時点)。</summary>
    public static readonly IReadOnlyList<(string Version, string Released, string ProjectedEol)> LongTerm =
    [
        ("6.18", "2025-11-30", "2028-12"),
        ("6.12", "2024-11-17", "2028-12"),
        ("6.6", "2023-10-29", "2027-12"),
        ("6.1", "2022-12-11", "2027-12"),
        ("5.15", "2021-10-31", "2026-12"),
        ("5.10", "2020-12-13", "2026-12"),
    ];

    public const string LongTermSource = "https://www.kernel.org/category/releases.html";

    /// <summary>起動の順番 (init/main.c)。</summary>
    public static readonly IReadOnlyList<string> InitCandidates = ["/init (initramfs)", "init= で指定したもの", "/sbin/init", "/etc/init", "/bin/init", "/bin/sh"];

    public const string InitSource = "https://raw.githubusercontent.com/torvalds/linux/master/init/main.c";
}

/// <summary>x86_64 の 4 段ページテーブルで仮想アドレスを分解する (48 ビット)。</summary>
public static class PageTable
{
    public sealed record Split(int Pgd, int Pud, int Pmd, int Pte, int Offset);

    /// <summary>上から 9 ビットずつ 4 段 + 下位 12 ビット (4 KiB ページ内の位置)。</summary>
    public static Split Decompose(ulong address) => new(
        (int)((address >> 39) & 0x1FF),
        (int)((address >> 30) & 0x1FF),
        (int)((address >> 21) & 0x1FF),
        (int)((address >> 12) & 0x1FF),
        (int)(address & 0xFFF));

    public static ulong Compose(Split s) =>
        ((ulong)(uint)s.Pgd << 39) | ((ulong)(uint)s.Pud << 30) | ((ulong)(uint)s.Pmd << 21) | ((ulong)(uint)s.Pte << 12) | (uint)s.Offset;

    /// <summary>ページ数 (端数は切り上げ)。</summary>
    public static ulong Pages(ulong bytes, int pageSize = 4096) => (bytes + (ulong)pageSize - 1) / (ulong)pageSize;
}
