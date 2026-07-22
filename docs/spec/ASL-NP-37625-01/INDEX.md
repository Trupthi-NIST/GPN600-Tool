# ASL-NP-37625-01 (GPN600 ICRW コマンド/インターフェイス仕様) — Markdown 索引

GPN600 ICRW のコマンド・インターフェイス仕様書をマークダウン化したもの。実装時の参照源（source-of-truth）。

## メタデータ

| 項目 | 値 |
|------|----|
| 原本 | `docs/ASL-NP-37625-01_B(draft).docx` |
| リビジョン | B (draft) |
| 変換日 | 2026-06-03 |
| 生成ファイル数 | 42 |
| データテーブル数 | 76（全件転記確認済み） |
| 変換方式 | 決定論的 Python 抽出（python-docx、本文順走査・ネストテーブルのアンラップ・「Header」スタイル本文の復元） |

注: 本文の説明テキストは原本で「Header」段落スタイルで記述されているため、通常のページヘッダ除外をすると本文が消える。本変換は「Header」スタイルを本文として取り込み、ToC スタイルのみ除外している。

## ファイルマップ

### 全体構成・下位層

| ファイル | 節 | 内容 |
|---------|----|----|
| [00-front.md](00-front.md) | — | 改訂履歴 |
| [01-introduction.md](01-introduction.md) | §1 | はじめに |
| [02-definitions-acronyms-and-abbreviations.md](02-definitions-acronyms-and-abbreviations.md) | §2 | 用語・略語定義 |
| [03-logical-level.md](03-logical-level.md) | §3 | 論理レベル（伝送制御・フォーマット・プロトコル） ← Fuzzing 対象 |
| [04-structure-of-firmware-areas.md](04-structure-of-firmware-areas.md) | §4 | ファームウェア領域構成 |
| [05-supervisor-program-code-area.md](05-supervisor-program-code-area.md) | §5 | Supervisor 領域（コマンド/状態/エラー一覧） |
| [06-command-explanation-of-supervisor-progra.md](06-command-explanation-of-supervisor-progra.md) | §6 | Supervisor コマンド説明（Initialize/Revision/Download/Switch） |
| [07-user-program-code-area.md](07-user-program-code-area.md) | §7 | User 領域（コマンド/状態/エラー一覧） |

### §8 User プログラム領域コマンド説明（コマンドごと）

| ファイル | 節 | コマンド | テストツール関連 |
|---------|----|---------|----------------|
| [08-command-explanation-of-user-program-code.md](08-command-explanation-of-user-program-code.md) | §8 | 章扉 | |
| [08-01-initialize-command.md](08-01-initialize-command.md) | §8.1 | Initialize | |
| [08-02-status-request-command.md](08-02-status-request-command.md) | §8.2 | Status request | |
| [08-03-withdraw-command.md](08-03-withdraw-command.md) | §8.3 | Withdraw | |
| [08-04-mag-track-read-command.md](08-04-mag-track-read-command.md) | §8.4 | Mag-Track Read | 磁気リード |
| [08-05-led-control-command.md](08-05-led-control-command.md) | §8.5 | LED control | |
| [08-06-unit-information.md](08-06-unit-information.md) | §8.6 | Unit information | |
| [08-07-swipe-read.md](08-07-swipe-read.md) | §8.7 | Swipe Read (Enable/Disable) | 磁気スワイプ |
| [08-08-revision-read-command.md](08-08-revision-read-command.md) | §8.8 | Revision read | |
| [08-09-ic-card-control-command.md](08-09-ic-card-control-command.md) | §8.9 | IC Card control（電源/通信 T=0,T=1/Warm Reset） | EMV/接触IC |
| [08-10-switch-command.md](08-10-switch-command.md) | §8.10 | Switch | |
| [08-11-timer-set-command.md](08-11-timer-set-command.md) | §8.11 | Timer Set | |
| [08-12-performance-log-command.md](08-12-performance-log-command.md) | §8.12 | Performance log | |
| [08-13-error-log-command.md](08-13-error-log-command.md) | §8.13 | Error log | |
| [08-14-performance-log-clear-command.md](08-14-performance-log-clear-command.md) | §8.14 | Performance log clear | |
| [08-15-qr-bar-code-operation-command.md](08-15-qr-bar-code-operation-command.md) | §8.15 | QR/Bar code | |
| [08-16-reset-command.md](08-16-reset-command.md) | §8.16 | Reset | |
| [08-17-contact-emv-level-2-command.md](08-17-contact-emv-level-2-command.md) | §8.17 | **Contact EMV Level 2**（StoreTerminalCFG/StartPayment/ReadRecord/SetEMVConfig/Action Analysis/OfflinePINVerify ほか + Fig.8-1/8-2 + Kernel error） | **オフラインPIN・EMV** |
| [08-18-pin-operation-command.md](08-18-pin-operation-command.md) | §8.18 | **PIN Operation**（Enter PIN/Get Key Code/Get PIN Block/Cancel） | **PIN操作** |
| [08-19-screen-control-command.md](08-19-screen-control-command.md) | §8.19 | Screen control | |
| [08-20-nfc-som-operation-command.md](08-20-nfc-som-operation-command.md) | §8.20 | NFC/SoM Operation | NFC |
| [08-21-mute-command.md](08-21-mute-command.md) | §8.21 | Mute | |
| [08-22-signature-operation-command.md](08-22-signature-operation-command.md) | §8.22 | Signature Operation | |
| [08-23-amount-display-command.md](08-23-amount-display-command.md) | §8.23 | Amount display | |
| [08-24-playing-movie.md](08-24-playing-movie.md) | §8.24 | Playing movie | |
| [08-25-sam-control-command.md](08-25-sam-control-command.md) | §8.25 | SAM control | |

