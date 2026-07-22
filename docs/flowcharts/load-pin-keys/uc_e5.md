# LoadPinKeysAsync -- UC-E5: CGS 失敗（デバイス拒否）

## What This UC Does

**CGS コマンド（Ke 注入）に対してデバイスが negative response を返した場合、keResult をそのまま返す。**

- Precondition: デバイス接続済み。Km・Ke 有効。CGS でデバイスが拒否。
- Postcondition: `_currentKwp` 変化なし。CGT は実行されない。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex, ...)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECKS["接続・パラメータチェック OK"]
        INJECT_KE["EncryptAndInjectKeyAsync(Km, Ke, 0x53)"]
        CHK_KE{"keResult.Success?"}
        RETURN_KE["return keResult<br/>(失敗の詳細をそのまま返す)"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        CGS[/"ExecuteCommand(CG 53H + TR-31)<br/>← negative response (Np...)"/]
    end

    Return(["return Success=false,<br/>NEGATIVE_RESPONSE_ERROR (0x0100)"])

    Start --> CHECKS --> INJECT_KE --> CGS --> CHK_KE
    CHK_KE -->|"Fail"| RETURN_KE --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **失敗チェックの場所はどこか?** | `DeviceManager.cs:384` — `if (!keResult.Success) return keResult;` |
| **なぜ keResult をそのまま返すか?** | `EncryptAndInjectKeyAsync` が構築した `DeviceCommandResult` に negative response の詳細が含まれているため |
| **Kwp は更新されるか?** | されない。`StoreKwp` は `DeviceManager.cs:392` で、CGT 成功後にのみ到達する |

## Annotations

- Precondition: CGS に対してデバイスが negative を返す（Km 不正、鍵状態不整合等）
- Postcondition: `_currentKwp` 変化なし、`_lastEncryptedPinBlock` 変化なし
