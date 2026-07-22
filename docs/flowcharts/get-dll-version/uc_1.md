# get-dll-version -- UC-1: バージョン文字列の正常取得

## What This UC Does

**`GetDllRevision` が非null文字列を返し、そのままバージョン文字列として返却される。**

- Precondition: `NidecLib.dll` が実行ファイルと同ディレクトリに存在する
- Postcondition: 内部状態変化なし

## Flowchart

```mermaid
flowchart TD
    Start(["GetDllVersion()"])

    subgraph L2_DM ["Layer 2 -- DeviceManager"]
        CALL[/"NidecLibWrapper.GetDllRevision() → 'x.y.z.w'"/]
        CHK["null でない → そのまま返す"]
    end

    Return(["return 'x.y.z.w'"])

    Start --> CALL --> CHK --> Return
```

## Reading Notes

| Question | Answer |
|----------|--------|
| **バージョン文字列のフォーマットは？** | NidecLib.dllが返す文字列に依存する。実機での確認値は現時点で未記録（UNKNOWN参照） |
| **`null` フォールバックはなぜ必要か？** | `GetDllRevision` のP/Invoke宣言が `[return: MarshalAs(UnmanagedType.LPStr)]` であり、DLLが空ポインタを返した場合にnullになり得る (`NidecLibWrapper.cs:54`) |

## Annotations

- Precondition: `NidecLib.dll` が存在する
- Postcondition: 内部状態変化なし（副作用なし）
