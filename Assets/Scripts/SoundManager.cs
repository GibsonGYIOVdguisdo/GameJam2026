using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central procedural audio manager. Auto-initializes before the first scene loads,
/// persists across scenes via DontDestroyOnLoad, and requires zero Inspector setup.
/// </summary>
public class SoundManager : MonoBehaviour
{
    private const int OneShotPoolSize = 24;
    private const int InitialLoopPoolSize = 12;

    private struct SfxSpec
    {
        public float BaseVolume;
        public float VolumeJitter;
        public float PitchJitter;
        public float Cooldown;
        public int MaxConcurrent;

        public SfxSpec(float baseVolume, float volumeJitter, float pitchJitter, float cooldown, int maxConcurrent = 4)
        {
            BaseVolume = baseVolume;
            VolumeJitter = volumeJitter;
            PitchJitter = pitchJitter;
            Cooldown = cooldown;
            MaxConcurrent = maxConcurrent;
        }
    }

    private sealed class OneShotVoice
    {
        public AudioSource Source;
        public SfxId Id;
        public float StartTime;
        public float EndTime;
        public float RequestedVolume;
        public bool Active;
    }

    private sealed class LoopVoice
    {
        public int Handle;
        public AudioSource Source;
        public SfxId Id;
        public float BaseVolume;
        public bool Active;
    }

    private static SoundManager instance;
    private static bool isQuitting;
    private static float masterVolume = 1f;
    private static bool muted;

    private readonly List<OneShotVoice> oneShotPool = new List<OneShotVoice>(OneShotPoolSize);
    private readonly List<LoopVoice> loopPool = new List<LoopVoice>(InitialLoopPoolSize);
    private readonly Dictionary<SfxId, float> lastPlayTime = new Dictionary<SfxId, float>();
    private readonly Dictionary<SfxId, SfxSpec> specs = new Dictionary<SfxId, SfxSpec>();

    private int nextLoopHandle = 1;

    /// <summary>
    /// Singleton instance (auto-created if accessed before initialization).
    /// </summary>
    public static SoundManager Instance
    {
        get
        {
            if (isQuitting) return null;
            if (instance == null)
                EnsureInitialized();
            return instance;
        }
    }

    /// <summary>
    /// Global master volume multiplier (0 to 1).
    /// </summary>
    public static float MasterVolume
    {
        get => masterVolume;
        set
        {
            masterVolume = Mathf.Clamp01(value);
            if (instance != null)
                instance.RefreshActiveVolumes();
        }
    }

    /// <summary>
    /// Global mute toggle.
    /// </summary>
    public static bool Muted
    {
        get => muted;
        set
        {
            muted = value;
            if (instance != null)
                instance.RefreshActiveVolumes();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        isQuitting = false;
        EnsureInitialized();
    }

    private static void EnsureInitialized()
    {
        if (isQuitting || instance != null) return;

        var go = new GameObject("SoundManager");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SoundManager>();
        instance.Initialize();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        if (oneShotPool.Count == 0)
            Initialize();
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            ProceduralSfxLibrary.ClearCache();
        }
    }

    private void Initialize()
    {
        BuildSpecs();

        for (int i = 0; i < OneShotPoolSize; i++)
        {
            oneShotPool.Add(new OneShotVoice
            {
                Source = CreatePooledSource($"OneShot_{i}", false),
                Active = false
            });
        }

        for (int i = 0; i < InitialLoopPoolSize; i++)
        {
            loopPool.Add(new LoopVoice
            {
                Source = CreatePooledSource($"Loop_{i}", true),
                Active = false
            });
        }
    }

    private AudioSource CreatePooledSource(string childName, bool loop)
    {
        var child = new GameObject(childName);
        child.transform.SetParent(transform, false);
        var src = child.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.dopplerLevel = 0f;
        return src;
    }

