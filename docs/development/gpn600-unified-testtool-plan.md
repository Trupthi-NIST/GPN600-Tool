# GPN600 統合セキュリティテストツール 実装計画書
Added by Trupthi : Currently all the encryption techniques are implemented.The DUKPT key injection is failing since it is not completely implemented (Requires addition of Key input).
Other than that I have tested Mag/IC , Fuzzing which works. In order to test EMVL2 and some other methods the DUKPT should be success first.Fixing the DUKPT Key injection is pending.After fixing that , test it and submit it.

最終更新: 2026-06-03（ASL-NP-37625-01 Rev B draft 到着に伴う改訂）
対象プロジェクト: `C:\Users\Sekiguchi\source\repos\Tool\GPN600\GPN600-001-Testtool`
ステータス: 計画（**コマンド仕様 ASL-NP-37625-01 到着済み**・多数モジュールが実装可能化／一部 既存コードに要修正の差異あり）

---

## 0. 仕様到着による変更点（ASL-NP-37625-01 Rev B draft）

### 0.0 実装ステータス（2026-06-03 時点）

全フェーズの骨格を実装し、4 エディションすべてクリーンビルド・独立 Sonnet レビュー済み（指摘は MINOR のみ・是正済み）。

| フェーズ | 状態 | 内容 |
|---------|------|------|
| Phase 0 | **完了** | モジュール基盤（`ITestModule`/`IModuleHost`/`IReadOnlyKeyState`/`CommandDescriptor`/`CommandCatalog`/`ModuleRegistry`/`ModuleHost`/`ModuleUi`）+ `RawCommandModule` |
| Phase 1 | **完了** | 既存機能を `KmInjectionModule`/`DeviceAuthModule`/`PinBlockAesModule`/`OfflinePinModule` へ移行。旧 MainWindow タブ・ハンドラを撤去しレジストリ駆動へ。MainWindow は共通シャーシ（接続/ログ/スワイプ・PIN プロンプト/ステータスバー）のみ保持 |
| Phase 2 | **完了** | 残りを `StubModule`（枠 + コマンドカタログ）で用意: KtLoad / EMV L2 / Mag-IC / EMV TAG / Online PIN / DUKPT / Encrypted Track / Fuzzing |
| Phase 3 | **完了** | 4 ティアのビルド時エディション（`-p:Edition=`）: InternalFull / PCILabSecurity / CustomerSubset / Factory。バイナリ grep 差分で除外モジュール型の**物理排除を検証**（CustomerSubset に `RawCommandModule`/`PinOpsModule` が 0 件） |
| Phase 4 | **一部完了** | 仕様確定済みの `PinOpsModule`（§8.18: Cp0/Cp1/Cp2/Cp3）を実バイトで実装し **D1/D2/D3 是正**。D4 是正済み。EMV L2/Mag-IC の実バイト配線は Stub のまま（次段） |
| Phase 5 | **枠のみ** | DUKPT 暗号移植・Fuzzing エンジン移植は HW + -03 詳細が必要なため Stub。次段で実装 |

追加是正（2026-06-03）: 否定応答（N レス）のエラー表示を `NidecLibWrapper.GetNegativeResponseMessage` で全面強化 — 仕様 §7.3（Table 7-7..7-11）+ §9 の全エラーコードを `DescribeErrorCode` で網羅し、cm/pm と C8 のカーネルエラー 2 バイトも表示。`DeviceManager.ExecuteCommand` 経由で全モジュール・PinService に波及。あわせて D5（CnQ 0x03 削除）・D6（CnZ の DF27/9F1E 削除）・D7（CnF0 バイパス `43 6E 46 30` 追加）を是正。これで D1〜D7 の全差異が是正済み。

残作業: ハードウェア検証（全モジュール）、Stub モジュールの実バイト配線、DUKPT/Fuzzing の中身。

### 0.1 何が変わったか

GPN600 ICRW のインターフェイス仕様 **`ASL-NP-37625-01` Rev B (draft)** が markdown 化され、`docs/spec/ASL-NP-37625-01/`（索引: [`INDEX.md`](../spec/ASL-NP-37625-01/INDEX.md)）に配置された。これにより本計画の中心的制約「GPN600 コマンド仕様がまだ無い」が**大きく解消**された。

仕様到着前後の状態変化:

| 観点 | 仕様到着前（旧計画） | 仕様到着後（本改訂） |
|------|---------------------|---------------------|
| コマンドバイト列 | 不明。`Stub.Pending` で枠のみ | §8.4/§8.7/§8.9/§8.17/§8.18 が**全バイト確定**。`CommandDescriptor.BuildBytes` に実バイト列をバインド可能 |
| §8.17 接触 EMV L2 | スタブ | **実装可能**（CnD/CnE/CnP 新規実装可、既存 Cn0/Cn6/CnZ/CnA/CnB/CnC/CnQ/CnF はバイト確認済み） |
| §8.18 PIN 操作 | スタブ | **実装可能**（Cp0/Cp1 は既存実装と一致、Cp2 DUKPT PIN ブロック・Cp3 キャンセルは新規実装可） |
| §8.4/§8.7 磁気 | スタブ | **実装可能**（C90 Enable / 39 41 Disable / 32 31/32/33 トラック読取が確定） |
| §8.9 IC カード制御 | スタブ | **実装可能**（49 30 電源 ON / 49 31 OFF / 49 32 状態 / 49 38 Warm Reset が確定） |
| 既存「実装済 awaiting HW」コード | 正しい前提 | **要検証/要修正**。仕様との照合で複数の差異を検出（§0.2） |

`ASL-NP-37625-03`（セキュリティ仕様, PreD）は引き続き Km 注入（§6）・デバイス認証（§7）・AES PIN ブロック（§8.1）・DUKPT 鍵導出の source-of-truth であり、本改訂の対象外（CG 系コマンド CGQ/CGR/CG7/CG8/CGS/CGT/CGʹ/Cpb/CpB は -03 が支配）。

**重要な前提**: §8.4 Mag-Track Read（プレーンテキスト読取）と §8.9.6–8.9.8/§8.9.10 の IC 通信分割・Auto 通信（CI6/CI7/CI9）は、仕様上「**評価用ファームのみ実装・量産ファーム未実装**」と明記されている。量産機では磁気は §8.17.9 Magnetic Data Notification（`43 6E 35`, DUKPT 暗号）経由になる。テストツールはこの差を意識して両経路を持つ必要がある。

### 0.2 仕様 vs 既存コード 差異（アクションアイテム）

**「実装済・ハードウェア検証待ち」のコードでも、仕様照合で以下の差異が判明した。Phase 1 でこれらを修正する。** 出典は `Services/PinService.cs`・`Models/Device/DeviceManager.cs`、仕様は `docs/spec/ASL-NP-37625-01/` 配下の各 md。

#### CRITICAL（機能不整合・要修正）

| # | 差異 | 対象コード | 仕様根拠 | 是正 |
|---|------|-----------|---------|------|
| D1 | **CpB のコマンドバイト pm が仕様の §8.18.3 と異なる**。`EncryptPinBlockAsync` は `43 70 42`（pm=42H='B'）を送るが、ASL-NP-37625-01 §8.18.3 Get PIN Block は `43 70 32`（pm=32H='2'）。**ただし `43 70 42` は -01 のコマンド表（Table 7-3）に存在しない**。これは -03（セキュリティ仕様 §8.1）の AES-Kwp PIN ブロックコマンドであり、-01 の §8.18.3 DUKPT PIN ブロックとは**別の 2 コマンド**である。 | `DeviceManager.EncryptPinBlockAsync`（`43 70 42`） | §8.18.3 / `08-18-pin-operation-command.md`（Cp2=pm32H）vs ASL-NP-37625-03 §8.1（CpB=pm42H） | 2 コマンドは別物として**両方を別フローで実装**。CpB（AES, §8.1）は -03 準拠で現状維持。Cp2（DUKPT, §8.18.3）は新規実装。命名を明確化（CpB/Cp2 を混同しない） |
| D2 | **§8.18.3 Cp2（DUKPT PIN ブロック `43 70 32`）が未実装**。応答は KSN(10)+暗号PINブロック(8, ISO9564 Format 0)+MAC(8)=26 バイトペイロード。`EncryptPinBlockAsync` の 16 バイト抽出ロジックは再利用不可（フォーマット・鍵体系が異なる）。 | 未実装 | §8.18.3 / `08-18-pin-operation-command.md` | Cp2 を新規実装。コマンドは確定、ホスト側 DUKPT 復号は -03 のDUKPT導出に依存（復号はゲート可、コマンド実装はブロックしない） |
| D3 | **§8.18.4 Cp3（PIN 操作キャンセル `43 70 33`）が未実装**。現状 `DeviceManager.CancelOperation()` は `NidecLibWrapper.CancelCommand()`（DLE+EOT = `10 04`, トランスポート層キャンセル）を呼ぶ。仕様は PIN 操作の論理キャンセルに `43 70 33`（バッファ済み PIN 桁の削除を含む）を要求。DLE/EOT と `43 70 33` は別機構。 | `DeviceManager.CancelOperation`（DLE/EOT のみ） | §8.18.4 / `08-18-pin-operation-command.md` | PIN 操作の中断は `43 70 33` を送る専用パスを追加 |

