using UnityEngine;

// Scrolls a background layer left and loops it seamlessly.
// Setup: an empty parent with this script, and 3 copies of the same sprite as
// children placed side by side at x = 0, tileWidth, 2 * tileWidth.
// Sky ~0.1, pyramids ~0.25, dunes ~0.5, ground strip = 1.
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)] public float speedFactor = 0.5f;
    [Tooltip("World width of one tile. Leave 0 to measure the first child sprite.")]
    public float tileWidth = 0f;

    float startX;

    void Start()
    {
        startX = transform.position.x;
        if (tileWidth <= 0f)
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) tileWidth = sr.bounds.size.x;
        }
    }

    void Update()
    {
        var director = DifficultyDirector.Instance;
        if (director == null || tileWidth <= 0f) return;

        transform.position += Vector3.left * director.WorldSpeed * speedFactor * Time.deltaTime;
        if (transform.position.x <= startX - tileWidth)
            transform.position += Vector3.right * tileWidth;
        // The world slides back briefly on a stumble; wrap that way too.
        else if (transform.position.x > startX)
            transform.position += Vector3.left * tileWidth;
    }
}
