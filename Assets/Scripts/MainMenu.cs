using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Title screen. Put this on an empty "MenuController" object in the MainMenu scene
// and hook the buttons' OnClick to Play, ToggleInstructions and Quit.
public class MainMenu : MonoBehaviour
{
    public string gameSceneName = "Game";
    public GameObject instructionsPanel;
    public TMP_Text highScoreText;

    void Start()
    {
        Time.timeScale = 1f;
        if (instructionsPanel != null) instructionsPanel.SetActive(false);
        if (highScoreText != null)
            highScoreText.text = $"Best: {PlayerPrefs.GetInt("HighScore", 0)}";
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return)) Play();
        if (Input.GetKeyDown(KeyCode.Escape) && instructionsPanel != null && instructionsPanel.activeSelf)
            instructionsPanel.SetActive(false);
    }

    public void Play() => SceneManager.LoadScene(gameSceneName);

    public void ToggleInstructions()
    {
        if (instructionsPanel != null) instructionsPanel.SetActive(!instructionsPanel.activeSelf);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
