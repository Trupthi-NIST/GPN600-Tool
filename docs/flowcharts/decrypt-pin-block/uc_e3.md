# DecryptPinBlock -- UC-E3: PAN 不正

## What This UC Does

**panString が null/空、1〜19 桁範囲外、または数字以外の文字を含む場合に INVALID_PARAMETER_ERROR を返す。**

- Precondition: `_currentKwp != null`。`_lastEncryptedPinBlock != null`。panString が不正。
- Postcondition: 状態変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["DecryptPinBlock(panString=invalid)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        PRE_OK["Kwp・ブロックチェック OK"]
        CHK_NULL{"panString null/空?"}
        TRIM["スペース・ハイフン除去"]
        CHK_LEN{"長さ 1〜19 桁?"}
        CHK_DIGIT{"全文字が 0〜9?"}
        FAIL_NULL["Fail(PAN is required)"]
        FAIL_LEN["Fail(PAN length must be 1-19)"]
        FAIL_DIGIT["Fail(PAN must contain only digits)"]
    end

    RET_NULL(["return INVALID_PARAMETER_ERROR"])
    RET_LEN(["return INVALID_PARAMETER_ERROR"])
    RET_DIGIT(["return INVALID_PARAMETER_ERROR"])

    Start --> PRE_OK --> CHK_NULL
    CHK_NULL -->|"Yes"| FAIL_NULL --> RET_NULL
    CHK_NULL -->|"No"| TRIM --> CHK_LEN
    CHK_LEN -->|"No"| FAIL_LEN --> RET_LEN
    CHK_LEN -->|"Yes"| CHK_DIGIT
    CHK_DIGIT -->|"No"| FAIL_DIGIT --> RET_DIGIT
```

## Annotations

- Source: `DeviceManager.cs:603` (null)、`DeviceManager.cs:607` (長さ)、`DeviceManager.cs:609` (数字)
