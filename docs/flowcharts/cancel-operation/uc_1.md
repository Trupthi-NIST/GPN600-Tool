# cancel-operation -- UC-1: 正常キャンセル

## What This UC Does

**接続中のデバイスに対して `CancelCommand` が受理され、進行中の操作が中断される。**

- Precondition: `IsConnected == true`
- Postcondition: デバイス側の進行中コマンドが中断される。`DeviceManager` 内部状態は変化しない

## Flowchart

```mermaid
flowchart TD
    Start(["CancelOperation()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK["IsConnected == true → 通過"]
        LOG1["INFO: 'Cancelling current device operation...'"]
        CANCEL[/"NidecLibWrapper.CancelCommand(_connectedPortName) → NO_ERROR"/]
        LOG2["SUCC: 'Cancel acknowledged by device'"]
    end

    Return(["return {Success=true, ErrorCode=NO_ERROR,<br/>ErrorMessage='Cancelled'}"])

    Start --> CHK --> LOG1 --> CANCEL --> LOG2 --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **何も実行中でない時に呼び出した場合はどうなるか？** | NidecLib側でno-opとして処理され、`NO_ERROR` が返る。コメントにも「Safe to call when nothing is in progress」と記載されている (`DeviceManager.cs:1136-1137`) |
| **キャンセル後にデバイスのコマンドを再発行できるか？** | はい。キャンセルは接続を切断しないため、`IsConnected == true` のまま次のコマンドを発行できる |

## Annotations

- Precondition: `IsConnected == true`
- Postcondition: デバイス側コマンド中断済み, 内部状態変化なし
