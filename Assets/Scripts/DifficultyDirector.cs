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

    public float Skill { get; private set; }

    public float CurrentSpeed => Mathf.Lerp(baseSpeed, maxSpeed, Skill);
    public float SpawnInterval => Mathf.Lerp(slowestSpawnInterval, fastestSpawnInterval, Skill);

    // Speed used to move the world. Zero when the game is not running,
    // so everything freezes on the ready, win and lose screens.
    public float WorldSpeed =>
        GameManager.Instance != null && GameManager.Instance.IsPlaying ? CurrentSpeed : 0f;

    void Awake()
    {
        Instance = this;
        Skill = startingSkill;
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
        Skill = Mathf.Clamp01(Skill + timeRamp * Time.deltaTime);
    }

    public void OnNearMiss() => Skill = Mathf.Clamp01(Skill + nearMissReward);
    public void OnPlayerHit() => Skill = Mathf.Clamp01(Skill - hitPenalty);
}
