# CapturePinEntryAsync -- UC-1: 正常完了（PINPAD 開放）

## What This UC Does

**Cp0 (EnterPIN) コマンドに対してデバイスが positive を返し、PINPAD が開放される。**

- Precondition: デバイス接続済み。Kwp 注入済み（`LoadPinKeysAsync` 完了）。
- Postcondition: デバイスの PINPAD が開放状態。カード所有者は PIN 入力可能。

## Flowchart

```mermaid
flowchart TD
    Start(["CapturePinEntryAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        BUILD["コマンドバイト: { 43 70 30 00 04 }（Cp0）"]
        LOG1[/"Cp0 + 00 04 送信中 ログ出力"/]
        LOG2[/"PINPAD 開放成功 ログ出力<br/>カード所有者へ PIN 入力を促す"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(Cp0, 10000ms)<br/>← positive response (P70 30...)"/]
    end

    Return(["return Success=true, NO_ERROR"])

    Start --> CHECK --> BUILD --> LOG1 --> EXEC --> LOG2 --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **コマンドは?** | Cp0 / EnterPIN = `43 70 30` + mode(0x00) + PIN桁(0x04) = 5 バイト（-01 §8.18.1）|
| **HW確認は?** | GPN600 では Cp0(70 30)→Pp000（成功）。MPT200 の Cpb(70 62) は GPN600 では無効（error 01）。よって §8.1 PIN入力は Cp0 |
| **positive 後に何をするか?** | カード所有者がデバイスのキーパッドで PIN を入力し Enter を押す |
| **OPEN issue** | Cp0 単体だと後続 CpB が error 04（PIN欠落）。§8.17 同様 Cp0→Cp1(GetKeyCode, Enter 0x18 まで)→CpB の順で PIN 確定が要る可能性（FW/-03 §8.1 確認待ち）|

## Annotations

- Precondition: `IsConnected == true`、Kwp デバイス注入済み
- Postcondition: デバイス PINPAD 開放状態
- Verification test: Cp0 開放は HW 確認済み（Pp000）。CpB まで通す完走テストは未完（error 04 / 磁気 PAN 問題）