#### MAJOR（仕様非定義値・要確認）

| # | 差異 | 対象コード | 仕様根拠 | 是正 |
|---|------|-----------|---------|------|
| D4 | **Cp1 Enter キーコードに 0x17 を許容**。`PinService.ExecutePinPolling()` が `0x17 || 0x18` を Enter として扱う。仕様 §8.18.2 のキーコード表は Enter=**0x18 のみ**。0x17（DC3）は仕様に無く MPT200 移植由来。GPN600 が 0x17 を別用途で返すと早期終了し得る。 | `PinService.cs`（ExecutePinPolling, 0x17/0x18 分岐） | §8.18.2 / `08-18-pin-operation-command.md` | 0x17 分岐を削除。ハードで 0x17 が観測される場合のみ「デバイス固有」とコメント明記 — **【是正済 Phase 0 / 2026-06-03】`PinService.cs` を 0x18 のみに修正、関連設計ドキュメントも更新** |
| D5 | **CnQ PINInputRequired に 0x03 を解釈**。`ParseTransactionInfo()` が 0x03 を「Online PIN required」と解釈。仕様 §8.17.11 は 0x00=不要 / 0x01=要求 の 2 値のみ。0x03 は仕様非定義（MPT200 移植由来の疑い）。 | `PinService.cs`（ParseTransactionInfo, 0x03 分岐） | §8.17.11 / `08-17-contact-emv-level-2-command.md` | ハードで 0x03 が返るか検証。返らなければ 0x03 分岐を削除 — **【是正済 2026-06-03】`PinService`/`PinTestResult` から 0x03 解釈を削除、未定義値は WARN ログ** |
| D6 | **CnZ に仕様非定義タグ DF27 を送信**。`BuildCnCCommand` が CnZ ペイロード先頭に `DF 27 01 01` を送る。§8.17.1 の必須/非必須タグ表に DF27 は無い。ベンダ拡張の可能性はあるが、厳格 FW では C5 エラーになり得る。 | `PinService.cs`（CnZ 構築, DF27） | §8.17.1 / `08-17-contact-emv-level-2-command.md` | ハードで DF27 込み/抜きを検証。不要なら削除 — **【是正済 2026-06-03】§8.17.1 タグ表に無い DF27・9F1E を CnZ から削除（C5 回避）** |

注: 当初の分析で「CnZ に必須タグ 5F57 が欠落」と疑われたが、再検証の結果 `9F 1A 02 03 92` / `5F 57 01 30` は正しく別 TLV として符号化されており **5F57 は存在する**（撤回済み）。

#### MINOR（診断・将来実装時の留意点）

| # | 差異 | 対象コード | 仕様根拠 | 是正 |
|---|------|-----------|---------|------|
| D7 | **CnF PIN バイパス変種が未実装**。§8.17.12 はオフライン PIN 検証をスキップする際 `43 6E 46 30`（末尾 30H 付加）を定義。`PinService` は素の `43 6E 46` のみ送る。 | `PinService.cs`（CnF） | §8.17.12 / `08-17-contact-emv-level-2-command.md` | バイパスボタン/パラメータを追加（テスト網羅性） — **【是正済 2026-06-03】`ExecuteOfflinePinTestAsync(bool pinBypass)` を追加。バイパス時は Cp0/Cp1 をスキップし `43 6E 46 30`（CnF0）を送信。OfflinePin モジュールに「PIN Bypass」チェックボックスを追加** |
| D8 | **CnD/CnE（First/Second Action Analysis）が未実装**。現状フローは Cn0→Cn6→CnZ→CnA→CnB→CnC→CnQ→Cp0→Cp1→CnF（Fig.8-1 オフライン PIN のみ）。フル EMV トランザクションには CnD（ARQC/TC/AAC 取得）・CnE（オンライン認証）が必要。 | 未実装 | §8.17.5/§8.17.6 / `08-17-contact-emv-level-2-command.md` | §8.17 フル EMV L2 モジュールで新規実装（バイト確定済み） |
| D9 | **CnP（Get EMV Tag Info `43 6E 50`）が未実装**。ReadRecord 後のタグ値デバッグに有用。制限タグ（56/57/5A/DF4F/5F24/42）は error 02。 | 未実装 | §8.17.10 / `08-17-contact-emv-level-2-command.md` | EMV モジュールの診断ツールとして追加 |
| D10 | **Swipe Read Disable（`43 39 41`）が未実装**。§8.7.2 は swipe-wait 解除＋バッファ消去を定義。現状はコマンド自然完了に依存。§8.7.1 は「正常読取後 SwipeRead は自動 disable」とも記す。 | 未実装（DeviceManager 磁気経路） | §8.7.2 / `08-07-swipe-read.md` | cancel/abort パスで Disable を発行 |
| D11 | **C22 プレーン磁気読取は評価用 FW 依存**。`CapturePanAsync` は C22（`43 32 32`）で平文 Track2 を取得。§8.4 は「平文読取は評価用 FW のみ・量産は暗号化」と明記。量産 GPN600 では §8.17.9 Magnetic Data Notification（`43 6E 35`, DUKPT）が正経路。 | `DeviceManager.CapturePanAsync`（C22 平文） | §8.4 / `08-04-mag-track-read-command.md`、§8.17.9 / `08-17-...` | 量産 FW 向けに §8.17.9 経路を実装（C22 平文は評価用として残す） |
| D12 | **C90 再有効化なし**。§8.7.1「正常読取後 SwipeRead は自動 disable」のため、リトライ間に再 Enable しないと 2 回目が失敗し得る。 | `DeviceManager.CapturePanAsync` | §8.7.1 / `08-07-swipe-read.md` | リトライ前に C90 を再送 |

これらは「動いていると思っていたコード」に含まれる差異であり、Phase 1（既存機能のモジュール化）で**移行と同時に是正**する。是正は rule 04 に従い独立 Sonnet レビューを通す。

---

## 1. 目的とスコープ

### 1.1 このツールは何か

NIDEC GPN600-001 ICCR（IC カードリーダー）の Security CPU に対して、鍵注入・デバイス認証・PIN/EMV 操作・DUKPT 鍵注入・ファジングなど、ASL-NP-37625 系仕様に定義された全セキュリティテスト項目を 1 本の実行ファイルで実行できる「統合テストツール」を構築する。

現状、これらの機能は複数の MPT200 系単機能ツール（`DecryptionDemoTool`, `SecurityTestTool`, `InjectionKt`, `MPT200FuzzingTool`, `IPEK_InjectionTool_*` など）に分散している。本計画はそれらを **GPN600 既存プロジェクトの拡張** という形で 1 つに統合し、外部リリース時には機能をビルド時に取捨選択できるようにする。

ベースとなる既存プロジェクトは GPN600-001 専用テストツールであり、USB 接続・`C0@2` 初期化・Km 注入（§6.2）・デバイス認証（§6.4/§6.5/§7.1/§7.2）・PIN ブロック（§8.1）・オフライン PIN（EMV Level-2）が **既に実装済み**（一部はハードウェア検証済み）である。ただし §0.2 のとおり、ASL-NP-37625-01 との照合で複数の要修正差異が判明している。

### 1.2 ロックされた設計判断（4 件・必須遵守）

| # | 判断 | 設計への影響 |
|---|------|-------------|
| 1 | **外部リリースの機能ゲートはビルド時エディション** | 非アクティブなモジュールは出荷バイナリに「物理的に存在しない」。MSBuild ビルド構成 + 条件付きコンパイル（`#if`）+ 条件付き `<Compile Remove>` でエディションごとに該当モジュールのみコンパイル・リンクする。 |
| 2 | **BASE は既存プロジェクトを拡張** | ゼロからの作り直しは禁止。既存の `DeviceManager`, `Aes128Crypto`, `Tr31Aes128Crypto`, `NidecLibWrapper`, `PinService` を再利用する。 |
| 3 | **モジュールアーキテクチャは単一アセンブリ内のタブ/パネル** | `ITestModule` のようなモジュールレジストリ抽象の背後に各モジュールを配置し、概念的にはプラガブルにする（実体は 1 アプリ内）。判断 1 と両立させる（= 単一アセンブリ内モジュールでありながらビルド時に除外可能）。 |
| 4 | **全モジュールにフレーム/スタブを用意。仕様が許す箇所はコマンドバイトをバインド** | 全モジュールの枠（コマンドカタログ/テスト手順の宣言）を用意する。ASL-NP-37625-01 到着により、§8.4/§8.7/§8.9/§8.17/§8.18 は**スタブではなく実バイト列をバインド**する（旧計画では「仕様到着後に後埋め」だった部分が今 actionable になった）。 |

