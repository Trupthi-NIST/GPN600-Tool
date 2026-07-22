# DecryptPinBlock

ホスト側で ISO 9564-1 フォーマット 4 の暗号化 PIN ブロックを Kwp で復号し、平文 PIN を取り出す（同期処理）。

## Signature

```csharp
// DeviceManager.cs:594
public DeviceCommandResult DecryptPinBlock(string panString)
```

## Responsibility

スペック §8.1（p.34–35）に従い、3 ステップで PIN ブロックを復号する。  
1. AES-128 ECB で `_lastEncryptedPinBlock` を Kwp 復号 → Intermediate Block B  
2. Intermediate Block B XOR PAN フィールド → Intermediate Block A  
3. AES-128 ECB で Intermediate Block A を Kwp 復号 → 平文 PIN フィールド  
4. 平文 PIN フィールドの nibble を解析（コントロール nibble 0x4、長さ nibble 4〜12）して PIN 文字列を返す。  
本 API はデバイス通信を行わない純粋なホスト側 CPU 処理である。

## Parameters

| # | Name | Type | Direction | Description | Constraints |
|---|---|---|---|---|---|
| 1 | panString | string | in | PAN の数字文字列 | 1〜19 桁の数字のみ（スペース・ハイフン除去後） |

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, NO_ERROR, Data = ASCII(PIN)` | 復号成功、平文 PIN | 全ステップ成功、コントロール nibble 0x4、長さ nibble 4〜12 | `DeviceManager.cs:633` |
| `Success = false, INVALID_PARAMETER_ERROR (0x0012)` | 事前条件未満 | Kwp が null（Load PIN Keys 未実行）| `DeviceManager.cs:597` |
| `Success = false, INVALID_PARAMETER_ERROR (0x0012)` | 事前条件未満 | `_lastEncryptedPinBlock` が null（Encrypt PIN Block 未実行） | `DeviceManager.cs:600` |
| `Success = false, INVALID_PARAMETER_ERROR (0x0012)` | PAN 不正 | null/空、長さ 1〜19 外、数字以外の文字を含む | `DeviceManager.cs:603`, `DeviceManager.cs:607`, `DeviceManager.cs:609` |
| `Success = false, UNKNOWN_ERROR (0x0018)` | 復号例外 | コントロール nibble ≠ 0x4、長さ nibble 範囲外、PAN／Kwp 不一致などの例外 | `DeviceManager.cs:644` |

## Preconditions

- `LoadPinKeysAsync` が完了し、`_currentKwp` が非 null であること
- `EncryptPinBlockAsync` が完了し、`_lastEncryptedPinBlock` が非 null であること
- panString が有効な数字文字列（1〜19 桁）であること

## Postconditions

- On success: `DeviceCommandResult.Data` に ASCII エンコードされた平文 PIN が格納される。`_currentKwp`・`_lastEncryptedPinBlock` は変化しない（複数回呼び出し可能）。
- On failure: ホスト側状態は変化しない。

## Internal Call Flow

1. `DeviceManager.cs:597` `_currentKwp` null チェック
2. `DeviceManager.cs:600` `_lastEncryptedPinBlock` null チェック
3. `DeviceManager.cs:603` PAN null チェック、`DeviceManager.cs:607` 長さチェック、`DeviceManager.cs:609` 数字チェック
4. `DeviceManager.cs:622` → `BuildIso9564PanField(trimmedPan)` — ISO 9564-1 PAN フィールド（16 バイト）構築
5. `DeviceManager.cs:623` → `Aes128Crypto.DecryptAes128(_currentKwp, _lastEncryptedPinBlock)` → Intermediate B
6. `DeviceManager.cs:625` Intermediate B XOR panField → Intermediate A（16 バイト）
7. `DeviceManager.cs:629` → `Aes128Crypto.DecryptAes128(_currentKwp, intermediateA)` → 平文 PIN フィールド
8. `DeviceManager.cs:630` → `ExtractPinFromField(plainPinField)` — nibble 解析、コントロール nibble 検証

See [flowcharts/decrypt-pin-block/overview.md](../flowcharts/decrypt-pin-block/overview.md) for detailed flowchart.

## Side Effects

- OnLogMessage イベントが発火する（SUCC または ERROR）
- 中間バイト配列（panField、intermediateB、intermediateA、plainPinField）は `finally` ブロックで `SecureClear` により消去される（`DeviceManager.cs:653`）

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| INVALID_PARAMETER_ERROR (0x0012) | Kwp なし | `LoadPinKeysAsync` を実行する |
| INVALID_PARAMETER_ERROR (0x0012) | 暗号化 PIN ブロックなし | `EncryptPinBlockAsync` を実行する |
| INVALID_PARAMETER_ERROR (0x0012) | PAN 不正 | PAN を 1〜19 桁の数字文字列で指定する |
| UNKNOWN_ERROR (0x0018) | コントロール nibble ≠ 0x4 | PAN または Kwp が誤っている。正しいカードの PAN と、対応する Load PIN Keys 操作を確認 |
| UNKNOWN_ERROR (0x0018) | その他例外 | ログの例外メッセージを確認 |

## Algorithm Detail: ISO 9564-1 PIN Block Format 4

### PAN フィールド構築（`BuildIso9564PanField`、`DeviceManager.cs:663`）

- 16 バイト（32 nibble）の配列
- nibble 0: `M = max(0, PAN_length - 12)` の下位 4 ビット
- nibble 1 から: PAN 桁を順に詰める（PAN < 12 桁の場合は右詰め）
- 残りは 0x0

### PIN フィールド解析（`ExtractPinFromField`、`DeviceManager.cs:700`）

- nibble 0: コントロール = 0x4（ISO 9564-1 format 4 識別子）
- nibble 1: N = PIN 長（4〜12）
- nibble 2〜(2+N-1): PIN 桁
- 残り: 0xA（フィル）と乱数（無視）

## Related APIs

- `LoadPinKeysAsync` — Kwp の準備
- `EncryptPinBlockAsync` — 暗号化 PIN ブロックの取得

## Related Documents

- Flowchart: [flowcharts/decrypt-pin-block/overview.md](../flowcharts/decrypt-pin-block/overview.md)
- External spec: `ASL-NP-37625-03_PreD.docx` §8.1 p.34–35（ISO 9564-1 format 4 アルゴリズム）
