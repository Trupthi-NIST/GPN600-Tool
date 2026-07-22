# execute-offline-pin-test -- UC-1: オフラインPIN必須、PIN正解

## What This UC Does

**EMV Level-2の7コマンドが全て成功し、PinRequired = 0x01（オフラインPIN）、ユーザーが正しいPINを入力してCnFが `0x50`（'P'）を返す正常ケース。**

- Precondition: デバイス接続済み、ICCカード挿入済み、対応AIDが1件以上存在
- Postcondition: `PinTestResult.Success == true`、PINが正しいことが確認済み

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteOfflinePinTestAsync()"])

    subgraph L2_Service ["Layer 2 -- PinService"]
        INIT["PinTestResult を初期化"]

        subgraph PHASE_A ["Phase A -- ExecuteEMVLevel2Commands"]
            CN0[/"Cn0 (43 6E 30): メモリ初期化<br/>→ Positive Response"/]
            CN6[/"Cn6 (43 6E 36 + 日時): 日時設定<br/>Year = DateTime.Now.Year - 1900"/]
            CNZ[/"CnZ (43 6E 5A + TLV): 端末設定<br/>Terminal Caps: 60 98 C8 (Offline PIN)"/]
            CNA[/"CnA (43 6E 41 + 5AID): アプリ探索<br/>→ AID 1件以上を検出"/]
            SELECT["Applications[0] を選択 (最高優先)"]
            CNB[/"CnB (43 6E 42 + AID): カードデータ読出し<br/>Number of tags byte = 0x00"/]
            CNC[/"CnC (43 6E 43 + CAPK TLV): CAPK設定<br/>RID: A00000000 3, Index: 0x99"/]
            CNQ[/"CnQ (43 6E 51): トランザクション情報取得<br/>→ PinRequired = 0x01 (Offline)"/]
        end

        subgraph PHASE_B ["Phase B -- ExecuteOfflinePinFlow"]
            CP0[/"Cp0 (43 70 30 00 04): PINPADオープン<br/>mode=0x00, pin_digits=0x04"/]
            POLL["Cp1 (43 70 31) ポーリング<br/>keyCode 0x20=数字, 0x18=Enter"]
            CNF[/"CnF (43 6E 46): OfflinePINVerify<br/>→ 応答[0] = 0x50 ('P')"/]
            SET_OK["Success=true<br/>Message: PIN verification: SUCCESS"]
        end
    end

    Return(["return PinTestResult { Success = true }"])

    Start --> INIT
    INIT --> CN0 --> CN6 --> CNZ --> CNA --> SELECT --> CNB --> CNC --> CNQ
    CNQ --> CP0 --> POLL --> CNF --> SET_OK --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **CnZ の Terminal Capabilities byte2 が 0x98 の意味は?** | bit3=1: Offline plaintext PIN for ICC, bit4=1: Signature. 0x98 = Offline PIN + Signature (`PinService.cs:49` で `terminalCapabilitiesByte2: 0x98` として渡される) |
| **CnA で AID 先頭に「Application selection method」バイトがない理由は?** | GPN600 -01 §8.17.2 仕様による。MPT200では先頭に selection method バイトが必要だったが、GPN600 では含めると `C5`（invalid length）エラーになる (`PinService.cs:193-195`) |
| **CnB の「Number of tags」バイトとは?** | GPN600 -01 §8.17.3 の追加フィールド。MPT200ソースにはなく、GPN600 では省略するとエラー `CA` が発生する (`PinService.cs:525`) |
| **CnQ 応答レイアウトは?** | 5バイトヘッダ + TVR(5) + TSI(2) + PinTriesRemaining(1) + PinRequired(1) = 最低14バイト (`PinService.cs:556`) |
| **PinRequired = 0x01 と 0x03 の違いは?** | 0x01 = Offline PIN（CnF で ICC 内で照合）、0x03 = Online PIN（ネットワーク経由で照合。このツールでは未サポート）、0x00 = PIN不要 (`PinTestResult.cs:39-41`) |
| **Cp0 の 5バイト版を使う理由は?** | MPT200 では 4バイト `Cp00` だったが、GPN600 では 5バイト版（`43 70 30 00 04`）が必要。4バイトだと length エラーになる (`PinService.cs:294-296`) |
| **Cp1 ポーリングの終了条件は?** | keyCode `0x18`（Enter, 0x17 は仕様非定義 D4）= 完了、`0x19`（Cancel）= キャンセル、`0x20`（数字）= 継続、`0x0A`（no key, 1s timeout）= 継続。最大600回 × 100ms = 60秒 (`PinService.cs:396-412`) |

## Annotations

- Precondition: デバイス接続済み、ICC カード挿入済み、CAPK はデフォルト（Mastercard RID + index 0x99）
- Postcondition: `PinTestResult.Success == true`
- Verification test: 実機テスト（ハードウェア確認待ち、`CLAUDE.md` 参照）