### 1.3 中心的制約の更新 — コマンド仕様は到着済み

旧計画の中心的制約「GPN600 コマンド仕様がまだ無い」は、`ASL-NP-37625-01` Rev B (draft) 到着により**大部分が解消**された。残る未確定は以下に限定される:

- **DUKPT 鍵導出アルゴリズム**（Cp2 のホスト側復号・暗号化トラック復号）— `ASL-NP-37625-03` 側に依存。**コマンドバイト自体は確定済み**なので、コマンド実装はブロックされない（復号ステップのみゲート）。
- **TR-34 / RSA 鍵交換の host セレモニー**（§10.4 相当）— G: ドライブのスクリプト不明（R2）。
- **暫定値の確定**（D4/D5/D6 の MPT200 由来値がハード上で実際にどう振る舞うか）。

そのため本設計のコマンド抽象化層（4 章）は引き続き有効だが、各 `CommandDescriptor.BuildBytes` は **`Stub.Pending` から実バイト列バインドへ移行**するのが本改訂の主眼である。

---

## 2. 対象テスト項目とモジュール一覧

下表は GPN600 テストツール対象仕様項目（`docs/GPN600_TestToolList_260416.xlsx` および各仕様節）を、モジュール名・出自ツール・現状ステータス・**仕様参照（ASL-NP-37625-01）**・エディションティアにマッピングしたものである。

ステータス凡例: **実装済** = GPN600 既存コードにハードウェア検証または実装済み（要差異是正は §0.2 参照） / **実装可能** = ASL-NP-37625-01 でコマンドバイトが確定し新規実装が可能 / **要修正** = 既存実装ありだが仕様照合で差異あり / **スタブ** = 枠のみ（コマンドバイト列は -03 または外部スクリプト待ち）。

| 仕様項目 | モジュール名 | 出自ツール | GPN600 現状 | spec参照（ASL-NP-37625-01） | エディションティア |
|---------|-------------|-----------|------------|---------------------------|------------------|
| §3.1 Kt ロード（一時鍵注入, RSA 4 ステップ） | `KtLoadModule` | InjectionKt (TMN/UL) | スタブ（RSA フロー枠のみ） | （-03 セキュリティ仕様支配） | Internal-Full / Factory |
| §6.2 Km 注入（CGʹ） | `KmInjectionModule` | DecryptionDemoTool / 既存 | **実装済**（`InjectMasterKeyAsync`） | （-03 §6.2 支配） | 全エディション |
| §6.4/§6.5 鍵交換 Ke/Kwa（CGQ→CGR） | `DeviceAuthModule`（前段） | DecryptionDemoTool / 既存 | **実装済**（`ExecuteAuthenticationSequenceAsync`） | （-03 §6.4/§6.5 支配） | 全エディション |
| §7.1/§7.2 デバイス認証（CG7→CG8） | `DeviceAuthModule`（後段） | DecryptionDemoTool / 既存 | **実装済**（同上） | （-03 §7 支配） | 全エディション |
| §6.6/§6.7 Ke-PIN / Kwp ロード（CGS→CGT） | `PinBlockModule`（前段） | DecryptionDemoTool / 既存 | **実装済**（`LoadPinKeysAsync`） | （-03 §6.6/§6.7 支配） | 全エディション |
| §8.1 PIN ブロック（AES, ISO9564 Format-4, CpB=`43 70 42`） | `PinBlockModule` | DecryptionDemoTool / 既存 | **実装済**（`CapturePanAsync`/`EncryptPinBlockAsync`/`DecryptPinBlock`）。**要留意**: CpB は -03 §8.1 のコマンドで -01 表に無い（D1）。C22 平文磁気は評価 FW 依存（D11/D12） | ASL-NP-37625-03 §8.1（-01 外）。磁気は §8.4 `08-04-...md` / §8.7 `08-07-...md` | 全エディション |
| §8.17.1 StoreTerminalCFG（CnZ=`43 6E 5A`） | `EmvL2Module` | SecurityTestTool / 既存 | **要修正**（DF27 タグ D6） | §8.17.1 / `08-17-contact-emv-level-2-command.md` | 全エディション |
| §8.17.2 StartPayment（CnA=`43 6E 41`） | `EmvL2Module` | SecurityTestTool / 既存 | **実装済**（バイト確認済） | §8.17.2 / `08-17-...md` | 全エディション |
| §8.17.3 ReadRecord（CnB=`43 6E 42`） | `EmvL2Module` | SecurityTestTool / 既存 | **実装済**（バイト確認済） | §8.17.3 / `08-17-...md` | 全エディション |
| §8.17.4 SetEMVConfig/CAPK（CnC=`43 6E 43`） | `EmvL2Module` | SecurityTestTool / 既存 | **実装済**（バイト確認済） | §8.17.4 / `08-17-...md` | 全エディション |
| §8.17.5 FirstActionAnalysis（CnD=`43 6E 44`） | `EmvL2Module` | — | **実装可能**（新規・バイト確定） | §8.17.5 / `08-17-...md` | Internal-Full / Security |
| §8.17.6 SecondActionAnalysis（CnE=`43 6E 45`） | `EmvL2Module` | — | **実装可能**（新規・バイト確定） | §8.17.6 / `08-17-...md` | Internal-Full / Security |
| §8.17.7 Set Date&Time（Cn6=`43 6E 36`） | `EmvL2Module` | SecurityTestTool / 既存 | **実装済**（秒上限 59 は仕様 61 と差・MINOR） | §8.17.7 / `08-17-...md` | 全エディション |
| §8.17.8 EMVMemoryReset（Cn0=`43 6E 30`） | `EmvL2Module` | SecurityTestTool / 既存 | **実装済** | §8.17.8 / `08-17-...md` | 全エディション |
| §8.17.9 Magnetic Data Notification（`43 6E 35`, DUKPT 磁気） | `MagEncryptReadModule` | — | **実装可能**（新規・量産 FW 正経路） | §8.17.9 / `08-17-...md` | Internal-Full / Security |
| §8.17.10 GetEMVTagInfo（CnP=`43 6E 50`） | `EmvL2Module` | — | **実装可能**（新規・診断） | §8.17.10 / `08-17-...md` | Internal-Full |
| §8.17.11 GetTransactionInfo（CnQ=`43 6E 51`） | `EmvL2Module` / `OfflinePinModule` | SecurityTestTool / 既存 | **要修正**（PINReq 0x03 D5） | §8.17.11 / `08-17-...md` | 全エディション |
| §8.17.12 オフライン PIN 検証（CnF=`43 6E 46`） | `OfflinePinModule` | SecurityTestTool / 既存 | **要修正**（バイパス変種 `43 6E 46 30` 未実装 D7・GPN600 未検証） | §8.17.12 / `08-17-...md` | 全エディション |
| §8.18.1 Enter PIN（Cp0=`43 70 30`+mode+digits） | `PinOpsModule` / `OfflinePinModule` | SecurityTestTool / 既存 | **実装済**（バイト一致） | §8.18.1 / `08-18-pin-operation-command.md` | 全エディション |
| §8.18.2 Get Key Code（Cp1=`43 70 31`） | `PinOpsModule` / `OfflinePinModule` | SecurityTestTool / 既存 | **要修正**（Enter=0x17 許容 D4） | §8.18.2 / `08-18-pin-operation-command.md` | 全エディション |
| §8.18.3 Get PIN Block（Cp2=`43 70 32`, DUKPT/ISO0） | `PinOpsModule` | — | **実装可能**（新規・コマンド確定。復号は -03 依存） | §8.18.3 / `08-18-pin-operation-command.md` | Security / Internal-Full |
| §8.18.4 Cancel PIN Operation（Cp3=`43 70 33`） | `PinOpsModule` | — | **実装可能**（新規・3 バイト） | §8.18.4 / `08-18-pin-operation-command.md` | 全エディション |
| §8.4 Mag-Track Read（`43 32 31/32/33/36`） | `MagReadModule` | — | **実装可能**（新規・評価 FW 平文。量産は §8.17.9） | §8.4 / `08-04-mag-track-read-command.md` | Internal-Full |
| §8.7 Swipe Read Enable/Disable（`43 39 30` / `43 39 41`） | `MagReadModule` | DeviceManager（Enable のみ） | **要修正**（Disable 未実装 D10・自動 disable 再有効化 D12） | §8.7 / `08-07-swipe-read.md` | 全エディション |
| §8.9 IC カード制御（電源/状態/Warm Reset/通信） | `IccControlModule` | — | **実装可能**（新規。49 30/31/32/38 量産可・49 36/37/39 は評価 FW のみ） | §8.9 / `08-09-ic-card-control-command.md` | Internal-Full / Security |
| §10.1 DUKPT TR-31 IPEK 注入 | `DukptIpekModule`（サブフロー A） | IPEK_InjectionTool_JCN | スタブ（TR-31 暗号再利用可・コマンド -03/外部待ち） | （-03/外部スクリプト依存） | Internal-Full / Factory |
| §10.4 DUKPT TR-34 / RSA 鍵交換 | `DukptIpekModule`（サブフロー B） | IPEK_InjectionTool_TMN / SecurityTestTool | スタブ（RsaCryptoManager 移植要） | （-03/外部スクリプト依存） | Internal-Full のみ |
| §11.1/§11.2 暗号化トラック（DUKPT 復号検証） | `EncryptedTrackModule` | IPEK_InjectionTool（DukptCrypto） | スタブ（DukptCrypto 移植要。応答バイトは §8.17.9 で確定） | §8.17.9 `08-17-...md`（読取部）+ -03（復号） | Internal-Full のみ |
| §3 ファジング（論理レベル・I/F ストレス） | `FuzzingModule` | MPT200FuzzingTool | **実装可能**（フレーム形式・cm/pm 網羅・エラーコード表が §3/§7/§9 で確定） | §3 `03-logical-level.md` / §7 `07-user-program-code-area.md` / §9 `09-explanation-of-error-code.md` | Internal-Full / Factory |
| （任意コマンド送信ツール） | `RawCommandModule` | DecryptionDemoTool CommandWindow | **実装済 Phase 0**（モジュール基盤の実証。`#if MODULE_RAWCOMMAND` でゲート） | §3 `03-logical-level.md` | Internal-Full のみ |
| 接続/切断/ログ（共通シャーシ） | 共通 chrome（モジュールではない） | 既存 MainWindow | **実装済** | §3.1 USB HID `03-logical-level.md` | 全エディション（ゲート不可） |

