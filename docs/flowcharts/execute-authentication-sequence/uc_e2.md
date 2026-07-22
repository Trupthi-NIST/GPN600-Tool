# ExecuteAuthenticationSequenceAsync -- UC-E2: masterKeyHex 不正

## What This UC Does

**masterKeyHex が null・空・32文字以外・非16進文字の場合、`INVALID_PARAMETER_ERROR` を返す。keHex / kwaHex の形式エラーも同じコードで返す。**

- Precondition: `IsConnected == true`。masterKeyHex または提供された keHex / kwaHex のいずれかが不正
- Postcondition: 全キー状態に変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteAuthenticationSequenceAsync<br/>(masterKeyHex, keHex, kwaHex)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK_CONN["IsConnected = true (通過)"]
        CHK_KM{"masterKeyHex = 32文字16進か?"}
        CHK_KE{"keHex 指定かつ不正か?"}
        CHK_KWA{"kwaHex 指定かつ不正か?"}
        FAIL_KM["Fail(INVALID_PARAMETER_ERROR,<br/>\"Master Key (Km) is required...\")"]
        FAIL_KE["Fail(INVALID_PARAMETER_ERROR,<br/>\"Invalid Ke format...\")"]
        FAIL_KWA["Fail(INVALID_PARAMETER_ERROR,<br/>\"Invalid Kwa format...\")"]
    end

    Return(["return Success=false,<br/>ErrorCode=0x0012"])

    Start --> CHK_CONN --> CHK_KM
    CHK_KM -->|"No"| FAIL_KM --> Return
    CHK_KM -->|"Yes"| CHK_KE
    CHK_KE -->|"不正"| FAIL_KE --> Return
    CHK_KE -->|"OK"| CHK_KWA
    CHK_KWA -->|"不正"| FAIL_KWA --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **masterKeyHex の検証はどこで行うか?** | `DeviceManager.cs:819-822` |
| **keHex 省略（null）と不正は区別されるか?** | される。null/空は自動生成パスへ進む（`DeviceManager.cs:838`）。指定されて32文字以外のみエラー（`DeviceManager.cs:840`） |
| **kwaHex の検証はどこか?** | `DeviceManager.cs:844-847` |

## Annotations

- Precondition: `IsConnected == true`、パラメータ不正
- Postcondition: 変化なし
- 外部仕様書: `ASL-NP-37625-03_PreD.docx` §6.4, §6.5
