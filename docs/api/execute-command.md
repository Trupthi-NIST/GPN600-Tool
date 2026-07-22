# ExecuteCommand

デバイスへのコマンド送受信プリミティブ。接続状態の検証、P/Invoke呼び出し、ログ記録、Negative Response判定をまとめて行う。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:1174
public DeviceCommandResult ExecuteCommand(byte[] commandData, uint timeoutMs = CommandTimeoutMs)
```

`CommandTimeoutMs` のデフォルト値は `5000`（5秒）。

## Responsibility

全デバイスコマンド操作の共通送受信レイヤー。接続済み確認・パラメータ検証を行い、`NidecLibWrapper.ExecuteCommand`（P/Invoke）を呼び出してコマンドを送受信する。送受信バイト列をHEX形式でUIログに記録し、Negative Response（応答先頭バイト `'N'`）を検出した場合はエラーとして返す。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|---|---|---|---|---|
| 1 | commandData | `byte[]` | in | 送信するコマンドバイト列 | null および長さ0は不可 |
| 2 | timeoutMs | `uint` | in | タイムアウト（ミリ秒）。省略時は5000ms | 0以上 |

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `DeviceCommandResult { Success = true }` | コマンド成功 | P/Invokeエラーなし、かつPositive Response | `DeviceManager.cs:1214` |
| `DeviceCommandResult { Success = false, ErrorCode = 0x0003 }` | デバイス未接続 | `IsConnected == false` | `DeviceManager.cs:1177` |
| `DeviceCommandResult { Success = false, ErrorCode = 0x0012 }` | パラメータ不正 | `commandData` が null または空 | `DeviceManager.cs:1179` |
| `DeviceCommandResult { Success = false, ErrorCode = err }` | P/Invokeエラー | `NidecLibWrapper.ExecuteCommand` が `NO_ERROR` 以外を返した | `DeviceManager.cs:1194` |
| `DeviceCommandResult { Success = false, ErrorCode = 0x0100 }` | Negative Response | 応答先頭バイトが `'N'`（`0x4E`） | `DeviceManager.cs:1208` |
| `DeviceCommandResult { Success = false, ErrorCode = 0x000D }` | アクセス違反 / 例外 | P/Invoke呼び出し中に例外発生 | `DeviceManager.cs:1225` |

### エラーコード定数一覧（`NidecLibWrapper.cs`）

| 定数名 | 値 | 意味 |
|---|---|---|
| `NO_ERROR` | `0x0000` | 成功 |
| `DEVICE_NOT_CONNECTED_ERROR` | `0x0003` | デバイス未接続 |
| `INVALID_PARAMETER_ERROR` | `0x0012` | 無効なパラメータ |
| `NEGATIVE_RESPONSE_ERROR` | `0x0100` | デバイスNegative Response |
| `ACCESS_VIOLATION_ERROR` | `0x000D` | アクセス違反 / 予期せぬ例外 |

## Preconditions

- `IsConnected == true`（満たさない場合は `DEVICE_NOT_CONNECTED_ERROR` を返す）
- `commandData != null && commandData.Length > 0`（満たさない場合は `INVALID_PARAMETER_ERROR` を返す）

## Postconditions

- 成功時: `DeviceCommandResult.ResponseData` にデバイスからの応答バイト列が格納される
- 失敗時: `DeviceCommandResult.ResponseData` は `null`（ただし Negative Response の場合は応答データが格納される）
- デバイス接続状態は変化しない

## Internal Call Flow

1. `DeviceManager.cs:1176` `IsConnected` をチェック → false なら即 `Fail(0x0003, ...)` を返す
2. `DeviceManager.cs:1178` `commandData` をチェック → null/空なら即 `Fail(0x0012, ...)` を返す
3. `DeviceManager.cs:1183` 受信バッファ `byte[8192]` を確保
4. `DeviceManager.cs:1184` `OnLogMessage("SEND", ...)` で送信バイトをUIログに記録
5. `DeviceManager.cs:1186` `NidecLibWrapper.ExecuteCommand` を呼び出し（P/Invoke）
6. `DeviceManager.cs:1190` 戻り値 `err != NO_ERROR` なら `Fail(err, ...)` を返す
7. `DeviceManager.cs:1197` 受信長で応答バイト列をコピー
8. `DeviceManager.cs:1199` `OnLogMessage("RECV", ...)` で受信バイトをUIログに記録
9. `DeviceManager.cs:1201` `IsNegativeResponse(response)` → 先頭バイトが `'N'` なら `NEGATIVE_RESPONSE_ERROR` を返す
10. `DeviceManager.cs:1214` 成功 `DeviceCommandResult` を返す

詳細は [flowcharts/execute-command/overview.md](../flowcharts/execute-command/overview.md) を参照。

## Side Effects

- `OnLogMessage` イベント（UIロググリッド）に送信バイト列（`SEND`）と受信バイト列（`RECV`）がHEX表記で記録される
- エラー時は `OnLogMessage("ERROR", ...)` も発火される

## Related Notes: SendDeviceInitCommand

`SendDeviceInitCommand` (`DeviceManager.cs:793`) はデバイス接続直後に自動的に呼び出される非公開メソッドで、`ExecuteCommand` の最初のユーザーではない。送信内容は `C0@2`（`43 30 40 32`）。仕様書（`ASL-NP-37625-03`）には記載がなく、チームの知見に基づくベンダー固有の初期化コマンドである。失敗は警告ログに記録されるが非致命的（処理を継続する）。

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| `0x0003` DEVICE_NOT_CONNECTED | 接続前に呼び出された | 接続シーケンスを完了してから呼び出す |
| `0x0012` INVALID_PARAMETER | commandData が null または空 | 呼び出し元でコマンドバイト列を確認する |
| `0x0009` REPLY_TIMEOUT | デバイス応答なし | タイムアウト値を増やすか、デバイスの状態を確認する |
| `0x0100` NEGATIVE_RESPONSE | デバイスがエラーを返した | `GetNegativeResponseMessage` でエラーコードを確認 |
| `0x000D` ACCESS_VIOLATION | P/Invoke中に例外発生（DLL未ロード等） | `NidecLib.dll` が実行ファイルと同じディレクトリにあることを確認 |

## Related APIs

- `NidecLibWrapper.ExecuteCommand` — このメソッドが呼び出すP/Invokeエントリーポイント (`NidecLibWrapper.cs:74`)
- `NidecLibWrapper.IsNegativeResponse` — Negative Response判定ロジック (`NidecLibWrapper.cs:114`)
- `NidecLibWrapper.CancelCommand` — 実行中のコマンドをキャンセルするP/Invoke (`NidecLibWrapper.cs:87`)

## Related Documents

- Flowchart: [flowcharts/execute-command/overview.md](../flowcharts/execute-command/overview.md)
- External spec: `ASL-NP-37625-03_PreD.docx` §5（応答フォーマット — Positive/Negative Response）
