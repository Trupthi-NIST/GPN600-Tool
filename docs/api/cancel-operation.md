# CancelOperation

デバイスで実行中のコマンドを中断するよう要求する同期メソッド。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:1139
public DeviceOperationResult CancelOperation()
```

## Responsibility

接続中のデバイスに対して `NidecLibWrapper.CancelCommand` を呼び出し、進行中のコマンド（PINPAD入力待ち Cp0 / C22ポーリング / Cpb長時間待機など）を中断させる。何も実行中でない場合でも成功を返す（NidecLib側でno-opとして処理される）。

## Parameters

なし

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, ErrorCode = NO_ERROR` | キャンセル受理 | `CancelCommand` が `NO_ERROR` を返した場合 | `DeviceManager.cs:1156` |
| `Success = false, ErrorCode = DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | `IsConnected == false` で呼び出された場合 | `DeviceManager.cs:1142` |
| `Success = false, ErrorCode = <err>` | NidecLibがエラーを返した | `CancelCommand` が非ゼロを返した場合 | `DeviceManager.cs:1160` |
| `Success = false, ErrorCode = UNKNOWN_ERROR (0x0018)` | 例外発生 | P/Invoke呼び出し中に例外が捕捉された場合 | `DeviceManager.cs:1165` |

## Preconditions

- `IsConnected == true` であること

## Postconditions

- On success: デバイス側の進行中コマンドが中断される。`DeviceManager` 内部の `IsConnected` などの状態は変化しない
- On failure: 内部状態は変化しない

## Internal Call Flow

1. `DeviceManager.cs:1141` — `IsConnected` をチェックし、未接続なら即座に `DEVICE_NOT_CONNECTED_ERROR` を返す
2. `DeviceManager.cs:1152` — `NidecLibWrapper.CancelCommand(_connectedPortName)` を呼び出す
3. `DeviceManager.cs:1153` — `NO_ERROR` の場合: SUCCログを出力して成功を返す
4. `DeviceManager.cs:1158` — 非ゼロの場合: `GetErrorMessage` でメッセージを取得してWARNログを出力し失敗を返す

詳細なフローチャートは [flowcharts/cancel-operation/overview.md](../flowcharts/cancel-operation/overview.md) を参照。

## Side Effects

- `OnLogMessage` イベント経由でログエントリを出力する（INFO / SUCC / WARN / ERROR）
- `DeviceManager` 内部状態の変化なし（接続状態、鍵データはそのまま）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| `DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続時に呼び出した | `IsConnected` を確認してから呼び出す |
| `UNKNOWN_ERROR (0x0018)` | P/Invoke例外 | NidecLib.dllの状態を確認する |

## Related APIs

- `ConnectUsbDeviceAsync` — 接続の確立（CancelOperationはこの後にのみ有効）
- `CapturePinEntryAsync` — キャンセル対象のコマンド例（Cp0 PINPAD待機）
- `CapturePanAsync` — キャンセル対象のコマンド例（C22ポーリング）

## Related Documents

- Flowchart: [flowcharts/cancel-operation/overview.md](../flowcharts/cancel-operation/overview.md)
