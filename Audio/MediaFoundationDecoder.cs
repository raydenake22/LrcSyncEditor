using LrcSyncEditor.Core;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace LrcSyncEditor.Audio
{
    /// <summary>
    /// 系統 Media Foundation 解碼: Windows 10/11 內建。
    /// .NET Framework 4.8 沒有受控封裝，直接以 COM Interop 呼叫 IMFSourceReader。
    /// 支援系統有解碼器的格式: FLAC，MP3，AAC/M4A，WMA，WAV。
    /// 輸出要求 32-bit float PCM，通道數與取樣率維持原檔。
    /// 參考: Microsoft Learn "Source Reader" 與 mfapi.h/mfreadwrite.h 介面定義 (GUID 與方法順序逐項核對標頭檔)。
    /// </summary>
    public static class MediaFoundationDecoder
    {
        private const uint MF_VERSION = 0x00020070;
        private const uint FirstAudioStream = 0xFFFFFFFD;
        private const uint AllStreams = 0xFFFFFFFE;
        private const uint EndOfStreamFlag = 0x2;

        private static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MF_MT_AUDIO_NUM_CHANNELS = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        private static readonly Guid MF_MT_AUDIO_SAMPLES_PER_SECOND = new Guid("5faeeae7-0290-4c31-9e8a-c534f68f9dba");
        private static readonly Guid MFMediaType_Audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        private static readonly Guid MFAudioFormat_Pcm = new Guid("00000001-0000-0010-8000-00aa00389b71");
        private static readonly Guid MFAudioFormat_Float = new Guid("00000003-0000-0010-8000-00aa00389b71");
        private static readonly Guid MF_MT_AUDIO_BLOCK_ALIGNMENT = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");
        private static readonly Guid MF_MT_AUDIO_AVG_BYTES_PER_SECOND = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731");
        private static readonly Guid MF_MT_AUDIO_BITS_PER_SAMPLE = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff66e");

        private static bool _started;
        private static readonly object StartLock = new object();

        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFStartup(uint version, uint flags);

        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFCreateMediaType(out IMFMediaType mediaType);

        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int MFCreateSourceReaderFromURL(string url, IMFAttributes attributes, out IMFSourceReader reader);

        private static void EnsureStarted()
        {
            lock (StartLock)
            {
                if (_started) return;
                int hr = MFStartup(MF_VERSION, 0);
                if (hr < 0)
                {
                    throw new InvalidOperationException(Strings.T("ErrorMediaFoundationInitializationFailed0x") + hr.ToString("X8") + ")。");
                }
                _started = true;
            }
        }

        private static void Check(int hr, string step)
        {
            if (hr < 0)
            {
                throw new InvalidOperationException(step + Strings.T("ErrorFailed0x") + hr.ToString("X8") + ")。");
            }
        }

        /// <summary>解碼整份檔案為 AudioBuffer (float 通道 + PCM16)。</summary>
        public static AudioBuffer Decode(string path)
        {
            EnsureStarted();
            IMFSourceReader reader = null;
            IMFMediaType partial = null;
            IMFMediaType actual = null;
            IMFMediaType native = null;
            try
            {
                Check(MFCreateSourceReaderFromURL(path, null, out reader), Strings.T("TextOpenAudioFile"));
                reader.SetStreamSelection(AllStreams, false);
                Check(reader.SetStreamSelection(FirstAudioStream, true), Strings.T("TextSelectAudioStream"));

                // 先讀原生格式的通道數/取樣率: 部分解碼器 (FLAC)
                // 設定輸出類型後實際類型不帶這些屬性，
                // 也需要在部分類型裡指定才肯轉換。
                uint nativeChannels = 0;
                uint nativeRate = 0;
                if (reader.GetNativeMediaType(FirstAudioStream, 0, out native) >= 0 && native != null)
                {
                    Guid chKey = MF_MT_AUDIO_NUM_CHANNELS;
                    Guid rateKey0 = MF_MT_AUDIO_SAMPLES_PER_SECOND;
                    native.GetUINT32(ref chKey, out nativeChannels);
                    native.GetUINT32(ref rateKey0, out nativeRate);
                }

                Check(MFCreateMediaType(out partial), Strings.T("TextCreateMediaType"));
                Guid majorKey = MF_MT_MAJOR_TYPE;
                Guid majorValue = MFMediaType_Audio;
                partial.SetGUID(ref majorKey, ref majorValue);
                Guid subtypeKey = MF_MT_SUBTYPE;
                Guid subtypeValue = MFAudioFormat_Pcm;
                partial.SetGUID(ref subtypeKey, ref subtypeValue);
                if (nativeChannels > 0)
                {
                    Guid chKey2 = MF_MT_AUDIO_NUM_CHANNELS;
                    partial.SetUINT32(ref chKey2, nativeChannels);
                }
                if (nativeRate > 0)
                {
                    Guid rateKey2 = MF_MT_AUDIO_SAMPLES_PER_SECOND;
                    partial.SetUINT32(ref rateKey2, nativeRate);
                }
                // 明確要求 16-bit 輸出，24-bit FLAC 若不指定解碼器可能輸出 24-bit packed，誤讀為 PCM16 使取樣數變 1.5 倍時長錯誤。
                Guid bitsKey = MF_MT_AUDIO_BITS_PER_SAMPLE;
                partial.SetUINT32(ref bitsKey, 16);
                Check(reader.SetCurrentMediaType(FirstAudioStream, IntPtr.Zero, partial), Strings.T("TextSetPCMOutput"));

                Check(reader.GetCurrentMediaType(FirstAudioStream, out actual), Strings.T("TextReadActualFormat"));
                Guid channelsKey = MF_MT_AUDIO_NUM_CHANNELS;
                if (actual.GetUINT32(ref channelsKey, out uint channels) < 0)
                {
                    channels = nativeChannels;
                }
                Guid rateKey = MF_MT_AUDIO_SAMPLES_PER_SECOND;
                if (actual.GetUINT32(ref rateKey, out uint sampleRate) < 0)
                {
                    sampleRate = nativeRate;
                }
                if (channels == 0 || sampleRate == 0)
                {
                    // Fallback 由區塊對齊 (通道數*2) 與平均位元組率推算。
                    Guid blockKey = MF_MT_AUDIO_BLOCK_ALIGNMENT;
                    Guid avgKey = MF_MT_AUDIO_AVG_BYTES_PER_SECOND;
                    actual.GetUINT32(ref blockKey, out uint blockAlign);
                    actual.GetUINT32(ref avgKey, out uint avgBytes);
                    if (channels == 0 && blockAlign >= 2)
                    {
                        channels = blockAlign / 2;
                    }
                    if (sampleRate == 0 && blockAlign > 0 && avgBytes > 0)
                    {
                        sampleRate = avgBytes / blockAlign;
                    }
                }
                if (channels == 0 || sampleRate == 0)
                {
                    throw new InvalidOperationException(Strings.T("ErrorInvalidAudioFormatChannels") + channels + Strings.T("ErrorSampleRate") + sampleRate + ")。");
                }
                Guid actualBitsKey = MF_MT_AUDIO_BITS_PER_SAMPLE;
                actual.GetUINT32(ref actualBitsKey, out uint bitsPerSample);
                // 實際類型可能不帶位元深度，改以區塊對齊推算: blockAlign = 通道數 * 每取樣位元組數。
                Guid actualBlockKey = MF_MT_AUDIO_BLOCK_ALIGNMENT;
                actual.GetUINT32(ref actualBlockKey, out uint actualBlockAlign);
                int bytesPerSample = 2;
                if (channels > 0 && actualBlockAlign >= channels)
                {
                    bytesPerSample = (int)(actualBlockAlign / channels);
                }
                else if (bitsPerSample == 24 || bitsPerSample == 32)
                {
                    bytesPerSample = (int)bitsPerSample / 8;
                }
                if (bytesPerSample != 2 && bytesPerSample != 3 && bytesPerSample != 4)
                {
                    bytesPerSample = 2;
                }
                Guid subtype = Guid.Empty;
                Guid actualSubtypeKey = MF_MT_SUBTYPE;
                actual.GetGUID(ref actualSubtypeKey, out subtype);
                bool isFloat = subtype == MFAudioFormat_Float;
                if (isFloat) bytesPerSample = 4;

                var interleaved = new List<short>();
                while (true)
                {
                    int hr = reader.ReadSample(FirstAudioStream, 0, out uint streamIndex, out uint flags, out long timestamp, out IMFSample sample);
                    Check(hr, Strings.T("TextDecode"));
                    if ((flags & EndOfStreamFlag) != 0)
                    {
                        if (sample != null)
                        {
                            Marshal.ReleaseComObject(sample);
                        }
                        break;
                    }
                    if (sample == null) continue;
                    try
                    {
                        // 直接取第一個緩衝區，ConvertToContiguousBuffer 在此解碼器回錯誤且可能留下無效指標。
                        Check(sample.GetBufferCount(out uint bufferCount), Strings.T("TextReadBufferCount"));
                        if (bufferCount == 0) continue;
                        Check(sample.GetBufferByIndex(0, out IMFMediaBuffer buffer), Strings.T("TextGetDecodeBuffer"));
                        if (buffer == null) continue;
                        try
                        {
                            Check(buffer.Lock(out IntPtr data, out uint maxLength, out uint currentLength), Strings.T("TextLockBuffer"));
                            if (data == IntPtr.Zero || currentLength > maxLength || currentLength > 67108864)
                            {
                                throw new InvalidOperationException(Strings.T("ErrorInvalidDecodeBufferLength") + currentLength + ")。");
                            }
                            try
                            {
                                int count = (int)currentLength / bytesPerSample;
                                var bytes = new byte[count * bytesPerSample];
                                Marshal.Copy(data, bytes, 0, bytes.Length);
                                for (int i = 0; i < count; i++)
                                {
                                    int offset = i * bytesPerSample;
                                    int pcmValue;
                                    if (bytesPerSample == 2)
                                    {
                                        pcmValue = (short)(bytes[offset] | (bytes[offset + 1] << 8));
                                    }
                                    else if (bytesPerSample == 3)
                                    {
                                        int value = bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16);
                                        if (value >= 0x800000)
                                        {
                                            value -= 0x1000000;
                                        }
                                        pcmValue = value >> 8;
                                    }
                                    else if (isFloat)
                                    {
                                        float value = BitConverter.ToSingle(bytes, offset);
                                        if (value > 1.0f) value = 1.0f;
                                        if (value < -1.0f) value = -1.0f;
                                        pcmValue = (int)(value * 32767.0f);
                                    }
                                    else
                                    {
                                        pcmValue = (bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24)) >> 16;
                                    }
                                    interleaved.Add((short)pcmValue);
                                }
                            }
                            finally
                            {
                                buffer.Unlock();
                            }
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(buffer);
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(sample);
                    }
                }

                if (interleaved.Count == 0)
                {
                    throw new InvalidOperationException(Strings.T("ErrorValidAudioDataWasFound"));
                }
                return AudioBuffer.FromPcm16(path, (int)sampleRate, (int)channels, interleaved.ToArray());
            }
            finally
            {
                if (native != null) Marshal.ReleaseComObject(native);
                if (actual != null) Marshal.ReleaseComObject(actual);
                if (partial != null) Marshal.ReleaseComObject(partial);
                if (reader != null) Marshal.ReleaseComObject(reader);
            }
        }

        [ComImport]
        [Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFAttributes
        {
            [PreserveSig] int GetItem(ref Guid key, IntPtr value);
            [PreserveSig] int GetItemType(ref Guid key, out uint type);
            [PreserveSig] int CompareItem(ref Guid key, IntPtr value, out bool result);
            [PreserveSig] int Compare(IMFAttributes theirs, uint matchType, out bool result);
            [PreserveSig] int GetUINT32(ref Guid key, out uint value);
            [PreserveSig] int GetUINT64(ref Guid key, out ulong value);
            [PreserveSig] int GetDouble(ref Guid key, out double value);
            [PreserveSig] int GetGUID(ref Guid key, out Guid value);
            [PreserveSig] int GetStringLength(ref Guid key, out uint length);
            [PreserveSig] int GetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder value, uint bufferSize, out uint length);
            [PreserveSig] int GetAllocatedString(ref Guid key, out IntPtr value, out uint length); [PreserveSig] int GetBlobSize(ref Guid key, out uint size);
            [PreserveSig] int GetBlob(ref Guid key, byte[] buffer, uint bufferSize, out uint blobSize);
            [PreserveSig] int GetAllocatedBlob(ref Guid key, out IntPtr buffer, out uint size);
            [PreserveSig] int GetUnknown(ref Guid key, ref Guid iid, out IntPtr value);
            [PreserveSig] int SetItem(ref Guid key, IntPtr value);
            [PreserveSig] int DeleteItem(ref Guid key);
            [PreserveSig] int DeleteAllItems();
            [PreserveSig] int SetUINT32(ref Guid key, uint value);
            [PreserveSig] int SetUINT64(ref Guid key, ulong value);
            [PreserveSig] int SetDouble(ref Guid key, double value);
            [PreserveSig] int SetGUID(ref Guid key, ref Guid value);
            [PreserveSig] int SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
            [PreserveSig] int SetBlob(ref Guid key, byte[] buffer, uint bufferSize);
            [PreserveSig] int SetUnknown(ref Guid key, IntPtr value);
            [PreserveSig] int LockStore();
            [PreserveSig] int UnlockStore();
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int GetItemByIndex(uint index, out Guid key, IntPtr value);
            [PreserveSig] int CopyAllItems(IMFAttributes destination);
        }

        [ComImport]
        [Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaType : IMFAttributes
        {
            // 只用到 IMFAttributes 部分，其餘方法不宣告。
        }

        [ComImport]
        [Guid("045fa593-8799-42b8-bc8d-8968c6453507")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFMediaBuffer
        {
            [PreserveSig] int Lock(out IntPtr data, out uint maxLength, out uint currentLength);
            [PreserveSig] int Unlock();
            [PreserveSig] int GetCurrentLength(out uint length);
            [PreserveSig] int SetCurrentLength(uint length);
            [PreserveSig] int GetMaxLength(out uint length);
        }

        [ComImport]
        [Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSample
        {
            [PreserveSig] int GetItem(ref Guid key, IntPtr value);
            [PreserveSig] int GetItemType(ref Guid key, out uint type);
            [PreserveSig] int CompareItem(ref Guid key, IntPtr value, out bool result);
            [PreserveSig] int Compare(IMFAttributes theirs, uint matchType, out bool result);
            [PreserveSig] int GetUINT32(ref Guid key, out uint value);
            [PreserveSig] int GetUINT64(ref Guid key, out ulong value);
            [PreserveSig] int GetDouble(ref Guid key, out double value);
            [PreserveSig] int GetGUID(ref Guid key, out Guid value);
            [PreserveSig] int GetStringLength(ref Guid key, out uint length);
            [PreserveSig] int GetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder value, uint bufferSize, out uint length);
            [PreserveSig] int GetAllocatedString(ref Guid key, out IntPtr value, out uint length); [PreserveSig] int GetBlobSize(ref Guid key, out uint size);
            [PreserveSig] int GetBlob(ref Guid key, byte[] buffer, uint bufferSize, out uint blobSize);
            [PreserveSig] int GetAllocatedBlob(ref Guid key, out IntPtr buffer, out uint size);
            [PreserveSig] int GetUnknown(ref Guid key, ref Guid iid, out IntPtr value);
            [PreserveSig] int SetItem(ref Guid key, IntPtr value);
            [PreserveSig] int DeleteItem(ref Guid key);
            [PreserveSig] int DeleteAllItems();
            [PreserveSig] int SetUINT32(ref Guid key, uint value);
            [PreserveSig] int SetUINT64(ref Guid key, ulong value);
            [PreserveSig] int SetDouble(ref Guid key, double value);
            [PreserveSig] int SetGUID(ref Guid key, ref Guid value);
            [PreserveSig] int SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
            [PreserveSig] int SetBlob(ref Guid key, byte[] buffer, uint bufferSize);
            [PreserveSig] int SetUnknown(ref Guid key, IntPtr value);
            [PreserveSig] int LockStore();
            [PreserveSig] int UnlockStore();
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int GetItemByIndex(uint index, out Guid key, IntPtr value);
            [PreserveSig] int CopyAllItems(IMFAttributes destination);
            [PreserveSig] int GetSampleFlags(out uint flags);
            [PreserveSig] int SetSampleFlags(uint flags);
            [PreserveSig] int GetSampleTime(out long time);
            [PreserveSig] int SetSampleTime(long time);
            [PreserveSig] int GetSampleDuration(out long duration);
            [PreserveSig] int SetSampleDuration(long duration);
            [PreserveSig] int GetBufferCount(out uint count);
            [PreserveSig] int GetBufferByIndex(uint index, out IMFMediaBuffer buffer);
            [PreserveSig] int ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
            [PreserveSig] int AddBuffer(IMFMediaBuffer buffer);
            [PreserveSig] int RemoveBufferByIndex(uint index);
            [PreserveSig] int RemoveAllBuffers();
            [PreserveSig] int GetTotalLength(out uint length);
            [PreserveSig] int CopyToBuffer(IMFMediaBuffer buffer);
        }

        [ComImport]
        [Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMFSourceReader
        {
            [PreserveSig] int GetStreamSelection(uint streamIndex, out bool selected);
            [PreserveSig] int SetStreamSelection(uint streamIndex, bool selected);
            [PreserveSig] int GetNativeMediaType(uint streamIndex, uint mediaTypeIndex, out IMFMediaType mediaType);
            [PreserveSig] int GetCurrentMediaType(uint streamIndex, out IMFMediaType mediaType);
            [PreserveSig] int SetCurrentMediaType(uint streamIndex, IntPtr reserved, IMFMediaType mediaType);
            [PreserveSig] int SetCurrentPosition(ref Guid timeFormat, IntPtr position);
            [PreserveSig] int ReadSample(uint streamIndex, uint controlFlags, out uint actualStreamIndex, out uint streamFlags, out long timestamp, out IMFSample sample);
            [PreserveSig] int Flush(uint streamIndex);
            [PreserveSig] int GetServiceForStream(uint streamIndex, ref Guid serviceGuid, ref Guid iid, out IntPtr value);
            [PreserveSig] int GetPresentationAttribute(uint streamIndex, ref Guid key, IntPtr value);
        }
    }
}
