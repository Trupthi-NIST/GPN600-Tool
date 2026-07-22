# connect-usb-device -- UC-1: 正常接続（初期化コマンド成功）

## What This UC Does

**デバイスが未接続の状態でUSB接続を確立し、ベンダー初期化コマンドが受理される。**

- Precondition: `IsConnected == false`, `NidecLib.dll` が存在する, GPN600-001がUSBで接続されている
- Postcondition: `IsConnected == true`, `_connectedPortName` にシリアル番号が設定される, `CurrentDeviceInfo` が更新される, `OnConnectionStateChanged(true)` が発火済み, C0@2が送信済み

## Flowchart

```mermaid
flowchart TD
    Start(["ConnectUsbDeviceAsync(pid='1105', serialNumber=0)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK["IsConnected == false → 通過"]
        LOG1["INFO: 接続開始ログ"]
        TRACE[/"TraceOpen('0', 'GPN600-001.log') → NO_ERROR"/]
        CONN[/"ConnectDevice('USB', '1105', 0, out portName) → NO_ERROR"/]
        STATE["_connectedPortName = portName<br/>CurrentDeviceInfo 更新<br/>IsConnected = true<br/>→ OnConnectionStateChanged(true) 発火"]
        SUCC_LOG["SUCC: 接続成功ログ"]
        INIT[/"SendDeviceInitCommand(): C0@2 送信 → 応答 'P' (成功)"/]
        INIT_LOG["SUCC: 初期化コマンド受理ログ"]
    end

    Return(["return {Success=true, ErrorCode=NO_ERROR,<br/>PortName=portName, DeviceInfo=...}"])

    Start --> CHK --> LOG1 --> TRACE --> CONN --> STATE --> SUCC_LOG --> INIT --> INIT_LOG --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **TraceOpen の portName 引数はなぜ "0" か？** | 接続前のため実際のポート名がまだ不明。NidecLibはこの引数を内部識別子として使用する。実ポート名は `ConnectDevice` 後に `_connectedPortName` に格納される (`DeviceManager.cs:101`) |
| **C0@2 失敗時はどうなるか？** | `SendDeviceInitCommand` は失敗をWARNログで記録するのみで、接続結果は `Success=true` のまま返却される (`DeviceManager.cs:793-801`) |
| **`serialNumber = 0` の意味は？** | NidecLibに「最初に見つかったデバイス」を接続させる指示。複数台接続時はシリアル番号で特定する (`DeviceManager.cs:97`) |

## Annotations

- Precondition: `IsConnected == false`, `NidecLib.dll` が `.exe` と同ディレクトリに存在する
- Postcondition: `IsConnected == true`, `OnConnectionStateChanged(true)` 発火済み
- Verification test: ハードウェアで確認済み (CLAUDE.md 実装ステータス参照)
