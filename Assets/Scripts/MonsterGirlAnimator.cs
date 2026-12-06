using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public enum MonsterGirlSkin
{
    Chara00101,
    Chara00102,
    Chara00501,
    Chara00502,
    Chara00601,
    Chara00602,
    Chara00701,
    Chara00702
}

public enum MonsterGirlAnimation
{
    Idle,
    Walk,
    IdleNormal,
    Sleep,
    Paralysis,
    Attack,
    Damage,
    Orb,
    Magic,
    Win,
    Eat,
    Drink,
    Book
}

public enum MonsterGirlDirection
{
    Down,
    Up,
    Left,
    Right,
    DownLeft,
    DownRight,
    UpLeft,
    UpRight
}

[ExecuteAlways]
[RequireComponent(typeof(Animator))]
public class MonsterGirlAnimator : MonoBehaviour
{
    [Header("Appearance")]
    public MonsterGirlSkin skin = MonsterGirlSkin.Chara00101;

    [Header("Animation")]
    public MonsterGirlAnimation loopAnimation = MonsterGirlAnimation.Idle;
    public bool loopEnabled = true;
    public MonsterGirlDirection facing = MonsterGirlDirection.Down;
    [Min(0f)] public float animationSpeed = 1f;

    [SerializeField, HideInInspector] Texture2D[] skinTextures;

    // 9-slice numpad order (indices 0..8 match *_1.anim .. *_9.anim)
    [SerializeField, HideInInspector] AnimationClip[] idleClips;
    [SerializeField, HideInInspector] AnimationClip[] walkClips;
    [SerializeField, HideInInspector] AnimationClip[] attackClips;
    [SerializeField, HideInInspector] AnimationClip[] damageClips;
    [SerializeField, HideInInspector] AnimationClip[] orbClips;

    [SerializeField, HideInInspector] AnimationClip idleNormalClip;
    [SerializeField, HideInInspector] AnimationClip sleepClip;
    [SerializeField, HideInInspector] AnimationClip paralysisClip;
    [SerializeField, HideInInspector] AnimationClip magicClip;
    [SerializeField, HideInInspector] AnimationClip winClip;
    [SerializeField, HideInInspector] AnimationClip eatClip;
    [SerializeField, HideInInspector] AnimationClip drinkClip;
    [SerializeField, HideInInspector] AnimationClip bookClip;

    static readonly int MainTexId = Shader.PropertyToID("_MainTex");

    Animator animator;
    SpriteRenderer spriteRenderer;
    MaterialPropertyBlock propertyBlock;

    PlayableGraph playableGraph;
    AnimationPlayableOutput playableOutput;
    AnimationClipPlayable currentPlayable;

    MonsterGirlAnimation currentAnimation;
    AnimationClip currentClip;
    bool currentShouldLoop;
    bool isPlayingTriggeredOneShot;
    bool isPausedAtEnd;

    bool hasCachedDefaultTransform;
    Vector3 defaultSpriteLocalPos;
    Quaternion defaultSpriteLocalRot;
    Vector3 defaultSpriteLocalScale;

    void Awake()
    {
        animator = GetComponent<Animator>();
        CacheRenderer();
    }

    void OnEnable()
    {
        ApplySkin();

        if (Application.isPlaying)
        {
            InitializePlayableGraph();
        }
    }

    void Start()
    {
        if (!Application.isPlaying) return;

        ApplySkin();
        InitializePlayableGraph();

        if (loopEnabled)
        {
            PlayAnimationInternal(loopAnimation, true);
        }
        else
        {
            PlayAnimationInternal(loopAnimation, false);
        }
    }

    void Update()
    {
        if (!Application.isPlaying || !playableGraph.IsValid() || !currentPlayable.IsValid()) return;

        if (!isPausedAtEnd)
        {
            currentPlayable.SetSpeed(animationSpeed);
        }

        if (currentClip == null || currentClip.length <= 0f) return;

        double time = currentPlayable.GetTime();
        if (time < currentClip.length) return;

        if (currentShouldLoop)
        {
            if (!currentClip.isLooping)
            {
                currentPlayable.SetTime(time % currentClip.length);
            }
        }
        else
        {
            if (isPlayingTriggeredOneShot)
            {
                isPlayingTriggeredOneShot = false;
                if (loopEnabled)
                {
                    PlayAnimationInternal(loopAnimation, true);
                    return;
                }
            }

            isPausedAtEnd = true;
            currentPlayable.SetTime(currentClip.length);
            currentPlayable.SetSpeed(0d);
        }
    }