### エラー・基本機能・付録

| ファイル | 節 | 内容 |
|---------|----|----|
| [09-explanation-of-error-code.md](09-explanation-of-error-code.md) | §9 | エラーコード説明（通信/読取/電源/ICC/F-ROM/EEPROM/EMV L2） |
| [10-explanation-of-basic-function.md](10-explanation-of-basic-function.md) | §10 | 基本機能（電源投入/初期化/カード検出手順） |
| [annex1.md](annex1.md) | ANNEX1 | 磁気/IC カード認識 ONE ACTION |
| [annex2.md](annex2.md) | ANNEX2 | ATR パラメータ値 |
| [annex4.md](annex4.md) | ANNEX4 | C-APDU フォーマット |
| [annex5.md](annex5.md) | ANNEX5 | IC カード活性化シーケンス |
| [annex6.md](annex6.md) | ANNEX6 | IC カード通信方式 |
| [annex7.md](annex7.md) | ANNEX7 | CRCC 計算方式 |

## トピック・クイックリファレンス（テストツール実装観点）

| トピック | 参照ファイル | 備考 |
|---------|------------|----|
| 伝送フォーマット・cm/pm・LRC・プロトコル | §3 [03-logical-level.md](03-logical-level.md) | Fuzzing 対象の論理レベル |
| コマンド一覧・状態コード・エラーコード（User） | §7 [07-user-program-code-area.md](07-user-program-code-area.md) | 全コマンドのインデックス |
| 接触 EMV Level 2 トランザクション全体フロー | §8.17 [08-17-...](08-17-contact-emv-level-2-command.md) | Fig.8-1（IC）/ Fig.8-2（CD Error） |
| OfflinePINVerify | §8.17.12（08-17 内） | テストリスト項目 §8.17.12 |
| Set EMV Config（CAPK 設定） | §8.17.4（08-17 内） | CnC 相当 |
| Set Date & Time | §8.17.7（08-17 内） | Cn6 相当 |
| Enter PIN / Get Key Code / Get PIN Block / Cancel | §8.18 [08-18-...](08-18-pin-operation-command.md) | PIN 操作。Get PIN Block は DUKPT 暗号 + ISO9564 Format 0 |
| 磁気トラック読取 / スワイプ | §8.4, §8.7 | Encrypted track（DUKPT）関連 |
| IC カード制御（電源・T=0/T=1 通信・Warm Reset） | §8.9 [08-09-...](08-09-ic-card-control-command.md) | |
| Kernel error code | §8.17 Table 8-1（08-17 内） | EMV L2 エラー |
| エラーコード全般 | §9 [09-...](09-explanation-of-error-code.md) | C4 タイムアウト等 |

## 関連仕様

- セキュリティ仕様: `ASL-NP-37625-03`（鍵交換・デバイス認証・AES 暗号。リポジトリ別管理）
- 本書はインターフェイス仕様（コマンド/応答のバイトフォーマット）。鍵・暗号の詳細はセキュリティ仕様を併読すること。

## 変換 QA

| チェック | 結果 |
|---------|----|
| データテーブル総数（原本 76 / md 76） | PASS |
| 「Header」スタイル本文の取り込み | PASS（本文 1109 ブロック、欠落していた説明文を復元） |
| ネストテーブル（レイアウト外枠）のアンラップ | PASS（外枠を展開し内側データテーブルを描画） |
| 章構成（H1 18 + ANNEX）の網羅 | PASS（42 ファイルに分割、§8 はコマンド単位） |
| 文字化け（全角・特殊記号） | PASS（UTF-8、‘’ “” ～ （） 等正常） |
| 最大ファイルサイズ（< 1500 行） | PASS（最大 08-17 = 666 行） |
