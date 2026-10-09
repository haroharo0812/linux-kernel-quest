namespace LinuxQuest.Core.Content;

/// <summary>
/// 全 9 ステージの台本。Scene はアニメーションの種類 (App 側の StageArt が描く)。
/// 台詞は 1 コマ 3 行 (全角 29 文字 × 3 行) に収まる長さにしてある。
/// 事実は 2026-10-09 に調べた一次情報 (kernel.org・kernelnewbies・man7・カーネルのソース) と、
/// この PC の WSL で実際に測った値 ({key}) にもとづく。
/// </summary>
public static class StageCatalog
{
    public const string Pen = "ペン先生";
    public const string Kernel = "カーネル";

    public static IReadOnlyList<Stage> All { get; } = Build();

    public static Stage Get(int no) => All.First(s => s.No == no);

    private static List<Stage> Build() =>
    [
        new Stage
        {
            No = 1, Title = "電源オン ～ブート～", MapName = "目覚めの浜", Phase = Phase.Boot,
            Goal = "電源を入れてから最初のプロセスが動くまでを知る",
            Beats =
            [
                new("s1_power", Pen, "ようこそ、ペンギンの国へ。Linux カーネルと、それを包むディストリビューションの動きを、この PC の WSL で確かめながら旅をするぞ。"),
                new("s1_chain", Pen, "電源を入れると、まず UEFI が動き、ブートローダー (GRUB2 や systemd-boot) を読む。ブートローダーがカーネルと initramfs をメモリに置き、カーネルへ渡す。"),
                new("s1_wsl", Pen, "カーネルは UEFI から直接起動もできる (EFI スタブ)。WSL では Hyper-V が initrd.img と一緒にカーネルを直接起動する。コマンドラインの {cmdline.initrd} がその跡じゃ。"),
                new("s1_dmesg", Kernel, "起動の記録 dmesg は 0 秒から始まる。版の表示、コマンドライン、CPU の起動、メモリ…これはこの PC で動いたカーネル {kernel} の本物のログだ。"),
                new("s1_rest", Kernel, "start_kernel が初期化を進め、最後に rest_init が init と kthreadd を作る。init を先に作るのは、PID 1 を取らせるためだ。"),
                new("s1_init", Kernel, "PID 1 にするプログラムは /init (initramfs)、init= の指定、/sbin/init、/etc/init、/bin/init、/bin/sh の順に探す。全部だめならパニックだ。"),
                new("s1_pid1", Pen, "多くのディストリでは PID 1 は systemd。{pid1note}"),
                new("s1_systemd", "systemd", "PID 1 の私がサービスを並べて起動する。この PC の Ubuntu では「{ubuntu.boot}」だった。WSL なのでファームウェアの時間は無い。"),
            ],
            Quiz =
            [
                new("カーネルとinitramfsをメモリに置いて、カーネルへ渡すのは？", ["ブートローダー", "systemd", "シェル"], 0,
                    "GRUB2 や systemd-boot がブートローダー。UEFI が読み込み、ブートローダーがカーネルを起動する。"),
                new("カーネルが最初の候補として実行する init は？", ["/init (initramfs の中)", "/bin/sh", "/etc/passwd"], 0,
                    "init/main.c は initramfs の /init を最初に試す。/bin/sh は最後の手段。"),
                new("init を kthreadd より先に作る理由は？", ["PID 1 を取らせるため", "メモリを節約するため", "速く起動するため"], 0,
                    "rest_init のコメントにも、init を先に作って PID 1 を得させる、とある。"),
            ],
            Terms =
            [
                new("UEFI", "電源投入後に最初に動くファームウェア。ブートローダーを読み込む。", 1),
                new("ブートローダー", "GRUB2・systemd-boot など。カーネルと initramfs をメモリに置いて起動する。", 1),
                new("initramfs", "起動直後に使う小さなルートファイルシステム。本物のディスクを見つけるまでの足場。", 1),
                new("dmesg", "カーネルが書くログ。起動からの秒数付きで記録される。", 1),
                new("PID 1 (init)", "最初のユーザー空間プロセス。多くのディストリでは systemd。", 1),
            ],
        },
        new Stage
        {
            No = 2, Title = "カーネルの門 ～システムコール～", MapName = "門の砦", Phase = Phase.Kernel,
            Goal = "プログラムがカーネルに頼みごとをする仕組みを知る",
            Beats =
            [
                new("s2_rings", Pen, "プログラムはユーザー空間、カーネルはカーネル空間で動く。ユーザー空間からはハードウェアに直接さわれん。頼みごとは必ずシステムコールじゃ。"),
                new("s2_entry", Kernel, "x86_64 では syscall 命令で私の中に入る。rax に番号、rdi・rsi・rdx・r10・r8・r9 に引数。入口は entry_SYSCALL_64 だ。"),
                new("s2_table", Kernel, "番号は表で決まっている。read が 0、write が 1、execve が 59、openat が 257。表はカーネルのソース syscall_64.tbl にある。"),
                new("s2_live", Pen, "実験: /proc/self/syscall を読むと、読んでいる本人が入っているシステムコールが分かる。結果は {sc.self}。読んでいるのだから当然じゃな。"),
                new("s2_wait", Pen, "眠っている sleep は {sc.sleep}、子を待つ親は {sc.wait} の中にいた。止まって見えるプロセスも、カーネルの中で待っておる。"),
                new("s2_modules", Kernel, "私は 1 つの大きなプログラムだが、モジュールで機能を足せる。この WSL カーネルは =y の設定が {cfgcount} 個、読み込み中のモジュールが {modcount} 個。"),
            ],
            Quiz =
            [
                new("x86_64 で read のシステムコール番号は？", ["0", "1", "59"], 0,
                    "syscall_64.tbl で read は 0、write は 1、execve は 59。"),
                new("システムコールの番号を入れるレジスタは？", ["rax", "rcx", "rsp"], 0,
                    "rax に番号。rcx は syscall 命令が戻り先を保存するのに使うので、第 4 引数は r10 に入れる。"),
                new("眠っている sleep が入っていたシステムコールは？", ["clock_nanosleep (230)", "write (1)", "execve (59)"], 0,
                    "実験で sleep を読むと 230 = clock_nanosleep の中で待っていた。"),
            ],
            Terms =
            [
                new("ユーザー空間 / カーネル空間", "普通のプログラムが動く場所と、カーネルが動く場所。ハードウェアに触れるのはカーネルだけ。", 2),
                new("システムコール", "プログラムがカーネルに頼みごとをする入口。番号で呼び分ける。", 2),
                new("/proc/PID/syscall", "そのプロセスがいま入っているシステムコールの番号と引数を見せるファイル。", 2),
                new("カーネルモジュール", "あとから読み込める部品。ドライバーなどをカーネル本体に足す。", 2),
            ],
        },
        new Stage
        {
            No = 3, Title = "プロセスの誕生", MapName = "誕生の森", Phase = Phase.Kernel,
            Goal = "プロセスが生まれ、動き、終わるまでを知る",
            Beats =
            [
                new("s3_fork", Pen, "新しいプロセスは fork (clone) で親を複製して作る。実験では親 {fork.parent} から子が 5 つ生まれ、PID は {fork.first} から順に増えた。"),
                new("s3_exec", Pen, "複製した子は execve で別のプログラムに入れ替わる。fork と exec の 2 段構えが UNIX 流じゃ。シェルがコマンドを動かすのも、この流れ。"),
                new("s3_task", Kernel, "私はプロセスを task_struct という構造体で管理する。/proc/PID/status は、その中身を文字で見せる窓だ。"),
                new("s3_states", Pen, "状態は R (実行)、S (眠り)、D (I/O 待ち)、Z (ゾンビ) など。この Ubuntu では {states} だった。ほとんどは眠って待っておる。"),
                new("s3_tree", Pen, "プロセスは木の形をしている。PID 1 がすべての祖先で、親が先に終わった子は原則 PID 1 に引き取られる (引き取り役の subreaper があればそちら)。"),
                new("s3_zombie", Pen, "子が終わると、親が wait で結果を受け取るまでゾンビ (Z) として残る。受け取られれば片付く。"),
            ],
            Quiz =
            [
                new("親を複製して新しいプロセスを作るのは？", ["fork / clone", "execve", "exit"], 0,
                    "fork (clone) で複製し、execve で中身を別のプログラムに入れ替える。"),
                new("状態 D の意味は？", ["I/O 待ちで起こせない眠り", "削除済み", "デバッグ中"], 0,
                    "D は uninterruptible sleep。S は起こせる眠り、Z はゾンビ。"),
                new("親が先に終わった子を引き取るのは？", ["PID 1", "PID 2 (kthreadd)", "誰も引き取らない"], 0,
                    "孤児になったユーザープロセスは PID 1 に引き取られる。kthreadd はカーネルスレッドの親。"),
            ],
            Terms =
            [
                new("fork / clone", "今のプロセスを複製して子を作るシステムコール。", 3),
                new("execve", "プロセスの中身を別のプログラムに入れ替えるシステムコール。", 3),
                new("task_struct", "カーネルがプロセス 1 つを表すのに使う構造体。", 3),
                new("ゾンビ", "終わったのに、親がまだ結果を受け取っていないプロセス。", 3),
            ],
        },
        new Stage
        {
            No = 4, Title = "スケジューラの舞台", MapName = "時間の舞台", Phase = Phase.Kernel,
            Goal = "CPU を誰にどれだけ渡すかの決め方を知る",
            Beats =
            [
                new("s4_cpu", "スケジューラ", "この PC の CPU は {cpus} 個。動きたいプロセスはそれより多い。誰をどれだけ動かすか決めるのが私だ。"),
                new("s4_eevdf", "スケジューラ", "6.6 からは EEVDF。受け取るべき時間との差 (lag) と締め切りを見て、権利があり締め切りが一番早いものを選ぶ。"),
                new("s4_weight", "スケジューラ", "nice 値で重みが変わる。nice 0 は 1024、nice 10 は 110。同じ CPU を取り合えば、取り分は重みの比になる。"),
                new("s4_experiment", Pen, "実験: 同じ CPU で nice 0 と nice 10 の無限ループを 2 秒回した。実測は {nice.share}% 対 {nice.other}%、重みの比なら {nice.expect}%。理屈どおりじゃ。"),
                new("s4_preempt", "スケジューラ", "動いているプロセスを途中で止めて入れ替えるのがプリエンプション。7.0 では主な CPU で選べる方式が full と lazy に絞られた。"),
                new("s4_ext", "スケジューラ", "6.12 からは sched_ext で、BPF で書いたスケジューラに差し替えられる。7.2 ではキャッシュを意識した割り当ても入った。"),
            ],
            Quiz =
            [
                new("6.6 で CFS を置き換えたスケジューラは？", ["EEVDF", "O(1)", "BFS"], 0,
                    "kernelnewbies の 6.6 の記事に、EEVDF が CFS を置き換えたとある。"),
                new("nice 0 と nice 10 が 1 つの CPU を取り合うと？", ["nice 0 が約 9 割", "半分ずつ", "nice 10 が約 9 割"], 0,
                    "重み 1024 と 110 の比で約 90.3%。実験でもほぼ同じになった。"),
                new("BPF でスケジューラを差し替える仕組みは？", ["sched_ext", "cgroup", "kthreadd"], 0,
                    "6.12 で入った sched_ext。"),
            ],
            Terms =
            [
                new("スケジューラ", "どのプロセスをいつ、どれだけ CPU で動かすか決めるカーネルの部品。", 4),
                new("EEVDF", "6.6 からのスケジューラ。lag と仮想締め切りで次を選ぶ。", 4),
                new("nice 値", "-20〜19 の優先度。小さいほど重みが大きく、CPU を多くもらえる。", 4),
                new("プリエンプション", "動いているプロセスを途中で止めて、別のプロセスに切り替えること。", 4),
                new("sched_ext", "BPF で書いたスケジューラに差し替える仕組み (6.12〜)。", 4),
            ],
        },
        new Stage
        {
            No = 5, Title = "メモリの迷宮", MapName = "記憶の迷宮", Phase = Phase.Kernel,
            Goal = "仮想メモリとページの仕組みを知る",
            Beats =
            [
                new("s5_virtual", Pen, "プロセスは自分専用の仮想アドレス空間を持つ。同じ番地でも、プロセスが違えば別の物理メモリを指しておる。"),
                new("s5_maps", Pen, "実験: /proc/self/maps でメモリの地図を見た。本体のコード、データ、ヒープ、共有ライブラリ、スタック、vDSO…全部で {maps.count} 区画。"),
                new("s5_pagetable", "MMU", "私が番地を変換する。仮想アドレスは {pagesize} バイトのページ単位で物理メモリに対応する。x86_64 は 48 ビットを 9・9・9・9・12 に分けて 4 段の表を引く。"),
                new("s5_walk", "MMU", "たとえばヒープの番地 {heap.addr} なら、表の番号は {heap.split}、ページ内の位置は {heap.off} だ。"),
                new("s5_cache", Pen, "使っていないメモリは、ファイルの中身を覚えておくページキャッシュに回す。この WSL では {mem.cached} MiB がキャッシュだった。"),
                new("s5_oom", Pen, "メモリが本当に尽きると OOM キラーが 1 つ選んで止める。oom_score_adj を +500 にしたプロセスは、スコアが {oom.high} に上がった。"),
            ],
            Quiz =
            [
                new("x86_64 の 4 段ページテーブルで、ページ内の位置は何ビット？", ["12 ビット", "9 ビット", "48 ビット"], 0,
                    "4 KiB = 2 の 12 乗。上の 36 ビットを 9 ビットずつ 4 段の表で引く。"),
                new("プロセスのメモリ地図を見られるファイルは？", ["/proc/self/maps", "/etc/fstab", "/dev/mem"], 0,
                    "maps に、番地の範囲・権限・何の領域かが並ぶ。"),
                new("oom_score_adj を大きくすると？", ["OOM のとき選ばれやすくなる", "メモリが増える", "速くなる"], 0,
                    "範囲は -1000〜+1000。-1000 なら OOM キラーの対象から外れる。"),
            ],
            Terms =
            [
                new("仮想アドレス空間", "プロセスごとの番地の世界。MMU が物理メモリに変換する。", 5),
                new("ページ", "メモリを管理する単位。x86_64 の基本は 4 KiB。", 5),
                new("ページテーブル", "仮想ページと物理ページの対応表。x86_64 は 4 段 (5 段の CPU もある)。", 5),
                new("ページキャッシュ", "ファイルの中身をメモリに覚えておく仕組み。2 回目の読み込みが速くなる。", 5),
                new("OOM キラー", "メモリが尽きたとき、プロセスを 1 つ選んで止める仕組み。", 5),
            ],
        },
        new Stage
        {
            No = 6, Title = "ファイルの都", MapName = "ファイルの都", Phase = Phase.Io,
            Goal = "「すべてはファイル」と VFS の仕組みを知る",
            Beats =
            [
                new("s6_vfs", Pen, "Linux では、ファイルもデバイスもカーネルの情報も『ファイル』として見せる。open・read・write の同じ呼び方で、VFS が実体に振り分ける。"),
                new("s6_fs", Pen, "中身を置くのが ext4・xfs・btrfs などのファイルシステム。この WSL カーネルが扱えるもの: {fs.list}。ルートは {rootfs} だった。"),
                new("s6_proc", Kernel, "/proc と /sys はディスクに無い。読まれるたびに私が中身を作る仮想ファイルだ。ここまでの実験も、ほとんど /proc を読んだだけだ。"),
                new("s6_mounts", Pen, "マウントで、木に枝を接ぎ足していく。この Ubuntu の多い順は {mounts}。"),
                new("s6_write", Pen, "書き込みはまずページキャッシュに入り、あとでまとめてディスクへ書かれる。いきなり電源を切ると困るのはこのためじゃ。"),
            ],
            Quiz =
            [
                new("いろいろなファイルシステムを同じ呼び方で扱えるようにする層は？", ["VFS", "MMU", "NAPI"], 0,
                    "Virtual File System。ext4 も /proc も、上からは同じ open・read で扱える。"),
                new("/proc の中身はどこにある？", ["読むたびにカーネルが作る", "ディスクの決まった場所", "メモリの外"], 0,
                    "/proc と /sys は仮想ファイルシステム。ディスクには無い。"),
                new("write したデータが最初に入るのは？", ["ページキャッシュ", "直接ディスク", "スワップ"], 0,
                    "まずメモリ上のキャッシュに入り、あとでまとめて書き出される。"),
            ],
            Terms =
            [
                new("VFS", "ファイルシステムの違いを隠して、同じシステムコールで扱えるようにする層。", 6),
                new("ext4 / xfs / btrfs", "代表的なファイルシステム。ディストリごとに既定が違う。", 6),
                new("/proc と /sys", "カーネルの状態をファイルの形で見せる仮想ファイルシステム。", 6),
                new("マウント", "ファイルシステムをディレクトリの木の一部としてつなぐこと。", 6),
            ],
        },
        new Stage
        {
            No = 7, Title = "ネットワークの港", MapName = "パケットの港", Phase = Phase.Io,
            Goal = "パケットがアプリとケーブルの間を行き来する道を知る",
            Beats =
            [
                new("s7_socket", Pen, "アプリは socket を開いて送受信する。送るデータは TCP/UDP、IP、netfilter、待ち行列 (qdisc)、ドライバーの順に下っていく。"),
                new("s7_netfilter", Kernel, "届いたパケットは prerouting から input へ、転送なら forward へ、出るときは output から postrouting へ。nftables はここに規則を置く。"),
                new("s7_napi", Kernel, "受信は NAPI。最初の割り込みで回収係を起こし、あとは割り込みを止めて、まとめて取りに行く。パケットが殺到しても溺れない。"),
                new("s7_cc", Pen, "TCP の混雑制御は差し替えられる。この WSL では {net.cc}、選べるのは {net.ccavail}。インターフェースは {net.ifaces}。"),
                new("s7_listen", Pen, "この Ubuntu では {net.listen} 個のポートが待ち受けていた。/proc/net/tcp を読むだけで分かるのじゃ。"),
            ],
            Quiz =
            [
                new("自分宛てのパケットが通る netfilter のフックの順は？", ["prerouting → input", "output → postrouting", "forward → input"], 0,
                    "自分宛ては prerouting → input。自分が出すものは output → postrouting。"),
                new("割り込みを止めてまとめて受信する仕組みは？", ["NAPI", "VFS", "OOM"], 0,
                    "NAPI は割り込みで起き、予算の数だけまとめて回収し、終わったら割り込みを戻す。"),
                new("iptables の後継として 3.13 で入ったのは？", ["nftables", "eBPF", "io_uring"], 0,
                    "kernelnewbies の 3.13 の記事に、iptables の後継とある。"),
            ],
            Terms =
            [
                new("ソケット", "アプリがネットワークで送受信するための窓口。", 7),
                new("netfilter / nftables", "パケットを止めたり書き換えたりするフックと、その規則。", 7),
                new("NAPI", "割り込みとまとめ取り (ポーリング) を組み合わせた受信方式。", 7),
                new("混雑制御", "TCP が送る速さを調整する仕組み。cubic や reno などを選べる。", 7),
            ],
        },
        new Stage
        {
            No = 8, Title = "隔離の城 ～コンテナの正体～", MapName = "隔離の城", Phase = Phase.Isolation,
            Goal = "名前空間・cgroup・権限でプロセスを閉じ込める仕組みを知る",
            Beats =
            [
                new("s8_ns", Pen, "名前空間は『見えるもの』を分ける仕組み。mnt・uts・ipc・pid・net・user・cgroup・time の 8 種類。この WSL でも {ns.count} 種類あった。"),
                new("s8_pidns", Pen, "実験: 新しい PID 名前空間の中では、自分が PID {pidns.inner} に見え、プロセスは {pidns.innerprocs} 個だけ。外には {pidns.outerprocs} 個あるのに。"),
                new("s8_uts", Pen, "UTS 名前空間の中でホスト名を linux-quest に変えても、外のホスト名は変わらなかった。コンテナが自分の名前を持てるのはこのため。"),
                new("s8_cgroup", Kernel, "cgroup v2 は『使える量』を分ける。CPU・メモリ・I/O・プロセス数などを抑えられる。この WSL で使えるのは {cg.ctrl}。"),
                new("s8_caps", Pen, "root の力は 41 個のケーパビリティに分かれる。実験では root が {caps.root} 個、nobody は {caps.nobody} 個を持っていた。"),
                new("s8_lsm", Kernel, "さらに LSM が強制アクセス制御をかける。SELinux・AppArmor・Landlock など。この WSL カーネルは組み込まれているが、動いている LSM は {lsm}。"),
                new("s8_container", Pen, "名前空間・cgroup・ケーパビリティ・LSM。この組み合わせがコンテナの正体じゃ。仮想マシンと違い、カーネルは 1 つを共有しておる。"),
            ],
            Quiz =
            [
                new("新しい PID 名前空間の中で、最初のプロセスの PID は？", ["1", "0", "外と同じ番号"], 0,
                    "実験でも中では PID 1 に見えた。外から見れば普通の番号を持っている。"),
                new("CPU やメモリの使用量に上限をかけるのは？", ["cgroup", "名前空間", "VFS"], 0,
                    "名前空間は見えるものを分け、cgroup は使える量を分ける。"),
                new("コンテナと仮想マシンの大きな違いは？", ["コンテナはカーネルを共有する", "コンテナはカーネルを 2 つ持つ", "違いはない"], 0,
                    "コンテナはホストのカーネル 1 つの上で、隔離されたプロセスとして動く。"),
            ],
            Terms =
            [
                new("名前空間", "プロセスから見える PID・マウント・ネットワークなどを分ける仕組み。", 8),
                new("cgroup v2", "プロセスの集まりごとに CPU・メモリなどの使用量を管理する仕組み (4.5 で安定)。", 8),
                new("ケーパビリティ", "root の特権を 41 個に分けたもの。必要な分だけ持たせられる。", 8),
                new("LSM", "SELinux・AppArmor などを差し込むカーネルの枠組み。", 8),
                new("コンテナ", "名前空間・cgroup などで隔離したプロセス。カーネルはホストと共有。", 8),
            ],
        },
        new Stage
        {
            No = 9, Title = "ディストリの大陸", MapName = "ディストリ大陸", Phase = Phase.Distro,
            Goal = "同じカーネルの上で、ディストリごとに何が違うかを知る",
            Beats =
            [
                new("s9_layers", Pen, "ディストリビューションは、カーネルにパッケージ管理・init・C ライブラリ・設定をのせた完成品。選び方で性格が変わる。"),
                new("s9_shared", Pen, "この PC の WSL では {distros} 個のディストリが、どれも同じカーネル {kernel} で動いていた。WSL では Microsoft が配るカーネルを共有するのじゃ。"),
                new("s9_kernels", Pen, "本来はディストリごとにカーネルが違う。Ubuntu 26.04 は 7.0、Debian 13 と RHEL 10 は 6.12、Alpine 3.24 は 6.18。最新の安定版は {stable}。"),
                new("s9_userland", Pen, "ユーザー空間は実際に違った。Ubuntu は systemd {ubuntu.systemd}・glibc {ubuntu.glibc}・deb {ubuntu.pkg} 個、AlmaLinux は systemd {alma.systemd}・glibc {alma.glibc}・rpm {alma.pkg} 個。"),
                new("s9_rust", Pen, "{rustnote}"),
                new("s9_families", Pen, "系統で道具が決まる。Debian 系は deb と apt、Red Hat 系は rpm と dnf、SUSE は zypper、Arch は pacman、Alpine は apk。"),
                new("s9_alpine", Pen, "Alpine は musl と OpenRC で小さく軽い。強制アクセス制御は Ubuntu が AppArmor、RHEL 系が SELinux、openSUSE は SELinux へ移った。"),
                new("s9_release", Pen, "リリースの考え方も違う。RHEL 系は 10 年使える固定版、Fedora は半年ごと、Arch と Tumbleweed はローリング。旅はここまで。おつかれさま！"),
            ],
            Quiz =
            [
                new("WSL の中の Ubuntu と AlmaLinux のカーネルは？", ["同じものを共有している", "ディストリごとに別", "カーネルは無い"], 0,
                    "WSL2 では Microsoft のカーネル 1 つを、全ディストリが共有していた。"),
                new("Alpine Linux の C ライブラリは？", ["musl", "glibc", "Bionic"], 0,
                    "Alpine は musl と OpenRC。多くのディストリは glibc と systemd。"),
                new("RHEL 系の標準のパッケージ管理は？", ["rpm / dnf", "deb / apt", "pacman"], 0,
                    "Red Hat 系は rpm と dnf。Debian 系は deb と apt。"),
            ],
            Terms =
            [
                new("ディストリビューション", "カーネルにユーザー空間一式をのせて配る完成品。", 9),
                new("パッケージ管理", "ソフトの導入・更新・削除をする仕組み。apt・dnf・zypper・pacman・apk など。", 9),
                new("glibc / musl", "C ライブラリ。多くは glibc、Alpine は小さな musl。", 9),
                new("ローリングリリース", "版を区切らず、常に最新へ更新し続ける配り方 (Arch・Tumbleweed)。", 9),
                new("WSL2", "Windows 上で本物の Linux カーネルを軽量 VM で動かす仕組み。カーネルは全ディストリで共有。", 9),
            ],
        },
    ];
}