    void LateUpdate()
    {
        if (spriteRenderer != null && propertyBlock != null)
        {
            spriteRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    void OnDisable()
    {
        DestroyPlayableGraph();
    }

    void OnDestroy()
    {
        DestroyPlayableGraph();
    }

    public void SetSkin(MonsterGirlSkin newSkin)
    {
        skin = newSkin;
        ApplySkin();
    }

    public void SetSkin(int index)
    {
        int count = Enum.GetValues(typeof(MonsterGirlSkin)).Length;
        int wrapped = ((index % count) + count) % count;
        SetSkin((MonsterGirlSkin)wrapped);
    }

    public void NextSkin() => SetSkin((int)skin + 1);
    public void PreviousSkin() => SetSkin((int)skin - 1);

    public Texture2D GetCurrentSkinTexture()
    {
        if (skinTextures == null || skinTextures.Length == 0) return null;
        int index = Mathf.Clamp((int)skin, 0, skinTextures.Length - 1);
        return skinTextures[index];
    }

    public void SetLoopAnimation(MonsterGirlAnimation animation)
    {
        loopAnimation = animation;
        loopEnabled = true;
        if (Application.isPlaying && !isPlayingTriggeredOneShot)
        {
            PlayAnimationInternal(loopAnimation, true);
        }
    }

    public void StopLoop()
    {
        loopEnabled = false;
        currentShouldLoop = false;
    }

    public void TriggerAnimation(MonsterGirlAnimation animation)
    {
        if (!Application.isPlaying) return;

        bool naturallyLoops = IsNaturallyLooping(animation);
        isPlayingTriggeredOneShot = !naturallyLoops;
        PlayAnimationInternal(animation, naturallyLoops);
    }

    public void FreezeOnFrame(MonsterGirlAnimation animation, float normalizedTime = 0f)
    {
        if (!Application.isPlaying) return;

        loopEnabled = false;
        isPlayingTriggeredOneShot = false;
        PlayAnimationInternal(animation, false);

        if (currentPlayable.IsValid() && currentClip != null)
        {
            double targetTime = Mathf.Clamp01(normalizedTime) * currentClip.length;
            currentPlayable.SetTime(targetTime);
            currentPlayable.SetSpeed(0d);
            playableGraph.Evaluate(0f);
            isPausedAtEnd = true;
        }
    }

    public void TriggerAnimation(string animationName)
    {
        if (string.IsNullOrEmpty(animationName)) return;

        if (Enum.TryParse(animationName, true, out MonsterGirlAnimation parsed))
        {
            TriggerAnimation(parsed);
        }
        else
        {
            Debug.LogWarning($"Unknown MonsterGirlAnimation: '{animationName}'", this);
        }
    }

    public void TriggerAttack() => TriggerAnimation(MonsterGirlAnimation.Attack);
    public void TriggerDamage() => TriggerAnimation(MonsterGirlAnimation.Damage);
    public void TriggerOrb() => TriggerAnimation(MonsterGirlAnimation.Orb);
    public void TriggerMagic() => TriggerAnimation(MonsterGirlAnimation.Magic);
    public void TriggerWin() => TriggerAnimation(MonsterGirlAnimation.Win);
    public void TriggerEat() => TriggerAnimation(MonsterGirlAnimation.Eat);
    public void TriggerDrink() => TriggerAnimation(MonsterGirlAnimation.Drink);
    public void TriggerBook() => TriggerAnimation(MonsterGirlAnimation.Book);

    public void SetDirection(MonsterGirlDirection direction)
    {
        if (facing == direction) return;
        facing = direction;

        if (Application.isPlaying)
        {
            RefreshCurrentClipForDirection();
        }
    }

    public void SetDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        SetDirection(VectorToDirection(direction));
    }

    public void SetSpeed(float speed)
    {
        animationSpeed = Mathf.Max(0f, speed);
        if (Application.isPlaying && currentPlayable.IsValid() && !isPausedAtEnd)
        {
            currentPlayable.SetSpeed(animationSpeed);
        }
    }

    void InitializePlayableGraph()
    {
        if (playableGraph.IsValid()) return;
        if (animator == null) animator = GetComponent<Animator>();
        if (animator == null) return;

        playableGraph = PlayableGraph.Create($"MonsterGirl_{name}");
        playableGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        playableOutput = AnimationPlayableOutput.Create(playableGraph, "Animation", animator);
        playableGraph.Play();
    }

    void DestroyPlayableGraph()
    {
        if (currentPlayable.IsValid())
        {
            currentPlayable.Destroy();
            currentPlayable = default;
        }

        if (playableGraph.IsValid())
        {
            playableGraph.Destroy();
            playableGraph = default;
        }

        currentClip = null;
        ResetSpriteTransform();
    }

    void PlayAnimationInternal(MonsterGirlAnimation animation, bool shouldLoop, bool preserveTime = false)
    {
        if (!Application.isPlaying) return;
        InitializePlayableGraph();
        if (!playableGraph.IsValid()) return;

        AnimationClip clip = ResolveClip(animation, facing);
        if (clip == null) return;

        CacheRenderer();
        ResetSpriteTransform();

        double startTime = 0d;
        if (preserveTime && currentPlayable.IsValid() && clip.length > 0f)
        {
            startTime = currentPlayable.GetTime() % clip.length;
        }

        AnimationClipPlayable previous = currentPlayable;
        currentPlayable = AnimationClipPlayable.Create(playableGraph, clip);
        currentPlayable.SetApplyFootIK(false);
        currentPlayable.SetApplyPlayableIK(false);
        currentPlayable.SetTime(startTime);
        currentPlayable.SetSpeed(animationSpeed);

        playableOutput.SetSourcePlayable(currentPlayable);
        playableGraph.Evaluate(0f);

        if (previous.IsValid())
        {
            previous.Destroy();
        }

        currentAnimation = animation;
        currentClip = clip;
        currentShouldLoop = shouldLoop;
        isPausedAtEnd = false;
    }

    void RefreshCurrentClipForDirection()
    {
        AnimationClip resolved = ResolveClip(currentAnimation, facing);
        if (resolved != null && resolved != currentClip)
        {
            PlayAnimationInternal(currentAnimation, currentShouldLoop, preserveTime: true);
        }
    }

    AnimationClip ResolveClip(MonsterGirlAnimation animation, MonsterGirlDirection direction)
    {
        int dirIndex = DirectionToNumpadIndex(direction);

        switch (animation)
        {
            case MonsterGirlAnimation.Idle: return GetDirectionalClip(idleClips, dirIndex);
            case MonsterGirlAnimation.Walk: return GetDirectionalClip(walkClips, dirIndex);
            case MonsterGirlAnimation.Attack: return GetDirectionalClip(attackClips, dirIndex);
            case MonsterGirlAnimation.Damage: return GetDirectionalClip(damageClips, dirIndex);
            case MonsterGirlAnimation.Orb: return GetDirectionalClip(orbClips, dirIndex);
            case MonsterGirlAnimation.IdleNormal: return idleNormalClip;
            case MonsterGirlAnimation.Sleep: return sleepClip;
            case MonsterGirlAnimation.Paralysis: return paralysisClip;
            case MonsterGirlAnimation.Magic: return magicClip;
            case MonsterGirlAnimation.Win: return winClip;
            case MonsterGirlAnimation.Eat: return eatClip;
            case MonsterGirlAnimation.Drink: return drinkClip;
            case MonsterGirlAnimation.Book: return bookClip;
            default: return null;
        }
    }

    static AnimationClip GetDirectionalClip(AnimationClip[] clips, int index)
    {
        if (clips == null || clips.Length == 0) return null;
        if (index >= 0 && index < clips.Length && clips[index] != null)
        {
            return clips[index];
        }
        return clips[0];
    }

    static bool IsNaturallyLooping(MonsterGirlAnimation animation)
    {
        switch (animation)
        {
            case MonsterGirlAnimation.Idle:
            case MonsterGirlAnimation.Walk:
            case MonsterGirlAnimation.IdleNormal:
            case MonsterGirlAnimation.Sleep:
            case MonsterGirlAnimation.Paralysis:
                return true;
            default:
                return false;
        }
    }

    static int DirectionToNumpadIndex(MonsterGirlDirection direction)
    {
        switch (direction)
        {
            case MonsterGirlDirection.DownLeft: return 0;  // *_1
            case MonsterGirlDirection.Down: return 1;      // *_2
            case MonsterGirlDirection.DownRight: return 2; // *_3
            case MonsterGirlDirection.Left: return 3;      // *_4
            case MonsterGirlDirection.Right: return 5;     // *_6
            case MonsterGirlDirection.UpLeft: return 6;    // *_7
            case MonsterGirlDirection.Up: return 7;        // *_8
            case MonsterGirlDirection.UpRight: return 8;   // *_9
            default: return 1;
        }
    }

    static MonsterGirlDirection VectorToDirection(Vector2 v)
    {
        float x = Mathf.Abs(v.x) > 0.25f ? Mathf.Sign(v.x) : 0f;
        float y = Mathf.Abs(v.y) > 0.25f ? Mathf.Sign(v.y) : 0f;

        if (x < 0f && y < 0f) return MonsterGirlDirection.DownLeft;
        if (x > 0f && y < 0f) return MonsterGirlDirection.DownRight;
        if (x < 0f && y > 0f) return MonsterGirlDirection.UpLeft;
        if (x > 0f && y > 0f) return MonsterGirlDirection.UpRight;
        if (x < 0f) return MonsterGirlDirection.Left;
        if (x > 0f) return MonsterGirlDirection.Right;
        if (y > 0f) return MonsterGirlDirection.Up;
        return MonsterGirlDirection.Down;
    }

    void CacheRenderer()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            if (!hasCachedDefaultTransform)
            {
                defaultSpriteLocalPos = spriteRenderer.transform.localPosition;
                defaultSpriteLocalRot = spriteRenderer.transform.localRotation;
                defaultSpriteLocalScale = spriteRenderer.transform.localScale;
                hasCachedDefaultTransform = true;
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
                spriteRenderer.GetPropertyBlock(propertyBlock);
            }
        }
    }

    void ResetSpriteTransform()
    {
        if (spriteRenderer == null || !hasCachedDefaultTransform) return;

        spriteRenderer.transform.localPosition = defaultSpriteLocalPos;
        spriteRenderer.transform.localRotation = defaultSpriteLocalRot;
        spriteRenderer.transform.localScale = defaultSpriteLocalScale;
    }

    void ApplySkin()
    {
        CacheRenderer();
        if (spriteRenderer == null || propertyBlock == null) return;
        if (skinTextures == null || skinTextures.Length == 0) return;

        int index = Mathf.Clamp((int)skin, 0, skinTextures.Length - 1);
        Texture2D target = skinTextures[index];
        if (target == null) return;

        propertyBlock.SetTexture(MainTexId, target);
        spriteRenderer.SetPropertyBlock(propertyBlock);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        ApplySkin();

        if (!Application.isPlaying || !playableGraph.IsValid()) return;

        if (currentPlayable.IsValid() && !isPausedAtEnd)
        {
            currentPlayable.SetSpeed(animationSpeed);
        }

        if (isPlayingTriggeredOneShot)
        {
            RefreshCurrentClipForDirection();
            return;
        }

        if (loopEnabled)
        {
            bool needsRestart = currentAnimation != loopAnimation || !currentShouldLoop || isPausedAtEnd;
            if (needsRestart)
            {
                PlayAnimationInternal(loopAnimation, true, preserveTime: currentAnimation == loopAnimation);
            }
            else
            {
                RefreshCurrentClipForDirection();
            }
        }
        else
        {
            currentShouldLoop = false;
            RefreshCurrentClipForDirection();
        }
    }
#endif
}
