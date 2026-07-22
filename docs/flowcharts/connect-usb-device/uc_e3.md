# connect-usb-device -- UC-E3: 例外発生（DLL不存在など）

## What This UC Does

**`Task.Run` ブロック内で例外が捕捉され、`ACCESS_VIOLATION_ERROR` を返す。**

- Precondition: `IsConnected == false`, `NidecLib.dll` が存在しないか、P/Invoke 呼び出し中に例外が発生する
- Postcondition: `IsConnected` は変化なし（`false` のまま）, 内部状態は変更されない

## Flowchart

```mermaid
flowchart TD
    Start(["ConnectUsbDeviceAsync(pid, serialNumber)"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CHK["IsConnected == false → 通過"]
        TASK_RUN["Task.Run 開始"]
        PINVOKE[/"TraceOpen / ConnectDevice P/Invoke 呼び出し"/]
        EX_CATCH["Exception キャッチ<br/>ex.Message を取得"]
        ERR_LOG["ERROR: 例外ログ出力"]
    end

    Return(["return {Success=false,<br/>ErrorCode=ACCESS_VIOLATION_ERROR (0x000D),<br/>ErrorMessage=ex.Message}"])

    Start --> CHK --> TASK_RUN --> PINVOKE
    PINVOKE -->|"例外発生"| EX_CATCH
    EX_CATCH --> ERR_LOG --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **ACCESS_VIOLATION_ERROR はなぜ選ばれているか？** | DLL例外（`DllNotFoundException`、メモリ違反など）の汎用的なマッピングとして使用されている (`DeviceManager.cs:140`) |
| **`DllNotFoundException` はここで捕捉されるか？** | はい。`catch (Exception ex)` は `DllNotFoundException` を含む全例外を捕捉する (`DeviceManager.cs:135`) |
| **このパスを防ぐには？** | `NidecLib.dll` と `NIDECLIB_CONFIG.INI` が実行ファイルと同ディレクトリに存在することを確認する（ポストビルドコピーが機能しているか確認） |

## Annotations

- Precondition: `NidecLib.dll` が欠落しているか、P/Invoke呼び出しが例外を発生させる
- Postcondition: 内部状態変化なし
