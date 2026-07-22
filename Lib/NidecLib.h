/**
 * NidecLib.h - Nidec統合デバイス制御ライブラリ
 * 
 * USB/RS232C/RSXPD デバイスの統一インターフェース
 * Windows/Linux クロスプラットフォーム対応
 */

#ifndef _NIDECLIB_H_
#define _NIDECLIB_H_

#ifdef __cplusplus
extern "C" {
#endif

// プラットフォーム依存の型定義
#ifdef _WIN32
    #include <windows.h>
    #define NIDEC_API __declspec(dllexport)
    #define NIDEC_CALL __stdcall
#else
    #include <stdint.h>
    #include <stdbool.h>
    typedef uint32_t DWORD;
    typedef const char* LPCSTR;
    typedef char* LPSTR;
    typedef uint8_t BYTE;
    typedef bool BOOL;
    #define NIDEC_API __attribute__((visibility("default")))
    #define NIDEC_CALL
#endif

// 最大データサイズ
#define MAX_DATA_ARRAY_SIZE     8192
#define MAX_PORT_NAME_SIZE      256
#define MAX_SERIAL_NUMBER_SIZE  256

// エラーコード定義
#define NO_ERROR                        0x0000
#define CANNOT_CREATE_OBJECT_ERROR      0x0001
#define CANNOT_OPEN_PORT_ERROR          0x0002
#define DEVICE_NOT_CONNECTED_ERROR      0x0003
#define DEVICE_ALREADY_CONNECTED_ERROR  0x0004
#define FAILED_TO_BEGIN_THREAD_ERROR    0x0005
#define FAILED_TO_SEND_COMMAND_ERROR    0x0006
#define FAILED_TO_RECEIVE_REPLY_ERROR   0x0007
#define COMMAND_CANCELED                0x0008
#define REPLY_TIMEOUT                   0x0009
#define TRACE_FILE_UNEXPECTED_ERROR     0x000A
#define TRACE_FILE_ALREADY_OPENED_ERROR 0x000B
#define TRACE_FILE_OPEN_ERROR           0x000C
#define ACCESS_VIOLATION_ERROR          0x000D
#define INVALID_DEVICE_TYPE_ERROR       0x000E
#define PROTOCOL_ERROR                  0x000F
#define CRC_ERROR                       0x0010
#define LRC_ERROR                       0x0011
#define INVALID_PARAMETER_ERROR         0x0012
#define BUFFER_TOO_SMALL_ERROR          0x0013
#define DEVICE_NOT_READY_ERROR          0x0014
#define CANNOT_OPEN_DRIVER_ERROR        0x0015

/**
 * ConnectDevice - デバイスへの接続
 * 
 * @param device_type    デバイスタイプ ("RS", "RSXPD", "USB")
 * @param port_name_in   接続先指定
 *                       RS/RSXPD: "COM1", "/dev/ttyUSB0" など
 *                       USB: PID値 ("1129" など) またはシリアル番号
 * @param connection_param  接続パラメータ
 *                         RS/RSXPD: ボーレート（9600, 19200等）
 *                         USB: シリアル番号（0または"NULL"指定で最初のデバイス）
 * @param port_name_out  接続されたポート名/シリアル番号を格納するバッファ
 *                       最低 MAX_PORT_NAME_SIZE バイト必要
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL ConnectDevice(
    LPCSTR device_type,
    LPCSTR port_name_in,
    DWORD connection_param,
    LPSTR port_name_out
);

/**
 * DisconnectDevice - デバイスの切断
 * 
 * @param port_name  切断するデバイスのポート名/シリアル番号
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL DisconnectDevice(
    LPCSTR port_name
);

/**
 * ============================================================================
 * ExecuteCommand - コマンドの実行
 * ============================================================================
 *
 * デバイスにコマンドを送信し、レスポンスを受信します。
 *
 * @param port_name          デバイスのポート名/シリアル番号
 * @param send_data          送信データ（コマンドバッファ）
 * @param send_data_len      送信データ長
 * @param receive_buffer     受信バッファ
 * @param receive_buffer_len 受信バッファサイズ（推奨: MAX_DATA_ARRAY_SIZE）
 * @param received_len       実際に受信したデータ長（出力パラメータ）
 * @param timeout_ms         タイムアウト（ミリ秒、推奨: 5000ms）
 *
 * @return エラーコード (NO_ERROR = 成功)
 *
 * ----------------------------------------------------------------------------
 * コマンド構造（送信データ: send_data）
 * ----------------------------------------------------------------------------
 *
 * バイト配列形式で構成されます：
 *
 *   [0]          [1]           [2]            [3...]
 * ┌────────────┬─────────────┬──────────────┬───────────────┐
 * │CommandTag  │ CommandCode │ ParameterCode│ Data (Option) │
 * │  1 byte    │   1 byte    │   1 byte     │  可変長       │
 * └────────────┴─────────────┴──────────────┴───────────────┘
 *
 * ● CommandTag (1 byte)
 *   - コマンドタグ（通常 0x43 = 'C'）
 *
 * ● CommandCode (1 byte)
 *   - コマンドコード（機能グループ識別子）
 *   - コマンド固有の値（アプリケーションにより異なる）
 *
 * ● ParameterCode (1 byte)
 *   - パラメータコード（具体的な操作指定）
 *   - コマンド固有の値（アプリケーションにより異なる）
 *
 * ● Data (可変長, オプション)
 *   - データ部（コマンドに応じて0～数千バイト）
 *   - データ開始位置: send_data[3]
 *
 * 【コマンド構築例】
 *
 *   // データなしコマンド (3バイト固定)
 *   BYTE command[] = { 0x43, 0x47, 0x43 };
 *
 *   // データ付きコマンド (3バイト + データ長)
 *   BYTE data[112];      // 送信するデータ
 *   BYTE command[115];
 *   command[0] = 0x43;   // CommandTag = 'C'
 *   command[1] = 0x47;   // CommandCode = 0x47
 *   command[2] = 0x51;   // ParameterCode = 0x51
 *   memcpy(&command[3], data, 112);  // データ部コピー
 *
 * ----------------------------------------------------------------------------
 * レスポンス構造（受信データ: receive_buffer）
 * ----------------------------------------------------------------------------
 *
 * バイト配列形式で返されます：
 *
 *   [0]       [1]           [2]            [3]   [4]    [5...]
 * ┌─────────┬─────────────┬──────────────┬─────┬─────┬───────────────┐
 * │ReplyTag │ CommandCode │ ParameterCode│ St1 │ St0 │ Data (Option) │
 * │ 1 byte  │   1 byte    │   1 byte     │ 1B  │ 1B  │  可変長       │
 * └─────────┴─────────────┴──────────────┴─────┴─────┴───────────────┘
 *
 * ● ReplyTag (1 byte)
 *   - 応答タグ
 *   - 0x50 = 'P': 成功（Positive Reply）
 *   - 0x4E = 'N': エラー（Negative Reply）
 *
 * ● CommandCode (1 byte)
 *   - コマンドコードのエコーバック（送信したものと同じ値）
 *
 * ● ParameterCode (1 byte)
 *   - パラメータコードのエコーバック（送信したものと同じ値）
 *
 * ● St1 (Status 1, 1 byte)
 *   - ステータス上位バイト
 *   - 0x30 = '0': 正常
 *   - その他: エラーコードまたは処理継続中を示す値
 *
 * ● St0 (Status 0, 1 byte)
 *   - ステータス下位バイト
 *   - 0x30 = '0': 正常
 *   - その他: エラーコード詳細
 *
 * ● Data (可変長, オプション)
 *   - データ部（レスポンスに応じて0～数千バイト）
 *   - データ開始位置: receive_buffer[5]
 *
 * 【レスポンス解析例】
 *
 *   BYTE response[MAX_DATA_ARRAY_SIZE];
 *   DWORD receivedLen = 0;
 *
 *   if (ExecuteCommand(port, command, cmdLen, response, sizeof(response), &receivedLen, 5000) == NO_ERROR)
 *   {
 *       // 基本フィールド解析
 *       BYTE replyTag = response[0];      // 'P' or 'N'
 *       BYTE st1 = response[3];           // ステータス1
 *       BYTE st0 = response[4];           // ステータス0
 *
 *       // 成功判定
 *       BOOL success = (replyTag == 0x50 && st1 == 0x30 && st0 == 0x30);
 *
 *       // データ部抽出（5バイト目以降）
 *       if (receivedLen > 5) {
 *           DWORD dataLen = receivedLen - 5;
 *           BYTE* data = &response[5];
 *           // ... データ処理 ...
 *       }
 *   }
 *
 * ----------------------------------------------------------------------------
 * ステータスコード（St1 / St0）
 * ----------------------------------------------------------------------------
 *
 * ┌──────┬──────┬────────────────────────────────────┐
 * │ St1  │ St0  │ 意味                               │
 * ├──────┼──────┼────────────────────────────────────┤
 * │ 0x30 │ 0x30 │ 正常終了                           │
 * │ その他│ その他│ エラーまたは処理継続中             │
 * │      │      │ （具体的な値はアプリケーション仕様）│
 * └──────┴──────┴────────────────────────────────────┘
 *
 * ----------------------------------------------------------------------------
 * 注意事項
 * ----------------------------------------------------------------------------
 *
 * ● バッファサイズ
 *   - receive_buffer_len は MAX_DATA_ARRAY_SIZE (8192) 以上を推奨
 *   - 受信データが不足する場合 BUFFER_TOO_SMALL_ERROR が返されます
 *
 * ● タイムアウト
 *   - 通常のコマンド: 5000ms (5秒) を推奨
 *   - 長時間処理: 10000ms (10秒) 以上を指定
 *   - ポーリング処理: 短い間隔（500ms程度）で繰り返し呼び出し
 *
 * ● エラーハンドリング
 *   - 戻り値が NO_ERROR でない場合、received_len は不定
 *   - ReplyTag が 0x4E ('N') の場合、St1/St0にエラー詳細が格納
 *
 * ● スレッドセーフ性
 *   - 同一ポートに対する同時呼び出しは不可
 *   - 異なるポートへの呼び出しは並列実行可能
 *
 * ============================================================================
 */
NIDEC_API DWORD NIDEC_CALL ExecuteCommand(
    LPCSTR port_name,
    const BYTE* send_data,
    DWORD send_data_len,
    BYTE* receive_buffer,
    DWORD receive_buffer_len,
    DWORD* received_len,
    DWORD timeout_ms
);

/**
 * CancelCommand - 実行中のコマンドをキャンセル
 * 
 * @param port_name  デバイスのポート名/シリアル番号
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL CancelCommand(
    LPCSTR port_name
);

/**
 * CheckConnection - デバイスの接続状態確認
 * 
 * @param port_name  デバイスのポート名/シリアル番号
 * 
 * @return TRUE: 接続中, FALSE: 未接続
 */
NIDEC_API BOOL NIDEC_CALL CheckConnection(
    LPCSTR port_name
);

/**
 * GetDllRevision - ライブラリバージョンの取得
 * 
 * @return バージョン文字列
 */
NIDEC_API LPCSTR NIDEC_CALL GetDllRevision(void);

/**
 * TraceOpen - トレースファイルを開く
 * 
 * @param port_name  デバイスのポート名/シリアル番号
 * @param file_path  ログファイルパス（NULLの場合デフォルト）
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL TraceOpen(
    LPCSTR port_name,
    LPCSTR file_path
);

/**
 * TraceWrite - トレースメッセージ書き込み
 * 
 * @param port_name  デバイスのポート名/シリアル番号
 * @param message    書き込むメッセージ
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL TraceWrite(
    LPCSTR port_name,
    LPCSTR message
);

/**
 * TraceControl - トレース出力の制御
 * 
 * @param port_name  デバイスのポート名/シリアル番号
 * @param enable     TRUE: 有効, FALSE: 無効
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL TraceControl(
    LPCSTR port_name,
    BOOL enable
);

/**
 * TraceClose - トレースファイルを閉じる
 * 
 * @param port_name  デバイスのポート名/シリアル番号
 * 
 * @return エラーコード (NO_ERROR = 成功)
 */
NIDEC_API DWORD NIDEC_CALL TraceClose(
    LPCSTR port_name
);

#ifdef __cplusplus
}
#endif

#endif // _NIDECLIB_H_