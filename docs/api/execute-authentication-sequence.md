# ExecuteAuthenticationSequenceAsync

CGQ → CGR → CG7 → CG8 の4ステップ相互認証シーケンスを実行し、デバイスの真正性を確認する。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:813
public async Task<DeviceCommandResult> ExecuteAuthenticationSequenceAsync(
    string masterKeyHex, string keHex = null, string kwaHex = null)
```

## Responsibility

仕様書 §6.4、§6.5、§7.1、§7.2 に定義された4ステップ相互認証を順次実行する。

1. **CGQ（0x51）**: Ke を Km 下に TR-31 ラップしてデバイスへ注入する。
2. **CGR（0x52）**: Kwa を Ke 下に TR-31 ラップしてデバイスへ注入する。
3. **CG7（0x37）**: デバイスから AES-ECB(Kwa, RndDt_A) を受信し、ホスト側で復号する。
4. **CG8（0x38）**: ホストが RndDt_B を生成してインターリーブ混合データを AES-ECB(Kwa) で暗号化して送信し、デバイス応答の AES-ECB(Kwa, RndDt_B) をバイト比較で検証する。

keHex / kwaHex を省略した場合、`Aes128Crypto.GenerateRandomKey(16)` で都度フレッシュなランダム鍵を生成する（§3.8 に基づき同一鍵の再利用をデバイスは拒否する）。

成功後は `_currentKe` にKeを保持し、後続のPIN鍵ロード（CGS）で再利用できる。

**警告**: CG8 のネガティブ応答が3回連続すると Km が消去されデバイスが永久ロックされる（§7.2）。本関数は自動リトライを行わない。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|------|------|-----------|-------------|-------------|
| 1 | `masterKeyHex` | `string` | in | マスター鍵 Km の16進数文字列 | 32文字（16バイト相当）必須。null/空・形式不正は不可 |
| 2 | `keHex` | `string` | in | 鍵暗号化鍵 Ke（省略可） | null または32文字16進文字列。省略時は自動生成 |
| 3 | `kwaHex` | `string` | in | 認証鍵 Kwa（省略可） | null または32文字16進文字列。省略時は自動生成 |

## Return Values

| Value | Meaning | Condition | Source |
|-------|---------|-----------|--------|
| `Success = true, ErrorCode = 0x0000` | 相互認証成功（デバイスが真正） | 4ステップ全て正常完了、RndDt_B 一致 | `DeviceManager.cs:873` |
| `Success = false, ErrorCode = 0x0003` | デバイス未接続 | `IsConnected == false` | `DeviceManager.cs:817` |
| `Success = false, ErrorCode = 0x0012` | masterKeyHex 不正 | null/空または32文字以外 | `DeviceManager.cs:820` |
| `Success = false, ErrorCode = 0x0012` | keHex 不正 | 指定されたが形式が不正 | `DeviceManager.cs:840` |
| `Success = false, ErrorCode = 0x0012` | kwaHex 不正 | 指定されたが形式が不正 | `DeviceManager.cs:845` |
| `Success = false, ErrorCode = 0x0100` | CGQ/CGR のネガティブ応答 | デバイスが Ke または Kwa 注入を拒否 | `DeviceManager.cs:943` |
| `Success = false, ErrorCode = 0x0100` | CG7 失敗 | デバイスがチャレンジ要求を拒否 | `DeviceManager.cs:985` |
| `Success = false, ErrorCode = 0x0100` | CG8 ネガティブ応答 | デバイスが相互認証を拒否（Km消去リスク） | `DeviceManager.cs:1055` |
| `Success = false, ErrorCode = 0x0017` | CG7 応答長不足 | レスポンスが21バイト未満 | `DeviceManager.cs:990` |
| `Success = false, ErrorCode = 0x0017` | CG8 応答長不足 | レスポンスが21バイト未満 | `DeviceManager.cs:1067` |
| `Success = false, ErrorCode = 0x0017` | RndDt_B 不一致 | デバイスが復号した RndDt_B がホスト生成値と不一致 | `DeviceManager.cs:1083` |
| `Success = false, ErrorCode = 0x0018` | 例外発生 | 暗号処理または NidecLib 呼び出し中に例外 | `DeviceManager.cs:888` |

## Preconditions

- `IsConnected == true`（USB 接続済み、C0@2 送信済み）
- Km 注入済み（`InjectMasterKeyAsync` が1回成功していること）
- masterKeyHex がデバイスに注入済みの Km と一致していること
- 前回の認証から1分以内（デバイス側 §7.2 ウィンドウ）。新セッションでは Connect 直後に実行すること

## Postconditions

- On success: `_currentKe` に Ke が保存される。`masterKeyBytes` / `providedKe` / `providedKwa` / `kwaBytes` / `rndDtA` は SecureClear 済み。
- On failure: 途中のステップで失敗した場合、既に送信済みの鍵（Ke / Kwa）はデバイス内に残る可能性がある。CG8 ネガティブが累積3回に達した場合は Km 消去。

## Internal Call Flow

1. `DeviceManager.cs:817` — `IsConnected` チェック
2. `DeviceManager.cs:819` — `Aes128Crypto.IsValidHexString(masterKeyHex, 16)` 検証
3. `DeviceManager.cs:835` — `Aes128Crypto.HexStringToBytes` で masterKeyHex 変換
4. `DeviceManager.cs:851` — `EncryptAndInjectKeyAsync(masterKeyBytes, providedKe, 0x51, "Ke")` — CGQ 実行
5. `DeviceManager.cs:854` — `StoreKe(keBytes)` — `_currentKe` に保存
6. `DeviceManager.cs:857` — `EncryptAndInjectKeyAsync(keBytes, providedKwa, 0x52, "Kwa")` — CGR 実行
7. `DeviceManager.cs:860` — `StoreKwa(kwaBytes)` — `_currentKwa` に保存
8. `DeviceManager.cs:863` — `RequestChallengeDataAsync(kwaBytes)` — CG7 実行、RndDt_A 取得
9. `DeviceManager.cs:868` — `ExecuteMutualAuthenticationAsync(kwaBytes, rndDtA)` — CG8 実行
10. `DeviceManager.cs:893-899` — `finally`: masterKeyBytes / providedKe / providedKwa / kwaBytes / rndDtA を SecureClear

詳細は [flowcharts/execute-authentication-sequence/overview.md](../flowcharts/execute-authentication-sequence/overview.md) を参照。

## Side Effects

- `_currentKe` フィールドへ Ke を保存（後続の PIN 鍵ロードで使用）
- `_currentKwa` フィールドへ Kwa を保存（認証中のみ。disconnect 時に SecureClear）
- `OnLogMessage` イベント発火（INFO / SUCC / ERROR / SEND / RECV）
- `NidecLibWrapper.TraceWrite` によるトレースログ書き込み
- デバイス内に Ke・Kwa を書き込み（各コマンド成功時）

## Error Handling

| Error Code | Cause | Recommended Action |
|------------|-------|--------------------|
| `0x0003` DEVICE_NOT_CONNECTED_ERROR | USB 未接続 | Connect してから再実行 |
| `0x0012` INVALID_PARAMETER_ERROR | masterKeyHex / keHex / kwaHex の形式不正 | 32文字16進文字列を入力させる |
| `0x0100` NEGATIVE_RESPONSE_ERROR（CGQ/CGR） | Ke / Kwa 注入をデバイスが拒否 | Km の値が正しいか確認。ログの NpXXX コードを参照 |
| `0x0100` NEGATIVE_RESPONSE_ERROR（CG8） | 相互認証失敗。**累積3回でKm消去・デバイスブリック** | 直ちに停止。Km の値を再確認してから1回のみ再試行 |
| `0x0017` INVALID_DATA_ERROR（CG7/CG8応答長） | レスポンスが21バイト未満 | NidecLib のバージョンまたはデバイスファームウェアを確認 |
| `0x0017` INVALID_DATA_ERROR（RndDt_B不一致） | デバイスが偽物または Kwa が不一致 | デバイスの真正性を確認。Kwa 自動生成オプションを使用 |
| `0x0018` UNKNOWN_ERROR | 例外 | 例外メッセージをログで確認 |

## Related APIs

- `InjectMasterKeyAsync` — 本関数の前提条件として Km 注入が必要
- `LoadPinKeysAsync` — 認証後に `_currentKe` を使って Ke(PIN) / Kwp を注入
- `Tr31Aes128Crypto.EncryptKeKeyAes128` — CGQ の TR-31 ブロック生成（`Tr31Aes128Crypto.cs:27`）
- `Tr31Aes128Crypto.EncryptKwaKeyAes128` — CGR の TR-31 ブロック生成（`Tr31Aes128Crypto.cs:35`）
- `Aes128Crypto.GenerateRandomKey` — Ke / Kwa / RndDt_B のランダム生成（`Aes128Crypto.cs:85`）

## Related Documents

- Flowchart: [flowcharts/execute-authentication-sequence/overview.md](../flowcharts/execute-authentication-sequence/overview.md)
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.4, §6.5, §7.1, §7.2
