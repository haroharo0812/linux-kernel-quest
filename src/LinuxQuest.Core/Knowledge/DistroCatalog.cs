namespace LinuxQuest.Core.Knowledge;

/// <summary>
/// 主要ディストリビューションの性格。2026-10-09 に調べた内容。
/// Unverified に入っている項目は「一般的な既定値だが今回出典を確かめられなかった」もので、画面では ？ を付けて出す。
/// </summary>
public sealed record Distro(
    string Key,
    string Name,
    string Family,
    string OsReleaseId,
    string Current,
    string Released,
    string SupportUntil,
    string Kernel,
    string Model,
    string Package,
    string Init,
    string Libc,
    string Mac,
    string RootFs,
    string Initramfs,
    string Bootloader,
    string EolSlug,
    IReadOnlyList<string> Sources,
    IReadOnlySet<string> Unverified)
{
    public bool IsVerified(string field) => !Unverified.Contains(field);
}

public static class DistroCatalog
{
    private static HashSet<string> U(params string[] f) => [.. f];

    public static readonly IReadOnlyList<Distro> All =
    [
        new("ubuntu", "Ubuntu", "Debian 系", "ubuntu", "26.04 LTS", "2026-04-23", "2031-05-29 (ESM 2036)", "7.0",
            "固定 (LTS は 2 年ごと・中間版は半年ごと)", "deb / apt", "systemd", "glibc", "AppArmor", "ext4", "dracut", "GRUB2", "ubuntu",
            ["https://endoflife.date/ubuntu", "https://discourse.ubuntu.com/t/26-04-lts-resolute-raccoon-shipping-with-the-final-7-0-linux-kernel/80838",
             "https://linuxiac.com/ubuntu-25-10-switches-to-dracut-as-default-initramfs-tool/"],
            U("Mac", "RootFs", "Bootloader")),
        new("debian", "Debian", "独立 (Debian 系の源流)", "debian", "13 trixie", "2025-08-09", "2028-08-09 (LTS 2030)", "6.12",
            "固定 (約 2 年ごと)", "deb / apt", "systemd", "glibc", "AppArmor", "ext4", "initramfs-tools", "GRUB2", "debian",
            ["https://endoflife.date/debian", "https://www.debian.org/releases/trixie/release-notes/whats-new.en.html"],
            U("Mac", "RootFs", "Initramfs", "Bootloader")),
        new("fedora", "Fedora", "Red Hat 系 (RHEL の上流)", "fedora", "44", "2026-04-28", "2027-06-02", "6.19 (更新で 7.1)",
            "固定 (半年ごと・約 13 か月)", "rpm / dnf", "systemd", "glibc", "SELinux", "btrfs (Workstation)", "dracut", "GRUB2", "fedora",
            ["https://endoflife.date/fedora", "https://linuxiac.com/fedora-44-officially-released-this-is-whats-new/"],
            U("Mac", "RootFs", "Initramfs", "Bootloader")),
        new("rhel", "RHEL", "Red Hat 系", "rhel", "10.2", "2025-05-20", "2035-05-31", "6.12",
            "固定 (3 年ごとの大版・半年ごとの小版・10 年)", "rpm / dnf", "systemd", "glibc", "SELinux", "xfs", "dracut", "GRUB2", "rhel",
            ["https://endoflife.date/rhel", "https://docs.nvidia.com/networking/display/rhel100/Changes-and-New-Features"],
            U("Mac", "RootFs", "Initramfs", "Bootloader")),
        new("almalinux", "AlmaLinux", "RHEL 互換", "almalinux", "10.2", "2025-05-27", "2035-05-31", "6.12",
            "RHEL に追随", "rpm / dnf", "systemd", "glibc", "SELinux", "xfs", "dracut", "GRUB2", "almalinux",
            ["https://endoflife.date/almalinux"],
            U("Kernel", "Mac", "RootFs", "Initramfs", "Bootloader")),
        new("rocky", "Rocky Linux", "RHEL 互換", "rocky", "10.2", "2025-06-11", "2035-05-31", "6.12",
            "RHEL に追随", "rpm / dnf", "systemd", "glibc", "SELinux", "xfs", "dracut", "GRUB2", "rocky-linux",
            ["https://endoflife.date/rocky-linux"],
            U("Kernel", "Mac", "RootFs", "Initramfs", "Bootloader", "OsReleaseId")),
        new("leap", "openSUSE Leap", "SUSE 系", "opensuse-leap", "16.0", "2025-10-01", "2027-10-31", "6.12",
            "固定 (SLES 16 が土台)", "rpm / zypper", "systemd", "glibc", "SELinux (AppArmor から変更)", "btrfs", "dracut", "GRUB2", "opensuse",
            ["https://endoflife.date/opensuse", "https://linuxiac.com/opensuse-leap-16-0-released-this-is-whats-new/", "https://computingforgeeks.com/install-opensuse-leap-16/"],
            U("RootFs", "Initramfs", "Bootloader")),
        new("tumbleweed", "openSUSE Tumbleweed", "SUSE 系", "opensuse-tumbleweed", "ローリング", "-", "-", "最新の安定版に追随",
            "ローリング (常に更新)", "rpm / zypper", "systemd", "glibc", "SELinux (2025 年の新規導入から)", "btrfs", "dracut", "GRUB2-BLS", "",
            ["https://news.opensuse.org/2025/02/13/tw-plans-to-adopt-selinux-as-default/", "https://news.opensuse.org/2025/11/13/tw-grub2-bls/"],
            U("Kernel", "RootFs", "Initramfs")),
        new("arch", "Arch Linux", "独立", "arch", "ローリング", "-", "-", "最新の安定版に追随",
            "ローリング (常に更新)", "pkg.tar.zst / pacman", "systemd", "glibc", "なし", "利用者が選ぶ", "mkinitcpio", "利用者が選ぶ", "",
            ["https://archlinux.org/"],
            U("Kernel", "Mac", "RootFs", "Initramfs", "Bootloader")),
        new("alpine", "Alpine Linux", "独立 (小さく軽い)", "alpine", "3.24", "2026-06-09", "2028-06-01", "6.18 LTS",
            "固定 (半年ごと・約 2 年)", "apk", "OpenRC", "musl", "なし", "ext4", "mkinitfs", "GRUB (UEFI) / syslinux", "alpine-linux",
            ["https://endoflife.date/alpine-linux", "https://www.linux-magazine.com/Online/News/Alpine-Linux-3.24-Features-Fresh-Desktops-and-a-Newer-Kernel"],
            U("Mac", "RootFs", "Initramfs", "Bootloader")),
    ];