    private void BuildSpecs()
    {
        specs.Clear();

        // Player
        specs[SfxId.Footstep] = new SfxSpec(0.32f, 0.06f, 0.10f, 0.07f, 2);
        specs[SfxId.Jump] = new SfxSpec(0.55f, 0.04f, 0.06f, 0.06f, 2);
        specs[SfxId.Land] = new SfxSpec(0.55f, 0.05f, 0.08f, 0.06f, 2);
        specs[SfxId.Climb] = new SfxSpec(0.35f, 0.05f, 0.08f, 0.10f, 2);
        specs[SfxId.Hurt] = new SfxSpec(0.75f, 0.04f, 0.06f, 0.10f, 2);
        specs[SfxId.Death] = new SfxSpec(0.85f, 0.00f, 0.03f, 0.25f, 1);

        // Weapons & Combat
        specs[SfxId.PunchWhoosh] = new SfxSpec(0.50f, 0.05f, 0.08f, 0.06f, 3);
        specs[SfxId.PunchHit] = new SfxSpec(0.75f, 0.05f, 0.08f, 0.05f, 3);
        specs[SfxId.WaterShoot] = new SfxSpec(0.55f, 0.05f, 0.08f, 0.05f, 3);
        specs[SfxId.WaterSplash] = new SfxSpec(0.55f, 0.06f, 0.10f, 0.05f, 3);
        specs[SfxId.IceFreeze] = new SfxSpec(0.65f, 0.04f, 0.06f, 0.08f, 2);
        specs[SfxId.FireBurst] = new SfxSpec(0.65f, 0.05f, 0.07f, 0.06f, 3);
        specs[SfxId.FireImpact] = new SfxSpec(0.65f, 0.05f, 0.08f, 0.06f, 3);
        specs[SfxId.WeaponPickup] = new SfxSpec(0.75f, 0.00f, 0.02f, 0.15f, 2);
        specs[SfxId.ChestOpen] = new SfxSpec(0.75f, 0.00f, 0.02f, 0.15f, 2);

        // Enemies & Hazards
        specs[SfxId.BatFlap] = new SfxSpec(0.32f, 0.06f, 0.10f, 0.10f, 3);
        specs[SfxId.BatLaser] = new SfxSpec(0.55f, 0.04f, 0.07f, 0.06f, 4);
        specs[SfxId.EnemyHit] = new SfxSpec(0.65f, 0.05f, 0.08f, 0.05f, 4);
        specs[SfxId.EnemyDeath] = new SfxSpec(0.75f, 0.04f, 0.06f, 0.06f, 3);
        specs[SfxId.AsteroidWhoosh] = new SfxSpec(0.55f, 0.06f, 0.10f, 0.12f, 3);
        specs[SfxId.CheetoSplat] = new SfxSpec(0.45f, 0.08f, 0.12f, 0.05f, 3);
        specs[SfxId.SpikeHit] = new SfxSpec(0.70f, 0.04f, 0.06f, 0.08f, 2);
        specs[SfxId.DeathLaserCharge] = new SfxSpec(0.70f, 0.00f, 0.02f, 0.15f, 2);
        specs[SfxId.DeathLaserImpact] = new SfxSpec(0.85f, 0.03f, 0.04f, 0.10f, 2);
        specs[SfxId.DeathLaserFry] = new SfxSpec(0.65f, 0.05f, 0.08f, 0.08f, 2);

        // World & Interactables
        specs[SfxId.ButtonPress] = new SfxSpec(0.60f, 0.03f, 0.05f, 0.06f, 2);
        specs[SfxId.ButtonRelease] = new SfxSpec(0.50f, 0.03f, 0.05f, 0.06f, 2);
        specs[SfxId.LaserDoorHum] = new SfxSpec(0.28f, 0.00f, 0.00f, 0.05f, 4);
        specs[SfxId.LaserDoorOpen] = new SfxSpec(0.70f, 0.02f, 0.04f, 0.10f, 2);
        specs[SfxId.StoneDoorOpen] = new SfxSpec(0.70f, 0.02f, 0.04f, 0.15f, 2);
        specs[SfxId.ExitPortal] = new SfxSpec(0.32f, 0.00f, 0.00f, 0.05f, 2);
        specs[SfxId.FridgeOpen] = new SfxSpec(0.65f, 0.02f, 0.04f, 0.12f, 2);
        specs[SfxId.FridgeEat] = new SfxSpec(0.70f, 0.04f, 0.06f, 0.10f, 2);
        specs[SfxId.CampfireCrackle] = new SfxSpec(0.35f, 0.00f, 0.00f, 0.05f, 3);
        specs[SfxId.CampfireHeal] = new SfxSpec(0.65f, 0.00f, 0.02f, 0.25f, 2);
        specs[SfxId.DialogBlip] = new SfxSpec(0.38f, 0.04f, 0.08f, 0.035f, 2);
        specs[SfxId.DialogOpen] = new SfxSpec(0.60f, 0.00f, 0.03f, 0.10f, 2);

        // Explosions & Victory
        specs[SfxId.BarrelFuse] = new SfxSpec(0.45f, 0.00f, 0.00f, 0.05f, 4);
        specs[SfxId.Explosion] = new SfxSpec(0.95f, 0.04f, 0.07f, 0.08f, 4);
        specs[SfxId.VictoryFanfare] = new SfxSpec(0.85f, 0.00f, 0.00f, 0.50f, 1);
        specs[SfxId.BalloonBoing] = new SfxSpec(0.45f, 0.06f, 0.12f, 0.05f, 4);
        specs[SfxId.BalloonPop] = new SfxSpec(0.65f, 0.06f, 0.12f, 0.04f, 4);

        // Fire Elemental Boss
        specs[SfxId.BossRoar] = new SfxSpec(0.88f, 0.03f, 0.05f, 0.25f, 2);
        specs[SfxId.BossFireballLaunch] = new SfxSpec(0.68f, 0.04f, 0.08f, 0.06f, 4);
        specs[SfxId.BossFireballHit] = new SfxSpec(0.75f, 0.05f, 0.08f, 0.05f, 4);
        specs[SfxId.GroundFireTelegraph] = new SfxSpec(0.65f, 0.02f, 0.05f, 0.12f, 3);
        specs[SfxId.GroundFireErupt] = new SfxSpec(0.82f, 0.04f, 0.06f, 0.08f, 3);
        specs[SfxId.BossDeathExplosion] = new SfxSpec(0.95f, 0.00f, 0.02f, 0.50f, 1);
    }

