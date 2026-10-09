namespace LinuxQuest.Core.Lab;

/// <summary>
/// WSL のディストリビューションの中で流すシェルスクリプト。
/// どれも「読むだけ」で、ファイルや設定を書き換えない (実験は一時的な名前空間や CPU 負荷を使うだけ)。
/// 出力は 1 行 1 項目の key=value。
/// </summary>
public static class ProbeScript
{
    /// <summary>全体を一度に調べる診断スクリプト。</summary>
    public const string Probe = """
        p() { printf '%s=%s\n' "$1" "$2"; }
        . /etc/os-release 2>/dev/null
        p os.id "$ID"; p os.like "$ID_LIKE"; p os.name "$PRETTY_NAME"; p os.version "$VERSION_ID"
        p kernel.release "$(uname -r)"; p kernel.machine "$(uname -m)"
        p kernel.version "$(cat /proc/version 2>/dev/null)"
        p kernel.cmdline "$(cat /proc/cmdline 2>/dev/null)"
        p pid1 "$(cat /proc/1/comm 2>/dev/null)"
        p pid1.exe "$(readlink /proc/1/exe 2>/dev/null)"
        p pid2 "$(cat /proc/2/comm 2>/dev/null)"
        p systemd "$(systemctl --version 2>/dev/null | head -n1)"
        p libc "$(ldd --version 2>&1 | head -n1)"
        p pkg "$(for m in apt dnf yum zypper pacman apk rpm dpkg; do command -v $m >/dev/null 2>&1 && printf '%s ' $m; done)"
        command -v dpkg-query >/dev/null 2>&1 && p pkg.count "$(dpkg-query -f '.\n' -W 2>/dev/null | wc -l) dpkg"
        command -v dpkg-query >/dev/null 2>&1 || { command -v rpm >/dev/null 2>&1 && p pkg.count "$(rpm -qa 2>/dev/null | wc -l) rpm"; }
        command -v pacman >/dev/null 2>&1 && p pkg.count "$(pacman -Q 2>/dev/null | wc -l) pacman"
        command -v apk >/dev/null 2>&1 && p pkg.count "$(apk info 2>/dev/null | wc -l) apk"
        p coreutils "$(readlink -f "$(command -v ls)")"
        p shell "$(readlink -f /bin/sh)"
        p cgroup.fs "$(stat -fc %T /sys/fs/cgroup 2>/dev/null)"
        p cgroup.controllers "$(cat /sys/fs/cgroup/cgroup.controllers 2>/dev/null)"
        p cgroup.self "$(cat /proc/self/cgroup 2>/dev/null)"
        p lsm "$(cat /sys/kernel/security/lsm 2>/dev/null)"
        p selinux "$(getenforce 2>/dev/null)"
        p apparmor "$(cat /sys/module/apparmor/parameters/enabled 2>/dev/null)"
        p pagesize "$(getconf PAGESIZE 2>/dev/null)"
        p mem "$(grep -E '^(MemTotal|MemAvailable|Cached|SwapTotal|AnonPages|PageTables):' /proc/meminfo | tr -s ' \n' ' |')"
        p cpu.count "$(grep -c ^processor /proc/cpuinfo)"
        p cpu.model "$(grep -m1 'model name' /proc/cpuinfo | cut -d: -f2 | sed 's/^ *//')"
        p root.fs "$(awk '$2=="/"{t=$3} END{print t}' /proc/self/mounts)"
        p mounts "$(awk '{print $3}' /proc/self/mounts | sort | uniq -c | sort -rn | head -n 8 | awk '{printf "%s:%s ", $2, $1}')"
        p filesystems "$(grep -v nodev /proc/filesystems | tr -s '\t\n' '  ')"
        p pid.max "$(cat /proc/sys/kernel/pid_max)"
        p swappiness "$(cat /proc/sys/vm/swappiness)"
        p overcommit "$(cat /proc/sys/vm/overcommit_memory)"
        p thp "$(cat /sys/kernel/mm/transparent_hugepage/enabled 2>/dev/null)"
        p modules "$(awk '{print $1}' /proc/modules 2>/dev/null | tr '\n' ' ')"
        p ns "$(ls /proc/self/ns 2>/dev/null | tr '\n' ' ')"
        p procs "$(ls -d /proc/[0-9]* 2>/dev/null | wc -l)"
        p kthreads "$(grep -l '^PPid:[[:space:]]*2$' /proc/[0-9]*/status 2>/dev/null | wc -l)"
        p states "$(cat /proc/[0-9]*/stat 2>/dev/null | sed 's/.*) //' | cut -d' ' -f1 | sort | uniq -c | awk '{printf "%s:%s ", $2, $1}')"
        p uptime "$(cut -d' ' -f1 /proc/uptime)"
        p loadavg "$(cat /proc/loadavg)"
        p syscall.self "$(cat /proc/self/syscall 2>/dev/null)"
        p status "$(grep -E '^(Name|State|Pid|PPid|Threads|VmRSS|voluntary_ctxt_switches|nonvoluntary_ctxt_switches|CapEff)' /proc/self/status | tr -s '\t\n' ' |')"
        p maps "$(cat /proc/self/maps | awk '{n=$6; if(n=="") n="(無名)"; print $1, $2, n}' | head -n 40 | tr '\n' '|')"
        p maps.count "$(cat /proc/self/maps | wc -l)"
        p sched "$(cat /proc/self/sched 2>/dev/null | grep -E '^(se\.vruntime|se\.vlag|se\.slice|se\.deadline|se\.sum_exec_runtime|nr_switches|policy|prio) ' | tr -s ' \n' ' |')"
        p oom "$(cat /proc/self/oom_score) $(cat /proc/self/oom_score_adj)"
        p ns.pid "$(readlink /proc/self/ns/pid)"
        p net.ifaces "$(awk 'NR>2{sub(":","",$1); print $1}' /proc/net/dev | tr '\n' ' ')"
        p net.cc "$(cat /proc/sys/net/ipv4/tcp_congestion_control 2>/dev/null)"
        p net.cc.avail "$(cat /proc/sys/net/ipv4/tcp_available_congestion_control 2>/dev/null)"
        p net.listen "$(awk 'NR>1 && $4=="0A"' /proc/net/tcp /proc/net/tcp6 2>/dev/null | wc -l)"
        p net.qdisc "$(cat /proc/sys/net/core/default_qdisc 2>/dev/null)"
        p cfg "$(zcat /proc/config.gz 2>/dev/null | grep -E '^(CONFIG_PREEMPT|CONFIG_PREEMPT_DYNAMIC|CONFIG_PREEMPT_NONE|CONFIG_PREEMPT_LAZY|CONFIG_PREEMPT_RT|CONFIG_HZ|CONFIG_SCHED_CLASS_EXT|CONFIG_RUST|CONFIG_BPF_SYSCALL|CONFIG_IO_URING|CONFIG_LRU_GEN|CONFIG_SECURITY_SELINUX|CONFIG_SECURITY_APPARMOR|CONFIG_SECURITY_LANDLOCK|CONFIG_BPF_LSM|CONFIG_CGROUPS|CONFIG_NF_TABLES|CONFIG_MODULES|CONFIG_EFI_STUB|CONFIG_BLK_DEV_INITRD|CONFIG_NET_SCH_FQ_CODEL)=' | tr '\n' ' ')"
        p cfg.count "$(zcat /proc/config.gz 2>/dev/null | grep -c '=y$')"
        p dmesg "$(dmesg 2>/dev/null | head -n 600 | grep -E 'Linux version|Command line|Memory:|smpboot: Total|Freeing unused kernel|Run .* as init|Trying to unpack rootfs|EXT4-fs .*mounted|clocksource: Switched|NET: Registered PF_INET |systemd\[1\]: (systemd|Detected)' | head -n 14 | cut -c1-150 | tr '\n' '|')"
        p boot.time "$(systemd-analyze 2>/dev/null | head -n1)"
        p services "$(systemctl list-units --type=service --state=running --no-legend 2>/dev/null | wc -l)"
        p hostname "$(hostname 2>/dev/null)"
        p end ok
        """;

