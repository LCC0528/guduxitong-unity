using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace GuduRehab.AI
{
    /// <summary>
    /// 纯 C# 音频工具：
    /// 1. 将任意采样率/声道的 Unity 麦克风 AudioClip 重采样并封装为 16kHz 单声道 16-bit PCM WAV（适配百度 STT）
    /// 2. 将百度 TTS (aue=6) 返回的 PCM WAV 字节流直接解析为 Unity AudioClip（免编解码器兼容问题）
    /// 3. 生成温和的合成提示音（采摘/完成任务反馈）
    /// </summary>
    public static class WavUtility
    {
        public static byte[] EncodeTo16kMonoWav(AudioClip clip, int recordedSamplesPerChannel)
        {
            if (clip == null || recordedSamplesPerChannel <= 0) return Array.Empty<byte>();

            int srcChannels = Mathf.Max(1, clip.channels);
            int srcRate = Mathf.Max(8000, clip.frequency);
            int clampedSamples = Mathf.Clamp(recordedSamplesPerChannel, 1, clip.samples);

            float[] raw = new float[clampedSamples * srcChannels];
            clip.GetData(raw, 0);

            // 1. 混音为单声道
            float[] mono = new float[clampedSamples];
            if (srcChannels == 1)
            {
                Array.Copy(raw, mono, clampedSamples);
            }
            else
            {
                for (int i = 0; i < clampedSamples; i++)
                {
                    float sum = 0f;
                    int baseIdx = i * srcChannels;
                    for (int c = 0; c < srcChannels; c++)
                    {
                        sum += raw[baseIdx + c];
                    }
                    mono[i] = sum / srcChannels;
                }
            }

            // 2. 线性重采样到 16000Hz
            const int targetRate = 16000;
            float[] resampled;
            if (srcRate == targetRate)
            {
                resampled = mono;
            }
            else
            {
                int targetLen = Mathf.Max(1, Mathf.RoundToInt((float)clampedSamples * targetRate / srcRate));
                resampled = new float[targetLen];
                double ratio = (double)(clampedSamples - 1) / Math.Max(1, targetLen - 1);
                for (int i = 0; i < targetLen; i++)
                {
                    double srcPos = i * ratio;
                    int idx0 = (int)srcPos;
                    int idx1 = Math.Min(idx0 + 1, clampedSamples - 1);
                    float frac = (float)(srcPos - idx0);
                    resampled[i] = mono[idx0] * (1f - frac) + mono[idx1] * frac;
                }
            }

            // 3. 写入标准 44 字节 WAV 头 + 16-bit PCM 数据
            int dataBytes = resampled.Length * 2;
            using (MemoryStream ms = new MemoryStream(44 + dataBytes))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);               // PCM chunk size
                bw.Write((short)1);         // AudioFormat = PCM
                bw.Write((short)1);         // NumChannels = 1
                bw.Write(targetRate);       // SampleRate = 16000
                bw.Write(targetRate * 2);   // ByteRate = SampleRate * Channels * Bits/8
                bw.Write((short)2);         // BlockAlign
                bw.Write((short)16);        // BitsPerSample
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);

                for (int i = 0; i < resampled.Length; i++)
                {
                    float sample = Mathf.Clamp(resampled[i], -1f, 1f);
                    short pcm = (short)Mathf.RoundToInt(sample * 32767f);
                    bw.Write(pcm);
                }

                return ms.ToArray();
            }
        }

        public static AudioClip ToAudioClip(byte[] wavBytes, string clipName = "AliTTS")
        {
            if (wavBytes == null || wavBytes.Length < 44) return null;

            try
            {
                if (Encoding.ASCII.GetString(wavBytes, 0, 4) != "RIFF" ||
                    Encoding.ASCII.GetString(wavBytes, 8, 4) != "WAVE")
                {
                    return null;
                }

                int channels = 1;
                int sampleRate = 16000;
                int bitsPerSample = 16;
                int dataOffset = -1;
                int dataSize = 0;

                int pos = 12;
                while (pos + 8 <= wavBytes.Length)
                {
                    string chunkId = Encoding.ASCII.GetString(wavBytes, pos, 4);
                    int chunkSize = BitConverter.ToInt32(wavBytes, pos + 4);
                    int chunkDataStart = pos + 8;

                    if (chunkId == "fmt " && chunkDataStart + 16 <= wavBytes.Length)
                    {
                        channels = BitConverter.ToInt16(wavBytes, chunkDataStart + 2);
                        sampleRate = BitConverter.ToInt32(wavBytes, chunkDataStart + 4);
                        bitsPerSample = BitConverter.ToInt16(wavBytes, chunkDataStart + 14);
                    }
                    else if (chunkId == "data")
                    {
                        dataOffset = chunkDataStart;
                        dataSize = Math.Min(chunkSize, wavBytes.Length - chunkDataStart);
                        break;
                    }

                    pos = chunkDataStart + chunkSize;
                    if ((chunkSize & 1) == 1) pos++; // WAV chunk 偶字节对齐
                }

                if (dataOffset < 0 || dataSize <= 0 || channels <= 0 || sampleRate <= 0)
                {
                    return null;
                }

                int bytesPerSample = Math.Max(1, bitsPerSample / 8);
                int totalSampleValues = dataSize / bytesPerSample;
                int frames = totalSampleValues / channels;
                if (frames <= 0) return null;

                float[] samples = new float[totalSampleValues];
                if (bitsPerSample == 16)
                {
                    for (int i = 0; i < totalSampleValues; i++)
                    {
                        short val = BitConverter.ToInt16(wavBytes, dataOffset + i * 2);
                        samples[i] = val / 32768f;
                    }
                }
                else if (bitsPerSample == 8)
                {
                    for (int i = 0; i < totalSampleValues; i++)
                    {
                        samples[i] = (wavBytes[dataOffset + i] - 128) / 128f;
                    }
                }
                else
                {
                    return null;
                }

                AudioClip clip = AudioClip.Create(clipName, frames, channels, sampleRate, false);
                clip.SetData(samples, 0);
                return clip;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WavUtility] WAV 解析失败: {ex.Message}");
                return null;
            }
        }

        public static AudioClip CreateChimeClip(float startFreq, float endFreq, float durationSec)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - 0.35f * t);
                samples[i] = Mathf.Sin(phase) * env * 0.28f;
            }

            AudioClip clip = AudioClip.Create("Chime", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 路边红蘑菇 Q 弹清脆波普音效（轻快上扬气泡音）。
        /// </summary>
        public static AudioClip CreateCurioPopClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 0.22f;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(360f, 1080f, Mathf.Pow(t, 0.55f));
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 4.5f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 5.2f);
                samples[i] = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f) * env * 0.34f;
            }

            AudioClip clip = AudioClip.Create("CurioPop", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 陶瓷罐温润清脆敲击音效（两声柔和空心咚咚声）。
        /// </summary>
        public static AudioClip CreateCeramicKnockClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 0.34f;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[count];
            int secondHitStart = Mathf.RoundToInt(sampleRate * 0.14f);

            for (int i = 0; i < count; i++)
            {
                float s = 0f;
                // 第一敲（稍低温润）
                float t1 = i / (float)sampleRate;
                if (t1 < 0.18f)
                {
                    float e1 = Mathf.Exp(-t1 * 22f);
                    s += (Mathf.Sin(2f * Mathf.PI * 392f * t1) * 0.72f + Mathf.Sin(2f * Mathf.PI * 784f * t1) * 0.28f) * e1;
                }
                // 第二敲（略亮清脆）
                if (i >= secondHitStart)
                {
                    float t2 = (i - secondHitStart) / (float)sampleRate;
                    float e2 = Mathf.Exp(-t2 * 20f);
                    s += (Mathf.Sin(2f * Mathf.PI * 523.25f * t2) * 0.70f + Mathf.Sin(2f * Mathf.PI * 1046.5f * t2) * 0.30f) * e2;
                }
                samples[i] = Mathf.Clamp(s * 0.34f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("CeramicKnock", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 木质路牌清亮木鱼/马林巴叮咚声。
        /// </summary>
        public static AudioClip CreateWoodSignClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 0.28f;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-t * 14f);
                float f1 = 587.33f; // D5
                float f2 = 880.00f; // A5
                float blend = t < 0.08f ? Mathf.Sin(2f * Mathf.PI * f1 * t) : Mathf.Sin(2f * Mathf.PI * f2 * t);
                float overtone = Mathf.Sin(2f * Mathf.PI * f1 * 2.75f * t) * Mathf.Exp(-t * 28f) * 0.3f;
                samples[i] = (blend * 0.75f + overtone) * env * 0.30f;
            }

            AudioClip clip = AudioClip.Create("WoodSign", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 分类放错时的温和无惩罚提示音（柔和暖木轻哼，绝不刺耳）。
        /// </summary>
        public static AudioClip CreateGentleNudgeClip()
        {
            const int sampleRate = 22050;
            const float durationSec = 0.24f;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(349.23f, 293.66f, t); // F4 -> D4 柔和轻落
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * 0.9f;
                samples[i] = Mathf.Sin(phase) * env * 0.22f;
            }

            AudioClip clip = AudioClip.Create("GentleNudge", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
