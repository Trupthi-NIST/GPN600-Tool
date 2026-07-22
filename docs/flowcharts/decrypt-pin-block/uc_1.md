# DecryptPinBlock -- UC-1: 正常復号（平文 PIN 取得）

## What This UC Does

**正しい Kwp と PAN で ISO 9564-1 フォーマット 4 の PIN ブロックを復号し、平文 PIN 文字列を返す。**

- Precondition: `_currentKwp != null`。`_lastEncryptedPinBlock != null`。panString が有効な数字文字列（1〜19 桁）。
- Postcondition: `DeviceCommandResult.Data` に ASCII エンコードされた平文 PIN が格納される。中間バイト配列は消去済み。

## Flowchart

```mermaid
flowchart TD
    Start(["DecryptPinBlock(panString)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECKS["Kwp・ブロック・PAN チェック OK"]
        BUILD_PAN["BuildIso9564PanField(pan)<br/>M ニブル + PAN ニブル → field[16]"]
        DEC_B["DecryptAes128(Kwp, encBlock)<br/>→ intermediateB[16]"]
        XOR["intermediateB[i] XOR panField[i]<br/>→ intermediateA[16]"]
        DEC_A["DecryptAes128(Kwp, intermediateA)<br/>→ plainPinField[16]"]
        EXTRACT["ExtractPinFromField:<br/>nibble0=0x4 ✓, nibble1=N(4-12)<br/>nibbles 2..N+1 → PIN digits"]
        LOG[/"SUCC: Decrypted PIN: XXXX ログ"/]
        FINALLY["finally: SecureClear<br/>(panField, intermediateB, intermediateA, plainPinField)"]
    end

    Return(["return Success=true,<br/>Data = Encoding.ASCII.GetBytes(pin)"])

    Start --> CHECKS --> BUILD_PAN --> DEC_B --> XOR --> DEC_A --> EXTRACT --> LOG --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **PAN フィールド構築アルゴリズムは?** | `DeviceManager.cs:663`：nibble 0 = `max(0, len-12)`、nibble 1 から PAN 桁を詰める（12 桁未満は右詰め） |
| **PIN フィールド解析でコントロール nibble は何か?** | ISO 9564-1 format 4 の識別子 `0x4`（`DeviceManager.cs:705`） |
| **`_lastEncryptedPinBlock` は消費されるか?** | されない。複数回の `DecryptPinBlock` 呼び出しが可能（`_lastEncryptedPinBlock` は変化しない） |
| **Kwp は消費されるか?** | されない。`_currentKwp` は切断まで保持 |

## Annotations

- Precondition: `_currentKwp != null`、`_lastEncryptedPinBlock != null`、PAN 有効
- Postcondition: 中間バイト消去済み、`_currentKwp`・`_lastEncryptedPinBlock` 変化なし
