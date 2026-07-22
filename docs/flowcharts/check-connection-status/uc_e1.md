# check-connection-status -- UC-E1: 切断が検出された

## What This UC Does

**`CheckConnection` が `false` を返し、内部の `IsConnected == true` と不一致になったため、接続断として状態をクリアする。**

- Precondition: `IsConnected == true`（UIは接続中と認識している）, しかし物理的にデバイスが切断されている
- Postcondition: `IsConnected == false`, `_connectedPortName == string.Empty`, `CurrentDeviceInfo` が空にリセットされる, `OnConnectionStateChanged(false)` が発火済み。鍵データ（Ke / Kwa / Kwp）はクリアされない

## Flowchart

```mermaid
flowchart TD
    Start(["CheckConnectionStatus()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_PORT["_connectedPortName が空でない → 通過"]
        CC[/"NidecLibWrapper.CheckConnection(_connectedPortName) → false"/]
        CHK_DIFF{"IsConnected (true) != false?"}
        SET_FALSE["IsConnected = false<br/>→ OnConnectionStateChanged(false) 発火"]
        CHK_LOST["isConnected == false → Yes"]
        CLEAR["_connectedPortName = string.Empty<br/>CurrentDeviceInfo = new DeviceInfo()"]
        WARN["WARN: 'Device connection lost' ログ"]
    end

    Return(["return false"])

    Start --> CHK_PORT --> CC --> CHK_DIFF
    CHK_DIFF -->|"Yes (不一致)"| SET_FALSE
    SET_FALSE --> CHK_LOST --> CLEAR --> WARN --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **鍵データ（Ke / Kwa / Kwp）はクリアされるか？** | クリアされない。`ClearStoredKeys` は呼ばれない。このパスは「物理断線の検出」であり、`DisconnectDeviceAsync` の「意図的切断」とは異なる (`DeviceManager.cs:226-231`) |
| **この後に `ConnectUsbDeviceAsync` を呼び出せるか？** | はい。`IsConnected == false` になるため、再接続が可能になる |
| **切断検出後、鍵データが残ることは問題か？** | 鍵データ（特に `_currentKwp`）はデバイスが切断されると無効になる。次の接続 + 認証シーケンスで上書きされるため、実用上の問題はないが、セキュリティ上は明示的な `ClearStoredKeys` が望ましい（既知課題） |

## Annotations

- Precondition: `IsConnected == true`, 物理的に切断済み
- Postcondition: `IsConnected == false`, ポート名クリア済み, 鍵データは残存（`DisconnectDeviceAsync` との違い）