注: 「全エディション」の基本機能（Km / Auth / PinBlock / OfflinePin）は外部顧客にも提供される PCI ラボ向けコアであり、ゲート対象外に近い。`Raw`/`Dukpt`/`Rsa`/`EncryptedTrack`/フル EMV の `CnD`/`CnE` は内部専用機能として外部エディションから物理的に除外する。

**§8.17 と §8.18 は複数のサブコマンドを束ねるため、UI 上は `EmvL2Module`（接触 EMV L2）と `PinOpsModule`（PIN 操作 4 コマンド）の 2 タブに集約する。** オフライン PIN フロー（Fig.8-1）は両者と §8.1 PinBlock を横断するため、`OfflinePinModule` をオーケストレータとして別タブに残す（タブ粒度は §10 のオープン質問）。

---

## 3. アーキテクチャ

### 3.1 採用方針 — 宣言的コマンドカタログ + 薄いモジュールシェル

レビュー判定で最高評価（9/10）を得た **Spec-Absence-First** 案を背骨とする。要点:

- 各モジュールは「デバイスロジックをほとんど持たない、コマンドカタログ（宣言）の上の薄いビュー」である。実際の送受信は既存 `DeviceManager` に委譲する。
- モジュールはモジュールレジストリ（`#if` でガードされた明示的な登録リスト）に登録され、`MainWindow` はレジストリを反復してタブを生成する。
- MVVM は **強制しない**。複数ステップのオーケストレーションがテスト性で得をするモジュール（Auth, KtLoad の RSA フロー, EMV L2 の Cn0→...→CnF フロー等）に限り任意で軽量 ViewModel を許可する。単純モジュールは code-behind のまま。

仕様到着により、コマンドカタログの大半は **`Stub.Pending` から実バイト列バインドへ移行**する。抽象化層自体は維持し、未確定箇所（DUKPT 復号・TR-34 セレモニー）のみスタブに残す。

### 3.2 主要コントラクト

```csharp
// Modules/ITestModule.cs （常時コンパイル・コア）
public interface ITestModule {
    string ModuleId { get; }            // "KmInjection", "DeviceAuth", "EmvL2", "PinOps" ...
    string TabHeader { get; }           // タブ見出し
    string SpecReference { get; }       // "ASL-NP-37625-01 §8.18" — サブタイトル/バッジ表示
    ICommandCatalog Catalog { get; }    // 宣言的なステップ一覧（4 章）
    UserControl CreateView(IModuleHost host);   // タブ本体を構築
    void OnConnectionChanged(bool isConnected); // モジュール自身がコントロールの活性制御
}

// モジュールが触ってよい範囲（狭いサーフェス）
public interface IModuleHost {
    DeviceManager Device { get; }                 // ExecuteCommand プリミティブ + 既存 async メソッド
    IReadOnlyKeyState Keys { get; }               // 読み取り専用 Ke/Kwa/Kwp アクセサ（6 章）
    void Log(string level, string message);
    AlertWindow ShowBlockingPrompt(string header, string message); // 既存 AlertWindow を再利用
}
```

`IModuleHost` を介してのみアクセスさせることで、モジュールが `NidecLibWrapper` を直接叩くことを防ぐ。`IReadOnlyKeyState` は `DeviceManager` が実装する新規の読み取り専用インターフェイスで、認証後の Ke を必要とするモジュール（`PinBlockModule`）が、`DeviceManager` の private フィールド（`_currentKe` 等, `DeviceManager.cs:29-35`）を晒さずに鍵状態を読めるようにする（コピーを返す）。

### 3.3 モジュールレジストリ（ビルド時ゲートと両立）

```csharp
// Modules/ModuleRegistry.cs
public static class ModuleRegistry {
    public static IReadOnlyList<ITestModule> CreateModules(IModuleHost host) {
        var list = new List<ITestModule>();
#if MODULE_KMINJECTION
        list.Add(new KmInjectionModule(host));
#endif
#if MODULE_DEVICEAUTH
        list.Add(new DeviceAuthModule(host));
#endif
#if MODULE_PINBLOCK
        list.Add(new PinBlockModule(host));
#endif
#if MODULE_OFFLINEPIN
        list.Add(new OfflinePinModule(host));
#endif
#if MODULE_PINOPS
        list.Add(new PinOpsModule(host));        // §8.18 Cp0/Cp1/Cp2/Cp3
#endif
#if MODULE_EMVL2
        list.Add(new EmvL2Module(host));         // §8.17 Cn0..CnQ + CnD/CnE/CnP
#endif
#if MODULE_MAGREAD
        list.Add(new MagReadModule(host));       // §8.4/§8.7
#endif
#if MODULE_ICCCONTROL
        list.Add(new IccControlModule(host));    // §8.9
#endif
#if MODULE_KTLOAD
        list.Add(new KtLoadModule(host));
#endif
#if MODULE_DUKPT
        list.Add(new DukptIpekModule(host));
#endif
#if MODULE_FUZZING
        list.Add(new FuzzingModule(host));
#endif
#if MODULE_RAWCOMMAND
        list.Add(new RawCommandModule(host));
#endif
        return list;
    }
}
```

レジストリは出荷バイナリにコンパイルされたモジュールのみを参照する（除外されたモジュールの型は IL に存在しないため、対応する `#if` ブロックも空コンパイルされる）。これが判断 1 と判断 3 を同時に満たす鍵である。

### 3.4 フラット MainWindow から共通シャーシへ

現状の `Views/MainWindow.xaml` は `FluentTabControl` に「PIN Block (AES)」など少数のハードコードタブを持つフラット構成である。タブ境界がモジュール抽象の自然な挿入点となる。

リファクタ後の責務分割:

- **共通 chrome（ゲート不可・常時存在）**: 接続行（Connect/Disconnect/Cancel + ステータスバッジ + DLL バージョン）、下部のログ `DataGrid`（レベルフィルタ + オートスクロール + クリア）、ステータスバー。`MainWindow.xaml.cs` には接続/切断/キャンセルハンドラ、ログ配線、モジュールロードループのみを残す。
- **モジュールタブ**: ハードコードタブを削除し、`<TabControl x:Name="ModuleTabs" .../>` を実行時にレジストリから populate する。
- **スタイル抽出（必須）**: `MainWindow.xaml` の `Window.Resources` 内のスタイルトークン（`CardStyle`, `PrimaryButton`, `ConnectButton`, `DisconnectButton`, `SecondaryButton`, `FluentTabItem`, `FluentTabControl`, `LogRow`/`LogLevelTag`/`LogCell`, ブラシ類, おおよそ 24〜305 行）を `Themes/SharedStyles.xaml` に移し `App.xaml` でマージする。これでモジュール UserControl が `{StaticResource CardStyle}` 等を `MainWindow` に依存せず参照できる。
- **`AlertWindow` と磁気スワイプのデバイスイベントフロー** は共通 chrome に残す（デバイスイベント駆動のため。`OnMagReadEnabled`/`OnMagSwipePollingEnded` は `DeviceManager` が所有・`MainWindow` が購読）。

### 3.5 コンポーネント図

