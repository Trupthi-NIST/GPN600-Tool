# EncryptPinBlockAsync

デバイス内部にバッファされた PIN と PAN を AES-128 ECB（Kwp）で暗号化した ISO 9564-1 フォーマット 4 の PIN ブロックを取得する（CpB コマンド）。

## Signature

```csharp
// DeviceManager.cs:541
public async Task<DeviceCommandResult> EncryptPinBlockAsync()
```

## Responsibility

CpB コマンド（ASCII 'C' 0x70 0x42、3 バイト）をデバイスへ送信する（スペック §8.1）。  
デバイスは PIN バッファと PAN バッファの内容を AES-ECB(Kwp) で暗号化した 16 バイトの PIN ブロックを返す。  
コマンド成功後、デバイスは PIN データおよびデバイス内部の Kwp を消去する。  
ホストは 16 バイトの暗号化 PIN ブロックを `_lastEncryptedPinBlock` に保存し、後続の `DecryptPinBlock` で使用できるようにする。

## Parameters

なし。

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, NO_ERROR, Data = byte[16]` | 正常完了、16 バイトの暗号化 PIN ブロック | CpB positive かつ ResponseData.Length ≥ 21 | `DeviceManager.cs:575` |
| `Success = true, NO_ERROR, Data = null` | CpB positive だがペイロード不足 | ResponseData.Length < 21（警告ログのみ） | `DeviceManager.cs:569` |
| `Success = false, DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | 呼び出し時点で接続されていない | `DeviceManager.cs:543` |
| `Success = false, NEGATIVE_RESPONSE_ERROR (0x0100)` | デバイス拒否（PIN/PAN 未取得等） | CpB に対して negative response を返した | `DeviceManager.cs:549` |
| `Success = false, REPLY_TIMEOUT (0x0009)` | タイムアウト | 10 秒以内に応答なし（PinBlockTimeoutMs） | `DeviceManager.cs:547` |

## Preconditions

- デバイスが接続済みであること
- `LoadPinKeysAsync` が完了し、Kwp がデバイスに注入済みであること
- `CapturePinEntryAsync`（Cp0）完了後、カード所有者が PIN を入力して Enter を押済みであること
- `CapturePanAsync`（C90→C22）が完了し、PAN がデバイスバッファに保持されていること
- C22 positive 後 5 秒以内に呼び出すこと（デバイスが PAN バッファを 5 秒後に消去）

## Postconditions

- On success: `_lastEncryptedPinBlock` に 16 バイトの暗号化 PIN ブロックが保存される。デバイス内部の PIN データおよび Kwp が消去される。
- On failure: `_lastEncryptedPinBlock` は変更されない。デバイスの状態は不定（PIN/PAN バッファがクリアされている可能性がある）。

## Internal Call Flow

1. `DeviceManager.cs:543` 接続チェック
2. `DeviceManager.cs:547` → `ExecuteCommand({ 'C', 0x70, 0x42 }, PinBlockTimeoutMs=10000)` — CpB 送信
3. `DeviceManager.cs:559` レスポンスレイアウト確認: `'P' 70H 42H st1 st0 + 16bytes`（合計 ≥21 バイト）
4. `DeviceManager.cs:561` `Buffer.BlockCopy(response, 5, encryptedPinBlock, 0, 16)` — 16 バイト抽出
5. `DeviceManager.cs:563` → `StoreLastEncryptedPinBlock(encryptedPinBlock)` — ホスト側保存

See [flowcharts/encrypt-pin-block/overview.md](../flowcharts/encrypt-pin-block/overview.md) for detailed flowchart.

## Side Effects

- `_lastEncryptedPinBlock` フィールドが更新される（成功時）
- デバイス内部の PIN データと Kwp が消去される（CpB 実行後）
- OnLogMessage イベントが複数回発火する

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| DEVICE_NOT_CONNECTED_ERROR (0x0003) | 未接続 | Connect してから再実行 |
| NEGATIVE_RESPONSE_ERROR (0x0100) | PIN または PAN データがデバイスに存在しない（error 02/04）| Capture PAN（C90→C22）と Capture PIN（Cp0）を先に実行し、PIN 入力と PAN 取得が完了していることを確認 |
| REPLY_TIMEOUT (0x0009) | タイムアウト | デバイス接続状態を確認 |

## Related APIs

- `LoadPinKeysAsync` — Kwp のデバイス注入（前提条件）
- `CapturePinEntryAsync` — PIN バッファへの PIN 収集（前提条件）
- `CapturePanAsync` — PAN バッファへの PAN 収集（前提条件）
- `DecryptPinBlock` — 本 API で取得した暗号化 PIN ブロックのホスト側復号

## Related Documents

- Flowchart: [flowcharts/encrypt-pin-block/overview.md](../flowcharts/encrypt-pin-block/overview.md)
- External spec: `ASL-NP-37625-03_PreD.docx` §8.1（CpB コマンド、p.34–35 の暗号化アルゴリズム）
