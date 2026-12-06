using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Identifiers for all procedural sound effects in the game.
/// </summary>
public enum SfxId
{
    // Player
    Footstep,
    Jump,
    Land,
    Climb,
    Hurt,
    Death,

    // Weapons & Combat
    PunchWhoosh,
    PunchHit,
    WaterShoot,
    WaterSplash,
    IceFreeze,
    FireBurst,
    FireImpact,
    WeaponPickup,
    ChestOpen,

    // Enemies & Hazards
    BatFlap,
    BatLaser,
    EnemyHit,
    EnemyDeath,
    AsteroidWhoosh,
    CheetoSplat,
    SpikeHit,
    DeathLaserCharge,
    DeathLaserImpact,
    DeathLaserFry,

    // World & Interactables
    ButtonPress,
    ButtonRelease,
    LaserDoorHum,
    LaserDoorOpen,
    StoneDoorOpen,
    ExitPortal,
    FridgeOpen,
    FridgeEat,
    CampfireCrackle,
    CampfireHeal,
    DialogBlip,
    DialogOpen,

    // Explosions & Victory
    BarrelFuse,
    Explosion,
    VictoryFanfare,
    BalloonBoing,
    BalloonPop,

    // Fire Elemental Boss
    BossRoar,
    BossFireballLaunch,
    BossFireballHit,
    GroundFireTelegraph,
    GroundFireErupt,
    BossDeathExplosion
}

/// <summary>
/// Synthesizes and caches rich, layered procedural AudioClips using AudioClip.Create + SetData.
/// Clips are lazy-cached on first use so startup overhead is near zero.
/// </summary>
public static class ProceduralSfxLibrary
{
    private const int SampleRate = 44100;
    private const float TwoPi = Mathf.PI * 2f;

    private static readonly Dictionary<SfxId, AudioClip> ClipCache = new Dictionary<SfxId, AudioClip>();

    /// <summary>
    /// Returns a cached AudioClip for the given SfxId, synthesizing it on first access.
    /// </summary>
    public static AudioClip GetClip(SfxId id)
    {
        if (ClipCache.TryGetValue(id, out AudioClip cached) && cached != null)
            return cached;

        AudioClip clip = SynthesizeClip(id);
        ClipCache[id] = clip;
        return clip;
    }

    /// <summary>
    /// Pre-generates and caches all SfxId clips. Optional; lazy caching is used by default.
    /// </summary>
    public static void PrewarmAll()
    {
        foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
        {
            GetClip(id);
        }
    }

    /// <summary>
    /// Clears cached procedural clips (useful on domain reload or cleanup).
    /// </summary>
    public static void ClearCache()
    {
        foreach (AudioClip clip in ClipCache.Values)
        {
            if (clip != null)
                UnityEngine.Object.Destroy(clip);
        }
        ClipCache.Clear();
    }

