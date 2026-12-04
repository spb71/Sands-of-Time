using UnityEngine;

// AI COMPONENT 1: Adaptive difficulty director.
// Keeps a "skill" estimate from 0 (struggling) to 1 (mastering) and uses it
// to set world speed and how often obstacles spawn.
// Put this on the same "GameManager" object.
public class DifficultyDirector : MonoBehaviour
{
    public static DifficultyDirector Instance { get; private set; }

    [Header("Speed (world units per second)")]
    public float baseSpeed = 6f;
    public float maxSpeed = 16f;

    [Header("Spawning (seconds between obstacles)")]
    public float slowestSpawnInterval = 2.2f;
    public float fastestSpawnInterval = 0.9f;

    [Header("Skill Model")]
    [Range(0f, 1f)] public float startingSkill = 0.2f;
    [Tooltip("Skill gained per second just by surviving.")]
    public float timeRamp = 0.006f;
    [Tooltip("Skill gained per near miss.")]
    public float nearMissReward = 0.04f;
    [Tooltip("Skill lost per hit.")]
    public float hitPenalty = 0.2f;

    [Header("Stumble (what happens when you hit something)")]
    [Tooltip("Seconds the beetle is knocked backward.")]
    public float knockbackTime = 0.15f;
    [Tooltip("World speed during the knockback. Negative = the world slides back.")]
    public float knockbackSpeed = -3f;
    [Tooltip("Seconds the beetle stands still, dazed. No jumping during this.")]
    public float stopTime = 0.35f;
    [Tooltip("Seconds to get back up to full speed.")]
    public float recoverTime = 0.6f;

    public float Skill { get; private set; }

    public float CurrentSpeed => Mathf.Lerp(baseSpeed, maxSpeed, Skill);
    public float SpawnInterval => Mathf.Lerp(slowestSpawnInterval, fastestSpawnInterval, Skill);

    // Time since the last stumble started; negative = not stumbling.
    float stumbleTimer = -1f;

    public bool IsStumbling => stumbleTimer >= 0f;
    // Knocked back or standing still: the beetle can't jump yet.
    public bool IsStunned => stumbleTimer >= 0f && stumbleTimer < knockbackTime + stopTime;

    // Speed used to move the world. Zero when the game is not running,
    // so everything freezes on the ready, win and lose screens.
    // During a stumble: brief knockback, a pause, then a ramp back to full speed.
    public float WorldSpeed
    {
        get
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return 0f;
            if (stumbleTimer < 0f) return CurrentSpeed;
            if (stumbleTimer < knockbackTime) return knockbackSpeed;

            float t = stumbleTimer - knockbackTime;
            if (t < stopTime) return 0f;
            return CurrentSpeed * Mathf.Clamp01((t - stopTime) / recoverTime);
        }
    }

    void Awake()
    {
        Instance = this;
        Skill = startingSkill;
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
        Skill = Mathf.Clamp01(Skill + timeRamp * Time.deltaTime);

        if (stumbleTimer >= 0f)
        {
            stumbleTimer += Time.deltaTime;
            if (stumbleTimer >= knockbackTime + stopTime + recoverTime) stumbleTimer = -1f;
        }
    }

    public void OnNearMiss() => Skill = Mathf.Clamp01(Skill + nearMissReward);
    public void OnPlayerHit() => Skill = Mathf.Clamp01(Skill - hitPenalty);
    public void Stumble() => stumbleTimer = 0f;
}
