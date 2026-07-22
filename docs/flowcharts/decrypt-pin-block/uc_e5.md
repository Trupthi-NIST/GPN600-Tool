# DecryptPinBlock -- UC-E5: その他例外

## What This UC Does

**AES 処理中など予期しない例外（ArgumentException 等）が発生した場合に UNKNOWN_ERROR を返す。**

- Precondition: 全チェック OK。AES 処理中に予期しない例外。
- Postcondition: 中間バイトは `finally` で消去。

## Flowchart

```mermaid
flowchart TD
    Start(["DecryptPinBlock(panString)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECKS["全チェック OK"]
        TRY["try: AES 処理実行"]
        EX["予期しない Exception 発生<br/>(ArgumentException 等)"]
        CATCH["catch(Exception ex)<br/>OnLogMessage ERROR ログ"]
        FINALLY["finally: SecureClear<br/>(panField, intermediateB, intermediateA, plainPinField)"]
    end

    Return(["return Success=false,<br/>UNKNOWN_ERROR (0x0018)"])

    Start --> CHECKS --> TRY --> EX --> CATCH --> FINALLY --> Return
```

## Annotations

- Source: `DeviceManager.cs:643`（catch）、`DeviceManager.cs:652`（finally）
- `Aes128Crypto.DecryptAes128` は key が 16 バイトでない、または data が 16/32 バイトでない場合に `ArgumentException` を投げる（`Aes128Crypto.cs:30`）
