# CheckConnectionStatus

NidecLibにデバイスの接続状態を問い合わせ、内部状態を同期する同期メソッド。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:215
public bool CheckConnectionStatus()
```

## Responsibility

`_connectedPortName` が空でないことを前提として、`NidecLibWrapper.CheckConnection` を呼び出す。返却値が内部の `IsConnected` と異なる場合は同期処理を行う。接続が失われていた場合はポート名とデバイス情報をクリアし、WARNログを出力する。

## Parameters

なし

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `true` | デバイスは接続中 | `CheckConnection` が `true` を返した場合 | `DeviceManager.cs:233` |
| `false` | ポート名未設定 | `_connectedPortName` が空の場合（事前チェック） | `DeviceManager.cs:218` |
| `false` | デバイスは未接続 | `CheckConnection` が `false` を返した場合 | `DeviceManager.cs:233` |
| `false` | 例外発生 | `CheckConnection` 呼び出し中に例外が捕捉された場合 | `DeviceManager.cs:238` |

## Preconditions

特になし（`_connectedPortName` が空の場合は即座に `false` を返す）

## Postconditions

- On `true` (接続確認): `IsConnected` は `true` のまま変化なし（または `true` に更新）
- On `false` (切断検出): `IsConnected == false`, `_connectedPortName == string.Empty`, `CurrentDeviceInfo` が空にリセットされ, `OnConnectionStateChanged(false)` が発火する, WARNログが出力される
- On exception: `false` を返す、内部状態は変化なし

## Internal Call Flow

1. `DeviceManager.cs:217` — `_connectedPortName` が空なら即座に `false` を返す
2. `DeviceManager.cs:222` — `NidecLibWrapper.CheckConnection(_connectedPortName)` を呼び出す
3. `DeviceManager.cs:223` — 戻り値が `IsConnected` と異なれば同期処理を開始する
4. `DeviceManager.cs:225` — `IsConnected = isConnected` を設定（`OnConnectionStateChanged` が発火）
5. `DeviceManager.cs:226` — 切断の場合: `_connectedPortName = string.Empty`, `CurrentDeviceInfo = new DeviceInfo()`, WARNログ出力

詳細なフローチャートは [flowcharts/check-connection-status/overview.md](../flowcharts/check-connection-status/overview.md) を参照。

## Side Effects

- 切断が検出された場合: `IsConnected` を `false` にセットし `OnConnectionStateChanged(false)` を発火させる
- 切断が検出された場合: `_connectedPortName` を `string.Empty` にリセットする
- 切断が検出された場合: `CurrentDeviceInfo` を空インスタンスにリセットする
- 切断が検出された場合: `OnLogMessage` 経由でWARNログを出力する
- 注意: 鍵データ (`_currentKe` 等) はクリアされない（`DisconnectDeviceAsync` との違い）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| 例外（戻り値 `false`） | P/Invoke呼び出し中の例外 | ログを確認してNidecLib.dllの状態を調べる |

## Related APIs

- `ConnectUsbDeviceAsync` — 接続の確立
- `DisconnectDeviceAsync` — 意図的な切断（鍵データもクリアする）

## Related Documents

- Flowchart: [flowcharts/check-connection-status/overview.md](../flowcharts/check-connection-status/overview.md)