    private static AudioClip SynthesizeClip(SfxId id)
    {
        float[] samples = id switch
        {
            // Player
            SfxId.Footstep => GenFootstep(),
            SfxId.Jump => GenJump(),
            SfxId.Land => GenLand(),
            SfxId.Climb => GenClimb(),
            SfxId.Hurt => GenHurt(),
            SfxId.Death => GenDeath(),

            // Weapons & Combat
            SfxId.PunchWhoosh => GenPunchWhoosh(),
            SfxId.PunchHit => GenPunchHit(),
            SfxId.WaterShoot => GenWaterShoot(),
            SfxId.WaterSplash => GenWaterSplash(),
            SfxId.IceFreeze => GenIceFreeze(),
            SfxId.FireBurst => GenFireBurst(),
            SfxId.FireImpact => GenFireImpact(),
            SfxId.WeaponPickup => GenWeaponPickup(),
            SfxId.ChestOpen => GenChestOpen(),

            // Enemies & Hazards
            SfxId.BatFlap => GenBatFlap(),
            SfxId.BatLaser => GenBatLaser(),
            SfxId.EnemyHit => GenEnemyHit(),
            SfxId.EnemyDeath => GenEnemyDeath(),
            SfxId.AsteroidWhoosh => GenAsteroidWhoosh(),
            SfxId.CheetoSplat => GenCheetoSplat(),
            SfxId.SpikeHit => GenSpikeHit(),
            SfxId.DeathLaserCharge => GenDeathLaserCharge(),
            SfxId.DeathLaserImpact => GenDeathLaserImpact(),
            SfxId.DeathLaserFry => GenDeathLaserFry(),

            // World & Interactables
            SfxId.ButtonPress => GenButtonPress(),
            SfxId.ButtonRelease => GenButtonRelease(),
            SfxId.LaserDoorHum => GenLaserDoorHum(),
            SfxId.LaserDoorOpen => GenLaserDoorOpen(),
            SfxId.StoneDoorOpen => GenStoneDoorOpen(),
            SfxId.ExitPortal => GenExitPortal(),
            SfxId.FridgeOpen => GenFridgeOpen(),
            SfxId.FridgeEat => GenFridgeEat(),
            SfxId.CampfireCrackle => GenCampfireCrackle(),
            SfxId.CampfireHeal => GenCampfireHeal(),
            SfxId.DialogBlip => GenDialogBlip(),
            SfxId.DialogOpen => GenDialogOpen(),

            // Explosions & Victory
            SfxId.BarrelFuse => GenBarrelFuse(),
            SfxId.Explosion => GenExplosion(),
            SfxId.VictoryFanfare => GenVictoryFanfare(),
            SfxId.BalloonBoing => GenBalloonBoing(),
            SfxId.BalloonPop => GenBalloonPop(),

            // Fire Elemental Boss
            SfxId.BossRoar => GenBossRoar(),
            SfxId.BossFireballLaunch => GenBossFireballLaunch(),
            SfxId.BossFireballHit => GenBossFireballHit(),
            SfxId.GroundFireTelegraph => GenGroundFireTelegraph(),
            SfxId.GroundFireErupt => GenGroundFireErupt(),
            SfxId.BossDeathExplosion => GenBossDeathExplosion(),
            _ => GenDialogBlip()
        };

        AudioClip clip = AudioClip.Create($"SFX_{id}", samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // -------------------------------------------------------------------------
    // DSP Helpers
    // -------------------------------------------------------------------------

    private static float[] Alloc(float durationSeconds)
    {
        return new float[Mathf.Max(1, Mathf.RoundToInt(durationSeconds * SampleRate))];
    }

    private static float NextWhite(System.Random rng)
    {
        return (float)(rng.NextDouble() * 2.0 - 1.0);
    }

    private static float Sine(float phase) => Mathf.Sin(phase * TwoPi);

    private static float Triangle(float phase)
    {
        float p = phase - Mathf.Floor(phase);
        return 1f - 4f * Mathf.Abs(p - 0.5f);
    }

    private static float Saw(float phase)
    {
        float p = phase - Mathf.Floor(phase);
        return 2f * p - 1f;
    }

    private static float SoftSquare(float phase, float drive = 3f)
    {
        return (float)Math.Tanh(Mathf.Sin(phase * TwoPi) * drive);
    }

    private static float ExpDecay(float t, float rate) => Mathf.Exp(-t * rate);

    private static float Adsr(float t, float duration, float attack, float decay, float sustainLevel, float release)
    {
        if (t < 0f || t >= duration) return 0f;
        if (t < attack && attack > 0f) return t / attack;
        float relStart = Mathf.Max(attack, duration - release);
        if (t >= relStart && release > 0f)
        {
            float relT = (t - relStart) / release;
            float preLevel = GetSustainLevel(t, attack, decay, sustainLevel);
            return preLevel * Mathf.Max(0f, 1f - relT);
        }
        return GetSustainLevel(t, attack, decay, sustainLevel);
    }

    private static float GetSustainLevel(float t, float attack, float decay, float sustainLevel)
    {
        if (decay <= 0f) return sustainLevel;
        float dt = t - attack;
        if (dt >= decay) return sustainLevel;
        return Mathf.Lerp(1f, sustainLevel, dt / decay);
    }

    private static void NormalizeAndSaturate(float[] buffer, float targetPeak = 0.88f, float drive = 1.25f)
    {
        float max = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float s = (float)Math.Tanh(buffer[i] * drive);
            buffer[i] = s;
            float abs = Mathf.Abs(s);
            if (abs > max) max = abs;
        }
        if (max > 0.0001f)
        {
            float scale = targetPeak / max;
            for (int i = 0; i < buffer.Length; i++)
                buffer[i] *= scale;
        }
    }

    private static void MakeSeamlessLoop(float[] buffer, float crossfadeSeconds = 0.06f)
    {
        int fadeSamples = Mathf.Min(buffer.Length / 4, Mathf.RoundToInt(crossfadeSeconds * SampleRate));
        if (fadeSamples <= 1) return;

        for (int i = 0; i < fadeSamples; i++)
        {
            float t = (float)i / fadeSamples;
            float fadeIn = Mathf.Sin(t * Mathf.PI * 0.5f);
            float fadeOut = Mathf.Cos(t * Mathf.PI * 0.5f);
            int tailIdx = buffer.Length - fadeSamples + i;
            float blended = buffer[i] * fadeIn + buffer[tailIdx] * fadeOut;
            buffer[i] = blended;
        }
        // Trim the tail overlap into a smooth loop length by zeroing/blending?
        // Instead, blend head with tail and fade tail out into head seamlessly:
        for (int i = 0; i < fadeSamples; i++)
        {
            float t = (float)i / fadeSamples;
            int tailIdx = buffer.Length - fadeSamples + i;
            buffer[tailIdx] = Mathf.Lerp(buffer[tailIdx], buffer[i], t);
        }
    }

    private static float LowPassCoeff(float cutoffHz)
    {
        float rc = 1f / (TwoPi * Mathf.Max(20f, cutoffHz));
        float dt = 1f / SampleRate;
        return dt / (rc + dt);
    }

    // -------------------------------------------------------------------------
    // Player SFX
    // -------------------------------------------------------------------------

    private static float[] GenFootstep()
    {
        float dur = 0.09f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(101);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(950f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float freq = Mathf.Lerp(145f, 52f, t / dur);
            phase += freq / SampleRate;

            float thud = Sine(phase) * ExpDecay(t, 45f) * 0.7f;
            float n = NextWhite(rng);
            lp += lpCoeff * (n - lp);
            float scuff = lp * ExpDecay(t, 38f) * 0.65f;
            float env = Adsr(t, dur, 0.002f, 0.03f, 0.3f, 0.03f);
            buf[i] = (thud + scuff) * env;
        }
        NormalizeAndSaturate(buf, 0.72f);
        return buf;
    }

    private static float[] GenJump()
    {
        float dur = 0.19f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(102);
        float phase = 0f;
        float subPhase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1600f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = 175f * Mathf.Pow(3.1f, u);
            phase += freq / SampleRate;
            subPhase += (freq * 0.5f) / SampleRate;

            float body = (Triangle(phase) * 0.65f + Sine(subPhase) * 0.35f) * ExpDecay(t, 8f);
            lp += lpCoeff * (NextWhite(rng) - lp);
            float air = lp * ExpDecay(t, 28f) * 0.35f;
            float env = Adsr(t, dur, 0.004f, 0.06f, 0.5f, 0.06f);
            buf[i] = (body + air) * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenLand()
    {
        float dur = 0.15f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(103);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(650f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float freq = Mathf.Lerp(125f, 38f, Mathf.Pow(t / dur, 0.6f));
            phase += freq / SampleRate;

            float thump = Sine(phase) * ExpDecay(t, 26f) * 0.9f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float grit = lp * ExpDecay(t, 32f) * 0.6f;
            float env = Adsr(t, dur, 0.002f, 0.04f, 0.25f, 0.05f);
            buf[i] = (thump + grit) * env;
        }
        NormalizeAndSaturate(buf, 0.85f);
        return buf;
    }

    private static float[] GenClimb()
    {
        float dur = 0.10f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(104);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1300f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float freq = Mathf.Lerp(310f, 165f, t / dur);
            phase += freq / SampleRate;

            float tap = Triangle(phase) * ExpDecay(t, 42f) * 0.7f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float scrape = lp * ExpDecay(t, 24f) * 0.35f;
            float env = Adsr(t, dur, 0.002f, 0.03f, 0.2f, 0.03f);
            buf[i] = (tap + scrape) * env;
        }
        NormalizeAndSaturate(buf, 0.70f);
        return buf;
    }

    private static float[] GenHurt()
    {
        float dur = 0.24f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(105);
        float phase = 0f;
        float modPhase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1800f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = Mathf.Lerp(310f, 88f, Mathf.Pow(u, 0.75f));
            modPhase += 38f / SampleRate;
            float fm = Sine(modPhase) * 0.25f;
            phase += freq / SampleRate;

            float growl = (Saw(phase + fm) * 0.55f + SoftSquare(phase * 0.5f, 2.5f) * 0.45f) * ExpDecay(t, 9f);
            lp += lpCoeff * (NextWhite(rng) - lp);
            float slap = lp * ExpDecay(t, 36f) * 0.55f;
            float env = Adsr(t, dur, 0.003f, 0.06f, 0.45f, 0.08f);
            buf[i] = (growl + slap) * env;
        }
        NormalizeAndSaturate(buf, 0.88f, 1.4f);
        return buf;
    }

