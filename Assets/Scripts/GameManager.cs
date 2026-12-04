using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Runs the game loop: Ready -> Playing -> Won or Lost.
// Put this on an empty "GameManager" object in the Game scene.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State { Ready, Playing, Won, Lost }
    public State CurrentState { get; private set; } = State.Ready;
    public bool IsPlaying => CurrentState == State.Playing;

    // Frame the run started on, so the Space press that starts the run
    // does not also make the beetle jump.
    public int StartFrame { get; private set; } = -1;

    [Header("Goal")]
    [Tooltip("Distance in meters needed to reach the pyramids and win.")]
    public float goalDistance = 2000f;

    [Header("Panels")]
    [Tooltip("In-game instructions shown before the run starts.")]
    public GameObject readyPanel;
    public GameObject hudPanel;
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("HUD Text")]
    public TMP_Text scoreText;
    public TMP_Text distanceText;
    public TMP_Text highScoreText;
    public TMP_Text warningText;

    [Header("End Screen Text")]
    public TMP_Text winScoreText;
    public TMP_Text loseScoreText;
    public TMP_Text loseReasonText;

    [Header("Audio (optional)")]
    public AudioSource sfxSource;
    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioSource musicSource;

    [Header("Scenes")]
    public string mainMenuSceneName = "MainMenu";

    public float Distance { get; private set; }
    public int Score => Mathf.FloorToInt(Distance) + bonusPoints;

    const string HighScoreKey = "HighScore";
    int bonusPoints;
    int highScore;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
    }

    void Start()
    {
        SetActive(readyPanel, true);
        SetActive(hudPanel, true);
        SetActive(winPanel, false);
        SetActive(losePanel, false);
        ShowWarning(false);
        UpdateHud();
    }

    void Update()
    {
        switch (CurrentState)
        {
            case State.Ready:
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    StartRun();
                break;

            case State.Playing:
                // Distance only grows while actually moving (pauses during a stumble).
                Distance += Mathf.Max(0f, DifficultyDirector.Instance.WorldSpeed) * Time.deltaTime;
                UpdateHud();
                if (Distance >= goalDistance) WinGame();
                break;

            case State.Won:
            case State.Lost:
                if (Input.GetKeyDown(KeyCode.R)) Restart();
                if (Input.GetKeyDown(KeyCode.Escape)) LoadMainMenu();
                break;
        }
    }

    public void StartRun()
    {
        if (CurrentState != State.Ready) return;
        CurrentState = State.Playing;
        StartFrame = Time.frameCount;
        SetActive(readyPanel, false);
    }

    public void AddBonus(int points)
    {
        if (!IsPlaying) return;
        bonusPoints += points;
    }

    public void ShowWarning(bool show)
    {
        if (warningText != null) warningText.gameObject.SetActive(show);
    }

    public void WinGame()
    {
        if (!IsPlaying) return;
        CurrentState = State.Won;
        Distance = goalDistance;
        SaveHighScore();
        UpdateHud();
        ShowWarning(false);
        SetActive(winPanel, true);
        if (winScoreText != null) winScoreText.text = $"Score: {Score}\nBest: {highScore}";
        EndAudio(winClip);
    }

    public void LoseGame(string reason)
    {
        if (!IsPlaying) return;
        CurrentState = State.Lost;
        SaveHighScore();
        UpdateHud();
        ShowWarning(false);
        SetActive(losePanel, true);
        if (loseReasonText != null) loseReasonText.text = reason;
        if (loseScoreText != null)
            loseScoreText.text = $"Distance: {Distance:0} m\nScore: {Score}\nBest: {highScore}";
        EndAudio(loseClip);
    }

    // Hook these to UI buttons on the win and lose panels.
    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    public void LoadMainMenu() => SceneManager.LoadScene(mainMenuSceneName);

    void SaveHighScore()
    {
        if (Score > highScore)
        {
            highScore = Score;
            PlayerPrefs.SetInt(HighScoreKey, highScore);
            PlayerPrefs.Save();
        }
    }

    void UpdateHud()
    {
        if (scoreText != null) scoreText.text = $"Score {Score}";
        if (distanceText != null) distanceText.text = $"{Distance:0} / {goalDistance:0} m";
        if (highScoreText != null) highScoreText.text = $"Best {Mathf.Max(highScore, Score)}";
    }

    void EndAudio(AudioClip clip)
    {
        if (musicSource != null) musicSource.Stop();
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