    private SfxSpec GetSpec(SfxId id)
    {
        if (specs.TryGetValue(id, out SfxSpec spec))
            return spec;
        return new SfxSpec(0.7f, 0.04f, 0.06f, 0.05f, 4);
    }

    // -------------------------------------------------------------------------
    // Public Static API
    // -------------------------------------------------------------------------

    /// <summary>
    /// Plays a 2D one-shot sound effect with cooldown throttling, pitch/volume jitter, and polyphony pooling.
    /// </summary>
    public static void Play(SfxId id, float volume = 1f, float pitchMultiplier = 1f)
    {
        var mgr = Instance;
        if (mgr == null) return;
        mgr.PlayInternal(id, null, volume, pitchMultiplier, 0f, 2f, 20f);
    }

    /// <summary>
    /// Plays a spatialized one-shot sound effect at a world position (defaults to 0.75 spatialBlend for 2D clarity).
    /// </summary>
    public static void PlayAt(
        SfxId id,
        Vector3 position,
        float volume = 1f,
        float pitchMultiplier = 1f,
        float spatialBlend = 0.75f,
        float minDistance = 2f,
        float maxDistance = 20f)
    {
        var mgr = Instance;
        if (mgr == null) return;
        mgr.PlayInternal(id, position, volume, pitchMultiplier, spatialBlend, minDistance, maxDistance);
    }

    /// <summary>
    /// Starts a looping sound effect (e.g., LaserDoorHum, CampfireCrackle, BarrelFuse, ExitPortal).
    /// Returns a positive handle that can be passed to StopLoop / SetLoopVolume / SetLoopPosition.
    /// </summary>
    public static int PlayLoop(
        SfxId id,
        Vector3? position = null,
        float volume = 1f,
        float pitchMultiplier = 1f,
        float spatialBlend = 0f,
        float minDistance = 2f,
        float maxDistance = 20f)
    {
        var mgr = Instance;
        if (mgr == null) return 0;
        return mgr.PlayLoopInternal(id, position, volume, pitchMultiplier, spatialBlend, minDistance, maxDistance);
    }

    /// <summary>
    /// Stops a specific looping sound by its handle.
    /// </summary>
    public static void StopLoop(int handle)
    {
        if (handle <= 0 || instance == null) return;
        instance.StopLoopByHandle(handle);
    }

    /// <summary>
    /// Stops all active looping sounds matching the given SfxId.
    /// </summary>
    public static void StopLoop(SfxId id)
    {
        if (instance == null) return;
        instance.StopLoopById(id);
    }

    /// <summary>
    /// Updates the volume of an active loop handle.
    /// </summary>
    public static void SetLoopVolume(int handle, float volume)
    {
        if (handle <= 0 || instance == null) return;
        instance.SetLoopVolumeInternal(handle, volume);
    }

    /// <summary>
    /// Updates the world position of an active loop handle.
    /// </summary>
    public static void SetLoopPosition(int handle, Vector3 position)
    {
        if (handle <= 0 || instance == null) return;
        instance.SetLoopPositionInternal(handle, position);
    }