```mermaid
graph TD
    subgraph Shell["MainWindow（共通シャーシ / ゲート不可）"]
        CONN[接続行<br/>Connect/Disconnect/Cancel]
        LOG[ログ DataGrid<br/>レベルフィルタ + オートスクロール]
        TABS[ModuleTabs TabControl]
        ALERT[AlertWindow<br/>スワイプ/PIN 入力プロンプト]
    end

    REG[ModuleRegistry<br/>#if ガード登録]
    HOST[IModuleHost<br/>Device / Keys / Log / Prompt]

    subgraph Modules["ITestModule 群（ビルド時にエディション選択）"]
        M1[KmInjectionModule]
        M2[DeviceAuthModule]
        M3[PinBlockModule]
        M4[OfflinePinModule]
        M5[PinOpsModule §8.18 ★実装可能]
        M6[EmvL2Module §8.17 ★実装可能]
        M7[MagReadModule §8.4/8.7 ★実装可能]
        M8[IccControlModule §8.9 ★実装可能]
        M9[KtLoadModule ▣スタブ]
        M10[DukptIpekModule ▣スタブ]
        M11[FuzzingModule ★実装可能]
        M12[RawCommandModule ★実装可能]
    end

    subgraph Core["既存コア（再利用・差異是正は最小限）"]
        DM[DeviceManager<br/>ExecuteCommand / async メソッド / 鍵状態]
        PS[PinService<br/>EMV Level-2 シーケンス]
        AES[Aes128Crypto]
        TR31[Tr31Aes128Crypto]
        NLW[NidecLibWrapper<br/>P/Invoke → NidecLib.dll]
    end

    TABS --> REG
    REG -->|生成| M1 & M2 & M3 & M4 & M5 & M6 & M7 & M8 & M9 & M10 & M11 & M12
    M1 & M2 & M3 & M4 & M5 & M6 & M7 & M8 & M9 & M10 & M11 & M12 -->|経由| HOST
    HOST --> DM
    HOST --> ALERT
    DM --> PS
    DM --> AES
    DM --> TR31
    DM --> NLW
    PS --> DM
    DM -.イベント.-> Shell
```

### 3.6 既存コアの再利用（判断 2）

以下は **再利用**（プロトコル/暗号コードは原則書き換えないが、§0.2 の差異是正に限り `DeviceManager`/`PinService` を最小修正する）:

| ファイル | 役割 | §0.2 差異 |
|---------|------|----------|
| `Models/Device/DeviceManager.cs` | 接続ライフサイクル、鍵状態、`ExecuteCommand` プリミティブ、既存コマンドメソッド | D1/D2/D3/D11/D12 |
| `Models/Communication/NidecLibWrapper.cs` | NidecLib.dll への P/Invoke、エラーコード、レスポンスパーサ | — |
| `Models/Cryptography/Aes128Crypto.cs` | AES-128 ECB/CBC、CMAC、`GenerateRandomKey`、`SecureClear`、hex ヘルパ | — |
| `Models/Cryptography/Tr31Aes128Crypto.cs` | TR-31 AES-128 鍵ブロック生成（3 ヘッダバリアント） | — |
| `Models/Device/DeviceOperationResults.cs` | 結果 DTO | — |
| `Models/Logging/LogEntry.cs`, `LogLevel.cs` | ログ DTO・8 レベル enum | — |
| `Models/Data/CapkConfig.cs`, `ApplicationInfo.cs`, `PinTestResult.cs` | データモデル | — |
| `Services/PinService.cs` | EMV Level-2 コマンドシーケンス | D4/D5/D6/D7 |
| `Views/AlertWindow.xaml(.cs)` | ブロッキングプロンプトモーダル | — |

---

## 4. コマンド抽象化層（仕様バイト列をバインド）

各テストステップを宣言的な `CommandDescriptor` として表現する。**ASL-NP-37625-01 到着により、§8.4/§8.7/§8.9/§8.17/§8.18 の `BuildBytes`/`ParseResponse` は実バイト列にバインドできる。** 抽象化層は維持しつつ、未確定箇所（DUKPT 復号・TR-34）のみスタブに残す。

### 4.1 データ型

```csharp
public sealed class CommandDescriptor {
    public string Id { get; }              // "CMD_PIN_GETKEYCODE"
    public string Label { get; }           // "Get Key Code for PIN (Cp1)"
    public string SpecRef { get; }         // "ASL-NP-37625-01 §8.18.2 / 08-18-pin-operation-command.md"
    public uint TimeoutMs { get; }
    // 型付きパラメータから wire バイト列を返す。仕様到着済み箇所は実バイト列を返す。
    // 未確定箇所（DUKPT 復号等）のみ SpecPendingException を投げる。
    public Func<CommandArgs, byte[]> BuildBytes { get; }
    // 任意: 生レスポンスを型付き結果へ。
    public Func<byte[], StepResult> ParseResponse { get; }
    public bool IsBound => BuildBytes != null && !_isStub;
}

public interface ICommandCatalog {
    IReadOnlyList<CommandDescriptor> Steps { get; }
    CommandDescriptor this[string id] { get; }
}
```

`SpecRef` フィールドは各コマンドにドキュメント引用（例 `ASL-NP-37625-01 §8.18.2 / 08-18-pin-operation-command.md`）を持たせ、UI バッジと「どの md ファイルの何節からバイト列を導いたか」を一意に辿れるようにする。仕様到着前は「Awaiting spec」だったバッジが、到着後は「Bound — §8.18.2」に変わる。

### 4.2 実バイト列バインドの具体例（仕様から直接導出）

#### 例 1: Get Key Code for PIN（Cp1, §8.18.2 / `08-18-pin-operation-command.md`）

3 バイト固定・データ無し。応答はヘッダ 5 バイト + キーコード 1 バイト。キーコードは仕様表で 0x20=数字 / 0x16=Backspace / 0x18=Enter / 0x19=Cancel / 0x23='#' / 0x2A='*' / 0x0A=無入力（1 秒タイムアウト）。**0x17 は仕様に無い（D4）**。

```csharp
new CommandDescriptor(
    id:      "CMD_PIN_GETKEYCODE",
    label:   "Get Key Code for PIN (Cp1)",
    specRef: "ASL-NP-37625-01 §8.18.2 / 08-18-pin-operation-command.md",
    timeoutMs: 1500,
    buildBytes: _ => new byte[] { 0x43, 0x70, 0x31 },          // 'C' 'p' '1' = Cp1
    parseResponse: resp => {
        // resp[0]='P'(0x50) resp[1]=0x70 resp[2]=0x31 resp[3]=st1 resp[4]=st0 resp[5]=keyCode
        if (resp.Length < 6) return StepResult.Malformed(resp);
        byte keyCode = resp[5];
        switch (keyCode) {
            case 0x18: return StepResult.PinEnterPressed();    // 仕様定義の Enter（0x18 のみ）
            case 0x19: return StepResult.PinCancelled();
            case 0x16: return StepResult.PinBackspace();
            case 0x20: return StepResult.PinDigitPressed();
            case 0x23: case 0x2A: return StepResult.PinSymbol(keyCode);
            case 0x0A: return StepResult.PinNoKey();           // 1 秒ポーリングタイムアウト
            default:   return StepResult.PinUnknownKey(keyCode); // 0x17 はここに落ちる（旧コードの誤許容を排除）
        }
    });
```

#### 例 2: OfflinePINVerify（CnF, §8.17.12 / `08-17-contact-emv-level-2-command.md`）

通常は `43 6E 46` の 3 バイト。**末尾に 30H を付加（`43 6E 46 30`）すると PIN 検証をスキップ**（バイパス・D7）。否定応答には残 PIN 試行回数（1 バイト）が付く。

```csharp
new CommandDescriptor(
    id:      "CMD_EMV_OFFLINEPIN",
    label:   "OfflinePINVerify (CnF)",
    specRef: "ASL-NP-37625-01 §8.17.12 / 08-17-contact-emv-level-2-command.md",
    timeoutMs: 30000,
    buildBytes: args => args.Bool("bypass")
        ? new byte[] { 0x43, 0x6E, 0x46, 0x30 }   // 'C' 'n' 'F' '0' = バイパス（PIN 検証スキップ）
        : new byte[] { 0x43, 0x6E, 0x46 },        // 'C' 'n' 'F'      = 通常検証
    parseResponse: resp => {
        if (resp.Length >= 3 && resp[0] == 0x4E)  // 'N' 否定
            return StepResult.Failure(resp, pinRemaining: resp.Length >= 6 ? resp[5] : (byte?)null);
        return StepResult.From(resp);             // 'P' 肯定（一致 or バイパス）
    });
```

### 4.3 スタブと実行パス

未確定ステップ（DUKPT 復号・TR-34 セレモニー）は引き続き `Stub.Pending(msg)` で `SpecPendingException` を投げ、`IsBound=false` を立てる。コマンド送信自体は確定していても**ホスト側復号が -03 依存**の場合は、コマンド descriptor は Bound・復号 descriptor のみ Pending とする（例: Cp2 は送れるが ISO0/DUKPT 復号は -03 待ち）。

全モジュール共通の単一実行パス（共通ロガー・タイムアウト・エラー処理の一元化点）:

