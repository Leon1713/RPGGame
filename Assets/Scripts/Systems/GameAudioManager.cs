using UnityEngine;

/// <summary>
/// Centralized audio controller allowing all BGM and gameplay SFX clips/volumes
/// to be configured on a single GameObject in the Inspector.
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    private const string MasterVolKey = "ElementalTrail_MasterVol";
    private const string MusicVolKey = "ElementalTrail_MusicVol";
    private const string SfxVolKey = "ElementalTrail_SfxVol";

    public static float MasterVolume { get; private set; } = 1f;
    public static float MusicVolumeMultiplier { get; private set; } = 1f;
    public static float SfxVolumeMultiplier { get; private set; } = 1f;
    private static bool volumesInitialized = false;

    [Header("Persistence")]
    [Tooltip("Keep this Audio Manager across scene loads if enabled")]
    public bool persistAcrossScenes = false;

    [Header("Background Music")]
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    public bool loopMusic = true;

    [Header("Movement SFX (Player)")]
    public AudioClip footstepSfx;
    [Range(0f, 1f)] public float footstepVolume = 0.6f;
    public float footstepInterval = 0.4f;
    public AudioClip jumpSfx;
    [Range(0f, 1f)] public float jumpVolume = 0.8f;

    [Header("Attacking SFX (Player)")]
    public AudioClip meleeAttackSfx;
    public AudioClip rangedAttackSfx;
    [Range(0f, 1f)] public float attackVolume = 0.85f;

    [Header("Orb Collection SFX")]
    public AudioClip orbCollectSfx;
    [Range(0f, 1f)] public float orbCollectVolume = 0.9f;

    [Header("Enemy SFX")]
    public AudioClip enemyAttackSfx;
    public AudioClip enemyHitSfx;
    public AudioClip enemyDeathSfx;
    [Range(0f, 1f)] public float enemyVolume = 0.8f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private LocomotionController playerMotor;
    private float nextFootstepTime;

    private void Awake()
    {
        EnsureVolumesLoaded();

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (persistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
    }

    private void Start()
    {
        if (backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = loopMusic;
            musicSource.volume = musicVolume * MusicVolumeMultiplier;
            musicSource.Play();
        }
    }

    private void Update()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicVolume * MusicVolumeMultiplier;
            musicSource.loop = loopMusic;
        }

        UpdateFootsteps();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void UpdateFootsteps()
    {
        if (footstepSfx == null) return;

        if (playerMotor == null)
        {
            InputBroker broker = FindFirstObjectByType<InputBroker>();
            if (broker != null)
            {
                playerMotor = broker.GetComponent<LocomotionController>();
            }
            else
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    playerMotor = playerObj.GetComponent<LocomotionController>();
                }
            }
        }

        if (playerMotor == null) return;

        if (playerMotor.isGrounded && playerMotor.isMoving && !playerMotor.isJumping)
        {
            if (Time.time >= nextFootstepTime)
            {
                PlayClip(footstepSfx, footstepVolume);
                nextFootstepTime = Time.time + Mathf.Max(0.05f, footstepInterval);
            }
        }
    }

    private void PlayClip(AudioClip clip, float volume)
    {
        float finalVol = volume * SfxVolumeMultiplier;
        if (clip == null || sfxSource == null || finalVol <= 0f) return;
        sfxSource.PlayOneShot(clip, finalVol);
    }

    public static void EnsureVolumesLoaded()
    {
        if (!volumesInitialized)
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolKey, 1f));
            MusicVolumeMultiplier = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 1f));
            SfxVolumeMultiplier = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 1f));
            volumesInitialized = true;
        }
        AudioListener.volume = MasterVolume;
    }

    public static void SetMasterVolume(float value)
    {
        EnsureVolumesLoaded();
        MasterVolume = Mathf.Clamp01(value);
        AudioListener.volume = MasterVolume;
        PlayerPrefs.SetFloat(MasterVolKey, MasterVolume);
    }

    public static void SetMusicVolume(float value)
    {
        EnsureVolumesLoaded();
        MusicVolumeMultiplier = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolKey, MusicVolumeMultiplier);
        if (Instance != null && Instance.musicSource != null)
        {
            Instance.musicSource.volume = Instance.musicVolume * MusicVolumeMultiplier;
        }
    }

    public static void SetSfxVolume(float value)
    {
        EnsureVolumesLoaded();
        SfxVolumeMultiplier = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolKey, SfxVolumeMultiplier);
    }

    public static void PlayJump()
    {
        if (Instance != null) Instance.PlayClip(Instance.jumpSfx, Instance.jumpVolume);
    }

    public static void PlayMeleeAttack()
    {
        if (Instance != null) Instance.PlayClip(Instance.meleeAttackSfx, Instance.attackVolume);
    }

    public static void PlayRangedAttack()
    {
        if (Instance != null) Instance.PlayClip(Instance.rangedAttackSfx, Instance.attackVolume);
    }

    public static void PlayOrbCollect()
    {
        if (Instance != null) Instance.PlayClip(Instance.orbCollectSfx, Instance.orbCollectVolume);
    }

    public static void PlayEnemyAttack()
    {
        if (Instance != null) Instance.PlayClip(Instance.enemyAttackSfx, Instance.enemyVolume);
    }

    public static void PlayEnemyHit()
    {
        if (Instance != null) Instance.PlayClip(Instance.enemyHitSfx, Instance.enemyVolume);
    }

    public static void PlayEnemyDeath()
    {
        if (Instance != null) Instance.PlayClip(Instance.enemyDeathSfx, Instance.enemyVolume);
    }
}
