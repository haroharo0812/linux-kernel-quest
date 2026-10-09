# リナックスクエスト ～カーネルとディストリの中をのぞく～

**Linux カーネルと主要ディストリビューションの動き** を、低解像度 (384×216) のドット絵アニメーションで解説するゲーム風アプリケーションです。
[ビルドクエスト](../expense-build-quest) と同じ作りで、こちらは **この PC の WSL で実際にコマンドを動かして挙動を確かめる「実機ラボ」** と、**kernel.org / endoflife.date から最新の版を取る「最新情報」** を持ちます。
作る前に集めた情報と出典は [docs/調査メモ.md](docs/調査メモ.md) にまとめています。

![タイトル](docs/screenshots/00_title.png)

## できること

| 画面 | 内容 |
| --- | --- |
| ぼうけん (9 ステージ・57 場面) | ブート / システムコール / プロセス / スケジューラ / メモリ / ファイル / ネットワーク / 隔離 (コンテナ) / ディストリ。各ステージの最後にクイズ 3 問、用語ずかん 41 語 |
| 実機ラボ (WSL) | インストール済みの WSL ディストリを選び、読むだけの診断スクリプトと 8 つの実験を実際に流す。概要・カーネル・プロセス・メモリ・隔離・実験・比較の 7 タブ |
| 最新情報 | kernel.org (releases.json) と endoflife.date から、カーネルの mainline / stable / longterm と各ディストリの現行版・サポート終了日を取得 |
| ディストリ図鑑 | 10 ディストリの系統・カーネル・パッケージ・init・libc・強制アクセス制御・既定の FS などを出典 URL 付きで。出典を確かめられなかった項目は ？ |

ステージの台詞と絵には、実機ラボの値がそのまま入ります (例: 「nice 0 と nice 10 を競わせたら実測 89.8%、重みの比なら 90.3%」)。
WSL が無い PC では、作者の PC で取った控え (Ubuntu 26.04 / AlmaLinux 9 / Oracle Linux 9 ×2) で同じ画面を見られます。

### 実機ラボの実験

| 実験 | 確かめること | 作者の PC での結果 |
| --- | --- | --- |
| fork | 子プロセスの PID と親 PID | 親から連番の子が 5 つ |
| システムコール | /proc/PID/syscall で「いまどの syscall の中か」 | 読む本人 0 (read)、待つ親 61 (wait4)、sleep 230 (clock_nanosleep) |
| スケジューラ | 同じ CPU で nice 0 と nice 10 の無限ループを 2 秒 | nice 0 が 87.9〜90.1% (重みの比 90.3%) |
| PID 名前空間 | unshare の中では自分が PID 1 | 中は PID 1・プロセス 3〜4 個 |
| UTS 名前空間 | 中でホスト名を変えても外は変わらない | 中だけ linux-quest |
| ケーパビリティ | root と nobody の CapEff | 41 個と 0 個 |
| メモリ地図 | /proc/self/maps | 37〜48 区画 |
| OOM スコア | oom_score_adj を +500 すると | 666 → 999〜1000 |

- 診断も実験も **ファイルや設定を書き換えません** (読むだけ。実験は一時的な名前空間と CPU 負荷、自分自身の oom_score_adj だけ)。見える範囲を広げるため root (`wsl -u root`) で流します。
- 結果は `%APPDATA%\LinuxQuest\lab.json` に残ります。初回はこの PC の結果が無いので控えを表示し、診断した時点でこの PC の結果に切り替わります。
- Docker Desktop の内部用ディストリは対象外です。

### この PC の WSL で分かったこと

- 4 つのディストリが **どれも同じカーネル 6.18.33.2-microsoft-standard-WSL2** で動いていた (WSL2 はカーネルを共有。Ubuntu 26.04 が本来使う 7.0 ではない)。
- Ubuntu 26.04 の `ls` は Rust 製 coreutils (`/usr/lib/cargo/bin/coreutils`)、`/bin/sh` は dash。
- systemd を有効にしていない Oracle Linux 9.1 では PID 1 が WSL 独自の `/init`。
- WSL カーネルは SELinux・AppArmor・Landlock・BPF LSM を組み込んでいるが、動いている LSM は無し。