```csharp
async Task<StepResult> RunStep(CommandDescriptor d, CommandArgs args) {
    if (!d.IsBound) {
        host.Log("WARN", $"{d.Id}: {d.SpecRef} not yet bound — awaiting spec");
        return StepResult.NotBound;
    }
    byte[] cmd = d.BuildBytes(args);
    var r = host.Device.ExecuteCommand(cmd, d.TimeoutMs);   // 既存プリミティブ・無改変
    return d.ParseResponse?.Invoke(r.ResponseData) ?? StepResult.From(r);
}
```

UI は `IsBound` に反応する。バインド済みステップは活性ボタンを、未バインドステップは **非活性ボタン + 「Awaiting spec — §x.y」インラインバッジ** を描画する。

### 4.4 同一カタログエントリの 3 段階ソース

同じ `CommandDescriptor` を時間軸で 3 通りにソースできる:

1. **`Stub.Pending`** — バイト列未知（現状: DUKPT 復号・TR-34 のみ）。
2. **MPT200 由来の暫定推測** — 明確にタグ付け（`SpecRef = "§x.y (MPT200-derived, unverified)"`）。UI バッジに当該タグを必ず表示。ASL-NP-37625-01 到着により**この区分は大幅に縮小**し、§8.4/§8.7/§8.9/§8.17/§8.18 は確定バイト列へ移行する。
3. **確定 GPN600 バイト列** — `ASL-NP-37625-01`（コマンド I/F）到着済み。`-03`（セキュリティ）は鍵・暗号部分のみ。

GPN600-001 で既に動作している機能（Km/Auth/PinBlock/OfflinePin）は、対応カタログエントリを既存 `DeviceManager`/`PinService` メソッド呼び出しにバインドする（§0.2 の差異是正を併せて行う）。

### 4.5 レスポンスフレーミングの一元化（仕様で確定）

ASL-NP-37625-01 §3.3/§3.4.1 により、論理フレームは確定した:

- 肯定応答: `'P'`(0x50) | cm | pm | st1 | st0 | [data]。**ペイロードはオフセット 5 から**（旧計画の前提が仕様で裏付けられた）。
- 否定応答: `'N'`(0x4E) | cm | pm | er1 | er0 | [error data]。er1/er0 は ASCII 2 バイト（例 C4 タイムアウト = `43 34`）。C8（EMV txn）は er0 の後に 2 バイトのカーネルエラーコードが続く。
- NFC は肯定 `'p'`(0x70) / 否定 `'n'`(0x6E)。
- 送信フレーム: `LEN(2B)` | command body。body 先頭は `'C'`(0x43, ICRW) または `'c'`(0x63, NFC)。

フレーミング解釈は **descriptor ごとではなく 1 つの共有 `ParseResponse` ヘルパに集約**する。Cp2（§8.18.3）/CnB（§8.17.3）/CnD（§8.17.5）など可変長・KSN/MAC 付きペイロードは、ヘッダ 5 バイトを共有ヘルパで剥がした後に各 descriptor 固有のパーサが処理する（例: Cp2 は header(5) + KSN(10) + 暗号PINブロック(8) + MAC(8)）。

---

## 5. ビルド時エディション機構

### 5.1 3 層スタック

非アクティブモジュールを出荷 EXE から物理的に除外する（コンパイルもリンクもされない）ため、3 層を重ねる。

**層 1 — MSBuild ビルド構成がエディション別コンパイルシンボルを定義。** プロジェクトは SDK スタイルでデフォルトグロビングが有効（csproj に明示的 `<Compile Include>` が一切無いことを確認済み）。各エディションは `<Configuration>` であり、その `<DefineConstants>` に含めるモジュールを列挙する:

```xml
<PropertyGroup Condition="'$(Configuration)'=='Internal'">
  <DefineConstants>$(DefineConstants);MODULE_KMINJECTION;MODULE_DEVICEAUTH;MODULE_PINBLOCK;MODULE_OFFLINEPIN;MODULE_PINOPS;MODULE_EMVL2;MODULE_MAGREAD;MODULE_ICCCONTROL;MODULE_KTLOAD;MODULE_DUKPT;MODULE_FUZZING;MODULE_RAWCOMMAND;EDITION_INTERNAL</DefineConstants>
</PropertyGroup>
<PropertyGroup Condition="'$(Configuration)'=='Security'">
  <DefineConstants>$(DefineConstants);MODULE_KMINJECTION;MODULE_DEVICEAUTH;MODULE_PINBLOCK;MODULE_OFFLINEPIN;MODULE_PINOPS;MODULE_EMVL2;MODULE_MAGREAD;MODULE_ICCCONTROL;EDITION_SECURITY</DefineConstants>
</PropertyGroup>
<PropertyGroup Condition="'$(Configuration)'=='External'">
  <DefineConstants>$(DefineConstants);MODULE_KMINJECTION;MODULE_DEVICEAUTH;MODULE_PINBLOCK;MODULE_OFFLINEPIN;EDITION_EXTERNAL</DefineConstants>
</PropertyGroup>
```

**層 2 — 条件付き `<Compile Remove>` が非アクティブモジュールの .cs をコンパイルから完全に除外。** デフォルトグロビングを **維持** し、非アクティブなものだけ `<Compile Remove>` する（**`<Compile Include>` で再包含する方式は採らない** — グロビングを切ると忘れた Include がモジュールを「無言で」落とし、ビルドは成功するため fail-open になる。Remove 方式は既定が「包含」で、ゲートが明示的かつ fail-safe）。モジュールフォルダ単位で同一シンボルをキーに 1 ItemGroup:

```xml
<ItemGroup Condition="!$(DefineConstants.Contains('MODULE_FUZZING'))">
  <Compile Remove="Modules\Fuzzing\**\*.cs" />
  <Page    Remove="Views\Modules\FuzzingView.xaml" />
</ItemGroup>
```

`<Page Remove>` でモジュールのコンパイル済み BAML もリソースから除外する。

**層 3 — `#if MODULE_XXX` ガードが (a) 各モジュール .cs ファイル本体全体 と (b) レジストリ内の登録行 をラップ。** ファイル本体ガードは belt-and-suspenders（保険）であり、誰かが `<Compile Remove>` を忘れてもシンボル無しのファイルは空コンパイルされ、レジストリは型を参照しない（= fail-safe）。両層は同一シンボルをキーにするため、モジュール 1 つにつきスイッチは正確に 1 つ。

### 5.2 エディションティア例

| エディション（Configuration） | 含むモジュール | 想定配布先 |
|---|---|---|
| `Internal`（Internal-Full） | 全モジュール（Km/Auth/PinBlock/OfflinePin/PinOps/EmvL2/MagRead/IccControl/KtLoad/Dukpt/EncryptedTrack/Fuzzing/Raw） | 社内開発・全機能検証 |
| `Security`（PCILab-Security） | Km/Auth/PinBlock/OfflinePin/PinOps/EmvL2/MagRead/IccControl | PCI ラボ・セキュリティ評価 |
| `External`（Customer-Subset） | Km/Auth/PinBlock/OfflinePin のみ | 外部顧客 |
| `Factory`（任意） | Km/Auth/KtLoad/Dukpt/Fuzzing | 工場ライン・鍵注入工程 |

`Debug-Internal` を開発作業の標準構成とする（全モジュールがコンパイルされ、XAML デザイナのチラつきを回避）。

### 5.3 レジストリは「コンパイルされたモジュールのみ」を見る

`ModuleRegistry.CreateModules` の `#if` ブロックは、エディションに含まれないモジュールでは空にコンパイルされ、当該モジュール型を一切参照しない。除外モジュールの .cs はそもそもコンパイル単位に渡されない（層 2）ので、その型・カタログ・バイト列は IL に出ない。実行時にレジストリが返すのは「そのエディションがコンパイルしたモジュール」のみ。

---

## 6. 既存機能の移行手順

ハードウェア検証済みの GPN600-001 機能（Km 注入・CGQ→CGR→CG7→CG8 認証・PIN ブロック §8.1・オフライン PIN）は **回帰させてはならない**。これらは「書き換え」ではなく「ラップ」で移行する。**ただし §0.2 の差異（D1〜D12）は移行と同時に是正する**（特に PinService の D4/D5/D6/D7、DeviceManager の D1/D2/D3/D10/D11/D12）。

### Step 1: スタイル抽出（挙動変更なし）

`MainWindow.xaml` の `Window.Resources` 内スタイル（CardStyle, PrimaryButton, FluentTabItem/FluentTabControl, Log* タグ, ブラシ・約 24〜305 行）を `Themes/SharedStyles.xaml` に切り出し `App.xaml` でマージ。クリーンリビルドし、見た目・挙動が一切変わらないことを確認。

### Step 2: コントラクト導入

