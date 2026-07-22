# ExecuteOfflinePinTestAsync

ICCカードに対してEMV Level-2トランザクション処理を実行し、オフラインPIN検証を行う。

## Signature

```csharp
// from Services/PinService.cs:34
public async Task<PinTestResult> ExecuteOfflinePinTestAsync()
```

## Responsibility

デバイスに挿入されたICCカードに対して、EMV Level-2コマンドシーケンス（Cn0 → Cn6 → CnZ → CnA → CnB → CnC → CnQ）を実行してトランザクション情報を取得し、続けてオフラインPINフロー（Cp0 → Cp1ポーリング → CnF）を実行してPINを検証する。カードが検出されない場合は最大5回まで再試行する。

## Parameters

本メソッドはパラメータを持たない。CAPKはコンストラクタで設定された `_currentCapk` フィールドを使用する（`SetCapkConfig` で変更可能）。

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `PinTestResult { Success = true }` | PIN検証成功 | CnF応答の先頭バイトが `0x50`（'P'） | `PinService.cs:330` |
| `PinTestResult { Success = false, Message = "PIN verification: FAILED — incorrect PIN (remaining attempts: N)" }` | PIN不一致、残試行あり | CnF応答の先頭バイトが `0x4E`（'N'）、応答[5]≠0 | `PinService.cs:340` |
| `PinTestResult { Success = false, Message = "PIN verification: FAILED — card blocked..." }` | カードブロック済み | CnF応答の先頭バイトが `0x4E`（'N'）、応答[5]==0 | `PinService.cs:339` |
| `PinTestResult { Success = false, Message = "Card detection failed after 5 attempts..." }` | カード未検出（5回再試行後） | CnA後にアプリが0件、5回上限到達 | `PinService.cs:59` |
| `PinTestResult { Success = false, Message = "PIN input was cancelled by user" }` | ユーザーによるキャンセル | Cp1ポーリングでkeyCode `0x19` 受信 | `PinService.cs:418` |
| `PinTestResult { Success = false, Message = "PIN input timeout..." }` | PINタイムアウト | 最大600回ポーリング到達、またはC4エラー応答 | `PinService.cs:384,423` |
| `PinTestResult { Success = false, Message = "..." }` | その他コマンド失敗 | 各コマンド（Cn0/Cn6/CnZ/CnB/CnC/CnQ/Cp0/CnF）のエラー | 各コマンド送信直後 |
| `PinTestResult { Success = false, Message = "Exception: ..." }` | 予期せぬ例外 | `Task.Run` 内の最外部 catch | `PinService.cs:76` |

## Preconditions

- `DeviceManager.IsConnected == true`（接続済み）
- ICCカードがデバイスに挿入されていること
- `_currentCapk` に有効なCAPK情報が設定されていること（デフォルト: Mastercard RID `A0000000 03`、インデックス `0x99`）

## Postconditions

- 成功時: `PinTestResult.Success == true`、PINが正しいことが確認済み
- 失敗時: `PinTestResult.Success == false`、`Message` に失敗理由が設定される
- いずれの場合もデバイス接続状態は変化しない

## Internal Call Flow

1. `PinService.cs:36` `Task.Run` でバックグラウンドスレッドに移行
2. `PinService.cs:49` `ExecuteEMVLevel2Commands(result, terminalCapabilitiesByte2: 0x98)` を呼び出し（フェーズA）
3. `PinService.cs:52` 失敗かつ "No applications found" の場合、最大5回まで500ms待機して再試行
4. `PinService.cs:72` フェーズA成功後 `ExecuteOfflinePinFlow(result)` を呼び出し（フェーズB）
5. `ExecuteOfflinePinFlow`: Cp0送信 → `ExecutePinPolling` でCp1ポーリング → CnF送信 → 応答解析

詳細は [flowcharts/execute-offline-pin-test/overview.md](../flowcharts/execute-offline-pin-test/overview.md) を参照。

## Side Effects

- `DeviceManager.TraceWrite` によりNidecLib内部トレースログに各ステップが記録される
- `DeviceManager.Log` によりUI側ロググリッドにステップ情報が表示される
- デバイスのICCカードリーダーモジュールがEMV Level-2トランザクション状態に遷移する

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| Cn0失敗 (`DeviceCommandResult.Success == false`) | メモリ初期化コマンドのNegative Response / タイムアウト | デバイス接続状態を確認して再実行 |
| Cn6失敗 | 日時設定コマンドのエラー | 同上 |
| CnZ失敗 | 端末設定コマンドのエラー | 同上 |
| CnA失敗（コマンド失敗） | アプリ探索コマンドのエラー | 同上 |
| CnA成功、アプリ0件 | カード未挿入またはAID不一致 | カードを挿入して再試行（最大5回自動リトライ） |
| CnB失敗 | カードデータ読み出しエラー | カードを再挿入して再試行 |
| CnC失敗 | CAPKセット失敗 | CAPKパラメータを確認 |
| CnQ失敗 / パース失敗 | トランザクション情報取得エラー | デバイス状態を確認 |
| Cp0失敗 | PINPADオープン失敗 | デバイスをリセットして再試行 |
| Cp1: C4エラー | デバイス側のPINP入力タイムアウト | PIN入力を迅速に行う |
| Cp1: 600回到達 | PIN入力最大待機時間超過 | より短時間でPINを入力する |
| CnF失敗 | PIN検証コマンドのエラー | デバイス接続状態を確認 |
| `0x4E` 応答 + 残試行0 | カードブロック | カードを交換する |

## Related APIs

- `ExecuteSetEmvConfigAsync` — CnCのみを単独実行するCAPKセットアップ API
- `DeviceManager.ExecuteCommand` — 全コマンドの送受信プリミティブ

## Related Documents

- Flowchart: [flowcharts/execute-offline-pin-test/overview.md](../flowcharts/execute-offline-pin-test/overview.md)
- External spec: `ASL-NP-37625-01` §8.17, §8.18（GPN600 -01 Interface Spec）
- External spec: `ASL-NP-37625-03_PreD.docx` §6, §7（Security Spec）
