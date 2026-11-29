using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class DeathCanvasManager : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;

    private void Awake()
    {
        if (panel == null)
            panel = transform.Find("Panel")?.gameObject;

        Button[] buttons = GetComponentsInChildren<Button>(true);
        foreach (Button b in buttons)
        {
            if (b.name == "Restart-btn") restartButton = b;
            else if (b.name == "quit-btn") quitButton = b;
        }

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartScene);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        if (panel != null)
            panel.SetActive(false);

        Time.timeScale = 1f;
    }

    public void Show()
    {
        if (panel != null)
            panel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}