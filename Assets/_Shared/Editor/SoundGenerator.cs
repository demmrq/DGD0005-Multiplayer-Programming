using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SoundGenerator
{
    private const int Rate = 22050;
    private const string Folder = "Assets/_Shared/Resources/Audio";
    private static System.Random rng = new System.Random(1234);

    [MenuItem("Tools/DUO-BOT/Generate Sounds")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(Folder);
        rng = new System.Random(1234);
        Save("music_loop", Music());
        Save("step_a", Step(1f));
        Save("step_b", Step(1.18f));
        Save("jump", Jump());
        Save("land", Land());
        Save("button_down", Click(900f, 0.25f, 0.06f));
        Save("button_up", Click(1300f, 0.18f, 0.05f));
        Save("door_open", Door(true));
        Save("door_close", Door(false));
        Save("bridge_extend", Bridge(true));
        Save("bridge_retract", Bridge(false));
        Save("lift_loop", LiftLoop());
        Save("charger_on", Charger(true));
        Save("charger_off", Charger(false));
        Save("saw_loop", SawLoop());
        Save("crate_loop", CrateLoop());
        Save("fail", Fail());
        Save("level_complete", Complete());
        AssetDatabase.Refresh();
    }

    private static float[] Music()
    {
        float bpm = 120f;
        float beat = 60f / bpm;
        int bars = 8;
        int length = (int)(bars * 4 * beat * Rate);
        float[] buf = new float[length];
        int[] roots = { 45, 45, 41, 41, 48, 48, 43, 43 };
        int[][] chords = { new[] { 0, 3, 7 }, new[] { 0, 3, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 } };
        int[] bassPattern = { 0, 0, 12, 0, 0, 12, 0, 7 };
        int[] arpPattern = { 0, 1, 2, 3, 2, 1, 0, 1, 2, 3, 2, 3, 1, 2, 0, 2 };

        for (int bar = 0; bar < bars; bar++)
        {
            float barStart = bar * 4 * beat;
            int root = roots[bar];
            int[] chord = chords[bar];

            for (int i = 0; i < 8; i++)
            {
                float t = barStart + i * beat * 0.5f;
                AddTone(buf, t, beat * 0.45f, Midi(root + bassPattern[i]), 0.2f, Wave.Square, 0.004f, 0.2f, true);
            }

            if (bar >= 2)
            {
                for (int i = 0; i < 16; i++)
                {
                    float t = barStart + i * beat * 0.25f;
                    int idx = arpPattern[i];
                    int note = idx == 3 ? root + 36 : root + 24 + chord[idx];
                    AddTone(buf, t, beat * 0.22f, Midi(note), 0.07f, Wave.Pulse, 0.002f, 0.12f, false);
                }
            }

            foreach (int interval in chord)
                AddTone(buf, barStart, 4 * beat, Midi(root + 12 + interval), 0.025f, Wave.Saw, 0.6f, 1.2f, true);

            for (int b = 0; b < 4; b++)
            {
                float t = barStart + b * beat;
                if (b == 0 || b == 2)
                    AddKick(buf, t, 0.5f);
                else
                    AddSnare(buf, t, 0.22f);
                AddHat(buf, t + beat * 0.5f, 0.07f);
                if (bar % 2 == 1 && b == 3)
                    AddKick(buf, t + beat * 0.5f, 0.35f);
            }
        }
        Normalize(buf, 0.75f);
        return buf;
    }

    private enum Wave { Sine, Square, Pulse, Saw, Triangle }

    private static float Midi(int note)
    {
        return 440f * Mathf.Pow(2f, (note - 69) / 12f);
    }

    private static float Osc(Wave w, float phase)
    {
        float p = phase - Mathf.Floor(phase);
        switch (w)
        {
            case Wave.Square: return p < 0.5f ? 1f : -1f;
            case Wave.Pulse: return p < 0.25f ? 1f : -1f;
            case Wave.Saw: return p * 2f - 1f;
            case Wave.Triangle: return p < 0.5f ? p * 4f - 1f : 3f - p * 4f;
            default: return Mathf.Sin(p * Mathf.PI * 2f);
        }
    }

    private static void AddTone(float[] buf, float start, float dur, float freq, float amp, Wave w, float attack, float release, bool smooth)
    {
        int s = (int)(start * Rate);
        int n = (int)((dur + release) * Rate);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = t < attack ? t / attack : (t < dur ? 1f : Mathf.Max(0f, 1f - (t - dur) / release));
            float v = Osc(w, freq * t);
            if (smooth)
            {
                lp += (v - lp) * 0.18f;
                v = lp;
            }
            int idx = (s + i) % buf.Length;
            buf[idx] += v * amp * env;
        }
    }

    private static void AddKick(float[] buf, float start, float amp)
    {
        int s = (int)(start * Rate);
        int n = (int)(0.22f * Rate);
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(130f, 42f, Mathf.Clamp01(t / 0.12f));
            phase += f / Rate;
            float env = Mathf.Exp(-t * 18f);
            buf[(s + i) % buf.Length] += Mathf.Sin(phase * Mathf.PI * 2f) * amp * env;
        }
    }

    private static void AddSnare(float[] buf, float start, float amp)
    {
        int s = (int)(start * Rate);
        int n = (int)(0.16f * Rate);
        float hp = 0f, last = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float noise = Noise();
            hp = 0.7f * (hp + noise - last);
            last = noise;
            float env = Mathf.Exp(-t * 28f);
            float tone = Mathf.Sin(t * 190f * Mathf.PI * 2f) * Mathf.Exp(-t * 40f);
            buf[(s + i) % buf.Length] += (hp * 0.8f + tone * 0.6f) * amp * env;
        }
    }

    private static void AddHat(float[] buf, float start, float amp)
    {
        int s = (int)(start * Rate);
        int n = (int)(0.04f * Rate);
        float hp = 0f, last = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float noise = Noise();
            hp = 0.5f * (hp + noise - last);
            last = noise;
            buf[(s + i) % buf.Length] += hp * amp * Mathf.Exp(-t * 90f);
        }
    }

    private static float[] Step(float pitch)
    {
        float[] buf = new float[(int)(0.09f * Rate)];
        float hp = 0f, last = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float noise = Noise();
            hp = 0.6f * (hp + noise - last);
            last = noise;
            float clank = Mathf.Sin(t * 520f * pitch * Mathf.PI * 2f) * Mathf.Exp(-t * 60f);
            float thud = Mathf.Sin(t * 110f * pitch * Mathf.PI * 2f) * Mathf.Exp(-t * 45f);
            buf[i] = (hp * 0.35f * Mathf.Exp(-t * 80f) + clank * 0.35f + thud * 0.6f);
        }
        Normalize(buf, 0.6f);
        return buf;
    }

    private static float[] Jump()
    {
        float[] buf = new float[(int)(0.16f * Rate)];
        float phase = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(260f, 760f, t / 0.16f);
            phase += f / Rate;
            buf[i] = Osc(Wave.Square, phase) * 0.3f * (1f - t / 0.16f);
        }
        LowPass(buf, 0.35f);
        Normalize(buf, 0.5f);
        return buf;
    }

    private static float[] Land()
    {
        float[] buf = new float[(int)(0.14f * Rate)];
        float phase = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            phase += Mathf.Lerp(140f, 50f, t / 0.14f) / Rate;
            buf[i] = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 30f) + Noise() * 0.15f * Mathf.Exp(-t * 60f);
        }
        Normalize(buf, 0.6f);
        return buf;
    }

    private static float[] Click(float freq, float dur, float amp)
    {
        float[] buf = new float[(int)(dur * Rate)];
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float a = Mathf.Sin(t * freq * Mathf.PI * 2f) * Mathf.Exp(-t * 50f);
            float b = t > 0.035f ? Mathf.Sin(t * freq * 1.5f * Mathf.PI * 2f) * Mathf.Exp(-(t - 0.035f) * 45f) : 0f;
            buf[i] = (a + b * 0.8f) * amp * 10f + Noise() * 0.2f * Mathf.Exp(-t * 200f);
        }
        Normalize(buf, 0.55f);
        return buf;
    }

    private static float[] Door(bool open)
    {
        float dur = 0.75f;
        float[] buf = new float[(int)(dur * Rate)];
        float phase = 0f, lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float k = t / dur;
            float f = open ? Mathf.Lerp(70f, 120f, k) : Mathf.Lerp(120f, 70f, k);
            phase += f / Rate;
            float motor = Osc(Wave.Saw, phase) * 0.35f + Osc(Wave.Square, phase * 2f) * 0.1f;
            lp += (Noise() - lp) * 0.08f;
            float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((dur - t) / 0.12f);
            buf[i] = (motor + lp * 0.9f) * env;
            if (!open && t > dur - 0.12f)
                buf[i] += Mathf.Sin((t - (dur - 0.12f)) * 90f * Mathf.PI * 2f) * Mathf.Exp(-(t - (dur - 0.12f)) * 30f) * 0.8f;
        }
        LowPass(buf, 0.3f);
        Normalize(buf, 0.6f);
        return buf;
    }

    private static float[] Bridge(bool extend)
    {
        float dur = 1.2f;
        float[] buf = new float[(int)(dur * Rate)];
        int clicks = 14;
        for (int c = 0; c < clicks; c++)
        {
            float t0 = c * (dur - 0.1f) / clicks;
            float f = extend ? 700f + c * 25f : 1050f - c * 25f;
            int s = (int)(t0 * Rate);
            for (int i = 0; i < (int)(0.05f * Rate) && s + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                buf[s + i] += Mathf.Sin(t * f * Mathf.PI * 2f) * Mathf.Exp(-t * 90f) * 0.6f + Noise() * 0.2f * Mathf.Exp(-t * 200f);
            }
        }
        float phase = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            phase += 95f / Rate;
            buf[i] += Osc(Wave.Saw, phase) * 0.12f * Mathf.Clamp01((dur - t) / 0.2f);
        }
        Normalize(buf, 0.5f);
        return buf;
    }

    private static float[] LiftLoop()
    {
        int n = Rate;
        float[] buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float wobble = 1f + 0.06f * Mathf.Sin(t * 4f * Mathf.PI * 2f);
            buf[i] = (Osc(Wave.Saw, 60f * t) * 0.5f + Osc(Wave.Square, 120f * t) * 0.15f + Mathf.Sin(t * 240f * Mathf.PI * 2f) * 0.1f) * wobble;
        }
        LowPass(buf, 0.25f);
        Normalize(buf, 0.5f);
        return buf;
    }

    private static float[] Charger(bool on)
    {
        float dur = on ? 0.9f : 0.7f;
        float[] buf = new float[(int)(dur * Rate)];
        float phase = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            float k = t / dur;
            float f = on ? Mathf.Lerp(180f, 1100f, k * k) : Mathf.Lerp(900f, 120f, k);
            phase += f / Rate;
            float zap = Osc(Wave.Saw, phase) * 0.3f + Noise() * 0.12f * (1f - k);
            float env = Mathf.Clamp01(t / 0.02f) * (1f - k * 0.6f);
            buf[i] = zap * env;
        }
        if (on)
        {
            AddTone(buf, 0.55f, 0.15f, Midi(84), 0.25f, Wave.Triangle, 0.005f, 0.2f, false);
            AddTone(buf, 0.66f, 0.15f, Midi(88), 0.25f, Wave.Triangle, 0.005f, 0.2f, false);
        }
        LowPass(buf, 0.5f);
        Normalize(buf, 0.55f);
        return buf;
    }

    private static float[] SawLoop()
    {
        int n = Rate / 2;
        float[] buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float mod = 0.6f + 0.4f * Mathf.Sin(t * 24f * Mathf.PI * 2f);
            buf[i] = (Osc(Wave.Saw, 220f * t) * 0.35f + Osc(Wave.Saw, 330f * t) * 0.2f + Noise() * 0.25f) * mod;
        }
        LowPass(buf, 0.4f);
        Normalize(buf, 0.45f);
        return buf;
    }

    private static float[] CrateLoop()
    {
        int n = Rate / 2;
        float[] buf = new float[n];
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise() - lp) * 0.05f;
            float grit = 0.7f + 0.3f * Mathf.Sin(t * 16f * Mathf.PI * 2f);
            buf[i] = lp * grit + Mathf.Sin(t * 70f * Mathf.PI * 2f) * 0.05f;
        }
        Normalize(buf, 0.45f);
        return buf;
    }

    private static float[] Fail()
    {
        float dur = 1.1f;
        float[] buf = new float[(int)(dur * Rate)];
        int[] notes = { 64, 61, 58, 52 };
        for (int k = 0; k < notes.Length; k++)
            AddTone(buf, k * 0.16f, 0.14f, Midi(notes[k]), 0.25f, Wave.Square, 0.004f, 0.1f, true);
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)Rate;
            buf[i] += Noise() * 0.18f * Mathf.Exp(-t * 6f) * (t < 0.03f ? t / 0.03f : 1f);
        }
        Normalize(buf, 0.6f);
        return buf;
    }

    private static float[] Complete()
    {
        float dur = 1.8f;
        float[] buf = new float[(int)(dur * Rate)];
        int[] notes = { 69, 72, 76, 81, 84 };
        for (int k = 0; k < notes.Length; k++)
        {
            AddTone(buf, k * 0.12f, 0.1f, Midi(notes[k]), 0.22f, Wave.Pulse, 0.003f, 0.12f, false);
            AddTone(buf, k * 0.12f, 0.1f, Midi(notes[k] - 12), 0.12f, Wave.Triangle, 0.003f, 0.12f, false);
        }
        AddTone(buf, 0.62f, 0.6f, Midi(81), 0.18f, Wave.Triangle, 0.01f, 0.5f, false);
        AddTone(buf, 0.62f, 0.6f, Midi(76), 0.12f, Wave.Triangle, 0.01f, 0.5f, false);
        AddTone(buf, 0.62f, 0.6f, Midi(69), 0.12f, Wave.Triangle, 0.01f, 0.5f, false);
        Normalize(buf, 0.6f);
        return buf;
    }

    private static float Noise()
    {
        return (float)(rng.NextDouble() * 2.0 - 1.0);
    }

    private static void LowPass(float[] buf, float a)
    {
        float y = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            y += (buf[i] - y) * a;
            buf[i] = y;
        }
    }

    private static void Normalize(float[] buf, float peak)
    {
        float max = 0.0001f;
        foreach (float v in buf)
            max = Mathf.Max(max, Mathf.Abs(v));
        float k = peak / max;
        for (int i = 0; i < buf.Length; i++)
            buf[i] *= k;
    }

    private static void Save(string name, float[] samples)
    {
        string path = Path.Combine(Folder, name + ".wav");
        using (FileStream fs = new FileStream(path, FileMode.Create))
        using (BinaryWriter w = new BinaryWriter(fs))
        {
            int dataSize = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataSize);
            w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(dataSize);
            foreach (float s in samples)
                w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), short.MinValue, short.MaxValue));
        }
    }
}
