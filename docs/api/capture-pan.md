# CapturePanAsync

磁気ストライプリーダーを有効化（C90）し、カードスワイプを最大 20 回ポーリング（C22）して PAN をデバイス内部バッファに取得する。

## Signature

```csharp
// DeviceManager.cs:510
public async Task<DeviceCommandResult> CapturePanAsync()
```

## Responsibility

C90 コマンド（ASCII 'C' '9' '0'、3 バイト）を送信して磁気ストライプリーダーを有効化し、positive 受信後に `OnMagReadEnabled` イベントを発火させる。  
その後 C22 コマンド（ASCII 'C' '2' '2'、3 バイト）を 500ms 間隔で最大 20 回ポーリングし、最初の positive response でポーリングを終了する。  
PAN はデバイス内部バッファに保存され、以後 5 秒以内に `EncryptPinBlockAsync`（CpB）を呼び出す必要がある。  
ポーリング終了時に `OnMagSwipePollingEnded(success)` を発火する。

## Parameters

なし。

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, NO_ERROR` | カードスワイプ検出、PAN 取得 | C22 ポーリングで positive を受信 | `DeviceManager.cs:758` または `DeviceManager.cs:773` |
| `Success = false, DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | 呼び出し時点で接続されていない | `DeviceManager.cs:512` |
| `Success = false, NEGATIVE_RESPONSE_ERROR (0x0100)` | C90 デバイス拒否 | C90 に対して negative が返った | `DeviceManager.cs:519` |
| `Success = false, REPLY_TIMEOUT (0x0009)` | ポーリングタイムアウト | 20 回の C22 ポーリングで positive なし | `DeviceManager.cs:784` |
| `Success = false, その他エラー` | C22 ハードエラー | NO_ERROR でも NEGATIVE_RESPONSE_ERROR でもないエラーコード | `DeviceManager.cs:748` |

## Preconditions

- デバイスが接続済みであること
- PIN 鍵がロード済みであること（`LoadPinKeysAsync` = CGS/CGT）
- §8.1 の正典フローは「LoadPinKeys → 本工程（C90/C22 で PAN 取得）→ `CapturePinEntryAsync`（Cp0 で PIN 入力）→ `EncryptPinBlockAsync`（CpB）」の順。PAN 取得は PIN 入力より前に行う。Cp0 は本工程の後工程であり、前提ではない。

## Postconditions

- On success: デバイス内部バッファに PAN が保持される。`OnMagSwipePollingEnded(true)` が発火。5 秒以内に `EncryptPinBlockAsync` を呼ぶこと。
- On failure: `OnMagSwipePollingEnded(false)` が発火。デバイスの磁気リーダー状態は不定。

## Internal Call Flow

1. `DeviceManager.cs:512` 接続チェック
2. `DeviceManager.cs:516` → `ExecuteCommand({ 'C','9','0' }, MagEnableTimeoutMs=5000)` — C90 送信
3. `DeviceManager.cs:525` → `OnMagReadEnabled?.Invoke()` — UI へ「カードをスワイプしてください」通知
4. `DeviceManager.cs:529` → `PollForCardSwipeAsync()` — C22 ポーリングループ（最大 20 × 500ms）
5. `DeviceManager.cs:532` → `OnMagSwipePollingEnded?.Invoke(pollResult.Success)` — UI へ終了通知

`PollForCardSwipeAsync` 内部では、C22 response が positive（`response[0] == 'P'`）であれば即座にループを終了する（`DeviceManager.cs:766`）。

See [flowcharts/capture-pan/overview.md](../flowcharts/capture-pan/overview.md) for detailed flowchart.

## Side Effects

- `OnMagReadEnabled` イベントが発火する（C90 positive 後）
- `OnMagSwipePollingEnded` イベントが発火する（ポーリング終了時）
- OnLogMessage イベントが複数回発火する

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| DEVICE_NOT_CONNECTED_ERROR (0x0003) | 未接続 | Connect してから再実行 |
| NEGATIVE_RESPONSE_ERROR (0x0100) | C90 デバイス拒否 | デバイスの状態を確認。磁気リーダーが利用可能か確認 |
| REPLY_TIMEOUT (0x0009) | 10 秒以内に未スワイプ | カードを磁気ストライプ面でスワイプしてリトライ |
| その他 | C22 ハードエラー | ログのエラーコードを確認。デバイス再接続を検討 |

## Related APIs

- `CapturePinEntryAsync` — §8.1 フローにおける後工程（Cp0）。PAN 取得の次に PIN を入力する
- `EncryptPinBlockAsync` — PAN 取得後 5 秒以内に呼び出す必要がある（CpB）

## Related Documents

- Flowchart: [flowcharts/capture-pan/overview.md](../flowcharts/capture-pan/overview.md)
- External spec: `ASL-NP-37625-03_PreD.docx` §8.1（C90／C22 コマンド定義）
