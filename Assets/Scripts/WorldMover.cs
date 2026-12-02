using UnityEngine;

// Moves an object left at the current world speed and deletes it once off-screen.
// Used by obstacle and collectible prefabs.
[RequireComponent(typeof(Rigidbody2D))]
public class WorldMover : MonoBehaviour
{
    [Tooltip("1 = same speed as the ground.")]
    public float speedFactor = 1f;
    public float despawnX = -15f;

    void Awake()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    void Update()
    {
        var director = DifficultyDirector.Instance;
        if (director == null) return;

        transform.position += Vector3.left * director.WorldSpeed * speedFactor * Time.deltaTime;
        if (transform.position.x < despawnX) Destroy(gameObject);
    }
}
