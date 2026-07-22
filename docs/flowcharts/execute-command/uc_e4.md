# execute-command -- UC-E4: 例外（DLL未ロード等）

## What This UC Does

**`NidecLibWrapper.ExecuteCommand` P/Invoke呼び出し中に例外が発生した場合（DLL未ロード、メモリアクセス違反等）。`ACCESS_VIOLATION_ERROR (0x000D)` を返す。**

- Precondition: デバイス接続済みだが `NidecLib.dll` が不正または未ロードの状態
- Postcondition: `DeviceCommandResult { Success = false, ErrorCode = 0x000D }` を返す

## Flowchart

```mermaid
flowchart TD
    Start(["ExecuteCommand(commandData, timeoutMs)"])

    subgraph L2_DeviceManager ["Layer 2 -- DeviceManager"]
        PINVOKE[/"NidecLibWrapper.ExecuteCommand() → 例外"/]
        CATCH["catch(Exception ex)"]
        LOG_ERR[/"OnLogMessage('ERROR',<br/>'ExecuteCommand exception: {ex.Message}')"/]
        FAIL["Fail(0x000D, ex.Message)"]
    end

    Return(["return DeviceCommandResult {<br/>Success=false, ErrorCode=0x000D }"])

    Start --> PINVOKE
    PINVOKE -->|"例外発生"| CATCH --> LOG_ERR --> FAIL --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **`ACCESS_VIOLATION_ERROR` という名前だが、DLLNotFoundException でも使われるか?** | はい。`catch(Exception ex)` で全例外をキャッチしてこのコードを返す。名前は DLL アクセス違反由来だが実際は任意の .NET 例外を示す (`DeviceManager.cs:1222`) |
| **DLL未ロードの実際の例外型は?** | `DllNotFoundException`。起動時に PostBuild で `NidecLib.dll` が実行ファイルと同じディレクトリにコピーされるが、コピーが失敗した場合にここで捕捉される |
| **このUCは通常の運用で発生するか?** | しない。`NidecLib.dll` が正しく配置され、デバイスが正常であれば発生しない。デバッグ環境での DLL 欠損時の防衛的エラーハンドリング |

## Annotations

- Precondition: NidecLib.dll が不正またはメモリ破壊が発生している
- Postcondition: `Success = false`、`ErrorCode = ACCESS_VIOLATION_ERROR (0x000D)`
