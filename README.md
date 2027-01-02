# LrcSyncEditor

[繁體中文](README.zh-TW.md)

LrcSyncEditor is a lyric timing editor designed for Windows 10 22H2. It separates the vocal track with an MDX-Net model, draws the vocal curve over the spectrogram, and aligns each LRC line with the exact moment the singer starts to sing, for fully visual, precise correction.

![LrcSyncEditor](docs/screenshot.png)

## Download

Download the latest release from the [Releases](../../releases) page, extract the .zip file, and run `LrcSyncEditor.exe`.

## Language

The user interface is available in Traditional Chinese, English, Simplified Chinese, and Japanese. It follows the system language by default and can be switched in the Help menu.

## System requirements

- Windows 10 22H2 (not tested for compatibility with Windows 11)
- .NET Framework 4.8

## Features

- Separates vocals and accompaniment in a single pass. Play either track alone, or both together.
- Aligns all lines at once, or only the lines you select.
- Saves standard LRC files.
- Stores the vocal track and curve in a `.vocal` file in the same location as the audio file.

## Building from source

The model and ONNX Runtime binaries are not included in this repository. Download `UVR_MDXNET_9482.onnx`, `onnxruntime.dll`, and `onnxruntime_providers_shared.dll` separately (for example from the Release zip) and place them in the project root, next to `LrcSyncEditor.csproj`, before building.

## Third-party components

This release includes ONNX Runtime (Microsoft, MIT License) and the UVR MDX-Net 9482 vocal separation model from the Ultimate Vocal Remover project. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for details.
