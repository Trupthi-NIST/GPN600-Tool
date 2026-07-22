# ReadPinKeystrokeAsync -- UC-1: 数字キーストローク取得

## What This UC Does

**Cp1 に対して positive が返り、`response[5] == 0x20`（マスクされた数字）を取得する。**

- Precondition: PINPAD 開放済み。カード所有者が少なくとも 1 桁を入力済み（Enter 未押下）。
- Postcondition: バッファの先頭エントリが 1 件消費される（destructive の可能性あり）。

## Flowchart

```mermaid
flowchart TD
    Start(["ReadPinKeystrokeAsync()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHECK["接続チェック OK"]
        BUILD["{ 43 70 31 }"]
        CHK_LEN["ResponseData.Length >= 6 OK"]
        DECODE["response[5] == 0x20"]
        LOG[/"SUCC: 数字キャプチャ（マスク済み）ログ出力"/]
    end

    subgraph L4_LIB ["Layer 4 -- NidecLibWrapper"]
        EXEC[/"ExecuteCommand(Cp1, 5000ms)<br/>← positive, response[5]=0x20"/]
    end

    Return(["return Success=true, ResponseData"])

    Start --> CHECK --> BUILD --> EXEC --> CHK_LEN --> DECODE --> LOG --> Return
```

## Annotations

- Precondition: PINPAD 開放済み、PIN 入力バッファに数字エントリあり
- Postcondition: バッファ先頭エントリ消費
- Source: `DeviceManager.cs:490`