コアに `Modules/ITestModule.cs`, `IModuleHost`, `ModuleContext`, `ICommandCatalog`/`CommandDescriptor`, `ModuleRegistry`, `Stub`, `StepResult` を追加。`DeviceManager` に `IReadOnlyKeyState` を実装する（`HasKe`/`HasKwp` と、`PinBlockModule` 限定で Ke の **コピー** を返す読み取りメソッド。private `_currentKe`/`_currentKwp` と `StoreKe`/`StoreKwp`（`DeviceManager.cs:1236-1257`）はそのまま private に維持。`ClearStoredKeys`（`DeviceManager.cs:1288`）の切断時クリアパスはゲートで決してコンパイルアウトしない）。

### Step 3: PIN Block モジュール移行 + 差異是正 + ハードウェア検証

「PIN Block (AES)」タブの XAML を `Views/Modules/PinBlockView.xaml`（UserControl）へ移設。Click ハンドラをモジュール側へ再配置し、無改変の `DeviceManager.InjectMasterKeyAsync` / `LoadPinKeysAsync` / `CapturePanAsync` / `EncryptPinBlockAsync` / `DecryptPinBlock` を呼ぶ。**この際 D1（CpB=`43 70 42` は -03 §8.1 のコマンドで -01 表に無い旨をコメント明記）・D11/D12（C22 平文・C90 再有効化）を是正**。Km/Auth/PinBlock のハードウェア再検証を行い回帰が無いことを確認。

### Step 4: Km / DeviceAuth / OfflinePin モジュール分離 + PinService 差異是正

Km 注入・デバイス認証を `KmInjectionModule` / `DeviceAuthModule` として独立タブ化。`OfflinePinModule` は既存 `PinService.ExecuteOfflinePinTestAsync` をラップ。**この際 PinService の D4（Cp1 の 0x17 許容削除）・D5（CnQ の 0x03 検証/削除）・D6（CnZ の DF27 検証/削除）・D7（CnF バイパス変種追加）を是正**。各是正は rule 04 の独立 Sonnet レビューを通す。`PinService` の他コードは無改変。

### Step 5: MainWindow を chrome へ縮小

ハードコードタブを削除し `ModuleTabs` をレジストリループで populate。`UpdateConnectionUi(bool)` のボタン名列挙を撤去 — 各モジュールの `OnConnectionChanged(bool)` が自分のコントロールの活性を制御する。

### Step 6: 独立 Sonnet レビュー + ハードウェア再検証（必須・rule 04）

`MainWindow` リファクタは複数ファイル・挙動影響ありのため、外部エディションを切る前に **独立 Sonnet サブエージェントレビュー** と **Km/Auth/PinBlock/OfflinePin のハードウェア再検証** を必須とする。差異是正（D1〜D12）の各々も execution path をトレースして有効性を確認（rule 13）。

---

## 7. フェーズ別ロードマップ

旧 Phase 4「仕様到着後に後埋め」は **actionable な実装タスクへ再編**した。仕様（ASL-NP-37625-01）が到着したため、コマンド実装を具体的フェーズに分解する。

```mermaid
flowchart LR
    P0[Phase 0<br/>足場<br/>レジストリ+共通chrome] --> P1[Phase 1<br/>既存機能のモジュール化<br/>+差異D1〜D12是正]
    P1 --> P2[Phase 2<br/>新規モジュール実装<br/>§8.18/§8.17/§8.4/8.7/8.9]
    P2 --> P3[Phase 3<br/>エディション<br/>ビルド構成]
    P3 --> P4[Phase 4<br/>DUKPT crypto<br/>+ファジング]
```

### Phase 0（a）: モジュールフレームワーク足場

- **成果物**: `ITestModule`/`IModuleHost`/`CommandDescriptor`/`ICommandCatalog`/`ModuleRegistry`/`Stub`/`StepResult`、`Themes/SharedStyles.xaml`（App.xaml マージ）、`IReadOnlyKeyState`（DeviceManager 実装）、共有 `ParseResponse` ヘルパ（§4.5 のフレーム確定版）。
- **完了条件**: フラット UI のままクリーンリビルド成功・スモークテストで挙動不変・スタイルがキー解決される。

### Phase 1（b）: 既存機能のモジュール化 + 仕様差異是正

- **成果物**: `KmInjectionModule`, `DeviceAuthModule`, `PinBlockModule`, `OfflinePinModule`, `EmvL2Module`（既存 Cn0/Cn6/CnZ/CnA/CnB/CnC/CnQ/CnF 部分）を既存 DeviceManager/PinService メソッドへ委譲。**§0.2 の D1〜D12 を是正**（PinService: D4/D5/D6/D7、DeviceManager: D1/D2 命名/D3/D10/D11/D12）。chrome へ縮小した MainWindow。
- **完了条件**: 全既存機能がハードウェアで回帰無し再確認・各差異是正の execution path 検証（rule 13）・独立 Sonnet レビュー APPROVE・`UpdateConnectionUi` のボタン名列挙撤去完了。

### Phase 2（c）: 新規アンロックモジュールの仕様準拠実装

ASL-NP-37625-01 でバイトが確定した新規コマンドを実装する。各 descriptor は §4.2 の要領で実バイト列をバインドし、`SpecRef` に md ファイルを引用する。

- **成果物**:
  - `PinOpsModule`（§8.18）: Cp0=`43 70 30`+mode+digits（既存）、Cp1=`43 70 31`（既存・D4 是正反映）、**Cp2=`43 70 32`（新規・DUKPT PIN ブロック・応答 KSN10+block8+MAC8）**、**Cp3=`43 70 33`（新規・PIN 操作キャンセル）**。Cp2 のホスト側 DUKPT 復号は Phase 4 までスタブ（コマンド送信・応答取得は Phase 2 で完了）。
  - `EmvL2Module`（§8.17 残り）: **CnD=`43 6E 44`（新規・First Action Analysis）**、**CnE=`43 6E 45`（新規・Second Action Analysis）**、**CnP=`43 6E 50`（新規・Get EMV Tag Info）**。
  - `MagReadModule`（§8.4/§8.7）: トラック読取 `43 32 31/32/33`、バッファクリア `43 32 36`、Swipe Enable `43 39 30`、**Swipe Disable `43 39 41`（新規・D10）**。評価 FW 平文経路。
  - `MagEncryptReadModule`（§8.17.9）: **Magnetic Data Notification `43 6E 35`（新規・量産 FW DUKPT 磁気・応答 KSN10+len+data+reserved8+serviceCode3）**。復号は Phase 4。
  - `IccControlModule`（§8.9）: **Power On `43 49 30`[+Vcc]、Power Off `43 49 31`、Status `43 49 32`、Warm Reset `43 49 38`（新規・量産可）**。ATR パース。`43 49 36/37/39`（CI6/CI7/CI9）は評価 FW のみのため別扱い。
- **完了条件**: 各新規コマンドがハードウェアで送受信確認（応答 `'P'`）・可変長応答（KSN/MAC 付き）が共有ヘルパ + 固有パーサで正しくパースされる・暗号化ペイロードは「未復号 hex 表示」で可視化（復号は Phase 4）・独立 Sonnet レビュー APPROVE。

### Phase 3（d）: エディションビルド構成

- **成果物**: `Internal`/`Security`/`External`/`Factory` の各 Configuration + DefineConstants（§5.1 の新モジュール込み）+ 各モジュールの条件付き `<Compile Remove>`/`<Page Remove>`、レジストリの `#if` 反映、CI 用の reflection 検証テスト + ildasm 除外検証スクリプト。
- **完了条件**: 各エディションがクリーンリビルドできる・`External` バイナリに内部専用型（`DukptIpekModule`, `RsaCryptoManager`, `RawCommandModule`, `EmvL2Module` の CnD/CnE 等）が ildasm で **存在しない** ことを確認・reflection テストが各エディションの期待 ModuleId セットと一致。

### Phase 4（e）: DUKPT crypto + ファジング

- **成果物**: `DukptIpekModule`（TR-31/TR-34 鍵注入。コマンドは -03/外部スクリプト依存）、`EncryptedTrackModule`（§8.17.9 応答の DUKPT 復号 + ISO9564 Format 0 PIN ブロック復号）、Cp2/Mag Notification の復号ステップ確定、`FuzzingModule`（§3 フレーム形式・cm/pm 網羅・§7/§9 エラーコード表に基づくファズターゲット — LEN 操作・R-ID トグル・mid-message DLE/EOT 注入・未定義 cm/pm 網羅で error 01 期待）、`RawCommandModule`。
- **完了条件**: DUKPT 復号がテストベクタで検証パス・ファジングが全エラーコード（§7.3/§9）の応答を正しく分類・暫定（MPT200 由来）タグが残っていない・UI から「Awaiting spec」バッジが消える。

---

## 8. テスト戦略

### 8.1 モジュール単位の検証

