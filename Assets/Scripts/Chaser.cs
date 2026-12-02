using UnityEngine;

// AI COMPONENT 3: State-machine chaser (the jackal).
//  Follow  - waits just off-screen behind the beetle
//  CloseIn - after a stumble, runs up right behind the beetle
//  Retreat - after a stretch of clean running, drops back to Follow
// A second stumble while it is closing in = caught = you lose.
public class Chaser : MonoBehaviour
{
    public static Chaser Instance { get; private set; }

    public enum State { Follow, CloseIn, Retreat }
    public State CurrentState { get; private set; } = State.Follow;

    [Header("Target")]
    public Transform player;

    [Header("Distances (world units behind the beetle)")]
    public float followGap = 7f;
    public float closeGap = 2.2f;

    [Header("Behaviour")]
    public float moveSpeed = 4f;
    [Tooltip("Seconds of clean running before the jackal backs off.")]
    public float recoverTime = 8f;
    [Tooltip("Tick for strict 'any hit ends the run' rules from the proposal.")]
    public bool catchOnFirstHit = false;

    [Header("Audio (optional)")]
    public AudioSource sfxSource;
    public AudioClip growlClip;

    float cleanTimer;

    void Awake() => Instance = this;

    void Start()
    {
        if (player == null && PlayerController.Instance != null)
            player = PlayerController.Instance.transform;
        if (player == null) return;

        Vector3 p = transform.position;
        p.x = player.position.x - followGap;
        transform.position = p;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (player == null || gm == null || !gm.IsPlaying) return;

        float gap = CurrentState == State.CloseIn ? closeGap : followGap;
        float targetX = player.position.x - gap;

        Vector3 p = transform.position;
        p.x = Mathf.MoveTowards(p.x, targetX, moveSpeed * Time.deltaTime);
        transform.position = p;

        switch (CurrentState)
        {
            case State.CloseIn:
                cleanTimer += Time.deltaTime;
                if (cleanTimer >= recoverTime)
                {
                    CurrentState = State.Retreat;
                    gm.ShowWarning(false);
                }
                break;

            case State.Retreat:
                if (Mathf.Approximately(p.x, targetX)) CurrentState = State.Follow;
                break;
        }
    }

    public void OnPlayerStumble()
    {
        var gm = GameManager.Instance;
        if (catchOnFirstHit || CurrentState == State.CloseIn)
        {
            gm.LoseGame("The jackal caught you!");
            return;
        }

        CurrentState = State.CloseIn;
        cleanTimer = 0f;
        gm.ShowWarning(true);
        if (sfxSource != null && growlClip != null) sfxSource.PlayOneShot(growlClip);
    }
}
