using UnityEngine;

// AI COMPONENT 3: State-machine chaser (the jackal).
// The jackal tracks a "gap": how far behind the beetle it is.
//  Follow  - full gap, waiting just off-screen behind the beetle
//  CloseIn - each stumble cuts the gap; the jackal lunges forward on-screen
//  Retreat - after a stretch of clean running, the gap slowly grows back
// If the gap reaches the catch distance, the jackal catches you and you lose.
// Hitting something while it is still close is what gets you caught.
public class Chaser : MonoBehaviour
{
    public static Chaser Instance { get; private set; }

    public enum State { Follow, CloseIn, Retreat }
    public State CurrentState { get; private set; } = State.Follow;

    [Header("Target")]
    public Transform player;

    [Header("Distances (world units behind the beetle)")]
    [Tooltip("Resting distance, off-screen.")]
    public float followGap = 6f;
    [Tooltip("How much closer the jackal gets each time you stumble.")]
    public float stumbleCost = 3f;
    [Tooltip("At this distance or closer, you are caught.")]
    public float catchGap = 0.5f;

    [Header("Behaviour")]
    [Tooltip("How fast the jackal closes in after a stumble (units per second).")]
    public float lungeSpeed = 6f;
    [Tooltip("Seconds of clean running before the jackal starts dropping back.")]
    public float recoverDelay = 3f;
    [Tooltip("How fast the jackal drops back (units per second).")]
    public float retreatSpeed = 0.6f;
    [Tooltip("Tick for strict 'any hit ends the run' rules.")]
    public bool catchOnFirstHit = false;

    [Header("Audio (optional)")]
    public AudioSource sfxSource;
    public AudioClip growlClip;

    float gap;          // where the jackal is now
    float targetGap;    // where it is heading
    float cleanTimer;

    public float Gap => gap;

    void Awake() => Instance = this;

    void Start()
    {
        if (player == null && PlayerController.Instance != null)
            player = PlayerController.Instance.transform;

        gap = targetGap = followGap;
        Place();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (player == null || gm == null || !gm.IsPlaying) return;

        switch (CurrentState)
        {
            case State.CloseIn:
                cleanTimer += Time.deltaTime;
                if (cleanTimer >= recoverDelay)
                {
                    CurrentState = State.Retreat;
                    gm.ShowWarning(false);
                }
                break;

            case State.Retreat:
                targetGap = Mathf.MoveTowards(targetGap, followGap, retreatSpeed * Time.deltaTime);
                if (targetGap >= followGap) CurrentState = State.Follow;
                break;
        }

        gap = Mathf.MoveTowards(gap, targetGap, lungeSpeed * Time.deltaTime);
        Place();

        if (gap <= catchGap) gm.LoseGame("The jackal caught you!");
    }

    // Called by the player each time it hits an obstacle.
    public void OnPlayerStumble()
    {
        targetGap = catchOnFirstHit ? 0f : Mathf.Max(0f, targetGap - stumbleCost);
        CurrentState = State.CloseIn;
        cleanTimer = 0f;

        GameManager.Instance.ShowWarning(true);
        if (sfxSource != null && growlClip != null) sfxSource.PlayOneShot(growlClip);
    }

    void Place()
    {
        if (player == null) return;
        Vector3 p = transform.position;
        p.x = player.position.x - gap;
        transform.position = p;
    }
}
