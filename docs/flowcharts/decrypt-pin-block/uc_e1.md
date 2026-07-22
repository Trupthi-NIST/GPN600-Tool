# DecryptPinBlock -- UC-E1: Kwp なし

## What This UC Does

**`_currentKwp` が null（`LoadPinKeysAsync` 未実行または切断後）の場合に即座に INVALID_PARAMETER_ERROR を返す。**

- Precondition: `_currentKwp == null`
- Postcondition: 状態変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["DecryptPinBlock(panString)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK{"_currentKwp == null?"}
        FAIL["Fail(INVALID_PARAMETER_ERROR,<br/>Kwp not available — run Load PIN Keys first)"]
    end

    Return(["return Success=false,<br/>INVALID_PARAMETER_ERROR (0x0012)"])

    Start --> CHK -->|"Yes"| FAIL --> Return
```

## Annotations

- Source: `DeviceManager.cs:597`
