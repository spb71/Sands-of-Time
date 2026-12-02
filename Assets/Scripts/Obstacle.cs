using UnityEngine;

// An obstacle. Low = jump over it. High = duck under it.
// Awards a near-miss bonus if the beetle passes it very closely without touching it.
[RequireComponent(typeof(WorldMover), typeof(Collider2D))]
public class Obstacle : MonoBehaviour
{
    public enum Kind { Low, High }

    public Kind kind = Kind.Low;

    [Header("Near Miss")]
    [Tooltip("How close (world units) counts as a near miss.")]
    public float nearMissDistance = 0.5f;
    public int nearMissBonus = 25;

    Collider2D col;
    bool passed;
    bool hitPlayer;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    public void MarkHit() => hitPlayer = true;

    void Update()
    {
        var player = PlayerController.Instance;
        var gm = GameManager.Instance;
        if (passed || player == null || gm == null || !gm.IsPlaying) return;

        // Once the obstacle has fully passed the beetle, check how close it was.
        if (col.bounds.max.x < player.Collider.bounds.min.x)
        {
            passed = true;
            if (hitPlayer) return;

            float gap = Physics2D.Distance(col, player.Collider).distance;
            if (gap <= nearMissDistance)
            {
                DifficultyDirector.Instance.OnNearMiss();
                gm.AddBonus(nearMissBonus);
            }
        }
    }
}
