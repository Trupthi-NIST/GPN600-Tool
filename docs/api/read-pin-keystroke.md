# ReadPinKeystrokeAsync

デバイスの PIN 入力バッファから次のキーストロークを 1 件読み出す診断コマンド（Cp1）。

## Signature

```csharp
// DeviceManager.cs:464
public async Task<DeviceCommandResult> ReadPinKeystrokeAsync()
```

## Responsibility

Cp1 コマンド（ASCII 'C' 0x70 0x31、3 バイト）をデバイスへ送信し、PIN 入力バッファの先頭 1 エントリを取得する。  
`response[5]` の値でキーストロークの種別を判定する：0x20 = 数字（実際の値はマスク済み）、0x18 = Enter 押下。  
4 桁 PIN の場合は Cp1 を 5 回成功させると（4 × 0x20 + 1 × 0x18）、6 回目は negative（Np102、キュー空）になる。  
本コマンドはデバッグ／診断用途であり、通常の §8.1 フローには含まれない。

## Parameters

なし。

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, NO_ERROR` | キーストローク取得成功 | positive response かつペイロード ≥6 バイト | `DeviceManager.cs:488` |
| `Success = false, DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | 呼び出し時点で接続されていない | `DeviceManager.cs:466` |
| `Success = false, NEGATIVE_RESPONSE_ERROR (0x0100)` | バッファ空または PIN 未入力 | デバイスが Np102 等の negative を返した | `DeviceManager.cs:473` |
| `Success = true` (ResponseData が短い) | ペイロード不足の警告 | positive だが ResponseData.Length < 6 | `DeviceManager.cs:481` |

## Preconditions

- デバイスが接続済みであること
- `CapturePinEntryAsync` 完了後、カード所有者が PIN を入力して Enter を押した後であること

## Postconditions

- On success: バッファの先頭エントリが 1 件消費される（キュー destructive の可能性あり — 後述の UNKNOWN 参照）
- On failure: バッファ状態は変化しない（キュー空の場合は元々エントリなし）

## Internal Call Flow

1. `DeviceManager.cs:466` 接続チェック
2. `DeviceManager.cs:469` コマンドバイト組み立て: `{ 0x43, 0x70, 0x31 }`
3. `DeviceManager.cs:471` → `ExecuteCommand(cmd, 5000)` — NidecLibWrapper 経由で送信
4. `DeviceManager.cs:481` ペイロード長チェック（≥6 バイト）
5. `DeviceManager.cs:488` `response[5]` を 0x20（数字）/ 0x18（Enter）/ その他で分岐してログ出力

See [flowcharts/read-pin-keystroke/overview.md](../flowcharts/read-pin-keystroke/overview.md) for detailed flowchart.

## Side Effects

- OnLogMessage イベントが発火する（SUCC または WARN レベル）
- PIN バッファへの副作用の有無は未確認（UNKNOWN — 下記参照）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| DEVICE_NOT_CONNECTED_ERROR (0x0003) | 未接続 | Connect してから再実行 |
| NEGATIVE_RESPONSE_ERROR (0x0100) | キュー空または PIN 未入力 | Cp0 後に Enter が押されているか確認。4 桁なら 5 回目以降は negative が正常 |

## UNKNOWN: Cp1 の破壊性

Cp1 の呼び出しが `EncryptPinBlockAsync`（CpB）で使用される PIN データを破壊するかどうかは、現時点でハードウェア上での検証が未完了である。通常の §8.1 フロー（Cp0 → PAN 取得 → CpB）では Cp1 を呼ばないことを推奨する。

## Related APIs

- `CapturePinEntryAsync` — PINPAD 開放（Cp0）
- `EncryptPinBlockAsync` — PIN ブロック暗号化（CpB）。Cp1 との干渉は未確認

## Related Documents

- Flowchart: [flowcharts/read-pin-keystroke/overview.md](../flowcharts/read-pin-keystroke/overview.md)
- External spec: `ASL-NP-37625-03_PreD.docx` §8.1
