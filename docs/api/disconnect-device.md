# DisconnectDeviceAsync

接続中のGPN600-001 ICCRをUSBから切断し、保持していた鍵データをすべてクリアする非同期メソッド。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:148
public async Task<DeviceOperationResult> DisconnectDeviceAsync()
```

## Responsibility

デバイスが接続中であることを確認した上で、`NidecLibWrapper.DisconnectDevice` を呼び出してUSB接続を解除する。切断成功後はトレースログを閉じ、メモリ上の鍵データ（Ke / Kwa / Kwp / 暗号化PINブロック）をすべてゼロクリアし、内部状態（`_connectedPortName`、`CurrentDeviceInfo`、`IsConnected`）をリセットする。

## Parameters

なし

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, ErrorCode = NO_ERROR` | 切断成功 | `DisconnectDevice` が `NO_ERROR` を返した場合 | `DeviceManager.cs:185` |
| `Success = false, ErrorCode = DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | `IsConnected == false` で呼び出された場合 | `DeviceManager.cs:152` |
| `Success = false, ErrorCode = <errorCode>` | NidecLib切断失敗 | `DisconnectDevice` が非ゼロを返した場合 | `DeviceManager.cs:194` |
| `Success = false, ErrorCode = ACCESS_VIOLATION_ERROR (0x000D)` | 例外発生 | `Task.Run` ブロック内で例外が捕捉された場合 | `DeviceManager.cs:207` |

## Preconditions

- `IsConnected == true` であること

## Postconditions

- On success: `IsConnected == false`, `_connectedPortName == string.Empty`, `CurrentDeviceInfo` が空の `DeviceInfo` にリセットされる, `OnConnectionStateChanged(false)` が発火する, Ke / Kwa / Kwp / 暗号化PINブロックがゼロクリアされる, トレースログが閉じられる
- On failure (DisconnectDevice非ゼロ返却): `IsConnected` は変化なし, 鍵データはクリアされない
- On failure (例外): `IsConnected` は変化なし, 鍵データはクリアされない

## Internal Call Flow

1. `DeviceManager.cs:150` — `IsConnected` をチェックし、未接続なら即座に `DEVICE_NOT_CONNECTED_ERROR` を返す
2. `DeviceManager.cs:162` — `Task.Run` でバックグラウンドスレッドに処理を移す
3. `DeviceManager.cs:166` — `NidecLibWrapper.DisconnectDevice(_connectedPortName)` を呼び出す
4. `DeviceManager.cs:172` — 成功時: `NidecLibWrapper.TraceClose(_connectedPortName)` を呼び出す（失敗してもWARNのみ）
5. `DeviceManager.cs:178` — `ClearStoredKeys()` で Ke / Kwa / Kwp / 暗号化PINブロックをゼロクリアする
6. `DeviceManager.cs:179` — `_connectedPortName = string.Empty`, `CurrentDeviceInfo = new DeviceInfo()`, `IsConnected = false` を設定する

詳細なフローチャートは [flowcharts/disconnect-device/overview.md](../flowcharts/disconnect-device/overview.md) を参照。

## Side Effects

- `IsConnected` を `false` にセットし `OnConnectionStateChanged(false)` を発火させる（成功時）
- `_connectedPortName` を `string.Empty` にリセットする（成功時）
- `CurrentDeviceInfo` を空インスタンスにリセットする（成功時）
- `_currentKe` / `_currentKwa` / `_currentKwp` / `_lastEncryptedPinBlock` をゼロクリアする（成功時）
- トレースログファイルを閉じる（成功時、失敗してもWARNのみ）
- `OnLogMessage` イベント経由でログエントリを出力する

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| `DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 切断時点で未接続 | 呼び出し側で `IsConnected` を確認してから呼び出す |
| `ACCESS_VIOLATION_ERROR (0x000D)` | P/Invoke呼び出し中の例外 | NidecLib.dll の状態を確認する |

## Related APIs

- `ConnectUsbDeviceAsync` — 接続の確立
- `CheckConnectionStatus` — 接続状態の確認
- `ClearStoredKeys` — 内部呼び出し: 鍵データのクリア

## Related Documents

- Flowchart: [flowcharts/disconnect-device/overview.md](../flowcharts/disconnect-device/overview.md)
