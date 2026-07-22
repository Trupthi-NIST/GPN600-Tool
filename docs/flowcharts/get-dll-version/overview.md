# get-dll-version -- overview

## What This API Does (One Sentence)

**`NidecLibWrapper.GetDllRevision()` を呼び出してNidecLib.dllのバージョン文字列を返す。**

- 接続状態に依存しない（常に呼び出し可能）
- `null` 返却時は `"Unknown"` にフォールバックする
- 例外発生時は `"Error"` を返す

## High-Level Flow

1. `NidecLibWrapper.GetDllRevision()` を呼び出す
2. `null` なら `"Unknown"` を返す
3. 例外なら ERRORログを出力して `"Error"` を返す

## Flowchart

```mermaid
flowchart TD
    START(["GetDllVersion()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager (同期)"]
        CALL[/"NidecLibWrapper.GetDllRevision()"/]
        CHK_NULL{"返却値が null?"}
        EX_CATCH["例外キャッチ<br/>ERROR ログ出力"]
    end

    RETURN_VER(["return バージョン文字列"])
    RETURN_UNKNOWN(["return 'Unknown'"])
    RETURN_ERROR(["return 'Error'"])

    START --> CALL
    CALL --> CHK_NULL
    CHK_NULL -->|"No"| RETURN_VER
    CHK_NULL -->|"Yes"| RETURN_UNKNOWN
    CALL -->|"例外"| EX_CATCH
    EX_CATCH --> RETURN_ERROR
```

## Use Case Index

| UC | Title | Outcome | File |
|---|---|---|---|
| UC-1 | バージョン文字列の正常取得 | バージョン文字列 | [uc_1.md](uc_1.md) |
| UC-E1 | 例外発生（DLL不存在など） | `"Error"` | [uc_e1.md](uc_e1.md) |
