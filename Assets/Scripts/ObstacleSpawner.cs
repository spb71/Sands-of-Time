using UnityEngine;

// AI COMPONENT 2: Rule-based fair obstacle spawner.
// Picks obstacles with weighted randomness tied to the player's skill,
// then checks rules so every layout can be cleared:
//  - minimum gap between obstacles scales with speed (time to land and react)
//  - duck obstacles only appear after a teaching distance
//  - never more than N of the same obstacle type in a row
// Put this on an empty "Spawner" object.
public class ObstacleSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    public Obstacle[] lowObstacles;
    public Obstacle[] highObstacles;
    public Collectible[] collectibles;

    [Header("Spawn Positions")]
    public float spawnX = 12f;
    [Tooltip("Y for low obstacles (sprite pivot at the bottom = top of the ground).")]
    public float lowY = -3f;
    [Tooltip("Y for high obstacles (bottom edge must be above a ducking beetle and below a standing one).")]
    public float highY = -2.35f;
    public float collectibleY = -1f;

    [Header("Fairness Rules")]
    [Tooltip("Minimum seconds of running between obstacles.")]
    public float minGapSeconds = 0.8f;
    [Tooltip("Duck obstacles appear only after this many meters.")]
    public float highObstacleUnlockDistance = 250f;
    public int maxSameKindInARow = 3;

    [Header("Odds")]
    [Range(0f, 1f)] public float highChanceEasy = 0.15f;
    [Range(0f, 1f)] public float highChanceHard = 0.45f;
    [Range(0f, 1f)] public float collectibleChance = 0.35f;

    float timer;
    float distanceSinceLast = 999f;
    Obstacle.Kind lastKind = Obstacle.Kind.Low;
    int sameKindStreak;

    void Update()
    {
        var gm = GameManager.Instance;
        var director = DifficultyDirector.Instance;
        if (gm == null || director == null || !gm.IsPlaying) return;

        float speed = director.CurrentSpeed;
        float worldSpeed = director.WorldSpeed;

        // Spawning pauses while the beetle is stumbling, so obstacles keep their spacing.
        float pace = speed > 0f ? Mathf.Max(0f, worldSpeed) / speed : 0f;
        timer += Time.deltaTime * pace;
        distanceSinceLast += worldSpeed * Time.deltaTime;

        float minGapDistance = speed * minGapSeconds;
        if (timer >= director.SpawnInterval && distanceSinceLast >= minGapDistance)
        {
            SpawnObstacle(director);
            // Small random jitter so the rhythm is not predictable.
            timer = -Random.Range(0f, 0.4f) * director.SpawnInterval;
            distanceSinceLast = 0f;
        }
    }

    void SpawnObstacle(DifficultyDirector director)
    {
        Obstacle.Kind kind = ChooseKind(director);
        Obstacle[] pool = kind == Obstacle.Kind.Low ? lowObstacles : highObstacles;
        if (pool == null || pool.Length == 0) return;

        Obstacle prefab = pool[Random.Range(0, pool.Length)];
        float y = kind == Obstacle.Kind.Low ? lowY : highY;
        Instantiate(prefab, new Vector3(spawnX, y, 0f), Quaternion.identity);

        sameKindStreak = kind == lastKind ? sameKindStreak + 1 : 1;
        lastKind = kind;

        // Place a collectible halfway to where the next obstacle will appear.
        if (collectibles != null && collectibles.Length > 0 && Random.value < collectibleChance)
        {
            float x = spawnX + director.CurrentSpeed * director.SpawnInterval * 0.5f;
            Collectible c = collectibles[Random.Range(0, collectibles.Length)];
            Instantiate(c, new Vector3(x, collectibleY, 0f), Quaternion.identity);
        }
    }

    Obstacle.Kind ChooseKind(DifficultyDirector director)
    {
        bool highAvailable = highObstacles != null && highObstacles.Length > 0 &&
                             GameManager.Instance.Distance >= highObstacleUnlockDistance;
        if (!highAvailable) return Obstacle.Kind.Low;

        float highChance = Mathf.Lerp(highChanceEasy, highChanceHard, director.Skill);
        Obstacle.Kind kind = Random.value < highChance ? Obstacle.Kind.High : Obstacle.Kind.Low;

        if (kind == lastKind && sameKindStreak >= maxSameKindInARow)
            kind = kind == Obstacle.Kind.Low ? Obstacle.Kind.High : Obstacle.Kind.Low;

        return kind;
    }
}
