# LoadPinKeysAsync

デバイスに対して PIN 用暗号鍵 Ke（CGS コマンド）と PIN ラッピング鍵 Kwp（CGT コマンド）を順に注入する。スペック §6.6、§6.7 に相当する 2 段階の鍵ロード操作をアトミックに実行する。

## Signature

```csharp
// DeviceManager.cs:348
public async Task<DeviceCommandResult> LoadPinKeysAsync(
    string masterKeyHex, string keHex = null, string kwpHex = null)
```

## Responsibility

マスター鍵（Km）で Ke をラップした TR-31 ブロックを CGS（47H 53H）でデバイスへ注入し、  
次に Ke で Kwp をラップした TR-31 ブロックを CGT（47H 54H）でデバイスへ注入する。  
Kwp は以後のホスト側 PIN ブロック復号（`DecryptPinBlock`）のためにホストの `_currentKwp` に保持される。  
keHex / kwpHex が省略された場合、それぞれ暗号論的乱数で自動生成する。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|---|---|---|---|---|
| 1 | masterKeyHex | string | in | マスター鍵 Km の16進数文字列 | 32 文字（16 バイト）、非 null |
| 2 | keHex | string | in | PIN 用暗号鍵 Ke の16進数文字列（省略可） | 32 文字（16 バイト）、空/null で自動生成 |
| 3 | kwpHex | string | in | PIN ラッピング鍵 Kwp の16進数文字列（省略可） | 32 文字（16 バイト）、空/null で自動生成 |

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, NO_ERROR` | 正常完了 | CGS・CGT ともにデバイスが positive を返し、Kwp 保存完了 | `DeviceManager.cs:397` |
| `Success = false, DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | 呼び出し時点で接続されていない | `DeviceManager.cs:352` |
| `Success = false, INVALID_PARAMETER_ERROR (0x0012)` | パラメータ不正 | Km が null/空/32文字以外、または Ke/Kwp が指定されたが不正形式 | `DeviceManager.cs:355`, `DeviceManager.cs:372`, `DeviceManager.cs:378` |
| `Success = false, NEGATIVE_RESPONSE_ERROR (0x0100)` | デバイス拒否 | CGS または CGT でデバイスが negative response を返した | `DeviceManager.cs:384` または `DeviceManager.cs:389` |
| `Success = false, UNKNOWN_ERROR (0x0018)` | 例外 | 暗号処理中に例外が発生した | `DeviceManager.cs:408` |

## Preconditions

- デバイスが接続済みであること（`IsConnected == true`）
- デバイス認証シーケンス（`ExecuteAuthenticationSequenceAsync`）が完了し、Km がデバイスに注入済みであること

## Postconditions

- On success: `_currentKwp` に Kwp が保存される。`_lastEncryptedPinBlock` がクリアされる。デバイス側に Ke・Kwp が注入済みとなる。
- On failure: `_currentKwp` および `_lastEncryptedPinBlock` は変更されない（途中失敗の場合、CGS 成功後 CGT 失敗でも Kwp は更新されない）。

## Internal Call Flow

1. `DeviceManager.cs:352` 接続チェック、`DeviceManager.cs:354` Km 形式チェック
2. `DeviceManager.cs:383` → `EncryptAndInjectKeyAsync(masterKeyBytes, providedKe, 0x53, "Ke (PIN)")` — Ke を TR-31 ラップして CGS 送信
3. `DeviceManager.cs:388` → `EncryptAndInjectKeyAsync(keBytes, providedKwp, 0x54, "Kwp")` — Kwp を TR-31 ラップして CGT 送信
4. `DeviceManager.cs:392` → `StoreKwp(kwpBytes)` — Kwp をホスト側フィールドに保存
5. `DeviceManager.cs:393` → `ClearLastEncryptedPinBlock()` — 旧 PIN ブロックを消去

`EncryptAndInjectKeyAsync` 内部では `Tr31Aes128Crypto.EncryptKeKeyAes128`（CGS）または `Tr31Aes128Crypto.EncryptKwpKeyAes128`（CGT）で 144 バイト TR-31 ブロックを生成し、`ExecuteCommand` 経由で `NidecLib.dll` へ渡す。

See [flowcharts/load-pin-keys/overview.md](../flowcharts/load-pin-keys/overview.md) for detailed flowchart.

## Side Effects

- `_currentKwp` フィールドが更新される（成功時のみ）
- `_lastEncryptedPinBlock` がクリアされる（成功時）
- OnLogMessage イベントが複数回発火する
- `NidecLib.dll` の TraceWrite に中間値が記録される（Km 平文は記録しない）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| DEVICE_NOT_CONNECTED_ERROR (0x0003) | 未接続 | Connect してから再実行 |
| INVALID_PARAMETER_ERROR (0x0012) | Km/Ke/Kwp の形式不正 | 32 文字の16進数文字列を指定する |
| NEGATIVE_RESPONSE_ERROR (0x0100) | CGS または CGT でデバイス拒否 | Km が正しいか確認。デバイスの鍵状態を確認する |
| UNKNOWN_ERROR (0x0018) | 暗号処理例外 | ログの例外メッセージを確認 |

## Related APIs

- `ExecuteAuthenticationSequenceAsync` — Km 注入（CGʹ）および認証（CGQ→CGR→CG7→CG8）の前提条件
- `EncryptPinBlockAsync` — 本 API 完了後に呼び出す PIN ブロック暗号化
- `DecryptPinBlock` — 本 API で保存した Kwp を使ってホスト側で PIN ブロック復号

## Related Documents

- Flowchart: [flowcharts/load-pin-keys/overview.md](../flowcharts/load-pin-keys/overview.md)
- External spec: `ASL-NP-37625-03_PreD.docx` §6.6（CGS）、§6.7（CGT）
