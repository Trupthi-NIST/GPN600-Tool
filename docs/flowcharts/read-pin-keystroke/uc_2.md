# ReadPinKeystrokeAsync -- UC-2: Enter キーストローク取得

## What This UC Does

**Cp1 に対して positive が返り、`response[5] == 0x18`（Enter）を取得する。**

- Precondition: カード所有者が PIN を全桁入力し Enter を押済み。
- Postcondition: Enter エントリが消費される。以後の Cp1 は negative（Np102 キュー空）になる。

## Flowchart

```mermaid
flowchart TD
    Start(["ReadPinKeystrokeAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        BUILD["{ 43 70 31 }"]
        CHK_LEN["ResponseData.Length >= 6 OK"]
        DECODE["response[5] == 0x18"]
        LOG[/"SUCC: Enter (PIN 入力完了) ログ出力"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(Cp1, 5000ms)<br/>← positive, response[5]=0x18"/]
    end

    Return(["return Success=true, ResponseData"])

    Start --> CHECK --> BUILD --> EXEC --> CHK_LEN --> DECODE --> LOG --> Return
```

## Annotations

- Precondition: Enter がバッファの先頭エントリ
- Postcondition: Enter エントリ消費済み
- Source: `DeviceManager.cs:493`
