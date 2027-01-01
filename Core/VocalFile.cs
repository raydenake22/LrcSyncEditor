using LrcSyncEditor.Audio;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// .vocal 人聲分軌檔: 來源音訊旁邊的 FLAC 人聲波形，曲線與來源 SHA-256 寫入 Vorbis Comment 標籤。
    /// </summary>
    public static class VocalFile
    {
        /// <summary>來源音訊旁邊的人聲分軌檔路徑。</summary>
        public static string PathFor(string audioPath)
        {
            return audioPath != null ? audioPath + ".vocal" : null;
        }

        /// <summary>只讀 .vocal 標籤內的曲線，不解碼波形。</summary>
        public static bool TryLoadCurve(string vocalPath, out float[] curve)
        {
            curve = null;
            try
            {
                var tags = AudioTags.Read(vocalPath);
                if (!tags.TryGetValue("lrc_curve", out string curveText)) return false;
                byte[] curveBytes = Convert.FromBase64String(curveText);
                curve = new float[curveBytes.Length / 4];
                Buffer.BlockCopy(curveBytes, 0, curve, 0, curve.Length * 4);
                return curve.Length > 0;
            }
            catch
            {
                curve = null;
                return false;
            }
        }

        public static string HashFile(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(stream);
                    return BitConverter.ToString(hash)
                    .Replace("-", string.Empty).ToLowerInvariant();
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 載入來源旁邊的 .vocal 檔: FLAC 人聲波形加標籤內曲線與來源 SHA-256 核對。伴奏以原曲相減還原。
        /// </summary>
        public static bool TryLoad(string audioPath, string sourceHash,
        AudioBuffer mix, out float[] curve,
        out MdxEngine.Result stems)
        {
            curve = null;
            stems = null;
            string vocalPath = PathFor(audioPath);
            if (vocalPath == null || !File.Exists(vocalPath) || mix == null)
            {
                return false;
            }
            try
            {
                var tags = AudioTags.Read(vocalPath);
                if (tags.TryGetValue("lrc_source_sha256", out string storedHash) && sourceHash != null && !string.Equals(storedHash, sourceHash, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                if (tags.TryGetValue("lrc_curve", out string curveText))
                {
                    byte[] curveBytes =
                    Convert.FromBase64String(curveText);
                    curve = new float[curveBytes.Length / 4];
                    Buffer.BlockCopy(curveBytes, 0, curve, 0,
                    curve.Length * 4);
                }
                AudioBuffer vocal;
                try
                {
                    vocal = MediaFoundationDecoder.Decode(vocalPath);
                }
                catch
                {
                    string tempPath = Path.Combine(Path.GetTempPath(), "LrcSyncEditor_" + Guid.NewGuid().ToString("N") + ".flac");
                    try
                    {
                        File.Copy(vocalPath, tempPath);
                        vocal = MediaFoundationDecoder.Decode(tempPath);
                    }
                    finally
                    {
                        try
                        {
                            File.Delete(tempPath);
                        }
                        catch { }
                    }
                }
                short[] vocalPcm = MdxEngine.ToStereo44100Pcm16(vocal);
                short[] mixPcm = MdxEngine.ToStereo44100Pcm16(mix);
                int frames = Math.Min(vocalPcm.Length, mixPcm.Length) / 2;
                stems = new MdxEngine.Result
                {
                    Curve = curve,
                    VocalPcm16 = vocalPcm,
                    MixPcm16 = mixPcm,
                    SampleRate = 44100,
                    Frames = frames,
                    ReadySamples = frames
                };
                return curve != null;
            }
            catch
            {
                curve = null;
                return false;
            }
        }

        /// <summary>
        /// MDX 完成後把人聲波形以 FLAC 存到來源旁邊的 .vocal 檔，曲線與來源雜湊寫入 Vorbis Comment 標籤。
        /// </summary>
        public static void SaveAsync(string audioPath, string sourceHash, MdxEngine.Result result, string version, Action<string> reportStatus)
        {
            string vocalPath = PathFor(audioPath);
            string hash = sourceHash;
            if (vocalPath == null || result == null) return;
          
            Task.Run(() =>
            {
                try
                {
                    // 人聲本來就是 PCM16，直接交 FLAC 編碼長度超過有效幀數時才複製裁切。
                    short[] pcm = result.VocalPcm16;
                    if (pcm.Length > result.Frames * 2)
                    {
                        pcm = new short[result.Frames * 2];
                        Array.Copy(result.VocalPcm16, pcm, pcm.Length);
                    }
                    var tags = new Dictionary<string, string>();
                    foreach (KeyValuePair<string, string> tag in
                    AudioTags.Read(audioPath))
                    {
                        tags[tag.Key.ToUpperInvariant()] = tag.Value;
                    }
                    if (result.Curve != null)
                    {
                        var curveBytes =
                        new byte[result.Curve.Length * 4];
                        Buffer.BlockCopy(result.Curve, 0,
                        curveBytes, 0, curveBytes.Length);
                        tags["LRC_CURVE"] =
                        Convert.ToBase64String(curveBytes);
                    }
                    if (hash != null)
                    {
                        tags["LRC_SOURCE_SHA256"] = hash;
                    }
                    tags["LRC_VERSION"] = version;
                    string tempPath = vocalPath + ".tmp";
                    FlacEncoder.Encode(tempPath, pcm,
                    result.SampleRate, tags);
                    if (File.Exists(vocalPath))
                    {
                        File.Delete(vocalPath);
                    }
                    File.Move(tempPath, vocalPath);
                    reportStatus?.Invoke(Strings.Format("StatusVocalStemSaved0", Path.GetFileName(vocalPath)));
                }
                catch (Exception ex)
                {
                    reportStatus?.Invoke(Strings.T("StatusErrorSavingVocalFile") + ex.Message);
                }
            });
        }
    }
}
