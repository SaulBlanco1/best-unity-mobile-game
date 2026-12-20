using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button closeOptionsButton;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Text progressText;

    private void Awake()
    {
        GameProgress.ApplySavedVolume();
        startButton.onClick.AddListener(StartGame);
        optionsButton.onClick.AddListener(OpenOptions);
        quitButton.onClick.AddListener(QuitGame);
        closeOptionsButton.onClick.AddListener(CloseOptions);
        optionsPanel.SetActive(false);
    }

    private void Start()
    {
        progressText.text = GameProgress.HasCompletedLevel(1)
            ? "NIVEL 1 COMPLETADO · PROGRESO GUARDADO"
            : "TU AVENTURA EMPIEZA AQUÍ";
    }

    private void OnDestroy()
    {
        startButton.onClick.RemoveListener(StartGame);
        optionsButton.onClick.RemoveListener(OpenOptions);
        quitButton.onClick.RemoveListener(QuitGame);
        closeOptionsButton.onClick.RemoveListener(CloseOptions);
    }

    private static void StartGame()
    {
        SceneManager.LoadScene("Level1");
    }

    private void OpenOptions()
    {
        optionsPanel.SetActive(true);
    }

    private void CloseOptions()
    {
        optionsPanel.SetActive(false);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
