# GetDllVersion

NidecLib.dllのリビジョン文字列を取得する同期メソッド。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:242
public string GetDllVersion()
```

## Responsibility

`NidecLibWrapper.GetDllRevision()` を呼び出し、DLLのバージョン文字列を返す。例外が発生した場合はエラーログを出力し `"Error"` を返す。NidecLibから `null` が返った場合は `"Unknown"` にフォールバックする。接続状態に依存しない（常に呼び出し可能）。

## Parameters

なし

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| バージョン文字列（例: `"1.0.0.0"`） | DLLのリビジョン | `GetDllRevision` が非null文字列を返した場合 | `DeviceManager.cs:246` |
| `"Unknown"` | DLLがnullを返した | `GetDllRevision` が `null` を返した場合 | `DeviceManager.cs:246` |
| `"Error"` | 例外発生 | P/Invoke呼び出し中に例外が捕捉された場合 | `DeviceManager.cs:250` |

## Preconditions

- `NidecLib.dll` が実行ファイルと同ディレクトリに存在すること（ない場合は例外が発生し `"Error"` を返す）

## Postconditions

- 内部状態の変化なし（副作用のない参照のみのメソッド）

## Internal Call Flow

1. `DeviceManager.cs:245` — `NidecLibWrapper.GetDllRevision()` を呼び出す
2. `DeviceManager.cs:246` — `null` の場合は `"Unknown"` にフォールバックして返す
3. `DeviceManager.cs:249` — 例外発生時はWARNログを出力し `"Error"` を返す

詳細なフローチャートは [flowcharts/get-dll-version/overview.md](../flowcharts/get-dll-version/overview.md) を参照。

## Side Effects

- 例外発生時のみ: `OnLogMessage` 経由でERRORログを出力する

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| 戻り値 `"Error"` | DllNotFoundException など例外発生 | `NidecLib.dll` が実行ファイルと同ディレクトリに存在するか確認する |

## Related APIs

- `ConnectUsbDeviceAsync` — `IsDllAvailable` が内部で `GetDllRevision` を呼び出す

## Related Documents

- Flowchart: [flowcharts/get-dll-version/overview.md](../flowcharts/get-dll-version/overview.md)
