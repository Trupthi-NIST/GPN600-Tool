# DecryptPinBlock -- UC-E2: 暗号化 PIN ブロックなし

## What This UC Does

**`_lastEncryptedPinBlock` が null（`EncryptPinBlockAsync` 未実行）の場合に INVALID_PARAMETER_ERROR を返す。**

- Precondition: `_currentKwp != null`。`_lastEncryptedPinBlock == null`。
- Postcondition: 状態変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["DecryptPinBlock(panString)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_KWP["_currentKwp チェック OK"]
        CHK_BLOCK{"_lastEncryptedPinBlock == null?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>No encrypted PIN block stored)"]
    end

    Return(["return Success=false,<br/>INVALID_PARAMETER_ERROR (0x0012)"])

    Start --> CHK_KWP --> CHK_BLOCK -->|"Yes"| FAIL --> Return
```

## Annotations

- Source: `DeviceManager.cs:600`
