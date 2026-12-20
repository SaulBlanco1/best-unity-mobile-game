using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class LevelController : MonoBehaviour
{
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private Button returnToMenuButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Text deathsText;

    private int deaths;
    private bool isComplete;

    private void Awake()
    {
        returnToMenuButton.onClick.AddListener(ReturnToMenu);
        retryButton.onClick.AddListener(RetryLevel);
    }

    private void Start()
    {
        completionPanel.SetActive(false);
        deathsText.text = "CAÍDAS: 0";
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        returnToMenuButton.onClick.RemoveListener(ReturnToMenu);
        retryButton.onClick.RemoveListener(RetryLevel);
    }

    public void RegisterDeath()
    {
        if (isComplete)
        {
            return;
        }

        deaths++;
        deathsText.text = $"CAÍDAS: {deaths}";
    }

    public void CompleteLevel()
    {
        if (isComplete)
        {
            return;
        }

        isComplete = true;
        GameProgress.CompleteLevel(1);
        Time.timeScale = 0f;
        completionPanel.SetActive(true);
    }

    private static void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private static void RetryLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Level1");
    }
}
