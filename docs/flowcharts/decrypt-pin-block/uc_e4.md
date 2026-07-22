# DecryptPinBlock -- UC-E4: コントロール nibble 不正（PAN/Kwp 誤り）

## What This UC Does

**復号は完了したが、平文 PIN フィールドのコントロール nibble が 0x4 でない場合、PAN または Kwp が誤っていることを示す UNKNOWN_ERROR を返す。**

- Precondition: 全チェック OK。AES 復号完了。コントロール nibble ≠ 0x4。
- Postcondition: 中間バイトは `finally` で消去。状態変化なし。

## Flowchart

```mermaid
flowchart TD
    Start(["DecryptPinBlock(panString)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECKS["全チェック OK"]
        DECRYPT["AES-ECB 復号 2 回 + XOR → plainPinField"]
        EXTRACT["ExtractPinFromField:<br/>nibble0 チェック"]
        CHK_CTRL{"nibble0 == 0x4?"}
        THROW["InvalidOperationException:<br/>control nibble 0xN, expected 0x4<br/>Likely: wrong PAN, wrong Kwp"]
        CATCH["catch → OnLogMessage ERROR ログ"]
        FINALLY["finally: SecureClear 全中間バイト"]
    end

    Return(["return Success=false,<br/>UNKNOWN_ERROR (0x0018)"])

    Start --> CHECKS --> DECRYPT --> EXTRACT --> CHK_CTRL
    CHK_CTRL -->|"No"| THROW --> CATCH --> FINALLY --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **コントロール nibble 不正の原因は何か?** | 最も一般的な原因は PAN の誤り（`ExtractPinFromField` 内 `DeviceManager.cs:707`）または Kwp の誤り |
| **長さ nibble が範囲外（< 4 または > 12）の場合も同様か?** | `ExtractPinFromField` が `InvalidOperationException` を投げ、同じ UC-E4 の経路をたどる（`DeviceManager.cs:712`） |
| **PIN 桁 nibble が 0〜9 外の場合も同様か?** | 同様に `InvalidOperationException` が発生する（`DeviceManager.cs:723`） |

## Annotations

- Source: `DeviceManager.cs:707`（コントロール nibble チェック）
