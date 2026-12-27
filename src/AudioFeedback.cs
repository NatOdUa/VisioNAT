using System;
using System.IO;
using System.Media;
using System.Threading;

namespace VisioNAT
{
    public enum AudioTone
    {
        StepUp,
        StepDown,
        ToggleOn,
        ToggleOff,
        Reset
    }

    /// <summary>
    /// Procedural zero-dependency mechanical audio click engine.
    /// Synthesizes high-fidelity tactile clicks in memory without any external audio files.
    /// </summary>
    public static class AudioFeedback
    {
        public static bool Enabled { get; set; }
        public static int Volume { get; set; } // 0 to 100

        static AudioFeedback()
        {
            Enabled = false;
            Volume = 25;
        }

        public static void Play(AudioTone tone)
        {
            if (!Enabled || Volume <= 0) return;

            int vol = Math.Max(0, Math.Min(100, Volume));

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    byte[] wav = GenerateWav(tone, vol);
                    using (MemoryStream ms = new MemoryStream(wav))
                    using (SoundPlayer player = new SoundPlayer(ms))
                    {
                        player.PlaySync();
                    }
                }
                catch { }
            });
        }

        private static byte[] GenerateWav(AudioTone tone, int volumePercent)
        {
            int sampleRate = 44100;
            short[] samples;

            double masterGain = (volumePercent / 100.0) * 0.75;

            switch (tone)
            {
                case AudioTone.StepUp:
                    samples = GenerateClick(sampleRate, 2150.0, 0.016, 220.0, masterGain);
                    break;
                case AudioTone.StepDown:
                    samples = GenerateClick(sampleRate, 1680.0, 0.018, 190.0, masterGain);
                    break;
                case AudioTone.ToggleOn:
                    samples = GenerateDoubleTick(sampleRate, 1600.0, 2300.0, 0.014, masterGain);
                    break;
                case AudioTone.ToggleOff:
                    samples = GenerateDoubleTick(sampleRate, 2200.0, 1400.0, 0.016, masterGain);
                    break;
                case AudioTone.Reset:
                    samples = GenerateClick(sampleRate, 1200.0, 0.022, 140.0, masterGain);
                    break;
                default:
                    samples = GenerateClick(sampleRate, 1900.0, 0.016, 200.0, masterGain);
                    break;
            }

            return EncodePcmToWav(samples, sampleRate);
        }

        private static short[] GenerateClick(int sampleRate, double freq, double durationSec, double decay, double gain)
        {
            int count = (int)(sampleRate * durationSec);
            short[] buffer = new short[count];

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-decay * t);
                double wave = Math.Sin(2.0 * Math.PI * freq * t);

                // Add subtle second harmonic for physical mechanical body
                wave += 0.35 * Math.Sin(2.0 * Math.PI * (freq * 1.6) * t);

                double sample = wave * env * gain * 32767.0;
                if (sample > 32767.0) sample = 32767.0;
                if (sample < -32768.0) sample = -32768.0;

                buffer[i] = (short)sample;
            }

            return buffer;
        }

        private static short[] GenerateDoubleTick(int sampleRate, double f1, double f2, double tickDurationSec, double gain)
        {
            int tickSamples = (int)(sampleRate * tickDurationSec);
            int gapSamples = (int)(sampleRate * 0.020); // 20ms gap
            short[] buffer = new short[(tickSamples * 2) + gapSamples];

            // First tick
            for (int i = 0; i < tickSamples; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-240.0 * t);
                double wave = Math.Sin(2.0 * Math.PI * f1 * t);
                buffer[i] = (short)Math.Max(-32768.0, Math.Min(32767.0, wave * env * gain * 32767.0));
            }

            // Gap remains 0

            // Second tick
            int start2 = tickSamples + gapSamples;
            for (int i = 0; i < tickSamples; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-240.0 * t);
                double wave = Math.Sin(2.0 * Math.PI * f2 * t);
                buffer[start2 + i] = (short)Math.Max(-32768.0, Math.Min(32767.0, wave * env * gain * 32767.0));
            }

            return buffer;
        }

        private static byte[] EncodePcmToWav(short[] samples, int sampleRate)
        {
            int subChunk2Size = samples.Length * 2; // 16-bit = 2 bytes
            int chunkSize = 36 + subChunk2Size;

            byte[] wav = new byte[44 + subChunk2Size];
            using (MemoryStream ms = new MemoryStream(wav))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                // RIFF header
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(chunkSize);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });

                // fmt sub-chunk
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16); // Subchunk1Size for PCM
                bw.Write((short)1); // AudioFormat: 1 (PCM)
                bw.Write((short)1); // NumChannels: 1 (Mono)
                bw.Write(sampleRate); // SampleRate
                bw.Write(sampleRate * 2); // ByteRate: SampleRate * NumChannels * BitsPerSample / 8
                bw.Write((short)2); // BlockAlign: NumChannels * BitsPerSample / 8
                bw.Write((short)16); // BitsPerSample: 16

                // data sub-chunk
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(subChunk2Size);

                for (int i = 0; i < samples.Length; i++)
                {
                    bw.Write(samples[i]);
                }
            }

            return wav;
        }
    }
}