    /// <summary>
    /// Returns true if the loop handle is currently playing.
    /// </summary>
    public static bool IsLoopPlaying(int handle)
    {
        if (handle <= 0 || instance == null) return false;
        return instance.IsLoopPlayingInternal(handle);
    }

    /// <summary>
    /// Stops all active looping sounds.
    /// </summary>
    public static void StopAllLoops()
    {
        if (instance == null) return;
        for (int i = 0; i < instance.loopPool.Count; i++)
        {
            var lv = instance.loopPool[i];
            if (lv.Active)
            {
                lv.Source.Stop();
                lv.Source.clip = null;
                lv.Active = false;
            }
        }
    }

    /// <summary>
    /// Stops all one-shot and looping sounds immediately.
    /// </summary>
    public static void StopAll()
    {
        if (instance == null) return;
        for (int i = 0; i < instance.oneShotPool.Count; i++)
        {
            var v = instance.oneShotPool[i];
            v.Source.Stop();
            v.Source.clip = null;
            v.Active = false;
        }
        StopAllLoops();
    }

    /// <summary>
    /// Pre-generates all procedural SFX clips immediately.
    /// </summary>
    public static void PrewarmAll()
    {
        EnsureInitialized();
        ProceduralSfxLibrary.PrewarmAll();
    }

    // -------------------------------------------------------------------------
    // Internal Pooling & Playback
    // -------------------------------------------------------------------------

    private void PlayInternal(
        SfxId id,
        Vector3? position,
        float volume,
        float pitchMultiplier,
        float spatialBlend,
        float minDistance,
        float maxDistance)
    {
        if (muted || masterVolume <= 0.001f || volume <= 0.001f)
            return;

        float now = Time.unscaledTime;
        SfxSpec spec = GetSpec(id);

        if (spec.Cooldown > 0f && lastPlayTime.TryGetValue(id, out float prevTime))
        {
            if (now - prevTime < spec.Cooldown)
                return;
        }

        // Enforce per-SfxId concurrency cap & free finished voices
        int sameIdCount = 0;
        OneShotVoice oldestSameId = null;
        OneShotVoice freeVoice = null;
        OneShotVoice oldestAny = null;

        for (int i = 0; i < oneShotPool.Count; i++)
        {
            var v = oneShotPool[i];
            if (v.Active && (!v.Source.isPlaying || now >= v.EndTime))
            {
                v.Active = false;
            }

            if (!v.Active)
            {
                if (freeVoice == null) freeVoice = v;
                continue;
            }

            if (oldestAny == null || v.StartTime < oldestAny.StartTime)
                oldestAny = v;

            if (v.Id == id)
            {
                sameIdCount++;
                if (oldestSameId == null || v.StartTime < oldestSameId.StartTime)
                    oldestSameId = v;
            }
        }

        OneShotVoice target;
        if (sameIdCount >= spec.MaxConcurrent && oldestSameId != null)
        {
            target = oldestSameId;
        }
        else if (freeVoice != null)
        {
            target = freeVoice;
        }
        else
        {
            target = oldestAny;
        }

        if (target == null) return;

        AudioClip clip = ProceduralSfxLibrary.GetClip(id);
        if (clip == null) return;

        lastPlayTime[id] = now;

        float volJitter = spec.VolumeJitter > 0f ? UnityEngine.Random.Range(-spec.VolumeJitter, spec.VolumeJitter) : 0f;
        float pitchJitter = spec.PitchJitter > 0f ? UnityEngine.Random.Range(-spec.PitchJitter, spec.PitchJitter) : 0f;

        float finalVol = Mathf.Clamp01(spec.BaseVolume * volume * (1f + volJitter)) * masterVolume;
        float finalPitch = Mathf.Clamp(pitchMultiplier * (1f + pitchJitter), 0.25f, 3f);

        var src = target.Source;
        src.Stop();
        src.clip = clip;
        src.volume = finalVol;
        src.pitch = finalPitch;

        if (position.HasValue)
        {
            Vector3 p = position.Value;
            src.transform.position = new Vector3(p.x, p.y, 0f);
            src.spatialBlend = Mathf.Clamp01(spatialBlend);
            src.minDistance = Mathf.Max(0.1f, minDistance);
            src.maxDistance = Mathf.Max(src.minDistance + 0.5f, maxDistance);
        }
        else
        {
            src.transform.localPosition = Vector3.zero;
            src.spatialBlend = 0f;
        }

        src.Play();

        target.Id = id;
        target.StartTime = now;
        target.EndTime = now + (clip.length / finalPitch) + 0.02f;
        target.RequestedVolume = Mathf.Clamp01(spec.BaseVolume * volume * (1f + volJitter));
        target.Active = true;
    }

