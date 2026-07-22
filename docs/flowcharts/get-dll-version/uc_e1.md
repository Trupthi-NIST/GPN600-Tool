# get-dll-version -- UC-E1: 例外発生（DLL不存在など）

## What This UC Does

**`GetDllRevision` P/Invoke呼び出しで例外が発生し、`"Error"` を返す。**

- Precondition: `NidecLib.dll` が存在しないか、P/Invoke呼び出しが例外を発生させる
- Postcondition: 内部状態変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["GetDllVersion()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CALL[/"NidecLibWrapper.GetDllRevision() → 例外発生"/]
        CATCH["Exception キャッチ<br/>ERROR ログ: 'GetDllVersion error: ...'"]
    end

    Return(["return 'Error'"])

    Start --> CALL
    CALL -->|"例外"| CATCH --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **`"Error"` 文字列を受けた呼び出し側はどう対処すべきか？** | `NidecLib.dll` が `.exe` と同ディレクトリに存在するか確認する。ポストビルドコピーが機能しているかを確認する |
| **`IsDllAvailable()` との違いは？** | `IsDllAvailable` は `DllNotFoundException` を個別に捕捉して `false` を返すが、`GetDllVersion` は全例外を `"Error"` 文字列にマップする。用途が異なる（UI表示用 vs 起動前チェック用） (`NidecLibWrapper.cs:157-165`) |

## Annotations

- Precondition: `NidecLib.dll` が欠落またはP/Invoke例外が発生する
- Postcondition: 内部状態変化なし
