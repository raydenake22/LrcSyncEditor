using System;
using System.Collections.Generic;
using System.Globalization;

namespace LrcSyncEditor.Core
{
    /// <summary>介面語言字串表，依系統語言或 ini 設定選繁體中文、英文、简体中文或日本語。</summary>
    public static class Strings
    {
        // 字串表欄位順序: [0] 繁體中文、[1] English、[2] 简体中文、[3] 日本語。
        // 新增語言: 每列加一欄翻譯、Initialize 與選單加一個選項、T 依語言選欄位，呼叫處不動。
        // 某欄為 null 或空字串時退回英文欄。含 {0} 的列以 Strings.Format 呼叫，其餘以 Strings.T 呼叫。
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "ButtonAlignAll", new string[] { "全部對齊", "Align all", "全部对齐", "すべて整列" } },
            { "ButtonAutoAlign", new string[] { "自動對齊", "Auto-align", "自动对齐", "自動整列" } },
            { "ButtonCancel", new string[] { "取消", "Cancel", "取消", "キャンセル" } },
            { "ButtonOK", new string[] { "確定", "OK", "确定", "OK" } },
            { "ButtonOpenExternalEditor", new string[] { "以外部編輯器開啟", "Open in external editor", "以外部编辑器打开", "外部エディターで開く" } },
            { "ButtonSave", new string[] { "儲存", "Save", "保存", "保存" } },
            { "Dialog01MDXNALyricTimestamp", new string[] { "{0} {1} MDX\n動態歌詞時間碼輔助校對編輯器。使用 MDX-Net 人聲分離曲線輔助對齊。\n\nCopyright © 2027 R22\nLicensed under the GNU General Public License v3.0.\nhttps://github.com/raydenake22/LrcSyncEditor\n\n人聲模型: UVR_MDXNET_9482 (ONNX Runtime)", "{0} {1} MDX\nA lyric timestamp editor that uses the MDX-Net vocal separation curve to assist alignment.\n\nCopyright © 2027 R22\nLicensed under the GNU General Public License v3.0.\nhttps://github.com/raydenake22/LrcSyncEditor\n\nVocal model: UVR_MDXNET_9482 (ONNX Runtime)", "{0} {1} MDX\n动态歌词时间码辅助校对编辑器。使用 MDX-Net 人声分离曲线辅助对齐。\n\nCopyright © 2027 R22\nLicensed under the GNU General Public License v3.0.\nhttps://github.com/raydenake22/LrcSyncEditor\n\n人声模型: UVR_MDXNET_9482 (ONNX Runtime)", "{0} {1} MDX\n動的歌詞タイムコード調整エディター。MDX-Net のボーカル分離カーブで整列を支援します。\n\nCopyright © 2027 R22\nLicensed under the GNU General Public License v3.0.\nhttps://github.com/raydenake22/LrcSyncEditor\n\nボーカル モデル: UVR_MDXNET_9482 (ONNX Runtime)" } },
            { "DialogAbout", new string[] { "關於此程式", "About", "关于此程序", "バージョン情報" } },
            { "DialogDoWantSaveChanges", new string[] { "要儲存變更嗎？", "Do you want to save changes?", "要保存更改吗？", "変更を保存しますか?" } },
            { "DialogError", new string[] { "發生錯誤", "Error", "发生错误", "エラー" } },
            { "DialogErrorOccurredDetailsWereWrittenLrcSyncEditor", new string[] { "發生錯誤，詳細資料已寫入 LrcSyncEditor.error.log。\n\n{0}", "An error occurred. Details were written to LrcSyncEditor.error.log.\n\n{0}", "发生错误，详细信息已写入 LrcSyncEditor.error.log。\n\n{0}", "エラーが発生しました。詳細は LrcSyncEditor.error.log に書き込まれました。\n\n{0}" } },
            { "DialogFailedLoadLyrics", new string[] { "載入歌詞失敗", "Failed to load lyrics", "加载歌词失败", "歌詞の読み込みに失敗しました" } },
            { "DialogFileDoesExistWasRemovedFrom", new string[] { "檔案不存在，已從最近使用的項目移除:\n\n", "The file does not exist and was removed from recent items:\n\n", "文件不存在，已从最近使用的项目移除:\n\n", "ファイルが存在しないため、最近使った項目から削除されました:\n\n" } },
            { "DialogLoadFailed", new string[] { "載入失敗", "Load failed", "加载失败", "読み込みに失敗しました" } },
            { "DialogMDXVocalSeparationInferenceFailed", new string[] { "MDX 人聲分離推理失敗。", "MDX vocal separation inference failed.", "MDX 人声分离推理失败。", "MDX ボーカル分離の推論に失敗しました。" } },
            { "DialogRecentItems", new string[] { "最近使用的項目", "Recent items", "最近使用的项目", "最近使った項目" } },
            { "DialogWarning", new string[] { "警告", "Warning", "警告", "警告" } },
            { "ErrorCannotOverwriteOriginalVersion0File", new string[] { "無法覆寫原始版本 0 號(.00.lrc)，請開啟無序號的工作檔，然後再試一次。", "Cannot overwrite the original version 0 file (.00.lrc). Open the working file without a version number and try again.", "无法覆盖原始版本 0 号(.00.lrc)，请打开无序号的工作文件，然后再试一次。", "元のバージョン 0 ファイル (.00.lrc) は上書きできません。番号のない作業ファイルを開いて、もう一度お試しください。" } },
            { "ErrorCouldOpenAudioOutputDeviceN", new string[] { "無法開啟音訊輸出裝置。\n\n錯誤碼: {0}", "Could not open the audio output device.\n\nError code: {0}", "无法打开音频输出设备。\n\n错误代码: {0}", "オーディオ出力デバイスを開けませんでした。\n\nエラー コード: {0}" } },
            { "ErrorFailed0x", new string[] { "失敗 (0x", " failed (0x", "失败 (0x", " に失敗しました (0x" } },
            { "ErrorInvalidAudioFormatChannels", new string[] { "音訊格式異常 (通道 ", "Invalid audio format (channels ", "音频格式异常 (通道", "オーディオ形式が不正です (チャンネル " } },
            { "ErrorInvalidBitDepth", new string[] { "位元深度異常: ", "Invalid bit depth: ", "位深度异常:", "ビット深度が不正です: " } },
            { "ErrorInvalidDecodeBufferLength", new string[] { "解碼緩衝區異常 (長度 ", "Invalid decode buffer (length ", "解码缓冲区异常 (长度", "デコード バッファーが不正です (長さ " } },
            { "ErrorMediaFoundationInitializationFailed0x", new string[] { "Media Foundation 初始化失敗 (0x", "Media Foundation initialization failed (0x", "Media Foundation 初始化失败 (0x", "Media Foundation の初期化に失敗しました (0x" } },
            { "ErrorONNXRuntimeError0", new string[] { "ONNX Runtime 錯誤: {0}", "ONNX Runtime error: {0}", "ONNX Runtime 错误: {0}", "ONNX Runtime エラー: {0}" } },
            { "ErrorOnlyPCMIEEEFloatSupported", new string[] { ")，只支援 PCM 與 IEEE float。", "). Only PCM and IEEE float are supported.", ")，只支持 PCM 与 IEEE float。", ")。PCM と IEEE float のみサポートされています。" } },
            { "ErrorOnnxruntimeDllDoesSupportRequiredC", new string[] { "onnxruntime.dll 不支援所需的 C API 版本。", "onnxruntime.dll does not support the required C API version.", "onnxruntime.dll 不支持所需的 C API 版本。", "onnxruntime.dll は必要な C API バージョンをサポートしていません。" } },
            { "ErrorSampleRate", new string[] { "，取樣率 ", ", sample rate ", "，采样率", "、サンプル レート " } },
            { "ErrorUnrecognizedRIFFHeaderValidWAVEAudio", new string[] { "無法識別 RIFF 標頭，不是正確的 WAVE 音訊。", "Unrecognized RIFF header. This is not valid WAVE audio.", "无法识别 RIFF 标头，不是正确的 WAVE 音频。", "RIFF ヘッダーを認識できません。有効な WAVE オーディオではありません。" } },
            { "ErrorUnrecognizedWAVEHeaderValidWAVEAudio", new string[] { "無法識別 WAVE 標頭，不是正確的 WAVE 音訊", "Unrecognized WAVE header. This is not valid WAVE audio", "无法识别 WAVE 标头，不是正确的 WAVE 音频", "WAVE ヘッダーを認識できません。有効な WAVE オーディオではありません" } },
            { "ErrorUnsupportedBitDepth", new string[] { "不支援的位元深度: ", "Unsupported bit depth: ", "不支持的位深度:", "サポートされていないビット深度: " } },
            { "ErrorUnsupportedWAVEEncodingFormat", new string[] { "不支援的 WAVE 編碼(format=", "Unsupported WAVE encoding (format=", "不支持的 WAVE 编码(format=", "サポートされていない WAVE エンコード (format=" } },
            { "ErrorValidAudioDataWasFound", new string[] { "找不到有效的音訊資料。", "No valid audio data was found.", "找不到有效的音频数据。", "有効なオーディオ データが見つかりませんでした。" } },
            { "ErrorWAVEAudioMissingFmtDataChunk", new string[] { "WAVE 音訊缺少 fmt 或 data 區塊。", "The WAVE audio is missing the fmt or data chunk.", "WAVE 音频缺少 fmt 或 data 块。", "WAVE オーディオに fmt または data チャンクがありません。" } },
            { "ErrorWaveOutPrepareHeaderFailedNNErrorCode0", new string[] { "waveOutPrepareHeader 失敗。\n\n錯誤碼: {0}", "waveOutPrepareHeader failed.\n\nError code: {0}", "waveOutPrepareHeader 失败。\n\n错误代码: {0}", "waveOutPrepareHeader に失敗しました。\n\nエラー コード: {0}" } },
            { "ErrorWaveOutWriteFailedNNErrorCodeResult", new string[] { "waveOutWrite 失敗。\n\n錯誤碼: {result}", "waveOutWrite failed.\n\nError code: {result}", "waveOutWrite 失败。\n\n错误代码: {result}", "waveOutWrite に失敗しました。\n\nエラー コード: {result}" } },
            { "Help10MsEarlierRNShowsAll", new string[] { "提前 10ms\r\n歌詞整體提早 10 ms 顯示。", "10 ms earlier\r\nShows all lyrics 10 ms earlier.", "提前 10ms\r\n歌词整体提前 10 ms 显示。", "10 ms 早く\r\n歌詞全体を 10 ms 早く表示します。" } },
            { "Help10MsLaterRNShowsAll", new string[] { "延後 -10ms\r\n歌詞整體延後 10 ms 顯示。", "10 ms later\r\nShows all lyrics 10 ms later.", "延后 -10ms\r\n歌词整体延后 10 ms 显示。", "10 ms 遅く\r\n歌詞全体を 10 ms 遅く表示します。" } },
            { "Help50MsEarlierRNShowsAll", new string[] { "提前 50ms\r\n歌詞整體提早 50 ms 顯示。", "50 ms earlier\r\nShows all lyrics 50 ms earlier.", "提前 50ms\r\n歌词整体提前 50 ms 显示。", "50 ms 早く\r\n歌詞全体を 50 ms 早く表示します。" } },
            { "Help50MsLaterRNShowsAll", new string[] { "延後 -50ms\r\n歌詞整體延後 50 ms 顯示。", "50 ms later\r\nShows all lyrics 50 ms later.", "延后 -50ms\r\n歌词整体延后 50 ms 显示。", "50 ms 遅く\r\n歌詞全体を 50 ms 遅く表示します。" } },
            { "HelpAccompanimentRNWithOnlyAccompanimentEnabled", new string[] { "伴奏\r\n只啟用伴奏時單獨播放移除人聲後的伴奏，人聲與伴奏都啟用時播放原始音訊，兩者都停用時靜音。", "Instrumental\r\nWith only instrumental enabled, plays the audio with vocals removed. With both enabled, plays the original audio. With both disabled, playback is silent.", "伴奏\r\n只启用伴奏时单独播放移除人声后的伴奏，人声与伴奏都启用时播放原始音频，两者都禁用时静音。", "インストゥルメンタル\r\nインストゥルメンタルのみ有効な場合はボーカルを除去した音声を再生し、両方有効な場合は元のオーディオを再生し、両方無効な場合は無音になります。" } },
            { "HelpAfterLineRNTheFirstVocal", new string[] { "句後線\r\n句後線是每行時間碼之後，在「最接近搜尋範圍」設定範圍內找到的第一個人聲上升點，搜尋範圍跟隨該設定。", "After line\r\nThe first vocal rise found after each line timestamp, within the Nearest search range setting.", "句后线\r\n句后线是每行时间码之后，在“最接近搜索范围”设置范围内找到的第一个人声上升点，搜索范围跟随该设置。", "行後ライン\r\n行後ラインは、各行のタイムコードの後で「最も近い検索範囲」の設定範囲内に見つかった最初のボーカル立ち上がり点です。検索範囲はその設定に従います。" } },
            { "HelpAlignAfterLineRNSearchesOnly", new string[] { "對齊句後線\r\n每行只往後尋找人聲上升點，搜尋範圍跟隨「最接近搜尋範圍」設定。", "Align to after line\r\nSearches only forward for a vocal rise, within the Nearest search range setting.", "对齐句后线\r\n每行只往后查找人声上升点，搜索范围跟随“最接近搜索范围”设置。", "行後ラインに整列\r\n各行で後方向のみボーカルの立ち上がり点を検索します。検索範囲は「最も近い検索範囲」の設定に従います。" } },
            { "HelpAlignAllRNCorrectsAllTimestamps", new string[] { "全部對齊\r\n使用 MDX 曲線修正全部時間碼；找不到合適上升點、超過容許距離或會撞到相鄰行的項目會被跳過。", "Align all\r\nCorrects all timestamps with the MDX curve. Lines with no suitable rise, beyond the tolerance, or colliding with a neighbor are skipped.", "全部对齐\r\n使用 MDX 曲线修正全部时间码；找不到合适上升点、超过容差距离或会与相邻行冲突的项目会被跳过。", "すべて整列\r\nMDX カーブを使用してすべてのタイムコードを修正します。適切な立ち上がり点が見つからないもの、許容距離を超えるもの、隣の行と衝突するものはスキップされます。" } },
            { "HelpAlignBeforeLineRNSearchesOnly", new string[] { "對齊句前線\r\n每行只往前尋找人聲上升點，搜尋範圍跟隨「最接近搜尋範圍」設定。", "Align to before line\r\nSearches only backward for a vocal rise, within the Nearest search range setting.", "对齐句前线\r\n每行只往前查找人声上升点，搜索范围跟随“最接近搜索范围”设置。", "行前ラインに整列\r\n各行で前方向のみボーカルの立ち上がり点を検索します。検索範囲は「最も近い検索範囲」の設定に従います。" } },
            { "HelpAlignNearestLineRNSearchesBefore", new string[] { "對齊最接近的線\r\n在目前時間碼前後，於「最接近搜尋範圍」設定範圍內尋找人聲上升點，對齊距離最近的一條參考線。", "Align to nearest line\r\nSearches before and after the current timestamp, within the Nearest search range setting, and aligns to the nearest reference line.", "对齐最接近的线\r\n在当前时间码前后，于“最接近搜索范围”设置范围内查找人声上升点，对齐距离最近的一条参考线。", "最も近いラインに整列\r\n現在のタイムコードの前後で、「最も近い検索範囲」の設定範囲内にボーカルの立ち上がり点を検索し、最も近い参照ラインに整列します。" } },
            { "HelpAutoAlignRNCorrectsTimestampsRubber", new string[] { "自動對齊\r\n對框選或 Ctrl+點選的多行，或目前單一選取行，依目前模式使用 MDX 曲線修正時間碼。", "Auto-align\r\nCorrects the timestamps of rubber-band or Ctrl+clicked lines, or the single selected line, with the MDX curve in the current mode.", "自动对齐\r\n对框选或 Ctrl+单击的多行，或当前单一所选行，按当前模式使用 MDX 曲线修正时间码。", "自動整列\r\nドラッグ選択または Ctrl+クリックで選択した複数行、または現在の単一行について、現在のモードで MDX カーブを使用してタイムコードを修正します。" } },
            { "HelpBack5SecondsRNMovesPlayback", new string[] { "往前 5 秒\r\n播放位置往前移 5 秒，並把該位置捲入時間軸可見範圍。", "Back 5 seconds\r\nMoves the playback position back 5 seconds and scrolls it into view on the timeline.", "往前 5 秒\r\n播放位置往前移 5 秒，并把该位置滚动到时间轴可见范围。", "5 秒戻る\r\n再生位置を 5 秒戻し、その位置をタイムラインの表示範囲にスクロールします。" } },
            { "HelpBeforeLineRNTheLastVocal", new string[] { "句前線\r\n句前線是每行時間碼之前，在「最接近搜尋範圍」設定範圍內找到的最後一個人聲上升點，搜尋範圍跟隨該設定。", "Before line\r\nThe last vocal rise found before each line timestamp, within the Nearest search range setting.", "句前线\r\n句前线是每行时间码之前，在“最接近搜索范围”设置范围内找到的最后一个人声上升点，搜索范围跟随该设置。", "行前ライン\r\n行前ラインは、各行のタイムコードの前で「最も近い検索範囲」の設定範囲内に見つかった最後のボーカル立ち上がり点です。検索範囲はその設定に従います。" } },
            { "HelpEmptyLineEndThresholdRNEmpty", new string[] { "空行結束臨界值\r\n空行會對齊到曲線向下超過此值的位置，以結束上一行歌詞的顯示。", "Empty-line end threshold\r\nEmpty lines align to where the curve falls below this value, ending the previous lyric line display.", "空行结束阈值\r\n空行会对齐到曲线向下超过此值的位置，以结束上一行歌词的显示。", "空行終了しきい値\r\n空行は、カーブがこの値を下回る位置に整列し、前の歌詞行の表示を終了します。" } },
            { "HelpEmptySpaceRNThisPlaceholderCan", new string[] { "空白位置\r\n這個是用來佔位的，您可以不用理會他。", "Empty space\r\nThis is a placeholder. You can ignore it.", "空白位置\r\n这个是用来占位的，您可以不用管它。", "空きスペース\r\nこれはプレースホルダーです。気にしないでください。" } },
            { "HelpForward5SecondsRNMovesPlayback", new string[] { "向後 5 秒\r\n播放位置往後移 5 秒，並把該位置捲入時間軸可見範圍。", "Forward 5 seconds\r\nMoves the playback position forward 5 seconds and scrolls it into view on the timeline.", "向后 5 秒\r\n播放位置往后移 5 秒，并把该位置滚动到时间轴可见范围。", "5 秒進む\r\n再生位置を 5 秒進め、その位置をタイムラインの表示範囲にスクロールします。" } },
            { "HelpHorizontalScrollBarRNViewsOther", new string[] { "水平捲軸\r\n檢視音訊的其他位置，不變更播放游標，歌詞時間碼或縮放比例。", "Horizontal scroll bar\r\nViews other parts of the audio without changing the play cursor, lyric timestamps, or zoom.", "水平滚动条\r\n查看音频的其他位置，不更改播放光标，歌词时间码或缩放比例。", "水平スクロール バー\r\nオーディオの他の位置を表示します。再生カーソル、歌詞タイムコード、ズーム倍率は変更されません。" } },
            { "HelpLyricEditorRNOneTimestampLyric", new string[] { "歌詞編輯視窗\r\n每行顯示一個時間碼與歌詞。點選歌詞片段或同步後，游標會移動到對應行。空白行寫成時間碼加一個空格以截斷上一行顯示。", "Lyric editor\r\nOne timestamp and lyric per line. Clicking a lyric clip or syncing moves the caret to the matching line. A blank line is written as a timestamp plus one space to truncate the previous line.", "歌词编辑窗口\r\n每行显示一个时间码与歌词。单击歌词片段或同步后，光标会移动到对应行。空白行写成时间码加一个空格以截断上一行显示。", "歌詞エディター\r\n各行にタイムコードと歌詞が表示されます。歌詞クリップをクリックするか同期すると、カーソルが対応する行に移動します。空行はタイムコードにスペースを付けた形式で書き込まれ、前の行の表示を打ち切ります。" } },
            { "HelpMDXCurveRNTheGreenCurve", new string[] { "MDX 曲線\r\n綠色曲線表示 MDX 估計的人聲強度，上升位置通常接近歌詞開始發聲的位置。", "MDX curve\r\nThe green curve shows the MDX-estimated vocal level. Its rises are usually near where a lyric line starts.", "MDX 曲线\r\n绿色曲线表示 MDX 估计的人声强度，上升位置通常接近歌词开始发声的位置。", "MDX カーブ\r\n緑のカーブは MDX が推定したボーカルの強さを表します。立ち上がり位置は通常、歌詞が発声し始める位置に近くなります。" } },
            { "HelpMagnetRNWhenDraggedNearPlay", new string[] { "磁石\r\n拖近播放游標、相鄰歌詞行或顯示中的句前線或句後線時，歌詞片段會貼齊該位置。", "Magnet\r\nWhen dragged near the play cursor, a neighboring lyric line, or a visible before/after line, a lyric clip snaps to that position.", "磁吸\r\n拖近播放光标、相邻歌词行或显示中的句前线或句后线时，歌词片段会贴齐该位置。", "マグネット\r\n再生カーソル、隣の歌詞行、表示中の行前ラインまたは行後ラインに近づけてドラッグすると、歌詞クリップがその位置にスナップします。" } },
            { "HelpNearestSearchRangeRNInMilliseconds", new string[] { "最接近搜尋範圍\r\n單位毫秒。決定句前線、句後線、磁石吸附與三種對齊模式可以距離原始時間碼多遠尋找上升點，顯示與對齊共用此搜尋範圍。", "Nearest search range\r\nIn milliseconds. How far from the original timestamp the before/after lines, magnet, and the three align modes may search for a rise. Display and alignment share this range.", "最接近搜索范围\r\n单位毫秒。决定句前线、句后线、磁吸吸附与三种对齐模式可以距离原始时间码多远查找上升点，显示与对齐共用此搜索范围。", "最も近い検索範囲\r\n単位はミリ秒です。行前ライン、行後ライン、マグネット スナップ、3 つの整列モードが元のタイムコードからどれだけ離れて立ち上がり点を検索できるかを決めます。表示と整列でこの検索範囲を共有します。" } },
            { "HelpNextLineRNMovesPlayCursor", new string[] { "下一行\r\n播放游標移至目前位置之後的最近一行歌詞，沒有下一行時移至歌曲結尾。", "Next line\r\nMoves the play cursor to the nearest lyric line after the current position, or to the end of the song if there is none.", "下一行\r\n播放光标移至当前位置之后的最近一行歌词，没有下一行时移至歌曲结尾。", "次の行\r\n再生カーソルを現在の位置より後で最も近い歌詞行に移動します。次の行がない場合は曲の最後に移動します。" } },
            { "HelpOffsetRNGlobalLRCTimeOffset", new string[] { "位移\r\nLRC 全域時間位移設定區。正數使歌詞提早顯示，負數使歌詞延後顯示。", "Offset\r\nGlobal LRC time offset. Positive values show lyrics earlier; negative values show them later.", "偏移\r\nLRC 全局时间偏移设置区。正数使歌词提前显示，负数使歌词延后显示。", "オフセット\r\nLRC の全体的な時間オフセット設定です。正の値で歌詞が早く表示され、負の値で遅く表示されます。" } },
            { "HelpOffsetRNWrittenOffsetTagMilliseconds", new string[] { "位移\r\n寫入 [offset:] 標籤，單位毫秒。正數使歌詞提早顯示，負數使歌詞延後顯示。", "Offset\r\nWritten to the [offset:] tag, in milliseconds. Positive values show lyrics earlier; negative values show them later.", "偏移\r\n写入 [offset:] 标签，单位毫秒。正数使歌词提前显示，负数使歌词延后显示。", "オフセット\r\n[offset:] タグに書き込まれます。単位はミリ秒です。正の値で歌詞が早く表示され、負の値で遅く表示されます。" } },
            { "HelpOpenExternalEditorRNSavesUnapplied", new string[] { "以外部編輯器開啟\r\n儲存未套用的變更，然後以 Windows 記事本開啟檔案，適合大量文字整理。", "Open in external editor\r\nSaves unapplied changes, then opens the file in Windows Notepad, suited to bulk text editing.", "以外部编辑器打开\r\n保存未应用的更改，然后以 Windows 记事本打开文件，适合大量文字整理。", "外部エディターで開く\r\n未適用の変更を保存してから、Windows のメモ帳でファイルを開きます。大量のテキスト整理に適しています。" } },
            { "HelpPauseRNStopsAtCurrentPosition", new string[] { "暫停\r\n停在目前位置，之後可從同一位置繼續播放。", "Pause\r\nStops at the current position so playback can resume from there.", "暂停\r\n停在当前位置，之后可从同一位置继续播放。", "一時停止\r\n現在の位置で停止します。後で同じ位置から再生を再開できます。" } },
            { "HelpPlayPauseRNPausesDuringPlayback", new string[] { "播放/暫停\r\n播放中按下會暫停，暫停或停止時按下會從播放游標位置播放，文字隨狀態切換。", "Play/Pause\r\nPauses during playback; when paused or stopped, plays from the play cursor. The text changes with the state.", "播放/暂停\r\n播放中按下会暂停，暂停或停止时按下会从播放光标位置播放，文字随状态切换。", "再生/一時停止\r\n再生中に押すと一時停止し、一時停止または停止中に押すと再生カーソルの位置から再生します。テキストは状態に応じて切り替わります。" } },
            { "HelpPlayRNPlaysFromPlayCursor", new string[] { "播放\r\n從播放游標位置播放，暫停時則從暫停位置繼續，播放游標在結尾時從頭播放。", "Play\r\nPlays from the play cursor, resumes from the paused position, or plays from the start if the cursor is at the end.", "播放\r\n从播放光标位置播放，暂停时则从暂停位置继续，播放光标在结尾时从头播放。", "再生\r\n再生カーソルの位置から再生します。一時停止中はその位置から再開し、再生カーソルが最後にある場合は最初から再生します。" } },
            { "HelpPlaybackDisplayToolbarRNTransportControls", new string[] { "播放與顯示工具列\r\n傳輸控制與顯示切換區。包含上一行、播放、暫停、停止、下一行、人聲與伴奏分軌、MDX 曲線、句前線、句後線、磁石與聲譜對比。", "Playback and display toolbar\r\nTransport controls and display toggles: previous line, play, pause, stop, next line, vocal and instrumental stems, MDX curve, before/after lines, magnet, and spectrogram contrast.", "播放与显示工具栏\r\n传输控制与显示切换区。包含上一行、播放、暂停、停止、下一行、人声与伴奏分轨、MDX 曲线、句前线、句后线、磁吸与频谱对比。", "再生と表示のツールバー\r\nトランスポート コントロールと表示切り替えの領域です。前の行、再生、一時停止、停止、次の行、ボーカルとインストゥルメンタルのステム、MDX カーブ、行前ライン、行後ライン、マグネット、スペクトログラムのコントラストが含まれます。" } },
            { "HelpPlaybackOptionsRNPlaybackControlsCurrent", new string[] { "播放選項\r\n播放控制區。顯示目前播放時間，並提供倒退 5 秒，播放/暫停與快進 5 秒。", "Playback options\r\nPlayback controls: current playback time, back 5 seconds, play/pause, and forward 5 seconds.", "播放选项\r\n播放控制区。显示当前播放时间，并提供后退 5 秒，播放/暂停与快进 5 秒。", "再生オプション\r\n再生コントロール領域です。現在の再生時間を表示し、5 秒戻る、再生/一時停止、5 秒進むを提供します。" } },
            { "HelpPlaybackTimeRNShowsCurrentPlayback", new string[] { "播放時間\r\n顯示目前播放位置。停止或暫停時顯示播放游標所在時間，格式為 分鐘:秒數.毫秒。", "Playback time\r\nShows the current playback position. When stopped or paused, shows the play cursor time as minutes:seconds.milliseconds.", "播放时间\r\n显示当前播放位置。停止或暂停时显示播放光标所在时间，格式为 分钟:秒数.毫秒。", "再生時間\r\n現在の再生位置を表示します。停止または一時停止中は再生カーソルの時間を表示します。形式は 分:秒.ミリ秒 です。" } },
            { "HelpPreviewRNTheCurrentLyricCentered", new string[] { "預覽視窗\r\n目前歌詞置中並以醒目提示色彩顯示，位移設定會影響目前行的判定。此區域為唯讀。", "Preview\r\nThe current lyric is centered and highlighted; the offset affects which line is current. This area is read-only.", "预览窗口\r\n当前歌词居中并以突出显示颜色显示，偏移设置会影响当前行的判定。此区域为只读。", "プレビュー\r\n現在の歌詞が中央揃えで強調色で表示されます。オフセット設定は現在の行の判定に影響します。この領域は読み取り専用です。" } },
            { "HelpPreviousLineRNMovesPlayCursor", new string[] { "上一行\r\n播放游標移至目前位置之前的最近一行歌詞，沒有上一行時移動到音訊開頭。", "Previous line\r\nMoves the play cursor to the nearest lyric line before the current position, or to the start of the audio if there is none.", "上一行\r\n播放光标移至当前位置之前的最近一行歌词，没有上一行时移动到音频开头。", "前の行\r\n再生カーソルを現在の位置より前で最も近い歌詞行に移動します。前の行がない場合はオーディオの先頭に移動します。" } },
            { "HelpSaveRNAppliesEditorContentsWrites", new string[] { "儲存\r\n套用文字編輯視窗內容並寫回檔案。重複歌詞組合成多時間碼單行，簽名標籤依設定寫入。", "Save\r\nApplies the editor contents and writes them back to the file. Repeated lyrics are combined into one line with multiple timestamps; signature tags are written per settings.", "保存\r\n应用文字编辑窗口内容并写回文件。重复歌词组合成多时间码单行，签名标签按设置写入。", "保存\r\nテキスト エディターの内容を適用してファイルに書き戻します。繰り返しの歌詞は複数のタイムコードを持つ 1 行にまとめられ、署名タグは設定に従って書き込まれます。" } },
            { "HelpSnapToleranceRNInMillisecondsBefore", new string[] { "貼齊容許值\r\n單位毫秒。句前線或句後線模式下，上升點超過此距離就不移動。空行尋找人聲結束點時也在此範圍內搜尋。", "Snap tolerance\r\nIn milliseconds. In before/after line modes, a rise farther than this is not used. Empty lines also search for the vocal end within this range.", "贴齐容差\r\n单位毫秒。句前线或句后线模式下，上升点超过此距离就不移动。空行查找人声结束点时也在此范围内搜索。", "スナップ許容値\r\n単位はミリ秒です。行前ラインまたは行後ラインモードでは、立ち上がり点がこの距離を超えると移動しません。空行でボーカルの終了点を検索する場合もこの範囲内を検索します。" } },
            { "HelpSnapVocalsRNLyricLinesSnap", new string[] { "自動貼齊人聲\r\n一般歌詞行貼齊選定模式的人聲上升點，空行貼齊人聲結束點。找不到合適位置時保留按下同步時的時間。", "Snap to vocals\r\nLyric lines snap to the vocal rise for the selected mode; empty lines snap to the vocal end. If no suitable position is found, the time when Sync was pressed is kept.", "自动贴齐人声\r\n一般歌词行贴齐所选模式的人声上升点，空行贴齐人声结束点。找不到合适位置时保留按下同步时的时间。", "ボーカルに自動スナップ\r\n通常の歌詞行は選択したモードのボーカル立ち上がり点にスナップし、空行はボーカルの終了点にスナップします。適切な位置が見つからない場合は、同期を押した時点の時間が保持されます。" } },
            { "HelpSpectrogramContrastRNMoveRightIncrease", new string[] { "聲譜對比\r\n向右以提高對比度，弱訊號較不明顯並突出強訊號。向左降低對比對，較弱的聲音以清晰顯示。", "Spectrogram contrast\r\nMove right to increase contrast, making weak signals less visible and strong signals stand out. Move left to lower contrast and show quieter sounds more clearly.", "频谱对比\r\n向右以提高对比度，弱信号较不明显并突出强信号。向左降低对比度，以便清晰显示较弱的声音。", "スペクトログラムのコントラスト\r\n右に移動するとコントラストが上がり、弱い信号は目立たなくなり、強い信号が際立ちます。左に移動するとコントラストが下がり、弱い音もはっきり表示されます。" } },
            { "HelpStatusBarRNShowsStatusMessages", new string[] { "狀態列\r\n顯示目前狀態訊息，游標位置資訊與 MDX 計算進度等。", "Status bar\r\nShows status messages, cursor position, MDX progress, and more.", "状态栏\r\n显示当前状态消息，光标位置信息与 MDX 计算进度等。", "ステータス バー\r\n現在のステータス メッセージ、カーソル位置情報、MDX の計算の進行状況などを表示します。" } },
            { "HelpStopRNStopsPlaybackMovesPlay", new string[] { "停止\r\n停止播放，並把播放游標移動到音訊開頭。", "Stop\r\nStops playback and moves the play cursor to the start of the audio.", "停止\r\n停止播放，并把播放光标移动到音频开头。", "停止\r\n再生を停止し、再生カーソルをオーディオの先頭に移動します。" } },
            { "HelpSyncOptionsRNSettingsSyncingAuto", new string[] { "同步選項\r\n同步與自動對齊的設定區域。包含同步選取行、自動貼齊人聲、對齊模式、貼齊容許值、空行結束臨界值、最接近搜尋範圍與自動對齊按鈕。", "Sync options\r\nSettings for syncing and auto-align: sync selected line, snap to vocals, align mode, snap tolerance, empty-line end threshold, nearest search range, and auto-align buttons.", "同步选项\r\n同步与自动对齐的设置区域。包含同步所选行、自动贴齐人声、对齐模式、贴齐容差、空行结束阈值、最接近搜索范围与自动对齐按钮。", "同期オプション\r\n同期と自動整列の設定領域です。選択行の同期、ボーカルへの自動スナップ、整列モード、スナップ許容値、空行終了しきい値、最も近い検索範囲、自動整列ボタンが含まれます。" } },
            { "HelpSyncSelectedLineRNInsertsUpdates", new string[] { "同步選取行\r\n插入或更新游標所在行的時間碼，空行會寫入時間碼加一個空格作為截斷行，完成後自動切換到下一行。", "Sync selected line\r\nInserts or updates the timestamp of the line at the caret. An empty line gets a timestamp plus one space as a truncation line. Moves to the next line when done.", "同步所选行\r\n插入或更新光标所在行的时间码，空行会写入时间码加一个空格作为截断行，完成后自动切换到下一行。", "選択行を同期\r\nカーソルのある行のタイムコードを挿入または更新します。空行には打ち切り行としてタイムコードとスペースが書き込まれ、完了後に自動で次の行に切り替わります。" } },
            { "HelpTimelineRNClickLyricClipSelect", new string[] { "時間軸\r\n點選歌詞片段可同步選取編輯行。拖動片段時修改時間碼，點選或拖動聲譜圖區域可移動播放游標並試聽。", "Timeline\r\nClick a lyric clip to select the matching editor line. Drag a clip to change its timestamp. Click or drag in the spectrogram to move the play cursor and audition.", "时间轴\r\n单击歌词片段可同步选择编辑行。拖动片段时修改时间码，单击或拖动频谱图区域可移动播放光标并试听。", "タイムライン\r\n歌詞クリップをクリックすると編集行が同期して選択されます。クリップをドラッグするとタイムコードが変更され、スペクトログラム領域をクリックまたはドラッグすると再生カーソルを移動して試聴できます。" } },
            { "HelpVocalsRNWithOnlyVocalsEnabled", new string[] { "人聲\r\n只啟用人聲時單獨播放分離後的人聲，人聲與伴奏都啟用時播放原始音訊，兩者都停用時靜音。", "Vocals\r\nWith only vocals enabled, plays the separated vocals alone. With both enabled, plays the original audio. With both disabled, playback is silent.", "人声\r\n只启用人声时单独播放分离后的人声，人声与伴奏都启用时播放原始音频，两者都禁用时静音。", "ボーカル\r\nボーカルのみ有効な場合は分離されたボーカルのみを再生し、ボーカルとインストゥルメンタルの両方が有効な場合は元のオーディオを再生し、両方無効な場合は無音になります。" } },
            { "HelpWhatRNYouClickedBorderPart", new string[] { "這是什麼呢?\r\n您按到一個邊界，這是 LRC 校對編輯器的一部份。", "What is this?\r\nYou clicked a border. This is part of the LRC Lyric Editor.", "这是什么呢?\r\n您按到一个边界，这是 LRC 校对编辑器的一部分。", "これは何ですか?\r\n境界をクリックしました。これは LRC 調整エディターの一部です。" } },
            { "LabelAccompaniment", new string[] { "伴奏", "Instrumental", "伴奏", "インストゥルメンタル" } },
            { "LabelAfterLine", new string[] { "句後線", "After line", "句后线", "行後ライン" } },
            { "LabelAlignAfterLine", new string[] { "對齊句後線", "After line", "对齐句后线", "行後ライン" } },
            { "LabelAlignBeforeLine", new string[] { "對齊句前線", "Before line", "对齐句前线", "行前ライン" } },
            { "LabelAlignNearestLine", new string[] { "對齊最接近的線", "Nearest line", "对齐最接近的线", "最も近いライン" } },
            { "LabelAuthorBy", new string[] { "作者 [by:]", "Author [by:]", "作者 [by:]", "作成者 [by:]" } },
            { "LabelBeforeLine", new string[] { "句前線", "Before line", "句前线", "行前ライン" } },
            { "LabelEmptyLineEndThreshold", new string[] { "空行結束臨界值", "Empty-line end threshold", "空行结束阈值", "空行終了しきい値" } },
            { "LabelMDXCurve", new string[] { "MDX 曲線", "MDX curve", "MDX 曲线", "MDX カーブ" } },
            { "LabelMagnet", new string[] { "磁石", "Magnet", "磁吸", "マグネット" } },
            { "LabelNearestSearchRange", new string[] { "最接近搜尋範圍", "Nearest search range", "最接近搜索范围", "最も近い検索範囲" } },
            { "LabelOffset", new string[] { "位移", "Offset", "偏移", "オフセット" } },
            { "LabelPlaybackOptions", new string[] { "播放選項", "Playback options", "播放选项", "再生オプション" } },
            { "LabelPlaybackTime", new string[] { "播放時間: ", "Playback time: ", "播放时间:", "再生時間: " } },
            { "LabelSpectrogramContrast2", new string[] { "聲譜對比 (+2)", "Spectrogram contrast (+2)", "频谱对比 (+2)", "コントラスト (+2)" } },
            { "LabelSyncOptions", new string[] { "同步選項", "Sync options", "同步选项", "同期オプション" } },
            { "LabelToolRe", new string[] { "製作工具 [re:", "Tool [re:", "制作工具 [re:", "作成ツール [re:" } },
            { "LabelVersionVe", new string[] { "版本 [ve:", "Version [ve:", "版本 [ve:", "バージョン [ve:" } },
            { "LabelVocals", new string[] { "人聲", "Vocals", "人声", "ボーカル" } },
            { "MenuAboutLrcSyncEditor", new string[] { "關於 LrcSyncEditor(&A)...", "About LrcSyncEditor (&A)...", "关于 LrcSyncEditor(&A)...", "LrcSyncEditor のバージョン情報(&A)..." } },
            { "MenuAlign", new string[] { "對齊(&A)", "Align (&A)", "对齐(&A)", "整列(&A)" } },
            { "MenuAlignAll", new string[] { "全部對齊(&A)", "Align All (&A)", "全部对齐(&A)", "すべて整列(&A)" } },
            { "MenuBack5SecondsJ", new string[] { "倒退 5 秒(&J)", "Back 5 Seconds (&J)", "后退 5 秒(&J)", "5 秒戻る(&J)" } },
            { "MenuEditE", new string[] { "編輯(&E)", "Edit (&E)", "编辑(&E)", "編集(&E)" } },
            { "MenuExitX", new string[] { "結束(&X)", "Exit (&X)", "退出(&X)", "終了(&X)" } },
            { "MenuExportAccompanimentI", new string[] { "匯出伴奏(&I)...", "Export Instrumental (&I)...", "导出伴奏(&I)...", "インストゥルメンタルをエクスポート(&I)..." } },
            { "MenuExportVocalsV", new string[] { "匯出人聲(&V)...", "Export Vocals (&V)...", "导出人声(&V)...", "ボーカルをエクスポート(&V)..." } },
            { "MenuFileF", new string[] { "檔案(&F)", "File (&F)", "文件(&F)", "ファイル(&F)" } },
            { "MenuFitWindowF", new string[] { "全曲顯示(&F)", "Zoom to Fit Song (&F)", "全曲显示(&F)", "曲全体を表示(&F)" } },
            { "MenuForward5SecondsK", new string[] { "前進 5 秒(&K)", "Forward 5 Seconds (&K)", "前进 5 秒(&K)", "5 秒進む(&K)" } },
            { "MenuHelpH", new string[] { "說明(&H)", "Help (&H)", "帮助(&H)", "ヘルプ(&H)" } },
            { "MenuLivePreviewP", new string[] { "即時預覽(&P)", "Live Preview (&P)", "实时预览(&P)", "ライブ プレビュー(&P)" } },
            { "MenuMagnetM", new string[] { "磁石(&M)", "Magnet (&M)", "磁吸(&M)", "マグネット(&M)" } },
            { "MenuNewNTCtrlN", new string[] { "開新檔案(&N)\tCtrl+N", "New (&N)\tCtrl+N", "新建文件(&N)\\tCtrl+N", "新規(&N)\tCtrl+N" } },
            { "MenuNextLyricLineN", new string[] { "下一行歌詞(&N)", "Next Lyric Line (&N)", "下一行歌词(&N)", "次の歌詞行(&N)" } },
            { "MenuOpenAudioO", new string[] { "開啟音訊(&O)...", "Open Audio (&O)...", "打开音频(&O)...", "オーディオを開く(&O)..." } },
            { "MenuOpenLRCL", new string[] { "開啟 LRC(&L)...", "Open LRC (&L)...", "打开 LRC(&L)...", "LRC を開く(&L)..." } },
            { "MenuPause", new string[] { "暫停(&A)", "Pause (&A)", "暂停(&A)", "一時停止(&A)" } },
            { "MenuPauseP", new string[] { "暫停(&P)", "Pause (&P)", "暂停(&P)", "一時停止(&P)" } },
            { "MenuPlayP", new string[] { "播放(&P)", "Play (&P)", "播放(&P)", "再生(&P)" } },
            { "MenuPreviousLyricLineB", new string[] { "上一行歌詞(&B)", "Previous Lyric Line (&B)", "上一行歌词(&B)", "前の歌詞行(&B)" } },
            { "MenuRecentItems", new string[] { "(沒有記錄)", "(No recent items)", "(无记录)", "(履歴なし)" } },
            { "MenuRecentItemsR", new string[] { "最近使用的項目(&R)", "Recent Items (&R)", "最近使用的项目(&R)", "最近使った項目(&R)" } },
            { "MenuRedoRTCtrlY", new string[] { "重做(&R)\tCtrl+Y", "Redo (&R)\tCtrl+Y", "重做(&R)\\tCtrl+Y", "やり直し(&R)\tCtrl+Y" } },
            { "MenuRefreshRTF5", new string[] { "重新整理(&R)\tF5", "Refresh (&R)\tF5", "刷新(&R)\\tF5", "最新の情報に更新(&R)\tF5" } },
            { "MenuSaveAs", new string[] { "另存新檔(&A)...", "Save As (&A)...", "另存为(&A)...", "名前を付けて保存(&A)..." } },
            { "MenuSaveSTCtrlS", new string[] { "儲存(&S)\tCtrl+S", "Save (&S)\tCtrl+S", "保存(&S)\\tCtrl+S", "保存(&S)\tCtrl+S" } },
            { "MenuSignatureInformationI", new string[] { "設定資訊(&I)...", "Signature Information (&I)...", "设置信息(&I)...", "署名情報(&I)..." } },
            { "MenuSnapVocalsV", new string[] { "自動貼齊人聲(&V)", "Snap to vocals (&V)", "自动贴齐人声(&V)", "自動スナップ(&V)" } },
            { "MenuSpectrogramFollowsStemsS", new string[] { "聲譜圖跟隨分軌(&S)", "Spectrogram Follows Stems (&S)", "频谱图跟随分轨(&S)", "スペクトログラムをステムに追従(&S)" } },
            { "MenuStopS", new string[] { "停止(&S)", "Stop (&S)", "停止(&S)", "停止(&S)" } },
            { "MenuSyncSelectedLineS", new string[] { "同步選取行(&S)", "Sync selected line (&S)", "同步所选行(&S)", "選択行を同期(&S)" } },
            { "MenuSyncSelectedLineY", new string[] { "同步選取行(&Y)", "Sync Selected Line (&Y)", "同步所选行(&Y)", "選択行を同期(&Y)" } },
            { "MenuUndoUTCtrlZ", new string[] { "復原(&U)\tCtrl+Z", "Undo (&U)\tCtrl+Z", "撤销(&U)\\tCtrl+Z", "元に戻す(&U)\tCtrl+Z" } },
            { "MenuVersionBackupSaveB", new string[] { "儲存版本備份(&B)", "Version Backup on Save (&B)", "保存版本备份(&B)", "バージョン バックアップを保存(&B)" } },
            { "MenuViewV", new string[] { "檢視(&V)", "View (&V)", "查看(&V)", "表示(&V)" } },
            { "MenuWhatSW", new string[] { "這是什麼說明(&W)", "What\'s This? (&W)", "这是什么帮助(&W)", "これは何ですか?(&W)" } },
            { "Status0Done1Aligned2Skipped", new string[] { "已{0}，共 {1} 項，已跳過 {2} 項。", "{0} done: {1} aligned, {2} skipped.", "已{0}，共 {1} 项，已跳过 {2} 项。", "{0} しました。合計 {1} 件、{2} 件をスキップしました。" } },
            { "StatusAllStemsDisabled", new string[] { "已停用所有軌道。", "All stems are disabled.", "已禁用所有轨道。", "すべてのステムが無効になっています。" } },
            { "StatusApplied0LyricLinesSaved", new string[] { "已套用 {0} 行歌詞文字並儲存。", "Applied {0} lyric lines and saved.", "已应用 {0} 行歌词文字并保存。", "{0} 行の歌詞テキストを適用して保存しました。" } },
            { "StatusApplied0LyricLinesVersionBackup", new string[] { "已套用 {0} 行歌詞文字，版本已備份。", "Applied {0} lyric lines; a version backup was created.", "已应用 {0} 行歌词文字，版本已备份。", "{0} 行の歌詞テキストを適用しました。バージョンがバックアップされました。" } },
            { "StatusAudioFileLoaded", new string[] { "並未載入音訊檔案。", "No audio file is loaded.", "并未加载音频文件。", "オーディオ ファイルが読み込まれていません。" } },
            { "StatusAudioLoadedStemsHaveEffect", new string[] { "並未載入音訊，分軌不會有作用。", "No audio is loaded; stems have no effect.", "并未加载音频，分轨不会有作用。", "オーディオが読み込まれていないため、ステムは機能しません。" } },
            { "StatusAudioLoadedThereStemExport", new string[] { "並未載入音訊，沒有可匯出的分軌。", "No audio is loaded; there is no stem to export.", "并未加载音频，没有可导出的分轨。", "オーディオが読み込まれていないため、エクスポートできるステムがありません。" } },
            { "StatusCanceled", new string[] { "已取消。", "Canceled.", "已取消。", "キャンセルされました。" } },
            { "StatusCaretTagLineSelectLyricLine", new string[] { "游標在標籤行，請先選取一行歌詞再同步。", "The caret is on a tag line. Select a lyric line before syncing.", "光标在标签行，请先选择一行歌词再同步。", "カーソルがタグ行にあります。同期する前に歌詞行を選択してください。" } },
            { "StatusComputingMDXVocalSeparation0", new string[] { "正在計算 MDX 人聲分離... 0%", "Computing MDX vocal separation... 0%", "正在计算 MDX 人声分离... 0%", "MDX ボーカル分離を計算しています... 0%" } },
            { "StatusComputingMDXVocalSeparation02", new string[] { "正在計算 MDX 人聲分離... {0}%", "Computing MDX vocal separation... {0}%", "正在计算 MDX 人声分离... {0}%", "MDX ボーカル分離を計算しています... {0}%" } },
            { "StatusComputingSpectrogram", new string[] { "正在計算聲譜圖", "Computing spectrogram", "正在计算频谱图", "スペクトログラムを計算しています" } },
            { "StatusComputingSpectrogram0", new string[] { "正在計算聲譜圖... {0}%", "Computing spectrogram... {0}%", "正在计算频谱图... {0}%", "スペクトログラムを計算しています... {0}%" } },
            { "StatusErrorSavingVocalFile", new string[] { "儲存 .vocal 檔案時發生錯誤: ", "Error saving the .vocal file: ", "保存 .vocal 文件时发生错误:", ".vocal ファイルの保存中にエラーが発生しました: " } },
            { "StatusExported01", new string[] { "已匯出{0}: {1}", "Exported {0}: {1}.", "已导出{0}: {1}", "{0} をエクスポートしました: {1}" } },
            { "StatusFFTSizeSet0", new string[] { "已設定 FFT 大小為 {0}。", "FFT size set to {0}.", "已设置 FFT 大小为 {0}。", "FFT サイズを {0} に設定しました。" } },
            { "StatusFFTSizeSet0RebuildingSpectrogram", new string[] { "已設定 FFT 大小為 {0}，正在重建聲譜圖。", "FFT size set to {0}. Rebuilding the spectrogram.", "已设置 FFT 大小为 {0}，正在重建频谱图。", "FFT サイズを {0} に設定しました。スペクトログラムを再構築しています。" } },
            { "StatusFailedLoadAudio", new string[] { "載入音訊失敗。", "Failed to load audio.", "加载音频失败。", "オーディオの読み込みに失敗しました。" } },
            { "StatusFileHasChanged", new string[] { "檔案未變更。", "The file has not changed.", "文件未更改。", "ファイルは変更されていません。" } },
            { "StatusHelpModeClickAnyControlView", new string[] { "說明模式已開啟，點選任意控制項檢視詳細說明，按一下 Esc 取消。", "Help mode is on. Click any control to view its detailed description, or press Esc to cancel.", "帮助模式已开启，单击任意控件查看详细帮助，按 Esc 取消。", "ヘルプ モードがオンになりました。任意のコントロールをクリックすると詳細が表示されます。Esc キーでキャンセルします。" } },
            { "StatusHelpModeOff", new string[] { "說明模式已關閉。", "Help mode is off.", "帮助模式已关闭。", "ヘルプ モードがオフになりました。" } },
            { "StatusLRCFileOpen", new string[] { "並未開啟 LRC 檔案。", "No LRC file is open.", "并未打开 LRC 文件。", "LRC ファイルが開かれていません。" } },
            { "StatusLanguageSettingApplied", new string[] { "語言設定已套用。", "Language setting applied.", "语言设置已应用。", "言語設定が適用されました。" } },
            { "StatusLine0CurveComputed1", new string[] { "第 {0} 行曲線已計算 {1}", "Line {0} curve computed {1}", "第 {0} 行曲线已计算 {1}", "{0} 行目のカーブが計算されました {1}" } },
            { "StatusLine0Snapped1", new string[] { "第 {0} 行已自動貼齊 {1}", "Line {0} snapped {1}", "第 {0} 行已自动贴齐 {1}", "{0} 行目が自動スナップされました {1}" } },
            { "StatusLoaded01Channels2Hz", new string[] { "已載入 {0}({1} 聲道, {2} Hz, {3})。", "Loaded {0} ({1} channels, {2} Hz, {3}).", "已加载 {0}({1} 声道, {2} Hz, {3})。", "{0} を読み込みました ({1} チャンネル, {2} Hz, {3})。" } },
            { "StatusLoaded01LyricLines", new string[] { "已載入 {0}，共 {1} 行歌詞。", "Loaded {0}, {1} lyric lines.", "已加载 {0}，共 {1} 行歌词。", "{0} を読み込みました。歌詞は {1} 行です。" } },
            { "StatusLoadedMDXCurveStemsFromVocal", new string[] { "已從 Vocal 檔案載入 MDX 曲線與分軌。", "Loaded the MDX curve and stems from the Vocal file.", "已从 Vocal 文件加载 MDX 曲线与分轨。", "Vocal ファイルから MDX カーブとステムを読み込みました。" } },
            { "StatusLoadedMDXVocalCurveFromVocal", new string[] { "已從 .vocal 檔載入 MDX 人聲曲線。", "Loaded the MDX vocal curve from the .vocal file.", "已从 .vocal 文件加载 MDX 人声曲线。", ".vocal ファイルから MDX ボーカル カーブを読み込みました。" } },
            { "StatusLoadingAudio", new string[] { "正在載入音訊...", "Loading audio...", "正在加载音频...", "オーディオを読み込んでいます..." } },
            { "StatusLyricLineSelectedSelectClickLine", new string[] { "並未選取歌詞行，請先選取或點選要對齊的行。", "No lyric line is selected. Select or click the line to align first.", "并未选择歌词行，请先选择或单击要对齐的行。", "歌詞行が選択されていません。整列する行を選択またはクリックしてください。" } },
            { "StatusLyricTextChangedClickSaveApply", new string[] { "歌詞文字已修改，按一下 [儲存] 以套用變更。", "Lyric text changed. Click Save to apply the changes.", "歌词文字已修改，单击 [保存] 以应用更改。", "歌詞テキストが変更されました。[保存] をクリックして変更を適用してください。" } },
            { "StatusLyricTextHasChanged", new string[] { "歌詞文字並未變更。", "Lyric text has not changed.", "歌词文字并未更改。", "歌詞テキストは変更されていません。" } },
            { "StatusMDXComputingPlaybackSwitchStemsWhen", new string[] { "MDX 計算中，完成後自動切換至分軌播放。", "MDX is computing; playback will switch to stems when done.", "MDX 计算中，完成后自动切换至分轨播放。", "MDX を計算しています。完了後に自動でステム再生に切り替わります。" } },
            { "StatusMDXComputingStemExportedWhenDone", new string[] { "MDX 計算中，完成後匯出分軌。", "MDX is computing; the stem will be exported when done.", "MDX 计算中，完成后导出分轨。", "MDX を計算しています。完了後にステムがエクスポートされます。" } },
            { "StatusMDXCurveReadyLoadAudioFirst", new string[] { "MDX 曲線尚未就緒，請先載入音訊。", "The MDX curve is not ready. Load audio first.", "MDX 曲线尚未就绪，请先加载音频。", "MDX カーブの準備ができていません。先にオーディオを読み込んでください。" } },
            { "StatusMDXVocalSeparationComplete0Frames", new string[] { "MDX 人聲分離已完成: {0} 個框架，已經過 {1:0.0} 秒，曲線與人聲/伴奏分軌已就緒。", "MDX vocal separation complete: {0} frames in {1:0.0} seconds. The curve and vocal/instrumental stems are ready.", "MDX 人声分离已完成: {0} 帧，已经过 {1:0.0} 秒，曲线与人声/伴奏分轨已就绪。", "MDX ボーカル分離が完了しました: {0} フレーム、{1:0.0} 秒経過。カーブとボーカル/インストゥルメンタルのステムの準備ができました。" } },
            { "StatusMDXVocalSeparationFailed", new string[] { "MDX 人聲分離失敗。", "MDX vocal separation failed.", "MDX 人声分离失败。", "MDX ボーカル分離に失敗しました。" } },
            { "StatusNewFileStartedManagedMemory0", new string[] { "已開新檔案。受控記憶體 {0:0} MB，工作集 {1:0} MB。", "New file started. Managed memory {0:0} MB, working set {1:0} MB.", "已新建文件。托管内存 {0:0} MB，工作集 {1:0} MB。", "新しいファイルを開始しました。マネージ メモリ {0:0} MB、ワーキング セット {1:0} MB。" } },
            { "StatusOpened0Notepad", new string[] { "已透過記事本開啟 {0}。", "Opened {0} in Notepad.", "已通过记事本打开 {0}。", "メモ帳で {0} を開きました。" } },
            { "StatusPlayingAccompanimentOnly", new string[] { "只播放伴奏。", "Playing instrumental only.", "只播放伴奏。", "インストゥルメンタルのみ再生しています。" } },
            { "StatusPlayingOriginalAudio", new string[] { "正在播放原始音訊。", "Playing the original audio.", "正在播放原始音频。", "元のオーディオを再生しています。" } },
            { "StatusPlayingVocalsOnly", new string[] { "只播放人聲。", "Playing vocals only.", "只播放人声。", "ボーカルのみ再生しています。" } },
            { "TextFirstRunPreviewHint", new string[] { "即時預覽已開啟。您可以在 [檢視] 功能表中將其關閉。", "Live preview is on. You can turn it off in the [View] menu.", "实时预览已开启。您可以在 [查看] 菜单中将其关闭。", "ライブ プレビューがオンになっています。\r\n[表示] メニューでオフにできます。" } },
            { "StatusReady", new string[] { "已就緒。", "Ready.", "已就绪。", "準備完了。" } },
            { "StatusRedone", new string[] { "已重做。", "Redone.", "已重做。", "やり直しました。" } },
            { "StatusSaveCanceled", new string[] { "已取消儲存。", "Save canceled.", "已取消保存。", "保存がキャンセルされました。" } },
            { "StatusSaved0", new string[] { "已儲存到 {0}。", "Saved to {0}.", "已保存到 {0}。", "{0} に保存しました。" } },
            { "StatusSaved02", new string[] { "已儲存 {0}。", "Saved {0}.", "已保存 {0}。", "{0} を保存しました。" } },
            { "StatusSavedAs0", new string[] { "已另存為 {0}。", "Saved as {0}.", "已另存为 {0}。", "{0} として保存しました。" } },
            { "StatusSavedCreatedVersion0", new string[] { "已儲存，並產生版本 {0}。", "Saved, and created version {0}.", "已保存，并生成版本 {0}。", "保存し、バージョン {0} を作成しました。" } },
            { "StatusSelectedLineSynced01Lyric", new string[] { "選取行已同步到 {0}{1}，歌詞片段已即時更新。", "Selected line synced to {0}{1}; the lyric clip was updated.", "所选行已同步到 {0}{1}，歌词片段已实时更新。", "選択行を {0}{1} に同期しました。歌詞クリップはリアルタイムで更新されました。" } },
            { "StatusSelectedLineSynced01Lyric2", new string[] { "選取行已同步到 {0}{1}，已產生歌詞片段。", "Selected line synced to {0}{1}; a lyric clip was created.", "所选行已同步到 {0}{1}，已生成歌词片段。", "選択行を {0}{1} に同期しました。歌詞クリップが作成されました。" } },
            { "StatusSignatureInformationSaved", new string[] { "已儲存設定資訊。", "Signature information saved.", "已保存设置信息。", "署名情報を保存しました。" } },
            { "StatusSpectrogramNowAlwaysShowsOriginalAudio", new string[] { "已設定聲譜圖永遠顯示原始音訊。", "The spectrogram now always shows the original audio.", "已设置频谱图始终显示原始音频。", "スペクトログラムが常に元のオーディオを表示するように設定しました。" } },
            { "StatusSpectrogramNowFollowsStems", new string[] { "已設定聲譜圖為顯示分軌。", "The spectrogram now follows the stems.", "已设置频谱图为显示分轨。", "スペクトログラムがステムを表示するように設定しました。" } },
            { "StatusStemsComputedYetRunningMDXVocal", new string[] { "分軌並未計算，正在執行 MDX 人聲分離...", "Stems are not computed yet. Running MDX vocal separation...", "分轨并未计算，正在执行 MDX 人声分离...", "ステムはまだ計算されていません。MDX ボーカル分離を実行しています..." } },
            { "StatusThereLyricLinesAlign", new string[] { "沒有歌詞行可對齊。", "There are no lyric lines to align.", "没有歌词行可对齐。", "整列する歌詞行がありません。" } },
            { "StatusThereNothingSave", new string[] { "沒有要儲存的內容。", "There is nothing to save.", "没有要保存的内容。", "保存するものがありません。" } },
            { "StatusThereNothingUndo", new string[] { "沒有可復原的步驟。", "There is nothing to undo.", "没有可撤销的步骤。", "元に戻す手順がありません。" } },
            { "StatusUndidLastStep", new string[] { "已復原上一步。", "Undid the last step.", "已撤销上一步。", "前の手順を元に戻しました。" } },
            { "StatusVersionBackupSave", new string[] { "已啟用儲存版本備份。", "Version backup on save is on.", "已启用保存版本备份。", "バージョン バックアップの保存を有効にしました。" } },
            { "StatusVersionBackupSaveOff", new string[] { "已停用儲存版本備份。", "Version backup on save is off.", "已禁用保存版本备份。", "バージョン バックアップの保存を無効にしました。" } },
            { "StatusVocalStemSaved0", new string[] { "人聲分軌已存到 {0}。", "Vocal stem saved to {0}.", "人声分轨已保存到 {0}。", "ボーカル ステムを {0} に保存しました。" } },
            { "Text126SpecifiedModuleCouldFoundUsually", new string[] { "(126 = 找不到指定的模組, 通常是相依的 onnxruntime_providers_shared.dll 不在 exe 同目錄)", " (126 = the specified module could not be found, usually because the dependent onnxruntime_providers_shared.dll is not in the same folder as the exe)", "(126 = 找不到指定的模块, 通常是依赖的 onnxruntime_providers_shared.dll 不在 exe 同文件夹)", "(126 = 指定されたモジュールが見つかりません。通常は依存する onnxruntime_providers_shared.dll が exe と同じフォルダーにありません)" } },
            { "Text193ValidWin32ApplicationUsually32", new string[] { "(193 = 不是有效的 Win32 應用程式, 通常是 32/64 位元不符: onnxruntime.dll 為 win-x64, 程序必須 64 位元)", " (193 = not a valid Win32 application, usually a 32/64-bit mismatch: onnxruntime.dll is win-x64 and the process must be 64-bit)", "(193 = 不是有效的 Win32 应用程序, 通常是 32/64 位不符: onnxruntime.dll 为 win-x64, 程序必须 64 位)", "(193 = 有効な Win32 アプリケーションではありません。通常は 32/64 ビットの不一致です: onnxruntime.dll は win-x64 のため、プロセスは 64 ビットである必要があります)" } },
            { "TextAudioFilesWavFlacMp3M4a", new string[] { "音訊檔案|*.wav;*.flac;*.mp3;*.m4a;*.aac;*.wma;*.ogg;*.vocal|所有檔案|*.*", "Audio files|*.wav;*.flac;*.mp3;*.m4a;*.aac;*.wma;*.ogg;*.vocal|All files|*.*", "音频文件|*.wav;*.flac;*.mp3;*.m4a;*.aac;*.wma;*.ogg;*.vocal|所有文件|*.*", "オーディオ ファイル|*.wav;*.flac;*.mp3;*.m4a;*.aac;*.wma;*.ogg;*.vocal|すべてのファイル|*.*" } },
            { "TextCouldFind", new string[] { "找不到 ", "Could not find ", "找不到", "見つかりません " } },
            { "TextCreateMediaType", new string[] { "建立媒體類型", "create the media type", "创建媒体类型", "メディア タイプを作成" } },
            { "TextCursorPosition", new string[] { "游標位置 ", "Cursor position ", "光标位置", "カーソル位置 " } },
            { "TextCurveDoesReachThreshold00", new string[] { "(容許值 {0:0}ms 內曲線不達到臨界值 {1:0.00}, 未貼齊)", " (curve does not reach threshold {0:0.00} within {1:0} ms tolerance; did not snap)", "(容差 {0:0}ms 内曲线不达到阈值 {1:0.00}, 未贴齐)", "(許容値 {0:0}ms 以内でカーブがしきい値 {1:0.00} に達しなかったため、スナップしませんでした)" } },
            { "TextDecode", new string[] { "解碼", "decode", "解码", "デコード" } },
            { "TextDrawSpectrogramSkippedOutRangeSourceRectangle", new string[] { "DrawSpectrogram 跳過越界來源矩形 src=({0},{1},{2},{3}) tile={4}x{5}", "DrawSpectrogram skipped out-of-range source rectangle src=({0},{1},{2},{3}) tile={4}x{5}", "DrawSpectrogram 跳过越界来源矩形 src=({0},{1},{2},{3}) tile={4}x{5}", "DrawSpectrogram が範囲外のソース矩形をスキップしました src=({0},{1},{2},{3}) tile={4}x{5}" } },
            { "TextEnableStemShowSpectrogram", new string[] { "啟用音軌以顯示聲譜圖。", "Enable a stem to show the spectrogram.", "启用音轨以显示频谱图。", "スペクトログラムを表示するにはステムを有効にしてください。" } },
            { "TextExportAccompaniment", new string[] { "匯出伴奏", "Export Instrumental", "导出伴奏", "インストゥルメンタルをエクスポート" } },
            { "TextExportVocals", new string[] { "匯出人聲", "Export Vocals", "导出人声", "ボーカルをエクスポート" } },
            { "TextGetDecodeBuffer", new string[] { "取得解碼緩衝區", "get the decode buffer", "获取解码缓冲区", "デコード バッファーを取得" } },
            { "TextLRCLyricsLrcAllFiles", new string[] { "LRC 歌詞|*.lrc|所有檔案|*.*", "LRC lyrics|*.lrc|All files|*.*", "LRC 歌词|*.lrc|所有文件|*.*", "LRC 歌詞|*.lrc|すべてのファイル|*.*" } },
            { "TextLRCLyricsLrcTxtAllFiles", new string[] { "LRC 歌詞|*.lrc;*.txt|所有檔案|*.*", "LRC lyrics|*.lrc;*.txt|All files|*.*", "LRC 歌词|*.lrc;*.txt|所有文件|*.*", "LRC 歌詞|*.lrc;*.txt|すべてのファイル|*.*" } },
            { "TextLoadLibraryFailedPreloadOnnxruntimeDllWin32", new string[] { "LoadLibrary 預載 onnxruntime.dll 失敗，Win32 錯誤碼 {0}{1}。路徑: {2}", "LoadLibrary failed to preload onnxruntime.dll, Win32 error {0}{1}. Path: {2}", "LoadLibrary 预加载 onnxruntime.dll 失败，Win32 错误代码 {0}{1}。路径: {2}", "LoadLibrary による onnxruntime.dll のプリロードに失敗しました。Win32 エラー コード {0}{1}。パス: {2}" } },
            { "TextLockBuffer", new string[] { "鎖定緩衝區", "lock the buffer", "锁定缓冲区", "バッファーをロック" } },
            { "TextLyrics", new string[] { "歌詞", "Lyrics", "歌词", "歌詞" } },
            { "TextMDXCurveReadyDidSnapVocal", new string[] { "(MDX 曲線未就緒, 並未貼齊人聲結束)", " (MDX curve not ready; did not snap to vocal end)", "(MDX 曲线未就绪, 并未贴齐人声结束)", "(MDX カーブの準備ができていないため、ボーカルの終了にスナップしませんでした)" } },
            { "TextMDXReadyHereDidSnap", new string[] { "(MDX 此處未就緒, 並未貼齊)", " (MDX not ready here; did not snap)", "(MDX 此处未就绪, 并未贴齐)", "(この位置では MDX の準備ができていないため、スナップしませんでした)" } },
            { "TextMDXReadyHereWaitingSnap", new string[] { "(MDX 此處未就緒, 等候自動貼齊)", " (MDX not ready here; waiting to snap)", "(MDX 此处未就绪, 等待自动贴齐)", "(この位置では MDX の準備ができていません。自動スナップを待っています)" } },
            { "TextMoving01000", new string[] { "正在移動 {0}({1:+0;-0;0} ms){2}", "Moving {0} ({1:+0;-0;0} ms){2}", "正在移动 {0}({1:+0;-0;0} ms){2}", "移動しています {0}({1:+0;-0;0} ms){2}" } },
            { "TextNativeOnnxruntimeDllFoundShouldSame", new string[] { "找不到原生 onnxruntime.dll(應與 exe 同目錄): ", "Native onnxruntime.dll not found (it should be in the same folder as the exe): ", "找不到原生 onnxruntime.dll(应与 exe 同文件夹):", "ネイティブ onnxruntime.dll が見つかりません (exe と同じフォルダーにある必要があります): " } },
            { "TextNearestLine", new string[] { "最接近的線", "nearest line", "最接近的线", "最も近いライン" } },
            { "TextOpenAudioFile", new string[] { "開啟音訊檔案", "open the audio file", "打开音频文件", "オーディオ ファイルを開く" } },
            { "TextOpenAudioFileShowSpectrogram", new string[] { "開啟音訊檔案以顯示聲譜圖。", "Open an audio file to show the spectrogram.", "打开音频文件以显示频谱图。", "スペクトログラムを表示するにはオーディオ ファイルを開いてください。" } },
            { "TextReadActualFormat", new string[] { "讀取實際格式", "read the actual format", "读取实际格式", "実際の形式を読み取り" } },
            { "TextReadBufferCount", new string[] { "讀取緩衝區數", "read the buffer count", "读取缓冲区数", "バッファー数を取得" } },
            { "TextRiseFound0Within10", new string[] { "({0}在容許值 {1:0}ms 內找不到上升點, 未貼齊)", " (no rise found for the {0} within {1:0} ms tolerance; did not snap)", "({0}在容差 {1:0}ms 内找不到上升点, 未贴齐)", "({0} の許容値 {1:0}ms 以内に立ち上がり点が見つからなかったため、スナップしませんでした)" } },
            { "TextSaveAs", new string[] { "另存新檔", "Save As", "另存为", "名前を付けて保存" } },
            { "TextSelectAudioStream", new string[] { "選取音訊串流", "select the audio stream", "选择音频流", "オーディオ ストリームを選択" } },
            { "TextSetPCMOutput", new string[] { "設定 PCM 輸出", "set PCM output", "设置 PCM 输出", "PCM 出力を設定" } },
            { "TextShouldSameFolderAsExe", new string[] { "(應與 exe 同目錄): ", " (it should be in the same folder as the exe): ", "(应与 exe 同文件夹):", "(exe と同じフォルダーにある必要があります): " } },
            { "TextSignatureInformation", new string[] { "設定資訊", "Signature information", "设置信息", "署名情報" } },
            { "TextSnapped0Error100", new string[] { "(自動貼齊{0}, 誤差 {1:+0;-0;0} ms)", " (snapped to {0}, error {1:+0;-0;0} ms)", "(自动贴齐{0}, 误差 {1:+0;-0;0} ms)", "(自動スナップ {0}、誤差 {1:+0;-0;0} ms)" } },
            { "TextSnappedVocalEndThreshold00", new string[] { "(貼齊人聲結束, 臨界值 {0:0.00}, 偏移 {1:+0;-0;0} ms)", " (snapped to vocal end, threshold {0:0.00}, offset {1:+0;-0;0} ms)", "(贴齐人声结束, 阈值 {0:0.00}, 偏移 {1:+0;-0;0} ms)", "(ボーカルの終了にスナップ、しきい値 {0:0.00}、オフセット {1:+0;-0;0} ms)" } },
            { "TextSpectrogramContrast0", new string[] { "聲譜對比 (+{0})", "Spectrogram contrast (+{0})", "频谱对比 (+{0})", "コントラスト (+{0})" } },
            { "TextSpectrogramContrast02", new string[] { "聲譜對比 ({0})", "Spectrogram contrast ({0})", "频谱对比 ({0})", "コントラスト ({0})" } },
            { "TextUntitled", new string[] { "未命名", "Untitled", "未命名", "無題" } },
            { "TextUntitledLrc", new string[] { "未命名.lrc", "Untitled.lrc", "未命名.lrc", "無題.lrc" } },
            { "TextWAVEAudioWav", new string[] { "WAVE 音訊|*.wav", "WAVE audio|*.wav", "WAVE 音频|*.wav", "WAVE オーディオ|*.wav" } },
            { "Tooltip10MsEarlier", new string[] { "提前 10ms", "10 ms earlier", "提前 10ms", "10 ms 早く" } },
            { "Tooltip10MsLater", new string[] { "延後 10ms", "10 ms later", "延后 10ms", "10 ms 遅く" } },
            { "Tooltip50MsEarlier", new string[] { "提前 50ms", "50 ms earlier", "提前 50ms", "50 ms 早く" } },
            { "Tooltip50MsLater", new string[] { "延後 50ms", "50 ms later", "延后 50ms", "50 ms 遅く" } },
            { "TooltipAdjustSpectrogramContrast", new string[] { "調整聲譜圖對比度", "Adjust spectrogram contrast", "调整频谱图对比度", "スペクトログラムのコントラストを調整" } },
            { "TooltipAutoAlignAllLyricsSelectedMode", new string[] { "以選取的模式自動對齊所有歌詞", "Auto-align all lyrics with the selected mode", "以所选模式自动对齐所有歌词", "選択したモードですべての歌詞を自動整列" } },
            { "TooltipAutoAlignSelectedLyrics", new string[] { "自動對齊目前選取的歌詞", "Auto-align the selected lyrics", "自动对齐当前所选歌词", "選択した歌詞を自動整列" } },
            { "TooltipAutomaticallyCorrectVocalPositionWhenSyncing", new string[] { "同步時自動修正到人聲位置", "Automatically correct to the vocal position when syncing", "同步时自动修正到人声位置", "同期時にボーカルの位置に自動修正" } },
            { "TooltipBack5Seconds", new string[] { "往前 5 秒", "Back 5 seconds", "往前 5 秒", "5 秒戻る" } },
            { "TooltipForward5Seconds", new string[] { "向後 5 秒", "Forward 5 seconds", "向后 5 秒", "5 秒進む" } },
            { "TooltipGoNextLyricLine", new string[] { "移至下一行歌詞", "Go to the next lyric line", "移至下一行歌词", "次の歌詞行に移動" } },
            { "TooltipGoPreviousLyricLine", new string[] { "移至上一行歌詞", "Go to the previous lyric line", "移至上一行歌词", "前の歌詞行に移動" } },
            { "TooltipOpenCurrentFileNotepad", new string[] { "以記事本開啟目前檔案", "Open the current file in Notepad", "以记事本打开当前文件", "メモ帳で現在のファイルを開く" } },
            { "TooltipPause", new string[] { "暫停", "Pause", "暂停", "一時停止" } },
            { "TooltipPlay", new string[] { "播放", "Play", "播放", "再生" } },
            { "TooltipPlayPause", new string[] { "播放/暫停", "Play/Pause", "播放/暂停", "再生/一時停止" } },
            { "TooltipSaveCurrentFile", new string[] { "儲存目前檔案", "Save the current file", "保存当前文件", "現在のファイルを保存" } },
            { "TooltipShowHideAfterLines", new string[] { "顯示或隱藏句後線", "Show or hide after lines", "显示或隐藏句后线", "行後ラインを表示または非表示" } },
            { "TooltipShowHideBeforeLines", new string[] { "顯示或隱藏句前線", "Show or hide before lines", "显示或隐藏句前线", "行前ラインを表示または非表示" } },
            { "TooltipShowHideMDXVocalCurve", new string[] { "顯示或隱藏 MDX 人聲曲線", "Show or hide the MDX vocal curve", "显示或隐藏 MDX 人声曲线", "MDX ボーカル カーブを表示または非表示" } },
            { "TooltipStop", new string[] { "停止", "Stop", "停止", "停止" } },
            { "TooltipSyncSelectedLyricCurrentPlaybackTime", new string[] { "同步已選取的歌詞到目前播放時間", "Sync the selected lyric to the current playback time", "同步所选歌词到当前播放时间", "選択した歌詞を現在の再生時間に同期" } },
            { "TooltipToggleAccompanimentStem", new string[] { "切換伴奏分軌", "Toggle the instrumental stem", "切换伴奏分轨", "インストゥルメンタル ステムを切り替え" } },
            { "TooltipToggleLyricClipSnapping", new string[] { "切換歌詞片段吸附效果", "Toggle lyric clip snapping", "切换歌词片段吸附效果", "歌詞クリップのスナップを切り替え" } },
            { "TooltipToggleVocalStem", new string[] { "切換人聲分軌", "Toggle the vocal stem", "切换人声分轨", "ボーカル ステムを切り替え" } },
            { "TooltipUseAfterLineAsAutoAlign", new string[] { "自動對齊時以句後線作為參考", "Use the after line as the auto-align reference", "自动对齐时以句后线作为参考", "自動整列時に行後ラインを参照として使用" } },
            { "TooltipUseBeforeLineAsAutoAlign", new string[] { "自動對齊時以句前線作為參考", "Use the before line as the auto-align reference", "自动对齐时以句前线作为参考", "自動整列時に行前ラインを参照として使用" } },
            { "TooltipUseNearestReferenceLineAutoAlign", new string[] { "自動對齊時以距離最近的參考線作為基準", "Use the nearest reference line for auto-align", "自动对齐时以距离最近的参考线作为基准", "自動整列時に最も近い参照ラインを基準として使用" } },
        };

        private static int _column = ColumnForCulture(CultureInfo.CurrentUICulture.Name);
        private static string _selection = "auto";

        /// <summary>目前介面是否為英文。</summary>
        public static bool IsEnglish
        {
            get { return _column == 1; }
        }

        /// <summary>目前語言選擇，auto、zh、en、zh-cn 或 ja。</summary>
        public static string Selection
        {
            get { return _selection; }
        }

        /// <summary>套用 ini 的 Language 覆寫，zh 用繁體中文，en 用英文，zh-cn 用简体中文，ja 用日本語，auto 或其他值依系統語言。</summary>
        public static void Initialize(string languageOverride)
        {
            if (string.Equals(languageOverride, "zh", StringComparison.OrdinalIgnoreCase))
            {
                _selection = "zh";
                _column = 0;
            }
            else if (string.Equals(languageOverride, "en", StringComparison.OrdinalIgnoreCase))
            {
                _selection = "en";
                _column = 1;
            }
            else if (string.Equals(languageOverride, "zh-cn", StringComparison.OrdinalIgnoreCase))
            {
                _selection = "zh-cn";
                _column = 2;
            }
            else if (string.Equals(languageOverride, "ja", StringComparison.OrdinalIgnoreCase))
            {
                _selection = "ja";
                _column = 3;
            }
            else
            {
                _selection = "auto";
                _column = ColumnForCulture(CultureInfo.CurrentUICulture.Name);
            }
        }

        /// <summary>依目前語言傳回字串表中該 key 的文字，缺翻譯時退回英文。</summary>
        public static string T(string key)
        {
            string[] row;
            if (!Table.TryGetValue(key, out row))
                return key;
            string text = _column < row.Length ? row[_column] : null;
            if (string.IsNullOrEmpty(text))
                text = row[1];
            return text;
        }

        /// <summary>傳回字串表中該 key 的格式字串並套用引數。</summary>
        public static string Format(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        private static int ColumnForCulture(string cultureName)
        {
            if (cultureName != null && cultureName.StartsWith("ja", StringComparison.OrdinalIgnoreCase))
                return 3;
            if (cultureName == null || !cultureName.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                return 1;
            bool simplified = cultureName.StartsWith("zh-CN", StringComparison.OrdinalIgnoreCase)
                || cultureName.StartsWith("zh-SG", StringComparison.OrdinalIgnoreCase)
                || cultureName.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase);
            return simplified ? 2 : 0;
        }
    }
}
