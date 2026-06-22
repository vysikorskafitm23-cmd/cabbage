using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Керує стартовим меню та паузою.
/// Знаходить кнопки у ієрархії по імені та підключає їх автоматично.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject startMenuPanel;
    public GameObject pauseMenuPanel;

    bool _gameStarted;

    void Awake()
    {
        // Ігру заморожуємо одразу — поки гравець не натиснув «ГРАТИ»
        Time.timeScale   = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    void Start()
    {
        if (startMenuPanel != null) startMenuPanel.SetActive(true);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged += OnGameStateChanged;

        // Підключаємо кнопки по імені — не потрібна ручна прив'язка в інспекторі
        WireButton("PlayButton",         OnPlayButton);
        WireButton("ResumeButton",       ResumeGame);
        WireButton("PauseRestartButton", RestartGame);
        WireButton("QuitButton",         QuitGame);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnGameStateChanged -= OnGameStateChanged;
    }

    void Update()
    {
        if (!_gameStarted) return;
        // ESC не працює після кінця гри (Win/Lose)
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive()) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (pauseMenuPanel != null && pauseMenuPanel.activeSelf)
                ResumeGame();
            else
                PauseGame();
        }
    }

    // ── Публічні дії (кнопки) ─────────────────────────────────────────────────

    public void OnPlayButton()
    {
        _gameStarted = true;
        if (startMenuPanel != null) startMenuPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

        Time.timeScale   = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        GameManager.Instance?.StartGame();
    }

    public void PauseGame()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
        Time.timeScale   = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    public void ResumeGame()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        Time.timeScale   = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ── Реакція на стан гри ───────────────────────────────────────────────────

    void OnGameStateChanged(GameManager.GameState state)
    {
        // Коли гра закінчилась — ховаємо паузу
        if (state == GameManager.GameState.Win || state == GameManager.GameState.Lose)
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        }
    }

    // ── Пошук кнопки у всій ієрархії ─────────────────────────────────────────

    void WireButton(string btnName, UnityEngine.Events.UnityAction action)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name != btnName) continue;
            var btn = t.GetComponent<Button>();
            if (btn != null) { btn.onClick.AddListener(action); return; }
        }
    }
}
