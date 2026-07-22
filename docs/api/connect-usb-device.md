# ConnectUsbDeviceAsync

USBポート経由でGPN600-001 ICCRへ接続し、ベンダー初期化コマンドを送信する非同期メソッド。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:72
public async Task<DeviceConnectionResult> ConnectUsbDeviceAsync(string pid = Gpn600UsbPid, uint serialNumber = 0)
```

## Responsibility

デバイスが未接続であることを確認した上で、`NidecLibWrapper.ConnectDevice` を呼び出してUSB接続を確立する。接続成功後はデバイス情報を更新し、`OnConnectionStateChanged` イベントを発火させる。さらにベンダー初期化コマンド（C0@2 = `43 30 40 32`）を非ファタルで送信し、Security CPUをコマンド受付可能状態にする。接続試行前にトレースログを開く。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|---|---|---|---|---|
| 1 | `pid` | `string` | in | USB Product ID文字列 | デフォルト値 `"1105"` (GPN600-001 PID) |
| 2 | `serialNumber` | `uint` | in | シリアル番号 (0 = 任意) | 0指定で最初に見つかったデバイスに接続 |

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, ErrorCode = NO_ERROR` | 接続成功 | `ConnectDevice` が `NO_ERROR` を返した場合 | `DeviceManager.cs:116` |
| `Success = false, ErrorCode = DEVICE_ALREADY_CONNECTED_ERROR (0x0004)` | 既に接続済み | `IsConnected == true` で呼び出された場合 | `DeviceManager.cs:76` |
| `Success = false, ErrorCode = <errorCode>` | NidecLib接続失敗 | `ConnectDevice` が非ゼロを返した場合 | `DeviceManager.cs:128` |
| `Success = false, ErrorCode = ACCESS_VIOLATION_ERROR (0x000D)` | 例外発生 | `Task.Run` ブロック内で例外が捕捉された場合 | `DeviceManager.cs:140` |

## Preconditions

- `NidecLib.dll` が実行ファイルと同ディレクトリに存在すること
- `IsConnected == false` であること

## Postconditions

- On success: `IsConnected == true`, `_connectedPortName` にシリアル番号が設定される, `CurrentDeviceInfo` が更新される, `OnConnectionStateChanged(true)` が発火する, ベンダー初期化コマンドの送信が試みられる
- On failure: `IsConnected` は変化なし, 内部状態は変更されない

## Internal Call Flow

1. `DeviceManager.cs:74` — `IsConnected` をチェックし、接続済みなら即座に `DEVICE_ALREADY_CONNECTED_ERROR` を返す
2. `DeviceManager.cs:90` — `Task.Run` でバックグラウンドスレッドに処理を移す
3. `DeviceManager.cs:90` — `NidecLibWrapper.TraceOpen("0", "GPN600-001.log")` を呼び出す
4. `DeviceManager.cs:97` — `NidecLibWrapper.ConnectDevice("USB", pid, serialNumber, serialNumberOut)` を呼び出す
5. `DeviceManager.cs:99` — 戻り値が `NO_ERROR` の場合、`_connectedPortName` / `CurrentDeviceInfo` / `IsConnected` を更新する
6. `DeviceManager.cs:114` — `SendDeviceInitCommand()` を呼び出してC0@2を送信する（失敗しても続行）

詳細なフローチャートは [flowcharts/connect-usb-device/overview.md](../flowcharts/connect-usb-device/overview.md) を参照。

## Side Effects

- `_connectedPortName` に接続シリアル番号を設定する（成功時）
- `CurrentDeviceInfo` を新しい `DeviceInfo` インスタンスで更新する（成功時）
- `IsConnected` プロパティを更新し、`OnConnectionStateChanged` イベントを発火させる（成功時）
- `OnLogMessage` イベント経由でログエントリを出力する
- トレースログファイル `GPN600-001.log` を開く（失敗しても続行）
- C0@2ベンダー初期化コマンドをデバイスに送信する（成功時、失敗しても続行）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| `DEVICE_ALREADY_CONNECTED_ERROR (0x0004)` | `ConnectUsbDeviceAsync` 呼び出し時点で既に接続済み | 呼び出し側で `IsConnected` を確認してから呼び出す |
| `CANNOT_OPEN_PORT_ERROR (0x0002)` | 指定PIDのUSBデバイスが見つからない | デバイスのUSB接続と電源を確認する |
| `DEVICE_ALREADY_CONNECTED_ERROR (0x0004)` | NidecLib内部で接続済みを検出 | 上記に同じ |
| `ACCESS_VIOLATION_ERROR (0x000D)` | P/Invoke呼び出し中の例外（DLL不存在など） | `NidecLib.dll` が実行ファイルと同ディレクトリに存在するか確認する |

## Related APIs

- `DisconnectDeviceAsync` — 接続の解除
- `CheckConnectionStatus` — 接続状態の確認
- `SendDeviceInitCommand` — 内部呼び出し: ベンダー初期化コマンド送信

## Related Documents

- Flowchart: [flowcharts/connect-usb-device/overview.md](../flowcharts/connect-usb-device/overview.md)
- External spec: `ASL-NP-37625-03` §6.4（認証前提条件）