    public static Distro Get(string key) => All.First(d => d.Key == key);

    /// <summary>/etc/os-release の ID から探す (Oracle Linux の "ol" など、表に無いものは null)。</summary>
    public static Distro? ByOsReleaseId(string id) => All.FirstOrDefault(d => d.OsReleaseId == id);

    /// <summary>ID_LIKE も見て系統を推定する (例: ol + fedora → Red Hat 系)。</summary>
    public static string FamilyOf(string id, string idLike)
    {
        if (ByOsReleaseId(id) is { } d) return d.Family;
        var like = idLike.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (like.Contains("rhel") || like.Contains("fedora")) return "Red Hat 系";
        if (like.Contains("debian") || like.Contains("ubuntu")) return "Debian 系";
        if (like.Contains("suse")) return "SUSE 系";
        if (like.Contains("arch")) return "Arch 系";
        return "不明";
    }

    /// <summary>画面で比べる項目 (プロパティ名, 見出し)。</summary>
    public static readonly IReadOnlyList<(string Field, string Label)> Fields =
    [
        ("Family", "系統"), ("Current", "現行版"), ("Kernel", "カーネル"), ("Model", "リリース"),
        ("Package", "パッケージ"), ("Init", "init"), ("Libc", "libc"), ("Mac", "強制アクセス制御"),
        ("RootFs", "既定の FS"), ("Initramfs", "initramfs"), ("Bootloader", "ブートローダー"), ("SupportUntil", "サポート終了"),
    ];

    public static string Value(Distro d, string field) =>
        typeof(Distro).GetProperty(field)?.GetValue(d) as string ?? "";
}