| 種別 | 方法 |
|---|---|
| バインド済みステップ（既存 Km/Auth/PinBlock/OfflinePin） | ハードウェア接続でエンドツーエンド実行・ログで SEND/RECV と 'P' 応答を確認 |
| 新規バインドステップ（Cp2/Cp3/CnD/CnE/CnP/Mag/ICC） | ハードウェアで送受信・応答バイトが仕様の md レイアウトと一致することを確認 |
| 差異是正（D1〜D12） | 是正前後で execution path をトレース（rule 13）・回帰が無いことを確認 |
| 未復号暗号ペイロード（Cp2/Mag Notification, Phase 2 時点） | KSN/block/MAC が正しい長さで切り出され hex 表示されることを確認 |
| 共通実行パス `RunStep` | バインド有無・タイムアウト・エラー応答（'N' + エラーコード ASCII 2 バイト）でログとエラー処理が一貫することを単体確認 |
| 鍵状態ハンドオフ | 認証後に PinBlock が Ke を取得できること・切断で `ClearStoredKeys` が呼ばれ `SecureClear` されることを確認 |

### 8.2 エディション検証（除外の物理的証明 — 判断 1 の文字通りのテスト）

二重で検証する（いずれも CI 必須）:

1. **ildasm/ILSpy 除外検証**: 各エディションの出荷バイナリを逆アセンブルし、内部専用型名（`DukptIpekModule`, `RsaCryptoManager`, `RawCommandModule`, `EncryptedTrackModule` 等）が `External`/`Security` に **存在しない** ことをアサート。
2. **reflection 登録セット検証**: `ModuleRegistry.CreateModules(...)` がそのエディションの **期待 ModuleId セットと正確に一致** することをアサートするテストを CI に組み込む。

### 8.3 リリースチェックリスト（外部エディションを切る前）

- [ ] クリーンリビルド（rule 14・インクリメンタル禁止）で全エディションがビルド成功。
- [ ] ildasm 検証: 外部エディションに内部専用型が皆無。
- [ ] reflection テスト: 各エディションの ModuleId セットが期待通り。
- [ ] Km/Auth/PinBlock/OfflinePin のハードウェア再検証パス。
- [ ] §0.2 差異是正（D1〜D12）が全件クローズ。
- [ ] 独立 Sonnet レビュー APPROVE（MainWindow リファクタ + 差異是正）。

---

## 9. リスクと未決事項

| # | リスク / 未決事項 | 影響 | 緩和策 |
|---|------------------|------|--------|
| R1 | ~~GPN600 版 `ASL-NP-37625-01` 未着~~ → **到着済み**（Rev B draft）。残るは DUKPT 復号アルゴリズム（-03 依存）と TR-34 セレモニー | コマンドバイトは確定・復号のみ未定 | コマンド実装は Phase 2 で完了・復号は Phase 4 にゲート |
| R2 | G: ネットワークドライブの DUKPT/ICM330 スクリプトがアクセス不能・内容不明 | DUKPT/TR-34 鍵注入の host セレモニーの全容が不明 | `DukptIpekModule` は構造プレースホルダのみ・E2E テスト前に解決必須 |
| R3 | GPN600 コードベースに DUKPT（`DukptCrypto`）・RSA（`RsaCryptoManager`）crypto が未存在 | TR-34/オンライン PIN/暗号化トラック復号を今は完成できない | 内部エディション限定（`#if`）で MPT200 から移植・`IDukptDecryptor` 等の抽象背後に隔離・3DES vs AES-DUKPT は仕様確認まで未確定 |
| R4 | UI リファクタ回帰リスク（イベント配線・`OnMagReadEnabled`/`AlertWindow` 所有・1 分 Ke 失効・Dispatcher マーシャリング） | ハードウェア検証済み挙動の破壊 | ハンドラ移動のみ・Step 3 後にハードウェア再検証・独立 Sonnet レビュー必須 |
| R5 | **§0.2 の差異是正（D1〜D12）が新たな回帰を生む** | 既存「動いていた」フローの破壊 | 各是正を execution path トレース（rule 13）+ 独立レビュー・特に D1（CpB/Cp2 混同）は -03/-01 の 2 コマンドを明確に分離 |
| R6 | レスポンスフレーミングは仕様で確定（offset 5）したが、可変長応答（KSN/MAC 付き）のパースミス | Cp2/CnB/CnD 等のパース誤動作 | 共有ヘルパでヘッダ剥離・固有パーサで KSN(10)/MAC(8) 等を厳密に切り出し・単体テスト |
| R7 | 2 箇所ゲート（ファイル本体 `#if` + `<Compile Remove>`）の同期ずれ | ビルドエラー or モジュール漏れ | モジュール 1 つにつき 1 シンボル・fail-safe 順序・reflection テストで担保 |
| R8 | 鍵状態の `IReadOnlyKeyState` 露出で Ke が広く漏れる懸念 | 機微鍵の漏洩 | コピーを返し読み取り専用・`PinBlockModule` 限定・切断時 SecureClear をゲートで決して外さない |
| R9 | **評価 FW / 量産 FW の挙動差**（§8.4 平文磁気・§8.9 CI6/CI7/CI9 が評価 FW のみ） | 量産機で C22 平文 PAN 取得が失敗・ICC Auto 通信が無応答 | 量産は §8.17.9 暗号磁気・§8.9 の 49 34/35 レガシー T=0/T=1 を正経路とし、評価専用パスはラベル分離 |
| R10 | 暫定（MPT200 由来）値の確定（D4 の 0x17・D5 の 0x03・D6 の DF27） | 仕様非定義値が実機でどう振る舞うか不明 | ハードで観測・仕様準拠（0x18 のみ等）へ収束・観測されれば「デバイス固有」と明記 |
| R11 | エディション増加でビルド/検証マトリクスが増大 | CI コスト増 | 各エディションを ildasm + reflection で機械検証・標準作業は `Debug-Internal` |

---

## 10. 未確認の前提・確認したい点（デフォルト案を併記）

以下はユーザー確認が必要なオープン質問である。仕様到着で多くが actionable になったため、**各項目に「デフォルトで進める案」を併記**し、別段の指示が無ければそのデフォルトで進める。

1. **エディションティアの確定**: デフォルト案 = 4 ティア（`Internal-Full` / `Security`（PCILab-Security）/ `External`（Customer-Subset）/ `Factory`）。新モジュール（PinOps/EmvL2/MagRead/IccControl）は `Security` と `Internal` に含め、`External` は Km/Auth/PinBlock/OfflinePin のみ（§5.2 の表）。確認点: 外部顧客に Km 注入・デバイス認証まで開示してよいか、PCI ラボに EMV CnD/CnE を含めるか。

2. **オンライン PIN / DUKPT のスコープ**: デフォルト案 = Phase 2 で Cp2（`43 70 32`）・Mag Notification（`43 6E 35`）の**コマンド送受信まで実装**し、ホスト側 DUKPT 復号は Phase 4 に回す（コマンドは即実装、復号はゲート）。確認点: DUKPT crypto（3DES vs AES-DUKPT）移植を Phase 4 で踏み込むか、当面「未復号 hex 表示」に留めるか。

3. **G: ドライブの DUKPT/ICM330 スクリプト**: デフォルト案 = `DukptIpekModule` は構造プレースホルダで進め、TR-34/IPEK 注入 E2E は入手後に着手。確認点: 入手経路を確保できるか。

4. **MPT200 由来暫定バイト列の許可**: デフォルト案 = ASL-NP-37625-01 で確定したコマンド（§8.4/§8.7/§8.9/§8.17/§8.18）は**仕様準拠バイト列のみをバインド**し、MPT200 由来の暫定値は使わない。残る暫定値候補（D4 の 0x17・D5 の 0x03・D6 の DF27）は仕様準拠（0x18 のみ等）を既定とし、ハード観測で覆る場合のみ「device-specific, unverified」タグで再導入。確認点: この方針で良いか。

5. **MVVM 採用範囲**: デフォルト案 = 単純モジュールは code-behind、複数ステップフロー（Auth/KtLoad RSA/EMV L2 Cn0→...→CnF/CnE）に限り任意 ViewModel。確認点: チーム内に MVVM 統一の要望はあるか。

6. **タブ粒度**: デフォルト案 = Km/Auth/PinBlock/OfflinePin を**それぞれ独立タブ**に分離（Step 4）し、§8.18 PIN 操作は `PinOpsModule` 1 タブ、§8.17 接触 EMV L2 は `EmvL2Module` 1 タブに集約。確認点: Km/Auth を PinBlock から分離するか同居させるか、PIN 操作 4 コマンド（Cp0/Cp1/Cp2/Cp3）を 1 タブにまとめるか個別ボタンで十分か。

7. **CnF バイパス・CnD/CnE の UI 露出**: デフォルト案 = CnF バイパス（`43 6E 46 30`）はチェックボックスで露出、CnD/CnE はフル EMV トランザクションモジュール（`Internal`/`Security` のみ）に配置。確認点: フル EMV トランザクション（ARQC/オンライン認証）をテストツール範囲に含めるか。

8. **Kt ロード（§3.1）の操作者編集可否**: デフォルト案 = 仕様到着時の判断として保留（MPT200 TMN は hidden/read-only/ハードコード）。確認点: GPN600 `KtLoadModule` で Kt フィールドを操作者編集可能にするか。