    private static float[] GenDeath()
    {
        float dur = 0.72f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(106);
        float phase = 0f;
        float subPhase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(900f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = 420f * Mathf.Exp(-2.3f * u);
            phase += freq / SampleRate;
            subPhase += (freq * 0.5f) / SampleRate;

            float tone = (Saw(phase) * 0.5f + Sine(subPhase) * 0.6f) * ExpDecay(t, 2.8f);
            lp += lpCoeff * (NextWhite(rng) - lp);
            float sweepNoise = lp * ExpDecay(t, 4.5f) * 0.45f;
            float env = Adsr(t, dur, 0.005f, 0.15f, 0.55f, 0.22f);
            buf[i] = (tone + sweepNoise) * env;
        }
        NormalizeAndSaturate(buf, 0.90f, 1.35f);
        return buf;
    }

    // -------------------------------------------------------------------------
    // Weapons & Combat SFX
    // -------------------------------------------------------------------------

    private static float[] GenPunchWhoosh()
    {
        float dur = 0.16f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(201);
        float phase = 0f;
        float lp = 0f;
        float hpPrev = 0f;
        float hpOut = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float arch = Mathf.Sin(u * Mathf.PI);
            float cutoff = Mathf.Lerp(350f, 1700f, arch);
            float lpCoeff = LowPassCoeff(cutoff);

            float n = NextWhite(rng);
            lp += lpCoeff * (n - lp);
            hpOut = 0.96f * (hpOut + lp - hpPrev);
            hpPrev = lp;

            phase += Mathf.Lerp(260f, 120f, u) / SampleRate;
            float airTone = Sine(phase) * 0.25f * arch;
            buf[i] = (hpOut * 1.4f + airTone) * arch;
        }
        NormalizeAndSaturate(buf, 0.78f);
        return buf;
    }

    private static float[] GenPunchHit()
    {
        float dur = 0.15f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(202);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(2200f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float freq = Mathf.Lerp(175f, 44f, Mathf.Pow(t / dur, 0.45f));
            phase += freq / SampleRate;

            float body = Sine(phase) * ExpDecay(t, 22f) * 0.95f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float crack = lp * ExpDecay(t, 55f) * 0.85f;
            float env = Adsr(t, dur, 0.001f, 0.03f, 0.2f, 0.05f);
            buf[i] = (body + crack) * env;
        }
        NormalizeAndSaturate(buf, 0.90f, 1.5f);
        return buf;
    }

    private static float[] GenWaterShoot()
    {
        float dur = 0.20f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(203);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = Mathf.Lerp(320f, 780f, Mathf.Sin(u * Mathf.PI * 0.85f));
            phase += freq / SampleRate;

            float bubble = Sine(phase) * ExpDecay(t, 12f) * 0.45f;
            float lpCoeff = LowPassCoeff(Mathf.Lerp(2600f, 900f, u));
            lp += lpCoeff * (NextWhite(rng) - lp);
            float spray = lp * ExpDecay(t, 14f) * 0.75f;
            float env = Adsr(t, dur, 0.004f, 0.05f, 0.4f, 0.07f);
            buf[i] = (bubble + spray) * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenWaterSplash()
    {
        float dur = 0.28f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(204);
        float lp = 0f;
        float p1 = 0f, p2 = 0f, p3 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float lpCoeff = LowPassCoeff(Mathf.Lerp(3400f, 800f, u));
            lp += lpCoeff * (NextWhite(rng) - lp);
            float splash = lp * ExpDecay(t, 10f) * 0.8f;

            p1 += Mathf.Lerp(450f, 920f, u) / SampleRate;
            p2 += Mathf.Lerp(780f, 520f, u) / SampleRate;
            p3 += Mathf.Lerp(1100f, 1550f, u) / SampleRate;
            float drops = (Sine(p1) * ExpDecay(t, 18f) + Sine(p2) * ExpDecay(Mathf.Max(0f, t - 0.03f), 20f) + Sine(p3) * ExpDecay(Mathf.Max(0f, t - 0.06f), 22f)) * 0.22f;

            float env = Adsr(t, dur, 0.003f, 0.06f, 0.45f, 0.10f);
            buf[i] = (splash + drops) * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenIceFreeze()
    {
        float dur = 0.42f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(205);
        float p1 = 0f, p2 = 0f, p3 = 0f;
        float hpPrev = 0f, hpOut = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            p1 += 1760f / SampleRate;
            p2 += 2637f / SampleRate;
            p3 += 3520f / SampleRate;

            float shimmer = (Sine(p1) * 0.45f + Sine(p2) * 0.35f + Sine(p3) * 0.25f) * ExpDecay(t, 6.5f);
            float n = NextWhite(rng);
            hpOut = 0.88f * (hpOut + n - hpPrev);
            hpPrev = n;
            float crackle = hpOut * (rng.NextDouble() < 0.18 ? 1.2f : 0.35f) * ExpDecay(t, 9f) * 0.45f;

            float env = Adsr(t, dur, 0.004f, 0.10f, 0.4f, 0.14f);
            buf[i] = (shimmer + crackle) * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenFireBurst()
    {
        float dur = 0.32f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(206);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float cutoff = Mathf.Lerp(320f, 1400f, Mathf.Sin(u * Mathf.PI * 0.7f));
            float lpCoeff = LowPassCoeff(cutoff);
            lp += lpCoeff * (NextWhite(rng) - lp);

            phase += Mathf.Lerp(140f, 75f, u) / SampleRate;
            float roar = (lp * 1.3f + Saw(phase) * 0.28f) * ExpDecay(t, 5.5f);
            float env = Adsr(t, dur, 0.01f, 0.08f, 0.5f, 0.12f);
            buf[i] = roar * env;
        }
        NormalizeAndSaturate(buf, 0.86f, 1.4f);
        return buf;
    }

    private static float[] GenFireImpact()
    {
        float dur = 0.25f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(207);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1600f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            phase += Mathf.Lerp(150f, 45f, t / dur) / SampleRate;
            float thump = Sine(phase) * ExpDecay(t, 16f) * 0.75f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float sizzle = lp * ExpDecay(t, 11f) * 0.7f;
            float env = Adsr(t, dur, 0.002f, 0.05f, 0.35f, 0.09f);
            buf[i] = (thump + sizzle) * env;
        }
        NormalizeAndSaturate(buf, 0.86f, 1.35f);
        return buf;
    }

    private static float[] GenWeaponPickup()
    {
        float dur = 0.38f;
        float[] buf = Alloc(dur);
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5 E5 G5 C6
        float stepDur = 0.07f;
        float p1 = 0f, p2 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / stepDur));
            float localT = t - idx * stepDur;
            float freq = notes[idx];
            p1 += freq / SampleRate;
            p2 += (freq * 2f) / SampleRate;

            float tone = (Triangle(p1) * 0.7f + Sine(p2) * 0.3f) * ExpDecay(localT, 7f);
            float env = Adsr(t, dur, 0.004f, 0.08f, 0.6f, 0.12f);
            buf[i] = tone * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenChestOpen()
    {
        float dur = 0.52f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(209);
        float creakPhase = 0f;
        float chord1 = 0f, chord2 = 0f, chord3 = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1200f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            // Latch click at 0.0s
            lp += lpCoeff * (NextWhite(rng) - lp);
            float latch = lp * ExpDecay(t, 70f) * 0.7f;

            // Creak 0.03 - 0.25s
            creakPhase += Mathf.Lerp(190f, 340f, Mathf.Clamp01(t / 0.25f)) / SampleRate;
            float creak = Saw(creakPhase) * (t < 0.25f ? ExpDecay(t, 10f) : 0f) * 0.25f;

            // Shimmer chord from 0.14s
            float st = Mathf.Max(0f, t - 0.14f);
            chord1 += 523.25f / SampleRate;
            chord2 += 659.25f / SampleRate;
            chord3 += 783.99f / SampleRate;
            float shimmer = t >= 0.14f
                ? (Sine(chord1) + Triangle(chord2) * 0.7f + Sine(chord3) * 0.6f) * ExpDecay(st, 5f) * 0.35f
                : 0f;

            float env = Adsr(t, dur, 0.002f, 0.10f, 0.55f, 0.16f);
            buf[i] = (latch + creak + shimmer) * env;
        }
        NormalizeAndSaturate(buf, 0.85f);
        return buf;
    }

    // -------------------------------------------------------------------------
    // Enemies & Hazards SFX
    // -------------------------------------------------------------------------

    private static float[] GenBatFlap()
    {
        float dur = 0.14f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(301);
        float lp = 0f;
        float lpCoeff = LowPassCoeff(520f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float pulse = Mathf.Sin(u * Mathf.PI);
            lp += lpCoeff * (NextWhite(rng) - lp);
            buf[i] = lp * pulse * 1.4f;
        }
        NormalizeAndSaturate(buf, 0.65f);
        return buf;
    }

    private static float[] GenBatLaser()
    {
        float dur = 0.22f;
        float[] buf = Alloc(dur);
        float phase = 0f;
        float modPhase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = 1450f * Mathf.Exp(-2.1f * u);
            modPhase += 65f / SampleRate;
            phase += freq / SampleRate;

            float zap = (Saw(phase + Sine(modPhase) * 0.08f) * 0.55f + Sine(phase) * 0.45f) * ExpDecay(t, 9f);
            float env = Adsr(t, dur, 0.002f, 0.04f, 0.45f, 0.06f);
            buf[i] = zap * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenEnemyHit()
    {
        float dur = 0.15f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(303);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1900f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            phase += Mathf.Lerp(260f, 75f, t / dur) / SampleRate;
            float punch = Triangle(phase) * ExpDecay(t, 24f) * 0.8f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float crunch = lp * ExpDecay(t, 45f) * 0.6f;
            float env = Adsr(t, dur, 0.001f, 0.03f, 0.25f, 0.05f);
            buf[i] = (punch + crunch) * env;
        }
        NormalizeAndSaturate(buf, 0.85f, 1.4f);
        return buf;
    }

    private static float[] GenEnemyDeath()
    {
        float dur = 0.38f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(304);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1200f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = 520f * Mathf.Exp(-2.2f * u);
            phase += freq / SampleRate;
            float warble = (Saw(phase) * 0.5f + Sine(phase * 0.5f) * 0.5f) * ExpDecay(t, 5.5f);
            lp += lpCoeff * (NextWhite(rng) - lp);
            float poof = lp * ExpDecay(t, 12f) * 0.55f;
            float env = Adsr(t, dur, 0.003f, 0.08f, 0.4f, 0.12f);
            buf[i] = (warble + poof) * env;
        }
        NormalizeAndSaturate(buf, 0.86f);
        return buf;
    }

    private static float[] GenAsteroidWhoosh()
    {
        float dur = 0.45f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(305);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float swell = Mathf.Sin(u * Mathf.PI);
            float lpCoeff = LowPassCoeff(Mathf.Lerp(180f, 650f, swell));
            lp += lpCoeff * (NextWhite(rng) - lp);
            phase += Mathf.Lerp(95f, 48f, u) / SampleRate;
            buf[i] = (lp * 1.4f + Sine(phase) * 0.4f) * swell;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenCheetoSplat()
    {
        float dur = 0.16f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(306);
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = Mathf.Lerp(620f, 165f, Mathf.Pow(u, 0.6f));
            phase += freq / SampleRate;
            float squish = Sine(phase) * ExpDecay(t, 18f) * 0.6f;

            float lpCoeff = LowPassCoeff(Mathf.Lerp(1800f, 450f, u));
            lp += lpCoeff * (NextWhite(rng) - lp);
            float wet = lp * ExpDecay(t, 24f) * 0.7f;
            float env = Adsr(t, dur, 0.002f, 0.04f, 0.25f, 0.05f);
            buf[i] = (squish + wet) * env;
        }
        NormalizeAndSaturate(buf, 0.78f);
        return buf;
    }

    private static float[] GenSpikeHit()
    {
        float dur = 0.18f;
        float[] buf = Alloc(dur);
        float p1 = 0f, p2 = 0f, p3 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            p1 += 1180f / SampleRate;
            p2 += 1740f / SampleRate;
            p3 += Mathf.Lerp(140f, 50f, t / dur) / SampleRate;

            float metal = (Sine(p1) * 0.5f + Sine(p2) * 0.4f) * ExpDecay(t, 28f);
            float thud = Sine(p3) * ExpDecay(t, 30f) * 0.65f;
            float env = Adsr(t, dur, 0.001f, 0.03f, 0.2f, 0.05f);
            buf[i] = (metal + thud) * env;
        }
        NormalizeAndSaturate(buf, 0.85f);
        return buf;
    }

    private static float[] GenDeathLaserCharge()
    {
        float dur = 0.65f;
        float[] buf = Alloc(dur);
        float phase = 0f;
        float lfoPhase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            float freq = 110f * Mathf.Pow(8f, u);
            phase += freq / SampleRate;
            lfoPhase += Mathf.Lerp(8f, 28f, u) / SampleRate;
            float lfo = 0.65f + 0.35f * Sine(lfoPhase);

            float wave = (Saw(phase) * 0.55f + Sine(phase * 2f) * 0.35f) * lfo;
            float env = Adsr(t, dur, 0.04f, 0.10f, 0.85f, 0.06f);
            buf[i] = wave * env * (0.35f + 0.65f * u);
        }
        NormalizeAndSaturate(buf, 0.85f);
        return buf;
    }

    private static float[] GenDeathLaserImpact()
    {
        float dur = 0.35f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(309);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(2800f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            phase += Mathf.Lerp(180f, 36f, Mathf.Pow(u, 0.45f)) / SampleRate;
            float sub = Sine(phase) * ExpDecay(t, 8f) * 0.9f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float zap = (lp * 0.7f + SoftSquare(phase * 3f, 2f) * 0.35f) * ExpDecay(t, 12f);
            float env = Adsr(t, dur, 0.002f, 0.06f, 0.45f, 0.12f);
            buf[i] = (sub + zap) * env;
        }
        NormalizeAndSaturate(buf, 0.92f, 1.5f);
        return buf;
    }

    private static float[] GenDeathLaserFry()
    {
        float dur = 0.22f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(310);
        float buzzPhase = 0f;
        float hpPrev = 0f, hpOut = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            buzzPhase += 120f / SampleRate;
            float buzz = Saw(buzzPhase) * 0.35f;
            float n = NextWhite(rng);
            hpOut = 0.86f * (hpOut + n - hpPrev);
            hpPrev = n;
            float arc = hpOut * (rng.NextDouble() < 0.25 ? 1.4f : 0.4f) * 0.7f;
            float env = Adsr(t, dur, 0.003f, 0.05f, 0.5f, 0.07f);
            buf[i] = (buzz + arc) * env;
        }
        NormalizeAndSaturate(buf, 0.85f, 1.4f);
        return buf;
    }

    // -------------------------------------------------------------------------
    // World & Interactables SFX
    // -------------------------------------------------------------------------

    private static float[] GenButtonPress()
    {
        float dur = 0.10f;
        float[] buf = Alloc(dur);
        float p1 = 0f, p2 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            p1 += Mathf.Lerp(820f, 320f, t / dur) / SampleRate;
            p2 += 155f / SampleRate;
            float click = Sine(p1) * ExpDecay(t, 55f) * 0.6f + Triangle(p2) * ExpDecay(t, 35f) * 0.6f;
            float env = Adsr(t, dur, 0.001f, 0.02f, 0.2f, 0.03f);
            buf[i] = click * env;
        }
        NormalizeAndSaturate(buf, 0.78f);
        return buf;
    }

    private static float[] GenButtonRelease()
    {
        float dur = 0.09f;
        float[] buf = Alloc(dur);
        float p1 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            p1 += Mathf.Lerp(340f, 640f, t / dur) / SampleRate;
            float click = Triangle(p1) * ExpDecay(t, 45f);
            float env = Adsr(t, dur, 0.001f, 0.02f, 0.2f, 0.03f);
            buf[i] = click * env;
        }
        NormalizeAndSaturate(buf, 0.70f);
        return buf;
    }

    private static float[] GenLaserDoorHum()
    {
        float dur = 1.00f;
        float[] buf = Alloc(dur);
        float p1 = 0f, p2 = 0f, p3 = 0f, lfo = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            p1 += 60f / SampleRate;
            p2 += 120f / SampleRate;
            p3 += 180.5f / SampleRate;
            lfo += 3f / SampleRate;

            float mod = 0.85f + 0.15f * Sine(lfo);
            buf[i] = (Sine(p1) * 0.55f + Sine(p2) * 0.30f + Saw(p3) * 0.12f) * mod;
        }
        MakeSeamlessLoop(buf, 0.05f);
        NormalizeAndSaturate(buf, 0.55f);
        return buf;
    }

    private static float[] GenLaserDoorOpen()
    {
        float dur = 0.40f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(404);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1800f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            phase += Mathf.Lerp(540f, 70f, Mathf.Pow(u, 0.65f)) / SampleRate;
            float down = (Saw(phase) * 0.45f + Sine(phase) * 0.55f) * ExpDecay(t, 6f);
            lp += lpCoeff * (NextWhite(rng) - lp);
            float hiss = lp * ExpDecay(t, 10f) * 0.45f;
            float env = Adsr(t, dur, 0.005f, 0.08f, 0.45f, 0.12f);
            buf[i] = (down + hiss) * env;
        }
        NormalizeAndSaturate(buf, 0.82f);
        return buf;
    }

    private static float[] GenStoneDoorOpen()
    {
        float dur = 0.65f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(405);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(320f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            lp += lpCoeff * (NextWhite(rng) - lp);
            phase += 62f / SampleRate;
            float grind = (lp * 1.5f + Triangle(phase) * 0.35f);
            float env = Adsr(t, dur, 0.04f, 0.12f, 0.7f, 0.18f);
            buf[i] = grind * env;
        }
        NormalizeAndSaturate(buf, 0.84f, 1.3f);
        return buf;
    }

    private static float[] GenExitPortal()
    {
        float dur = 1.20f;
        float[] buf = Alloc(dur);
        float p1 = 0f, p2 = 0f, p3 = 0f, p4 = 0f, lfo = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            p1 += 220f / SampleRate;
            p2 += 330f / SampleRate;
            p3 += 440.5f / SampleRate;
            p4 += 554.37f / SampleRate;
            lfo += 1.6667f / SampleRate;

            float shimmer = 0.75f + 0.25f * Sine(lfo);
            buf[i] = (Sine(p1) * 0.4f + Sine(p2) * 0.3f + Sine(p3) * 0.2f + Sine(p4) * 0.15f) * shimmer;
        }
        MakeSeamlessLoop(buf, 0.08f);
        NormalizeAndSaturate(buf, 0.55f);
        return buf;
    }

    private static float[] GenFridgeOpen()
    {
        float dur = 0.28f;
        float[] buf = Alloc(dur);
        float phase = 0f;
        float humPhase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            phase += Mathf.Lerp(180f, 420f, Mathf.Clamp01(t / 0.12f)) / SampleRate;
            humPhase += 110f / SampleRate;
            float pop = Sine(phase) * ExpDecay(t, 24f) * 0.65f;
            float hum = Sine(humPhase) * 0.25f;
            float env = Adsr(t, dur, 0.004f, 0.06f, 0.5f, 0.10f);
            buf[i] = (pop + hum) * env;
        }
        NormalizeAndSaturate(buf, 0.76f);
        return buf;
    }

    private static float[] GenFridgeEat()
    {
        float dur = 0.26f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(408);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(1600f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float bite1 = ExpDecay(t, 45f);
            float bite2 = t >= 0.11f ? ExpDecay(t - 0.11f, 45f) : 0f;
            float crunch = lp * (bite1 + bite2) * 0.85f;

            phase += Mathf.Lerp(420f, 680f, t / dur) / SampleRate;
            float blip = t >= 0.16f ? Sine(phase) * ExpDecay(t - 0.16f, 20f) * 0.45f : 0f;
            buf[i] = crunch + blip;
        }
        NormalizeAndSaturate(buf, 0.80f);
        return buf;
    }

    private static float[] GenCampfireCrackle()
    {
        float dur = 1.20f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(409);
        float lp = 0f;
        float lpCoeff = LowPassCoeff(380f);
        float popEnv = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float n = NextWhite(rng);
            lp += lpCoeff * (n - lp);
            if (rng.NextDouble() < 0.0025)
                popEnv = 1f;
            popEnv *= 0.992f;
            float crackle = n * popEnv * 0.9f;
            buf[i] = lp * 0.8f + crackle;
        }
        MakeSeamlessLoop(buf, 0.08f);
        NormalizeAndSaturate(buf, 0.62f);
        return buf;
    }

    private static float[] GenCampfireHeal()
    {
        float dur = 0.55f;
        float[] buf = Alloc(dur);
        float[] notes = { 440f, 554.37f, 659.25f, 880f }; // A4 C#5 E5 A5
        float step = 0.09f;
        float p1 = 0f, p2 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / step));
            float localT = t - idx * step;
            float freq = notes[idx];
            p1 += freq / SampleRate;
            p2 += (freq * 1.5f) / SampleRate;

            float chime = (Sine(p1) * 0.75f + Triangle(p2) * 0.25f) * ExpDecay(localT, 5.5f);
            float env = Adsr(t, dur, 0.008f, 0.12f, 0.55f, 0.18f);
            buf[i] = chime * env;
        }
        NormalizeAndSaturate(buf, 0.75f);
        return buf;
    }

    private static float[] GenDialogBlip()
    {
        float dur = 0.055f;
        float[] buf = Alloc(dur);
        float phase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            phase += Mathf.Lerp(470f, 540f, t / dur) / SampleRate;
            float env = Adsr(t, dur, 0.005f, 0.015f, 0.5f, 0.02f);
            buf[i] = (Triangle(phase) * 0.7f + Sine(phase * 2f) * 0.2f) * env;
        }
        NormalizeAndSaturate(buf, 0.60f);
        return buf;
    }

    private static float[] GenDialogOpen()
    {
        float dur = 0.18f;
        float[] buf = Alloc(dur);
        float phase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float freq = t < 0.075f ? 523.25f : 783.99f;
            phase += freq / SampleRate;
            float env = Adsr(t, dur, 0.004f, 0.04f, 0.55f, 0.06f);
            buf[i] = (Triangle(phase) * 0.75f + Sine(phase * 2f) * 0.2f) * env;
        }
        NormalizeAndSaturate(buf, 0.72f);
        return buf;
    }

    // -------------------------------------------------------------------------
    // Explosions & Victory SFX
    // -------------------------------------------------------------------------

    private static float[] GenBarrelFuse()
    {
        float dur = 0.80f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(501);
        float hpPrev = 0f, hpOut = 0f;
        float spark = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float n = NextWhite(rng);
            hpOut = 0.82f * (hpOut + n - hpPrev);
            hpPrev = n;
            if (rng.NextDouble() < 0.004) spark = 1f;
            spark *= 0.99f;
            buf[i] = hpOut * (0.45f + 0.75f * spark);
        }
        MakeSeamlessLoop(buf, 0.06f);
        NormalizeAndSaturate(buf, 0.65f);
        return buf;
    }

    private static float[] GenExplosion()
    {
        float dur = 0.85f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(502);
        float subPhase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            subPhase += Mathf.Lerp(115f, 26f, Mathf.Pow(u, 0.35f)) / SampleRate;
            float boom = Sine(subPhase) * ExpDecay(t, 5.5f) * 1.1f;

            float lpCoeff = LowPassCoeff(Mathf.Lerp(2600f, 220f, Mathf.Pow(u, 0.5f)));
            lp += lpCoeff * (NextWhite(rng) - lp);
            float roar = lp * ExpDecay(t, 4.2f) * 1.25f;

            float env = Adsr(t, dur, 0.002f, 0.12f, 0.45f, 0.25f);
            buf[i] = (boom + roar) * env;
        }
        NormalizeAndSaturate(buf, 0.94f, 1.6f);
        return buf;
    }

    private static float[] GenVictoryFanfare()
    {
        float dur = 1.40f;
        float[] buf = Alloc(dur);
        // C5 (0.0), E5 (0.14), G5 (0.28), C6 (0.42 -> end)
        float p1 = 0f, p2 = 0f, p3 = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float leadFreq;
            float localT;
            if (t < 0.14f) { leadFreq = 523.25f; localT = t; }
            else if (t < 0.28f) { leadFreq = 659.25f; localT = t - 0.14f; }
            else if (t < 0.42f) { leadFreq = 783.99f; localT = t - 0.28f; }
            else { leadFreq = 1046.50f; localT = t - 0.42f; }

            p1 += leadFreq / SampleRate;
            float lead = (Saw(p1) * 0.45f + Triangle(p1) * 0.55f) * ExpDecay(localT, t < 0.42f ? 7f : 2.2f);

            float chord = 0f;
            if (t >= 0.42f)
            {
                p2 += 523.25f / SampleRate;
                p3 += 783.99f / SampleRate;
                chord = (Triangle(p2) * 0.4f + Triangle(p3) * 0.35f) * ExpDecay(localT, 2.0f);
            }

            float env = Adsr(t, dur, 0.008f, 0.15f, 0.75f, 0.35f);
            buf[i] = (lead + chord) * env;
        }
        NormalizeAndSaturate(buf, 0.86f);
        return buf;
    }

    private static float[] GenBalloonBoing()
    {
        float dur = 0.22f;
        float[] buf = Alloc(dur);
        float phase = 0f;
        float vibPhase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;
            vibPhase += 22f / SampleRate;
            float baseFreq = Mathf.Lerp(210f, 390f, Mathf.Sin(u * Mathf.PI * 0.65f));
            float freq = baseFreq + Sine(vibPhase) * 65f * ExpDecay(t, 6f);
            phase += freq / SampleRate;

            float env = Adsr(t, dur, 0.004f, 0.05f, 0.45f, 0.08f);
            buf[i] = (Sine(phase) * 0.75f + Triangle(phase * 2f) * 0.25f) * env;
        }
        NormalizeAndSaturate(buf, 0.78f);
        return buf;
    }

    private static float[] GenBalloonPop()
    {
        float dur = 0.10f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(505);
        float phase = 0f;
        float lp = 0f;
        float lpCoeff = LowPassCoeff(3200f);

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            phase += Mathf.Lerp(420f, 110f, t / dur) / SampleRate;
            float snap = Sine(phase) * ExpDecay(t, 65f) * 0.85f;
            lp += lpCoeff * (NextWhite(rng) - lp);
            float burst = lp * ExpDecay(t, 55f) * 0.85f;
            buf[i] = snap + burst;
        }
        NormalizeAndSaturate(buf, 0.86f, 1.5f);
        return buf;
    }

    // -------------------------------------------------------------------------
    // Fire Elemental Boss SFX
    // -------------------------------------------------------------------------

    private static float[] GenBossRoar()
    {
        float dur = 1.05f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(601);
        float subPhase = 0f;
        float growlPhase = 0f;
        float modPhase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;

            modPhase += Mathf.Lerp(32f, 18f, u) / SampleRate;
            float fm = Sine(modPhase) * 28f;

            subPhase += Mathf.Lerp(95f, 46f, Mathf.Pow(u, 0.7f)) / SampleRate;
            growlPhase += (Mathf.Lerp(118f, 64f, u) + fm) / SampleRate;

            float sub = Sine(subPhase) * 0.65f;
            float growl = (Saw(growlPhase) * 0.45f + SoftSquare(growlPhase * 0.5f, 2.2f) * 0.35f);

            float fireCutoff = Mathf.Lerp(420f, 1750f, Mathf.Sin(u * Mathf.PI * 0.85f));
            lp += LowPassCoeff(fireCutoff) * (NextWhite(rng) - lp);
            float fireNoise = lp * 1.15f;

            float crackle = rng.NextDouble() < 0.004 ? NextWhite(rng) * 0.45f : 0f;
            float env = Adsr(t, dur, 0.04f, 0.22f, 0.68f, 0.35f);
            buf[i] = (sub + growl * 0.6f + fireNoise + crackle) * env;
        }
        NormalizeAndSaturate(buf, 0.90f, 1.45f);
        return buf;
    }

    private static float[] GenBossFireballLaunch()
    {
        float dur = 0.36f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(602);
        float punchPhase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;

            punchPhase += Mathf.Lerp(230f, 54f, Mathf.Pow(u, 0.45f)) / SampleRate;
            float thump = Sine(punchPhase) * ExpDecay(t, 12f) * 0.85f;

            float cutoff = Mathf.Lerp(400f, 2200f, Mathf.Sin(Mathf.Min(1f, u * 1.3f) * Mathf.PI * 0.7f));
            lp += LowPassCoeff(cutoff) * (NextWhite(rng) - lp);
            float whoosh = lp * ExpDecay(t, 5.2f) * 1.15f;

            float env = Adsr(t, dur, 0.004f, 0.08f, 0.42f, 0.12f);
            buf[i] = (thump + whoosh) * env;
        }
        NormalizeAndSaturate(buf, 0.88f, 1.4f);
        return buf;
    }

    private static float[] GenBossFireballHit()
    {
        float dur = 0.48f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(603);
        float subPhase = 0f;
        float midPhase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;

            subPhase += Mathf.Lerp(148f, 32f, Mathf.Pow(u, 0.4f)) / SampleRate;
            midPhase += Mathf.Lerp(290f, 75f, u) / SampleRate;
            float punch = (Sine(subPhase) * 0.95f + Triangle(midPhase) * 0.35f) * ExpDecay(t, 10.5f);

            float cutoff = Mathf.Lerp(2800f, 380f, Mathf.Pow(u, 0.6f));
            lp += LowPassCoeff(cutoff) * (NextWhite(rng) - lp);
            float blast = lp * ExpDecay(t, 6.2f) * 1.2f;

            float sizzle = NextWhite(rng) * ExpDecay(t, 14f) * 0.3f;
            float env = Adsr(t, dur, 0.002f, 0.08f, 0.38f, 0.16f);
            buf[i] = (punch + blast + sizzle) * env;
        }
        NormalizeAndSaturate(buf, 0.90f, 1.55f);
        return buf;
    }

    private static float[] GenGroundFireTelegraph()
    {
        float dur = 0.85f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(604);
        float tonePhase = 0f;
        float subPhase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;

            float pulse = 0.65f + 0.35f * Sine(t * Mathf.Lerp(5f, 16f, u));
            subPhase += Mathf.Lerp(62f, 128f, u * u) / SampleRate;
            tonePhase += Mathf.Lerp(220f, 440f, u) / SampleRate;

            float omen = (Sine(subPhase) * 0.55f + Triangle(tonePhase) * 0.25f) * pulse;

            float cutoff = Mathf.Lerp(260f, 1950f, u * u);
            lp += LowPassCoeff(cutoff) * (NextWhite(rng) - lp);
            float hiss = lp * (0.35f + 0.65f * u);

            float env = Adsr(t, dur, 0.05f, 0.15f, 0.85f, 0.10f);
            buf[i] = (omen + hiss) * env;
        }
        NormalizeAndSaturate(buf, 0.82f, 1.3f);
        return buf;
    }

    private static float[] GenGroundFireErupt()
    {
        float dur = 0.62f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(605);
        float subPhase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;

            subPhase += Mathf.Lerp(135f, 38f, Mathf.Pow(u, 0.42f)) / SampleRate;
            float thump = Sine(subPhase) * ExpDecay(t, 8f) * 1.0f;

            float cutoff = Mathf.Lerp(450f, 3000f, Mathf.Sin(Mathf.Min(1f, u * 1.4f) * Mathf.PI * 0.65f));
            lp += LowPassCoeff(cutoff) * (NextWhite(rng) - lp);
            float pillar = lp * ExpDecay(t, 3.8f) * 1.3f;

            float crackle = rng.NextDouble() < 0.008 ? NextWhite(rng) * ExpDecay(t, 4f) * 0.7f : 0f;
            float env = Adsr(t, dur, 0.004f, 0.10f, 0.55f, 0.20f);
            buf[i] = (thump + pillar + crackle) * env;
        }
        NormalizeAndSaturate(buf, 0.92f, 1.55f);
        return buf;
    }

    private static float[] GenBossDeathExplosion()
    {
        float dur = 1.75f;
        float[] buf = Alloc(dur);
        var rng = new System.Random(606);
        float subPhase = 0f;
        float blast2Phase = 0f;
        float lp = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / SampleRate;
            float u = t / dur;

            // Primary detonation boom
            subPhase += Mathf.Lerp(125f, 24f, Mathf.Pow(u, 0.35f)) / SampleRate;
            float boom1 = Sine(subPhase) * ExpDecay(t, 3.8f) * 1.15f;

            // Secondary blast wave at t = 0.22s
            float boom2 = 0f;
            if (t >= 0.22f)
            {
                float t2 = t - 0.22f;
                blast2Phase += Mathf.Lerp(150f, 28f, Mathf.Min(1f, t2 / 0.8f)) / SampleRate;
                boom2 = (Sine(blast2Phase) + Saw(blast2Phase * 0.5f) * 0.25f) * ExpDecay(t2, 3.2f) * 0.95f;
            }

            float cutoff = Mathf.Lerp(3200f, 240f, Mathf.Pow(u, 0.45f));
            lp += LowPassCoeff(cutoff) * (NextWhite(rng) - lp);
            float inferno = lp * ExpDecay(t, 2.4f) * 1.35f;

            float debris = rng.NextDouble() < 0.006 ? NextWhite(rng) * ExpDecay(t, 2.2f) * 0.65f : 0f;
            float env = Adsr(t, dur, 0.003f, 0.25f, 0.50f, 0.45f);
            buf[i] = (boom1 + boom2 + inferno + debris) * env;
        }
        NormalizeAndSaturate(buf, 0.95f, 1.65f);
        return buf;
    }
}