    private int PlayLoopInternal(
        SfxId id,
        Vector3? position,
        float volume,
        float pitchMultiplier,
        float spatialBlend,
        float minDistance,
        float maxDistance)
    {
        AudioClip clip = ProceduralSfxLibrary.GetClip(id);
        if (clip == null) return 0;

        LoopVoice target = null;
        for (int i = 0; i < loopPool.Count; i++)
        {
            if (!loopPool[i].Active)
            {
                target = loopPool[i];
                break;
            }
        }

        if (target == null)
        {
            target = new LoopVoice
            {
                Source = CreatePooledSource($"Loop_{loopPool.Count}", true),
                Active = false
            };
            loopPool.Add(target);
        }

        SfxSpec spec = GetSpec(id);
        float baseVol = Mathf.Clamp01(spec.BaseVolume * volume);
        float finalPitch = Mathf.Clamp(pitchMultiplier, 0.25f, 3f);

        var src = target.Source;
        src.Stop();
        src.clip = clip;
        src.loop = true;
        src.pitch = finalPitch;
        src.volume = muted ? 0f : baseVol * masterVolume;

        if (position.HasValue)
        {
            Vector3 p = position.Value;
            src.transform.position = new Vector3(p.x, p.y, 0f);
            src.spatialBlend = Mathf.Clamp01(spatialBlend);
            src.minDistance = Mathf.Max(0.1f, minDistance);
            src.maxDistance = Mathf.Max(src.minDistance + 0.5f, maxDistance);
        }
        else
        {
            src.transform.localPosition = Vector3.zero;
            src.spatialBlend = 0f;
        }

        src.Play();

        int handle = nextLoopHandle++;
        target.Handle = handle;
        target.Id = id;
        target.BaseVolume = baseVol;
        target.Active = true;
        return handle;
    }

    private void StopLoopByHandle(int handle)
    {
        for (int i = 0; i < loopPool.Count; i++)
        {
            var lv = loopPool[i];
            if (lv.Active && lv.Handle == handle)
            {
                lv.Source.Stop();
                lv.Source.clip = null;
                lv.Active = false;
                return;
            }
        }
    }

    private void StopLoopById(SfxId id)
    {
        for (int i = 0; i < loopPool.Count; i++)
        {
            var lv = loopPool[i];
            if (lv.Active && lv.Id == id)
            {
                lv.Source.Stop();
                lv.Source.clip = null;
                lv.Active = false;
            }
        }
    }

    private void SetLoopVolumeInternal(int handle, float volume)
    {
        for (int i = 0; i < loopPool.Count; i++)
        {
            var lv = loopPool[i];
            if (lv.Active && lv.Handle == handle)
            {
                SfxSpec spec = GetSpec(lv.Id);
                lv.BaseVolume = Mathf.Clamp01(spec.BaseVolume * volume);
                lv.Source.volume = muted ? 0f : lv.BaseVolume * masterVolume;
                return;
            }
        }
    }

    private void SetLoopPositionInternal(int handle, Vector3 position)
    {
        for (int i = 0; i < loopPool.Count; i++)
        {
            var lv = loopPool[i];
            if (lv.Active && lv.Handle == handle)
            {
                lv.Source.transform.position = new Vector3(position.x, position.y, 0f);
                return;
            }
        }
    }

    private bool IsLoopPlayingInternal(int handle)
    {
        for (int i = 0; i < loopPool.Count; i++)
        {
            var lv = loopPool[i];
            if (lv.Active && lv.Handle == handle)
                return lv.Source.isPlaying;
        }
        return false;
    }

    private void RefreshActiveVolumes()
    {
        float effectiveMaster = muted ? 0f : masterVolume;
        for (int i = 0; i < oneShotPool.Count; i++)
        {
            var v = oneShotPool[i];
            if (v.Active)
                v.Source.volume = v.RequestedVolume * effectiveMaster;
        }
        for (int i = 0; i < loopPool.Count; i++)
        {
            var lv = loopPool[i];
            if (lv.Active)
                lv.Source.volume = lv.BaseVolume * effectiveMaster;
        }
    }
}
