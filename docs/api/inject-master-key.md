# InjectMasterKeyAsync

デバイスへマスター鍵（Km）を注入する。TR-31 AES-128 形式で Km を Kt 下に暗号化し、CGʹ コマンド（47H 60H）としてデバイスへ送信する。

## Signature

```csharp
// from Models/Device/DeviceManager.cs:264
public async Task<DeviceCommandResult> InjectMasterKeyAsync(string ktHex, string kmHex)
```

## Responsibility

仕様書 §6.2 に従い、工場出荷時（またはバージン状態）のデバイスへ Km を1回だけ恒久注入する。
Km を Kt 下に TR-31 AES-128 形式でラップし、コマンド `'C' 'G' 0x60` + 144 バイト TR-31 ブロックとして送信する。
デバイスが応答した時点で、Km はデバイス内のセキュア記憶域へ不可逆的に書き込まれる。
既に Km が設定済みのデバイスへ再送してもポジティブ応答が返り、Km は変更されない（べき等性）。
kt/km の秘密バイト列は `finally` ブロックで `Aes128Crypto.SecureClear` により必ずゼロ消去される。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|------|------|-----------|-------------|-------------|
| 1 | `ktHex` | `string` | in | 一時鍵 Kt の16進数文字列 | 32文字（16バイト相当）の16進文字列。null/空・桁数違い・非16進文字は不可 |
| 2 | `kmHex` | `string` | in | マスター鍵 Km の16進数文字列 | 32文字（16バイト相当）の16進文字列。同上 |

## Return Values

| Value | Meaning | Condition | Source |
|-------|---------|-----------|--------|
| `Success = true, ErrorCode = 0x0000` | Km 注入成功（デバイスがポジティブ応答） | デバイス接続済み、Kt/Km 正常、コマンド受理 | `DeviceManager.cs:301` |
| `Success = false, ErrorCode = 0x0003` | デバイス未接続 | `IsConnected == false` | `DeviceManager.cs:267` |
| `Success = false, ErrorCode = 0x0012` | Kt パラメータ不正 | ktHex が null/空または32文字以外 | `DeviceManager.cs:270` |
| `Success = false, ErrorCode = 0x0012` | Km パラメータ不正 | kmHex が null/空または32文字以外 | `DeviceManager.cs:273` |
| `Success = false, ErrorCode = 0x0100` | デバイスがネガティブ応答を返した | CG` に対するデバイスのネガティブ応答 | `DeviceManager.cs:1205` |
| `Success = false, ErrorCode = 0x0018` | 例外発生 | TR-31 暗号化または NidecLib 呼び出し中に例外 | `DeviceManager.cs:319` |

## Preconditions

- `IsConnected == true`（USB 接続済み、デバイス初期化コマンド C0@2 送信済み）
- Kt はデバイスに事前設定された16バイト AES-128 一時鍵と一致していること
- Km は注入する16バイト AES-128 マスター鍵

## Postconditions

- On success: デバイス内に Km が恒久書き込みされる（以後の CG` はべき等な no-op）。`_currentKe` / `_currentKwa` は本関数では変更されない。
- On failure: デバイス状態は変化しない。ktBytes / kmBytes / encrypted は SecureClear 済み。

## Internal Call Flow

1. `DeviceManager.cs:267` — `IsConnected` チェック
2. `DeviceManager.cs:269` — `Aes128Crypto.IsValidHexString(ktHex, 16)` 検証
3. `DeviceManager.cs:272` — `Aes128Crypto.IsValidHexString(kmHex, 16)` 検証
4. `DeviceManager.cs:286` — `Aes128Crypto.HexStringToBytes` で Kt / Km をバイト列に変換
5. `DeviceManager.cs:289` — `Tr31Aes128Crypto.EncryptKeKeyAes128(ktBytes, kmBytes, ...)` でTR-31 ブロック生成（ヘッダ `D0144K1AD00N0000`）
6. `DeviceManager.cs:292` — コマンドバイト列構築: `'C' 'G' 0x60` + 144バイトTR-31
7. `DeviceManager.cs:299` — `ExecuteCommand(command)` でデバイスへ送信（タイムアウト 5000ms）
8. `DeviceManager.cs:324-328` — `finally` ブロックで ktBytes / kmBytes / encrypted を SecureClear

詳細なフローチャートは [flowcharts/inject-master-key/overview.md](../flowcharts/inject-master-key/overview.md) を参照。

## Side Effects

- `OnLogMessage` イベント発火（INFO / SUCC / ERROR）
- `NidecLibWrapper.TraceWrite` によるトレースログ書き込み（`GPN600-001.log`）
- デバイス内セキュア記憶域への Km 書き込み（成功時・不可逆）

## Error Handling

| Error Code | Cause | Recommended Action |
|------------|-------|--------------------|
| `0x0003` DEVICE_NOT_CONNECTED_ERROR | USB 未接続 | Connect してから再実行 |
| `0x0012` INVALID_PARAMETER_ERROR | Kt または Km の形式不正 | UI で32文字の16進文字列を入力させる |
| `0x0100` NEGATIVE_RESPONSE_ERROR | デバイスが CGʹ を拒否 | デバイスログを確認。Kt の値が間違っている可能性 |
| `0x0018` UNKNOWN_ERROR | 例外（暗号化失敗、NidecLib クラッシュ等） | 例外メッセージをログで確認 |

## Related APIs

- `ExecuteAuthenticationSequenceAsync` — Km 注入後に実行する認証シーケンス
- `Tr31Aes128Crypto.EncryptKeKeyAes128` — TR-31 ブロック生成（`Tr31Aes128Crypto.cs:27`）

## Related Documents

- Flowchart: [flowcharts/inject-master-key/overview.md](../flowcharts/inject-master-key/overview.md)
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.2