    /// <summary>実験 1 つ分。</summary>
    public sealed record Experiment(string Id, string Title, string Purpose, string Script, bool NeedsRoot, double ExpectedSeconds);

    public static readonly IReadOnlyList<Experiment> Experiments =
    [
        new("fork", "fork の実験", "子プロセスを 5 回作り、PID と親の PID を見る",
            """
            echo parent=$$
            for i in 1 2 3 4 5; do sh -c 'echo child=$$ ppid=$PPID'; done
            """, false, 1),
        new("syscall", "システムコールの実験", "動いている最中のプロセスが、いまどのシステムコールの中にいるかを見る",
            """
            echo self=$(cut -d' ' -f1 /proc/self/syscall)
            echo self=$(cut -d' ' -f1 /proc/self/syscall)
            sh -c 'cat /proc/$$/syscall; true' | cut -d' ' -f1 | sed 's/^/waiting_parent=/'
            sleep 1 & s=$!; sleep 0.2; echo sleeping=$(cut -d' ' -f1 /proc/$s/syscall); wait $s
            """, false, 2),
        new("nice", "スケジューラの実験", "同じ CPU で nice 0 と nice 10 の無限ループを 2 秒回し、実際の CPU 時間を比べる",
            """
            command -v taskset >/dev/null 2>&1 || { echo error=taskset がありません; exit 0; }
            taskset -c 0 sh -c 'while :; do :; done' & a=$!
            taskset -c 0 nice -n 10 sh -c 'while :; do :; done' & b=$!
            sleep 2
            echo nice0_ns=$(cut -d' ' -f1 /proc/$a/schedstat)
            echo nice10_ns=$(cut -d' ' -f1 /proc/$b/schedstat)
            echo nice0_sw=$(grep -E '^nr_switches' /proc/$a/sched | awk '{print $3}')
            kill $a $b
            """, false, 3),
        new("pidns", "PID 名前空間の実験", "新しい PID 名前空間の中では、自分が PID 1 に見えることを確かめる",
            """
            echo outer_pid=$$ outer_procs=$(ls -d /proc/[0-9]* | wc -l)
            unshare --pid --fork --mount-proc sh -c 'echo inner_pid=$$ inner_procs=$(ls -d /proc/[0-9]* | wc -l)' 2>&1 | sed 's/^unshare:/error=unshare:/'
            """, true, 1),
        new("uts", "UTS 名前空間の実験", "名前空間の中でホスト名を変えても、外には影響しないことを確かめる",
            """
            echo outer_before=$(cat /proc/sys/kernel/hostname)
            unshare -u sh -c 'echo linux-quest > /proc/sys/kernel/hostname; echo inner=$(cat /proc/sys/kernel/hostname)' 2>&1 | sed 's/^unshare:/error=unshare:/'
            echo outer_after=$(cat /proc/sys/kernel/hostname)
            """, true, 1),
        new("caps", "ケーパビリティの実験", "root と一般ユーザー (nobody) の実効ケーパビリティ (CapEff) を比べる",
            """
            echo root=$(grep CapEff /proc/self/status | awk '{print $2}')
            echo nobody=$(su -s /bin/sh nobody -c "grep CapEff /proc/self/status" 2>/dev/null | awk '{print $2}')
            """, true, 1),
        new("maps", "メモリ地図の実験", "1 つのプロセスの仮想メモリに、何がどこに置かれているかを見る",
            """
            cat /proc/self/maps | awk '{n=$6; if(n=="") n="(無名)"; print "map=" $1 " " $2 " " n}'
            """, false, 1),
        new("oom", "OOM スコアの実験", "メモリが尽きたときに選ばれやすさを表す oom_score を、プロセスごとに比べる",
            """
            for p in 1 $$; do echo "oom=$p $(cat /proc/$p/comm) $(cat /proc/$p/oom_score) $(cat /proc/$p/oom_score_adj)"; done
            sh -c 'echo 500 > /proc/self/oom_score_adj; echo "oom=$$ adj500 $(cat /proc/self/oom_score) $(cat /proc/self/oom_score_adj)"'
            """, false, 1),
    ];
}
