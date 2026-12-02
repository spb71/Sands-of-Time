using UnityEngine;

// A gem or ankh coin. Bobs up and down, gives bonus points when touched.
[RequireComponent(typeof(WorldMover), typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    public int value = 50;
    public AudioClip pickupClip;
    public float bobHeight = 0.15f;
    public float bobSpeed = 4f;

    float baseY;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        baseY = transform.position.y;
    }

    void Update()
    {
        Vector3 p = transform.position;
        p.y = baseY + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = p;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null) return;

        GameManager.Instance.AddBonus(value);
        if (pickupClip != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(pickupClip, Camera.main.transform.position);
        Destroy(gameObject);
    }
}
