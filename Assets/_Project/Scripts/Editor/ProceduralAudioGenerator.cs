using System;
using System.IO;
using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Synthesizes the placeholder sound set as 16-bit mono .wav files. Pure DSP, deterministic
    /// (fixed seeds), no external assets. Real audio replaces these through SoundLibrarySO.
    /// </summary>
    internal static class ProceduralAudioGenerator
    {
        private const int SR = 44100;
        private const float TwoPi = Mathf.PI * 2f;

        internal readonly struct Recipe
        {
            public readonly SoundId Id;
            public readonly string File;
            public readonly Func<float[]> Synth;
            public readonly float Volume, PitchMin, PitchMax, MinInterval;

            public Recipe(SoundId id, string file, Func<float[]> synth, float volume, float pitchMin = 1f, float pitchMax = 1f, float minInterval = 0.05f)
            {
                Id = id; File = file; Synth = synth; Volume = volume;
                PitchMin = pitchMin; PitchMax = pitchMax; MinInterval = minInterval;
            }
        }

        internal static readonly Recipe[] Recipes =
        {
            new Recipe(SoundId.UiHover, "sfx_ui_hover", UiHover, 0.35f, 0.95f, 1.08f, 0.04f),
            new Recipe(SoundId.UiClick, "sfx_ui_click", UiClick, 0.8f, 0.96f, 1.03f),
            new Recipe(SoundId.ElevatorDing, "sfx_elevator_ding", ElevatorDing, 0.65f),
            new Recipe(SoundId.GrateDoor, "sfx_grate_door", GrateDoor, 0.75f, 0.95f, 1.05f, 0.1f),
            new Recipe(SoundId.ElevatorRumble, "sfx_elevator_rumble", ElevatorRumble, 0.8f, 1f, 1f, 0.3f),
            new Recipe(SoundId.PowerDown, "sfx_power_down", PowerDown, 0.85f),
            new Recipe(SoundId.Shoot, "sfx_shoot", Shoot, 0.45f, 0.92f, 1.1f, 0.04f),
            new Recipe(SoundId.HitEnemy, "sfx_hit_enemy", HitEnemy, 0.6f, 0.9f, 1.1f, 0.03f),
            new Recipe(SoundId.PlayerHurt, "sfx_player_hurt", PlayerHurt, 0.8f, 0.96f, 1.04f, 0.1f),
            new Recipe(SoundId.SwordSwing, "sfx_sword_swing", SwordSwing, 0.55f, 0.9f, 1.12f, 0.04f),
            new Recipe(SoundId.SwordParry, "sfx_sword_parry", SwordParry, 0.6f, 0.94f, 1.08f, 0.05f),
            new Recipe(SoundId.MiniGameClick, "sfx_minigame_click", MiniGameClick, 0.6f, 0.95f, 1.1f, 0.03f),
            new Recipe(SoundId.MiniGameSpark, "sfx_minigame_spark", MiniGameSpark, 0.7f, 0.9f, 1.1f, 0.08f),
            new Recipe(SoundId.MiniGameComplete, "sfx_minigame_complete", MiniGameComplete, 0.75f),
            new Recipe(SoundId.EscapeSiren, "sfx_escape_siren", EscapeSiren, 0.6f),
            new Recipe(SoundId.EnemyDeath, "sfx_enemy_death", EnemyDeath, 0.6f, 0.9f, 1.12f, 0.05f),
            new Recipe(SoundId.EscapeSirenUrgent, "sfx_escape_siren_urgent", EscapeSirenUrgent, 0.65f),
            new Recipe(SoundId.RoomClear, "sfx_room_clear", RoomClear, 0.7f),
            new Recipe(SoundId.ItemPickup, "sfx_item_pickup", ItemPickup, 0.7f),
            new Recipe(SoundId.WallCrack, "sfx_wall_crack", WallCrack, 0.75f, 0.9f, 1.1f, 0.06f),
            new Recipe(SoundId.UiPause, "sfx_ui_pause", UiPause, 0.6f),
            new Recipe(SoundId.SkillReady, "sfx_skill_ready", SkillReady, 0.45f, 0.98f, 1.03f, 0.1f),
            new Recipe(SoundId.Heartbeat, "sfx_heartbeat", Heartbeat, 0.7f, 1f, 1f, 0.3f),
            new Recipe(SoundId.Stamp, "sfx_stamp", Stamp, 0.8f),
            new Recipe(SoundId.DoorSlam, "sfx_door_slam", DoorSlam, 0.75f),
            new Recipe(SoundId.VendBuy, "sfx_vend_buy", VendBuy, 0.8f),
            new Recipe(SoundId.VendDeny, "sfx_vend_deny", VendDeny, 0.6f),
            new Recipe(SoundId.AmbIndustrialDrone, "amb_industrial_drone", IndustrialDrone, 0.55f, 1f, 1f, 0f)
        };

        /// <summary>Writes every missing (or, with overwrite, every) clip. Returns files written.</summary>
        internal static int WriteAll(string assetFolder, bool overwrite)
        {
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetFolder);
            Directory.CreateDirectory(full);
            int written = 0;
            foreach (Recipe r in Recipes)
            {
                string path = Path.Combine(full, r.File + ".wav");
                if (!overwrite && System.IO.File.Exists(path)) continue;
                WriteWav(path, r.Synth());
                written++;
            }
            return written;
        }

        // ================================================================ sounds

        private static float[] UiHover()
        {
            var rng = new System.Random(11);
            float[] b = Buf(0.07f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = Tick(t, rng) + 0.5f * Tick(t - 0.014f, rng);
            }
            HighPass(b, 400f);
            return Finish(b, 0.55f);
        }

        private static float Tick(float t, System.Random rng)
        {
            if (t < 0f) return 0f;
            return Noise(rng) * Env(t, 0.0003f, 0.002f) * 0.6f
                 + Mathf.Sin(TwoPi * 3400f * t) * Env(t, 0f, 0.012f) * 0.35f
                 + Mathf.Sin(TwoPi * 5200f * t) * Env(t, 0f, 0.006f) * 0.2f;
        }

        private static float[] UiClick()
        {
            var rng = new System.Random(12);
            float[] b = Buf(0.4f);
            float phase = 0f, lp = 0f;
            float[] partials = { 430f, 1170f, 1890f, 2710f };
            float[] amps = { 0.25f, 0.18f, 0.12f, 0.08f };
            float[] decays = { 0.12f, 0.08f, 0.06f, 0.04f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float f = 55f + 90f * Mathf.Exp(-t / 0.03f);
                phase += TwoPi * f / SR;
                float thump = Mathf.Sin(phase) * Env(t, 0.001f, 0.07f);
                lp = LowPassStep(lp, Noise(rng), 1200f);
                float body = lp * Env(t, 0.0005f, 0.012f) * 1.4f;
                float ring = 0f;
                for (int p = 0; p < partials.Length; p++) ring += Mathf.Sin(TwoPi * partials[p] * t) * amps[p] * Env(t, 0.0005f, decays[p]);
                float tl = t - 0.055f;
                float latch = tl < 0f ? 0f : (Noise(rng) * Env(tl, 0f, 0.004f) * 0.5f + Mathf.Sin(TwoPi * 2200f * tl) * Env(tl, 0f, 0.01f) * 0.2f);
                b[i] = thump + body + ring + latch;
            }
            return Finish(b, 0.9f);
        }

        private static float[] ElevatorDing()
        {
            var rng = new System.Random(13);
            float[] b = Buf(2.4f);
            const float f0 = 932f;
            float[] ratios = { 0.5f, 1f, 2f, 2.76f, 3f, 5.4f };
            float[] amps = { 0.25f, 1f, 0.45f, 0.3f, 0.2f, 0.08f };
            float[] decays = { 1.8f, 1.4f, 0.9f, 0.6f, 0.5f, 0.25f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float s = 0f;
                for (int p = 0; p < ratios.Length; p++)
                {
                    float vib = 1f + 0.0015f * Mathf.Sin(TwoPi * 5f * t);
                    s += Mathf.Sin(TwoPi * f0 * ratios[p] * vib * t) * amps[p] * Env(t, 0.002f, decays[p]);
                }
                s += Noise(rng) * Env(t, 0f, 0.003f) * 0.3f;
                b[i] = s;
            }
            return Finish(b, 0.85f);
        }

        private static float[] GrateDoor()
        {
            var rng = new System.Random(14);
            float[] b = Buf(1.15f);

            // sliding scrape: band-limited noise under a slide envelope
            float lp = 0f, hp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                lp = LowPassStep(lp, Noise(rng), 3500f);
                hp = LowPassStep(hp, lp, 600f);
                float band = lp - hp;
                float slide = t < 0.05f ? t / 0.05f : (t < 0.8f ? 1f - 0.3f * (t - 0.05f) / 0.75f : Mathf.Exp(-(t - 0.8f) / 0.05f));
                b[i] = band * slide * 0.35f;
            }

            // rattles: small random metallic impacts along the slide
            float time = 0.01f;
            while (time < 0.8f)
            {
                float amp = 0.3f + (float)rng.NextDouble() * 0.4f;
                AddImpact(b, time, rng, amp, 700f, 3200f, 0.02f, 0.045f, 3);
                time += 0.02f + (float)rng.NextDouble() * 0.035f;
            }

            // end clank (the door hits its stop)
            AddThump(b, 0.82f, 120f, 70f, 0.08f, 0.9f);
            float[] clank = { 310f, 760f, 1290f, 2050f };
            float[] clankDecay = { 0.25f, 0.18f, 0.12f, 0.1f };
            int start = (int)(0.82f * SR);
            for (int i = start; i < b.Length; i++)
            {
                float t = T(i - start);
                float s = Noise(rng) * Env(t, 0f, 0.006f) * 0.7f;
                for (int p = 0; p < clank.Length; p++) s += Mathf.Sin(TwoPi * clank[p] * t) * Env(t, 0.0005f, clankDecay[p]) * (0.5f - p * 0.08f);
                b[i] += s;
            }
            return Finish(b, 0.9f);
        }

        private static float[] ElevatorRumble()
        {
            var rng = new System.Random(15);
            float[] b = Buf(3.2f);
            float phase = 0f, whine = 0f, brown = 0f, lp = 0f;
            float len = b.Length / (float)SR;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float f = Mathf.Lerp(44f, 52f, t / len);
                phase += TwoPi * f / SR;
                float saw = 0f;
                for (int h = 1; h <= 6; h++) saw += Mathf.Sin(phase * h) / h;
                float trem = 1f + 0.3f * Mathf.Sin(TwoPi * 7f * t);
                brown = Mathf.Clamp(brown + Noise(rng) * 0.02f, -1f, 1f) * 0.999f;
                lp = LowPassStep(lp, brown, 200f);
                whine += TwoPi * Mathf.Lerp(210f, 260f, t / len) / SR;
                float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((len - t) / 0.6f);
                b[i] = (saw * 0.45f * trem + lp * 2.5f + Mathf.Sin(whine) * 0.06f) * env;
            }
            for (float time = 0.2f; time < len - 0.6f; time += 0.12f + (float)rng.NextDouble() * 0.25f)
                AddImpact(b, time, rng, 0.08f, 400f, 1400f, 0.02f, 0.05f, 2);
            return Finish(b, 0.85f);
        }

        private static float[] PowerDown()
        {
            var rng = new System.Random(16);
            float[] b = Buf(2.2f);
            float len = b.Length / (float)SR;
            float phase = 0f, buzzPhase = 0f, hp = 0f;
            float gate = 1f, gateTimer = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float f = 30f + 470f * Mathf.Exp(-t / 0.5f);
                phase += TwoPi * f / SR;
                float tone = (Mathf.Sin(phase) + Mathf.Sin(phase * 3f) / 3f) * Mathf.Exp(-t / 0.9f) * 0.6f;

                // flickering mains buzz: random on/off segments, off more often as it dies
                gateTimer -= 1f / SR;
                if (gateTimer <= 0f)
                {
                    gateTimer = 0.03f + (float)rng.NextDouble() * 0.09f;
                    gate = rng.NextDouble() < 0.75f - 0.3f * (t / len) ? 1f : 0f;
                }
                buzzPhase += TwoPi * 100f / SR;
                float buzz = Mathf.Sign(Mathf.Sin(buzzPhase)) * 0.18f * gate * Mathf.Exp(-t / 1.1f);

                // crackle
                float crackle = 0f;
                if (rng.NextDouble() < (40.0 / SR) * (1.0 - t / len)) crackle = (float)(rng.NextDouble() * 2 - 1) * 0.8f;
                hp = LowPassStep(hp, crackle, 3000f);
                b[i] = tone + buzz + (crackle - hp);
            }
            AddThump(b, 0f, 80f, 45f, 0.1f, 0.7f);
            FadeTail(b, 0.3f);
            return Finish(b, 0.9f);
        }

        private static float[] Shoot()
        {
            var rng = new System.Random(17);
            float[] b = Buf(0.14f);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float f = 220f + 700f * Mathf.Exp(-t / 0.018f);
                phase += TwoPi * f / SR;
                float pop = (Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f)) * Env(t, 0.001f, 0.04f);
                lp = LowPassStep(lp, Noise(rng), 4000f);
                b[i] = pop + lp * Env(t, 0f, 0.003f) * 0.4f;
            }
            return Finish(b, 0.75f);
        }

        private static float[] HitEnemy()
        {
            var rng = new System.Random(18);
            float[] b = Buf(0.2f);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float f = 60f + 110f * Mathf.Exp(-t / 0.02f);
                phase += TwoPi * f / SR;
                lp = LowPassStep(lp, Noise(rng), 1800f);
                b[i] = Mathf.Sin(phase) * Env(t, 0.001f, 0.06f) + lp * Env(t, 0.0005f, 0.03f) * 1.4f;
            }
            Crush(b, 3, 5);
            LowPass(b, 2800f); // keep the crunch, lose the fizz
            return Finish(b, 0.85f);
        }

        private static float[] PlayerHurt()
        {
            var rng = new System.Random(19);
            float[] b = Buf(0.38f);
            float pa = 0f, pb = 0f, pz = 0f;
            float len = b.Length / (float)SR;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float drop = Mathf.Lerp(1f, 0.7f, t / len);
                pa += 98f * drop / SR;
                pb += 104f * drop / SR;
                float saw = (pa % 1f) * 2f - 1f + (pb % 1f) * 2f - 1f;
                float buzz = (float)Math.Tanh(saw * 2.5f) * Env(t, 0.002f, 0.18f);
                pz += TwoPi * (300f + 600f * Mathf.Exp(-t / 0.02f)) / SR;
                float zap = Mathf.Sin(pz) * Env(t, 0f, 0.05f) * 0.5f;
                b[i] = buzz * 0.7f + zap + Noise(rng) * Env(t, 0f, 0.02f) * 0.4f;
            }
            return Finish(b, 0.85f);
        }

        private static float[] SwordSwing()
        {
            // Whoosh: noise through a band that sweeps up then down, fast attack, soft tail.
            var rng = new System.Random(23);
            float[] b = Buf(0.22f);
            float len = b.Length / (float)SR;
            float lp = 0f, hp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float k = t / len;
                float center = Mathf.Lerp(700f, 2600f, Mathf.Sin(Mathf.Min(1f, k * 1.3f) * Mathf.PI));
                lp = LowPassStep(lp, Noise(rng), center * 1.6f);
                hp = LowPassStep(hp, lp, center * 0.6f);
                float env = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI);
                b[i] = (lp - hp) * env * env;
            }
            return Finish(b, 0.8f);
        }

        private static float[] SwordParry()
        {
            // Bright metal clang with a short spark of noise.
            var rng = new System.Random(24);
            float[] b = Buf(0.6f);
            float[] partials = { 1780f, 2640f, 3910f, 5230f, 7100f };
            float[] decays = { 0.32f, 0.22f, 0.15f, 0.1f, 0.06f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float s = Noise(rng) * Env(t, 0f, 0.004f) * 0.8f;
                for (int p = 0; p < partials.Length; p++) s += Mathf.Sin(TwoPi * partials[p] * t) * Env(t, 0.0005f, decays[p]) * (0.5f - p * 0.07f);
                b[i] = s;
            }
            return Finish(b, 0.85f);
        }

        private static float[] MiniGameClick()
        {
            var rng = new System.Random(20);
            float[] b = Buf(0.09f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = Noise(rng) * Env(t, 0f, 0.0025f) * 0.7f
                     + Mathf.Sin(TwoPi * 2600f * t) * Env(t, 0f, 0.008f) * 0.3f
                     + Mathf.Sin(TwoPi * 520f * t) * Env(t, 0.0005f, 0.02f) * 0.4f;
            }
            return Finish(b, 0.7f);
        }

        private static float[] MiniGameSpark()
        {
            var rng = new System.Random(21);
            float[] b = Buf(0.5f);
            float buzzPhase = 0f, level = 1f, segment = 0f, crackle = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                segment -= 1f / SR;
                if (segment <= 0f)
                {
                    segment = 0.01f + (float)rng.NextDouble() * 0.02f;
                    level = (float)rng.NextDouble();
                }
                buzzPhase += TwoPi * 120f / SR;
                float buzz = Mathf.Sign(Mathf.Sin(buzzPhase)) * level * 0.35f;
                if (rng.NextDouble() < 300.0 / SR) crackle = (float)(rng.NextDouble() * 2 - 1);
                else crackle *= 0.6f;
                b[i] = (buzz + crackle * 0.9f + Noise(rng) * 0.15f * level) * Env(t, 0.001f, 0.18f);
            }
            HighPass(b, 250f);
            return Finish(b, 0.85f);
        }

        private static float[] MiniGameComplete()
        {
            float[] b = Buf(0.75f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = Chime(t, 660f, 0.25f) + Chime(t - 0.16f, 990f, 0.4f);
            }
            return Finish(b, 0.8f);
        }

        private static float Chime(float t, float f, float decay)
        {
            if (t < 0f) return 0f;
            float s = Mathf.Sin(TwoPi * f * t) + 0.3f * Mathf.Sin(TwoPi * f * 2f * t) + 0.15f * Mathf.Sin(TwoPi * f * 3f * t);
            return s * Env(t, 0.003f, decay);
        }

        private static float[] EscapeSiren()
        {
            // Two klaxon pulses per second; silent edges make the 2s clip loop seamlessly.
            float[] b = Buf(2f);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float local = t % 1f - 0.02f;
                float s = 0f;
                if (local >= 0f && local < 0.62f)
                {
                    float f = Mathf.Lerp(420f, 560f, Mathf.Clamp01(local / 0.35f));
                    phase += TwoPi * f / SR;
                    float env = Mathf.Clamp01(local / 0.01f) * Mathf.Clamp01((0.62f - local) / 0.06f);
                    s = (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 3f) + 0.2f * Mathf.Sin(phase * 5f)) * env;
                }
                lp = LowPassStep(lp, (float)Math.Tanh(s * 1.8f), 2500f);
                b[i] = lp;
            }
            return Finish(b, 0.85f);
        }

        private static float[] EnemyDeath()
        {
            // Crunchy burst: falling thump + crackle of debris.
            var rng = new System.Random(31);
            float[] b = Buf(0.45f);
            AddThump(b, 0f, 220f, 45f, 0.09f, 1f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                lp = LowPassStep(lp, Noise(rng), 2600f);
                float crackle = rng.NextDouble() < 0.02 * Mathf.Exp(-t / 0.15f) ? Noise(rng) : 0f;
                b[i] += lp * Env(t, 0.001f, 0.07f) * 0.9f + crackle * 0.7f;
            }
            Crush(b, 2, 6);
            return Finish(b, 0.85f);
        }

        private static float[] EscapeSirenUrgent()
        {
            // Faster, higher klaxon: four pulses per second, 2s seamless loop.
            float[] b = Buf(2f);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float local = t % 0.5f - 0.01f;
                float s = 0f;
                if (local >= 0f && local < 0.34f)
                {
                    float f = Mathf.Lerp(560f, 760f, Mathf.Clamp01(local / 0.2f));
                    phase += TwoPi * f / SR;
                    float env = Mathf.Clamp01(local / 0.008f) * Mathf.Clamp01((0.34f - local) / 0.04f);
                    s = (Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase * 3f) + 0.2f * Mathf.Sin(phase * 5f)) * env;
                }
                lp = LowPassStep(lp, (float)Math.Tanh(s * 2.2f), 2800f);
                b[i] = lp;
            }
            return Finish(b, 0.85f);
        }

        private static float[] RoomClear()
        {
            // Heavy bolt unlatch + rising two-note chime.
            var rng = new System.Random(32);
            float[] b = Buf(1.1f);
            AddImpact(b, 0f, rng, 0.8f, 300f, 900f, 0.03f, 0.08f, 5);
            AddThump(b, 0f, 120f, 50f, 0.08f, 0.7f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] += Chime(t - 0.12f, 523f, 0.3f) * 0.45f + Chime(t - 0.26f, 784f, 0.5f) * 0.45f;
            }
            return Finish(b, 0.8f);
        }

        private static float[] SkillReady()
        {
            // Small bright tick + glint.
            float[] b = Buf(0.35f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = Chime(t, 1568f, 0.12f) * 0.6f + Chime(t - 0.04f, 2349f, 0.15f) * 0.4f;
            }
            return Finish(b, 0.7f);
        }

        private static float[] Heartbeat()
        {
            // Lub-dub: two low muffled thumps.
            float[] b = Buf(0.6f);
            AddThump(b, 0f, 70f, 38f, 0.09f, 1f);
            AddThump(b, 0.17f, 60f, 34f, 0.08f, 0.7f);
            return Finish(b, 0.9f);
        }

        private static float[] Stamp()
        {
            // Rubber stamp on a desk: dull thud + papery slap.
            var rng = new System.Random(41);
            float[] b = Buf(0.5f);
            AddThump(b, 0f, 110f, 45f, 0.07f, 1f);
            AddImpact(b, 0f, rng, 0.7f, 900f, 3500f, 0.01f, 0.05f, 3);
            return Finish(b, 0.85f);
        }

        private static float[] DoorSlam()
        {
            // Two iron panels meeting: clang + boom.
            var rng = new System.Random(42);
            float[] b = Buf(1.2f);
            AddThump(b, 0f, 90f, 40f, 0.18f, 1f);
            AddImpact(b, 0f, rng, 0.9f, 400f, 2400f, 0.02f, 0.35f, 6);
            for (int i = 0; i < b.Length; i++) b[i] += Chime(T(i), 233f, 0.6f) * 0.15f + Chime(T(i), 371f, 0.45f) * 0.1f;
            return Finish(b, 0.85f);
        }

        private static float[] VendBuy()
        {
            // Coin rattles in, a bell dings, the product thunks into the tray.
            var rng = new System.Random(43);
            float[] b = Buf(0.9f);
            AddImpact(b, 0f, rng, 0.35f, 2500f, 7000f, 0.005f, 0.04f, 3);
            AddImpact(b, 0.07f, rng, 0.25f, 2500f, 7000f, 0.005f, 0.04f, 2);
            for (int i = 0; i < b.Length; i++) b[i] += Chime(T(i) - 0.15f, 1568f, 0.35f) * 0.35f + Chime(T(i) - 0.15f, 2093f, 0.3f) * 0.15f;
            AddThump(b, 0.42f, 140f, 55f, 0.08f, 0.9f);
            AddImpact(b, 0.42f, rng, 0.5f, 600f, 2600f, 0.01f, 0.08f, 3);
            return Finish(b, 0.85f);
        }

        private static float[] VendDeny()
        {
            // Short electric buzz.
            float[] b = Buf(0.3f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.28f - t) / 0.05f);
                b[i] = (Mathf.Repeat(t * 110f, 1f) * 2f - 1f) * 0.5f * env + Mathf.Sin(t * 220f * 6.2832f) * 0.2f * env;
            }
            return Finish(b, 0.7f);
        }

        private static float[] ItemPickup()
        {
            // Quick ascending arpeggio.
            float[] b = Buf(0.6f);
            float[] notes = { 659f, 880f, 1175f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float s = 0f;
                for (int n = 0; n < notes.Length; n++) s += Chime(t - n * 0.06f, notes[n], 0.18f + n * 0.08f);
                b[i] = s;
            }
            return Finish(b, 0.8f);
        }

        private static float[] WallCrack()
        {
            // Stone crack: sharp noise transient + low knock + grit tail.
            var rng = new System.Random(33);
            float[] b = Buf(0.4f);
            AddThump(b, 0f, 160f, 60f, 0.05f, 0.9f);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                lp = LowPassStep(lp, Noise(rng), 3500f);
                float grit = rng.NextDouble() < 0.04 * Mathf.Exp(-t / 0.1f) ? Noise(rng) * 0.6f : 0f;
                b[i] += lp * Env(t, 0f, 0.02f) * 1.3f + grit;
            }
            LowPass(b, 5000f);
            return Finish(b, 0.85f);
        }

        private static float[] UiPause()
        {
            // Soft descending two-tone.
            float[] b = Buf(0.45f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = Chime(t, 784f, 0.12f) * 0.6f + Chime(t - 0.08f, 523f, 0.2f) * 0.6f;
            }
            return Finish(b, 0.7f);
        }

        private static float[] IndustrialDrone()
        {
            var rng = new System.Random(22);
            const float loop = 24f, xfade = 3f;
            float[] b = Buf(loop + xfade);
            float brown = 0f, lowNoise = 0f, airLp = 0f, airHp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float swell = 0.75f + 0.25f * Mathf.Sin(TwoPi * 0.07f * t);
                float drone = Mathf.Sin(TwoPi * 41.2f * t) * 0.5f
                            + Mathf.Sin(TwoPi * 41.5f * t) * 0.4f
                            + Mathf.Sin(TwoPi * 61.7f * t) * 0.25f
                            + Mathf.Sin(TwoPi * 82.4f * t) * 0.15f;
                brown = Mathf.Clamp(brown + Noise(rng) * 0.02f, -1f, 1f) * 0.9995f;
                lowNoise = LowPassStep(lowNoise, brown, 120f);
                float breath = 0.6f + 0.4f * Mathf.Sin(TwoPi * 0.05f * t + 1.3f);
                airLp = LowPassStep(airLp, Noise(rng), 900f);
                airHp = LowPassStep(airHp, airLp, 300f);
                float air = (airLp - airHp) * (0.5f + 0.5f * Mathf.Sin(TwoPi * 0.11f * t)) * 0.05f;
                b[i] = drone * swell * 0.55f + lowNoise * 3f * breath + air;
            }

            // metal groans
            foreach (float at in new[] { 3.5f, 11f, 18.5f })
            {
                int start = (int)(at * SR);
                float ph = 0f;
                for (int i = start; i < Mathf.Min(b.Length, start + 5 * SR); i++)
                {
                    float t = T(i - start);
                    float f = Mathf.Lerp(180f, 120f, t / 5f) * (1f + 0.01f * Mathf.Sin(TwoPi * 4f * t));
                    ph += TwoPi * f / SR;
                    float env = Mathf.Clamp01(t / 1f) * Mathf.Exp(-Mathf.Max(0f, t - 1f) / 1.2f);
                    b[i] += (Mathf.Sin(ph) + 0.4f * Mathf.Sin(ph * 2.3f) + 0.2f * Mathf.Sin(ph * 3.7f)) * env * 0.09f;
                }
            }

            // distant clanks with a cheap echo tail
            float[] clanks = new float[b.Length];
            foreach (float at in new[] { 1.7f, 7.2f, 14.1f, 20.3f })
            {
                AddImpact(clanks, at, rng, 0.35f, 250f, 1300f, 0.3f, 0.8f, 4);
            }
            float lpc = 0f;
            for (int i = 0; i < clanks.Length; i++) { lpc = LowPassStep(lpc, clanks[i], 1200f); clanks[i] = lpc; }
            int delay = (int)(0.35f * SR);
            for (int i = delay; i < clanks.Length; i++) clanks[i] += clanks[i - delay] * 0.4f;
            for (int i = 0; i < b.Length; i++) b[i] += clanks[i] * 0.5f;

            b = Loop(b, (int)(xfade * SR));
            return Finish(b, 0.7f, fadeEdges: false);
        }

        // ================================================================ DSP helpers

        private static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * SR)];
        private static float T(int i) => i / (float)SR;
        private static float Noise(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);

        private static float Env(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            if (t < attack) return t / attack;
            return Mathf.Exp(-(t - attack) / Mathf.Max(decay, 1e-5f));
        }

        private static float LowPassStep(float y, float x, float cutoff)
        {
            float a = 1f - Mathf.Exp(-TwoPi * cutoff / SR);
            return y + a * (x - y);
        }

        private static void LowPass(float[] b, float cutoff)
        {
            float y = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                y = LowPassStep(y, b[i], cutoff);
                b[i] = y;
            }
        }

        private static void HighPass(float[] b, float cutoff)
        {
            float y = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                y = LowPassStep(y, b[i], cutoff);
                b[i] -= y;
            }
        }

        private static void Crush(float[] b, int hold, int bits)
        {
            float steps = Mathf.Pow(2f, bits - 1);
            float held = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                if (i % hold == 0) held = Mathf.Round(b[i] * steps) / steps;
                b[i] = held;
            }
        }

        private static void AddImpact(float[] b, float at, System.Random rng, float amp, float fMin, float fMax,
                                      float decayMin, float decayMax, int partials)
        {
            int start = (int)(at * SR);
            var freqs = new float[partials];
            var decays = new float[partials];
            for (int p = 0; p < partials; p++)
            {
                freqs[p] = fMin + (float)rng.NextDouble() * (fMax - fMin);
                decays[p] = decayMin + (float)rng.NextDouble() * (decayMax - decayMin);
            }
            int length = (int)(decayMax * 6f * SR);
            for (int i = 0; i < length && start + i < b.Length; i++)
            {
                float t = T(i);
                float s = Noise(rng) * Env(t, 0f, 0.002f) * 0.5f;
                for (int p = 0; p < partials; p++) s += Mathf.Sin(TwoPi * freqs[p] * t) * Env(t, 0.0003f, decays[p]) / partials;
                b[start + i] += s * amp;
            }
        }

        private static void AddThump(float[] b, float at, float fStart, float fEnd, float decay, float amp)
        {
            int start = (int)(at * SR);
            float phase = 0f;
            int length = (int)(decay * 6f * SR);
            for (int i = 0; i < length && start + i < b.Length; i++)
            {
                float t = T(i);
                float f = fEnd + (fStart - fEnd) * Mathf.Exp(-t / (decay * 0.5f));
                phase += TwoPi * f / SR;
                b[start + i] += Mathf.Sin(phase) * Env(t, 0.001f, decay) * amp;
            }
        }

        private static void FadeTail(float[] b, float seconds)
        {
            int n = Mathf.Min(b.Length, (int)(seconds * SR));
            for (int i = 0; i < n; i++) b[b.Length - 1 - i] *= i / (float)n;
        }

        /// <summary>Equal-power crossfade of the tail into the head: result loops seamlessly.</summary>
        private static float[] Loop(float[] b, int xfade)
        {
            int length = b.Length - xfade;
            var o = new float[length];
            for (int i = 0; i < length; i++) o[i] = b[i];
            for (int i = 0; i < xfade; i++)
            {
                float k = i / (float)xfade;
                o[i] = b[i] * Mathf.Sin(k * Mathf.PI * 0.5f) + b[length + i] * Mathf.Cos(k * Mathf.PI * 0.5f);
            }
            return o;
        }

        private static float[] Finish(float[] b, float peak, bool fadeEdges = true)
        {
            // remove DC, short edge fades against clicks, normalize
            double mean = 0;
            for (int i = 0; i < b.Length; i++) mean += b[i];
            mean /= b.Length;
            float max = 1e-6f;
            for (int i = 0; i < b.Length; i++)
            {
                b[i] -= (float)mean;
                max = Mathf.Max(max, Mathf.Abs(b[i]));
            }
            if (fadeEdges)
            {
                int fadeIn = Mathf.Min(b.Length, 22);
                for (int i = 0; i < fadeIn; i++) b[i] *= i / (float)fadeIn;
                int fadeOut = Mathf.Min(b.Length, SR / 100);
                for (int i = 0; i < fadeOut; i++) b[b.Length - 1 - i] *= i / (float)fadeOut;
            }
            float gain = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] = Mathf.Clamp(b[i] * gain, -1f, 1f);
            return b;
        }

        private static void WriteWav(string path, float[] samples)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);      // PCM
                w.Write((short)1);      // mono
                w.Write(SR);
                w.Write(SR * 2);        // byte rate
                w.Write((short)2);      // block align
                w.Write((short)16);     // bits
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                foreach (float s in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * 32767f));
            }
        }
    }
}
