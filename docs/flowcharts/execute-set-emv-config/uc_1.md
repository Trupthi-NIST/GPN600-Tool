# execute-set-emv-config -- UC-1: CAPK設定成功

## What This UC Does

**BuildCnCCommand でCAPK TLVを構築し、デバイスへの送信が成功して応答[0] == 0x50 ('P') を受信した正常ケース。**

- Precondition: デバイス接続済み、`CapkConfig` のフィールドが全て非null
- Postcondition: `true` を返す。デバイス内CAPKレジスタに設定値が書き込まれた状態

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteSetEmvConfigAsync(capk)"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        BUILD["BuildCnCCommand(capk)<br/>固定部: Amount/FloorLimit/TAC/DDOL<br/>CAPK部: FFA1-FFA5 TLV"]
        SEND[/"CnC (43 6E 43 + payload) 送信<br/>タイムアウト 5000ms"/]
        CHK_OK{"DeviceCommandResult<br/>.Success == true?"}
        CHK_RESP{"応答[0] == 0x50?"}
        LOG_SUCC["SUCC: 'EMV configuration set successfully'"]
    end

    Return(["return true"])

    Start --> BUILD --> SEND --> CHK_OK
    CHK_OK -->|"OK"| CHK_RESP
    CHK_RESP -->|"0x50"| LOG_SUCC --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **BuildCnCCommand の固定フィールドとは?** | Amount(6B BCD) + OtherAmount(6B) + 9F1B FloorLimit(4B) + 9F49 DDOL(3B) + DF1E TAC-Default(5B) + DF1F TAC-Denial(5B) + DF20 TAC-Online(5B) + DF1C MaxTargetPct(4B) + DF1D TargetPct(4B) + DF21 Threshold(4B) (`PinService.cs:591-638`) |
| **CAPK TLV フィールドの構成は?** | FFA1(RID, 5B) + FFA2(Index, 1B) + FFA3(Modulus, N B) + FFA4(Exponent, N B) + FFA5(Hash, 20B) (`PinService.cs:641-668`) |
| **デフォルトCAPKの内容は?** | Mastercard RID `A0 00 00 00 03`, Index `0x99`, Modulus 64B, Exponent `0x03`, Hash 20B (`CapkConfig.cs:24-35`) |
| **Amount フィールド（0x000000000208）の意味は?** | テスト用固定値。単位は不明（仕様書 -01 が未確認のため）。208 = 日本円 2円08銭の可能性 |

## Annotations

- Precondition: デバイス接続済み
- Postcondition: デバイスCAPK設定済み、`return true`
