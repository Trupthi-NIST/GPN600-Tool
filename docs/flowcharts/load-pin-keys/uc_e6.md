# LoadPinKeysAsync -- UC-E6: CGT 失敗（デバイス拒否）

## What This UC Does

**CGS（Ke 注入）は成功したが、CGT コマンド（Kwp 注入）に対してデバイスが negative response を返した場合。**

- Precondition: デバイス接続済み。CGS 成功。CGT でデバイスが拒否。
- Postcondition: `_currentKwp` 変化なし。デバイス側に Ke は注入済み、Kwp は未注入。

## Flowchart

```mermaid
flowchart TD
    Start(["LoadPinKeysAsync(masterKeyHex, ...)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECKS["接続・パラメータチェック OK"]
        INJECT_KE["EncryptAndInjectKeyAsync(Km, Ke, 0x53) → OK"]
        INJECT_KWP["EncryptAndInjectKeyAsync(Ke, Kwp, 0x54)"]
        CHK_KWP{"kwpResult.Success?"}
        RETURN_KWP["return kwpResult<br/>(失敗の詳細をそのまま返す)"]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        CGT[/"ExecuteCommand(CG 54H + TR-31)<br/>← negative response (Np...)"/]
    end

    Return(["return Success=false,<br/>NEGATIVE_RESPONSE_ERROR (0x0100)"])

    Start --> CHECKS --> INJECT_KE --> INJECT_KWP --> CGT --> CHK_KWP
    CHK_KWP -->|"Fail"| RETURN_KWP --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **失敗チェックの場所はどこか?** | `DeviceManager.cs:389` — `if (!kwpResult.Success) return kwpResult;` |
| **デバイス側の Ke はどうなるか?** | 既に CGS で注入済みの状態のまま残る（デバイス側でロールバックされない） |
| **Kwp はホスト側でクリアされるか?** | `StoreKwp` に到達しないため、旧 `_currentKwp` がそのまま残る |

## Annotations

- Precondition: CGS 成功、CGT に対してデバイスが negative を返す（Ke 不正等）
- Postcondition: デバイス側 Ke 注入済み・Kwp 未注入。ホスト側 `_currentKwp` 変化なし
