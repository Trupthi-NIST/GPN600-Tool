# ExecuteSetEmvConfigAsync

CnCコマンド（Set EMV Config）を単独で送信して、デバイスにCAPKを設定する。

## Signature

```csharp
// from Services/PinService.cs:87
public async Task<bool> ExecuteSetEmvConfigAsync(CapkConfig capk = null)
```

## Responsibility

`BuildCnCCommand` でTLVエンコードされた `CnC` コマンドバイト列を構築し、`DeviceManager.ExecuteCommand` 経由でデバイスに送信する。応答の先頭バイトが `0x50`（'P'）であれば成功とみなす。フルの Offline PIN テストを実行せずにCAPK設定のみを行いたい場合に使用する。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|---|---|---|---|---|
| 1 | capk | `CapkConfig` | in | 設定するCAPK。`null` の場合は `CapkConfig.GetDefaultConfig()` を使用 | null許容 |

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `true` | CnC成功 | 応答データ[0] == `0x50` | `PinService.cs:105` |
| `false` | CnC失敗（コマンドエラー） | `DeviceCommandResult.Success == false` | `PinService.cs:100` |
| `false` | CnC失敗（予期しない応答） | 応答データ[0] != `0x50` | `PinService.cs:115` |
| `false` | 例外 | `Task.Run` 内の catch 節 | `PinService.cs:121` |

## Preconditions

- `DeviceManager.IsConnected == true`（接続済み）
- `CapkConfig` のフィールド（`Rid`、`Modulus`、`Exponent`、`Hash`）が非 null であること

## Postconditions

- 成功時（`true`）: デバイスにCAPKが設定済みの状態になる
- 失敗時（`false`）: デバイスのCAPK状態は不定（以前の設定が残っている可能性あり）

## Internal Call Flow

1. `PinService.cs:96` `BuildCnCCommand(capk)` でコマンドバイト列を構築
2. `PinService.cs:97` `DeviceManager.ExecuteCommand(commandC, 5000)` でデバイスに送信
3. `PinService.cs:98` `responseC.Success` を確認
4. `PinService.cs:104` 応答データ[0] を `0x50` と比較して結果を返す

詳細は [flowcharts/execute-set-emv-config/overview.md](../flowcharts/execute-set-emv-config/overview.md) を参照。

## Side Effects

- `DeviceManager.TraceWrite` によりトレースログにCnCコマンドの詳細（RID、インデックス、鍵長）が記録される
- `DeviceManager.Log` によりUI側ロググリッドに結果が表示される
- デバイス内部のCAPKレジスタが更新される（成功時）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| `DeviceCommandResult.Success == false` | コマンド送信失敗（Negative Response、タイムアウト等） | デバイス接続を確認して再試行 |
| 予期しない応答（先頭バイトが `0x50` 以外） | デバイスがCAPKを拒否 | CAPKのModulus/Hash/Exponentの正確性を確認 |
| 例外 | `BuildCnCCommand` 内でのバッファ構築エラー等 | `CapkConfig` のフィールドが null でないことを確認 |

## Related APIs

- `ExecuteOfflinePinTestAsync` — CnCを内部で呼び出すフルテストフロー
- `DeviceManager.ExecuteCommand` — コマンド送受信プリミティブ

## Related Documents

- Flowchart: [flowcharts/execute-set-emv-config/overview.md](../flowcharts/execute-set-emv-config/overview.md)
- External spec: `ASL-NP-37625-01` §8.17（CnC コマンド定義）
