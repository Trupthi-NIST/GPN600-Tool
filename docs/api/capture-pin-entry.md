# CapturePinEntryAsync

デバイスの PINPAD を開き、カード所有者が PIN を入力できる状態にする（Cp0 / EnterPIN、`43 70 30 00 04`、-01 §8.18.1）。

> HW確認（2026-06-16）: GPN600 では Cp0(70 30) が正（Pp000/Pp003）。MPT200 の Cpb(70 62) は GPN600 では無効でエラー01 を返す。よって §8.1 PIN 入力は Cp0。
> 正しい §8.1 制御（FW提示シーケンス, 2026-06-23）:
> `Cp0$00$04` → **（画面で4桁PIN + ENTER をタップ）** → `Cp1` を Enter まで繰り返し（レスポンス 0x20 ×4 → 0x18）→ `CpB`（AES format4）。
> 重要: Cp1 の **負応答 Np102 = error 02 は「まだキーストロークが無い」一時状態**であり、致命的ではない（§9.1の「前提未達で実行不可」と同義）。**0x18(Enter) が来るまでポーリング継続**するのが正解。Bus Hound（2026-06-23）で Cp0 の100ms後にCp1を撃って Np102 になったのは、人がまだ入力していなかったため。以前「Cp1は§8.1で無効」と誤判定したが撤回。
> 実装: `WaitForPinEntryAsync` が Cp1 を Enter までポーリング（0x20=桁, 0x18=Enter, 0x19=Cancel, C4=端末タイムアウト, Dismiss=中断）。その後 CpB。

## Signature

```csharp
// DeviceManager.cs:432
public async Task<DeviceCommandResult> CapturePinEntryAsync()
```

## Responsibility

Cp0 コマンド（ASCII 'C' 0x70 0x30 + mode 0x00 + PIN桁 0x04、5 バイト、-01 §8.18.1 EnterPIN）をデバイスへ送信し、PINPAD を開く。  
デバイスは PINPAD が開いた時点で即座に positive response を返す。  
その後、カード所有者がデバイスのキーパッドで PIN を入力して Enter を押すと、PIN データはデバイス内部に保持される。  
ホストは PIN の中身を受け取らない（セキュリティ設計）。PIN データは後続の CpB（`EncryptPinBlockAsync`）で消費される。

## Parameters

なし。

## Return Values

| Value | Meaning | Condition | Source |
|---|---|---|---|
| `Success = true, NO_ERROR` | PINPAD 開放成功 | デバイスが Cp0 に対して positive を返した | `DeviceManager.cs:440` |
| `Success = false, DEVICE_NOT_CONNECTED_ERROR (0x0003)` | 未接続 | 呼び出し時点で接続されていない | `DeviceManager.cs:434` |
| `Success = false, NEGATIVE_RESPONSE_ERROR (0x0100)` | デバイス拒否 | デバイスが Cp0 に対して negative response を返した | `DeviceManager.cs:449` |
| `Success = false, REPLY_TIMEOUT (0x0009)` | タイムアウト | 10 秒以内に応答なし（PinEntryTimeoutMs=10000） | `DeviceManager.cs` |

## Preconditions

- デバイスが接続済みであること
- Load PIN Keys（`LoadPinKeysAsync`）が完了していること（Kwp がデバイスに注入済み）

## Postconditions

- On success: デバイスの PINPAD が開放状態になる。カード所有者の PIN 入力を受け付ける状態。
- On failure: デバイスの PINPAD 状態は変化しない。

## Internal Call Flow

1. 接続チェック
2. コマンドバイト組み立て: `{ 0x43, 0x70, 0x30, 0x00, 0x04 }`（Cp0 EnterPIN）
3. `ExecuteCommand(cmd, PinEntryTimeoutMs=10000)` — NidecLibWrapper 経由で送信（PINPAD オープン後すぐ positive）

See [flowcharts/capture-pin-entry/overview.md](../flowcharts/capture-pin-entry/overview.md) for detailed flowchart.

## Side Effects

- デバイス上の PINPAD が開放される（物理的な UI 状態変化）
- OnLogMessage イベントが発火する

## Error Handling

| Error Code | Cause | Recommended Action |
|---|---|---|
| DEVICE_NOT_CONNECTED_ERROR (0x0003) | 未接続 | Connect してから再実行 |
| NEGATIVE_RESPONSE_ERROR (0x0100) | デバイス拒否 | Load PIN Keys が完了しているか確認。デバイスの状態を確認する |
| REPLY_TIMEOUT (0x0009) | 応答タイムアウト | デバイスの接続状態を確認する |

## Related APIs

- `LoadPinKeysAsync` — 前提：Kwp をデバイスに注入しておく必要がある
- `ReadPinKeystrokeAsync` — 診断用：PIN バッファのキーストロークを1件ずつ読み出す（破壊的かどうか未確認）
- `CapturePanAsync` — カードスワイプによる PAN 取得
- `EncryptPinBlockAsync` — PIN 入力完了後の PIN ブロック暗号化

## Related Documents

- Flowchart: [flowcharts/capture-pin-entry/overview.md](../flowcharts/capture-pin-entry/overview.md)
- External spec: `ASL-NP-37625-01` §8.18.1 EnterPIN（Cp0 `43 70 30`）; CpB は -03 §8.1（`43 70 42`）
- 注: MPT200 は §8.1 で Cpb(`43 70 62`)を使うが、GPN600 では Cpb は無効（error 01）。GPN600 は Cp0 を使う