## 操作

| キー | 内容 |
| --- | --- |
| Enter / Space / クリック | すすむ・決定 (ラボでは診断、最新情報では取得) |
| ← / Backspace / 右クリック | 1 コマもどる (ラボではタブ切替) |
| ↑ ↓ | 選ぶ |
| A | 自動再生 (ラボでは全ディストリを診断) |
| 1〜8 | ラボの「実験」タブで実験を実行 |
| L / G | 実機ラボ / 用語ずかん (Tab でディストリ図鑑) |
| M / + - / F11 / F12 / F1 | 音 / 文字の速さ / 全画面 / 画面を保存 / 操作説明 |
| Esc | もどる |

起動はデスクトップの「リナックスクエスト」、または `起動.cmd`。

## 構成

```
linux-kernel-quest
├ src
│ ├ LinuxQuest.Core   UI に依存しない部分
│ │ ├ Lab             WSL の実行 (wsl -l -q / wsl -d … -u root -- sh -s)・診断スクリプト・結果の読み取り・実験の読み解き
│ │ ├ Live            kernel.org / endoflife.date の取得と読み取り (控えつき)
│ │ ├ Knowledge       システムコール番号・ケーパビリティ・nice の重み・名前空間・ページテーブル・ディストリ図鑑 (出典つき)
│ │ ├ Content         9 ステージの台本と、台詞に実測値を差し込む LabFacts
│ │ └ Data            作者の PC の WSL で取った控え (lab-snapshot.json)
│ └ LinuxQuest.App    WinForms。384×216 のキャンバスを整数倍に拡大
├ tests/LinuxQuest.Tests  外部パッケージなしのテストランナー (57 件)
├ docs                    調査メモ・全 72 画面のスクリーンショット
└ 起動.cmd
```

- .NET 10 (net10.0-windows)、外部 NuGet パッケージなし。
- 控えの作り直し: `dotnet run --project tests\LinuxQuest.Tests -- --capture .` (この PC の WSL を全部調べ、kernel.org と endoflife.date を取り直す。ホスト名は控えに残さない)

## テスト

```
dotnet run --project tests\LinuxQuest.Tests
```

57 件。台本 (全台詞が会話窓 3 行に収まる・差し込みが必ず解決される)、診断結果の読み取り、実験の読み解き、控えの実験結果が理屈どおりか (nice の取り分が理論値から 5 ポイント以内、syscall 番号、PID 名前空間で PID 1…)、kernel.org / endoflife.date の JSON (eol が日付でも真偽値でも)、全 57 場面を 6 つの時刻で描いて会話窓にはみ出さないこと (控えのデータでも空のデータでも)、画面遷移、そして **この PC の WSL で診断と実験を本当に流す結合テスト** (WSL が無ければ省略) です。

## スクリーンショット

| | |
| --- | --- |
| ![実機ラボ](docs/screenshots/95_lab_6_比較.png) | ![実験](docs/screenshots/95_lab_5_実験.png) |
| ![dmesg](docs/screenshots/s1_04_s1_dmesg.png) | ![syscall](docs/screenshots/s2_05_s2_wait.png) |
| ![nice](docs/screenshots/s4_04_s4_experiment.png) | ![ページテーブル](docs/screenshots/s5_04_s5_walk.png) |
| ![PID 名前空間](docs/screenshots/s8_02_s8_pidns.png) | ![カーネルの版](docs/screenshots/s9_03_s9_kernels.png) |
| ![ユーザー空間](docs/screenshots/s9_04_s9_userland.png) | ![最新情報](docs/screenshots/96_latest.png) |
