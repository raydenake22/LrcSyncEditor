# LrcSyncEditor

[English](README.md)

LrcSyncEditor 設計為 Windows 10 22H2 平台的歌詞時間碼編輯器。透過 MDX-Net 模型分離人聲軌道，把人聲曲線繪製在聲譜圖上，並把每一行 LRC 歌詞對齊到歌手開口的確切時刻，完全可視化精確校正。

![LrcSyncEditor](docs/screenshot.zh-TW.png)

## 下載

從 [Releases](../../releases) 頁面下載最新版本，解壓縮 .zip 檔案後執行 `LrcSyncEditor.exe`。

## 語言

使用者介面提供繁體中文、英文、簡體中文與日文，預設跟隨系統語言，可在說明功能表中切換。

## 系統需求

- Windows 10 22H2 (並未為 Windows 11 進行相容性測試)
- .NET Framework 4.8

## 功能

- 一次完成人聲與伴奏分離，可單獨播放任一軌道，或同時播放兩軌。
- 一次對齊全部歌詞，或只對齊選取的行。
- 儲存為標準 LRC 檔案。
- 人聲軌道與曲線儲存在音訊檔案相同位置的 `.vocal` 檔案。

## 從原始碼建置

模型與 ONNX Runtime 二進位檔不包含在此存放庫中。請自行下載 `UVR_MDXNET_9482.onnx`、`onnxruntime.dll` 與 `onnxruntime_providers_shared.dll`（例如取自 Release ZIP），放在專案根目錄、`LrcSyncEditor.csproj` 旁邊，再進行建置。

## 第三方元件

此版本包含 ONNX Runtime（Microsoft，MIT 授權）與 Ultimate Vocal Remover 專案的 UVR MDX-Net 9482 人聲分離模型。詳細資訊請參閱 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
