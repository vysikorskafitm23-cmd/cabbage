using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI collectiblesText;
    public GameObject      interactionPromptRoot;
    public TextMeshProUGUI interactionPrompt;

    [Header("Win Screen")]
    public GameObject      winPanel;
    public TextMeshProUGUI winTimeText;
    public Button          winRestartButton;

    [Header("Lose Screen")]
    public GameObject losePanel;
    public Button     loseRestartButton;

    void Start()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);
        SetPromptActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTimeChanged         += UpdateTimer;
            GameManager.Instance.OnCollectibleChanged  += UpdateCollectibles;
            GameManager.Instance.OnGameStateChanged    += HandleGameState;
        }

        winRestartButton.onClick.AddListener(Restart);
        loseRestartButton.onClick.AddListener(Restart);

        // Початковий стан лічильника
        UpdateCollectibles(0, 0);
        UpdateTimer(0);
    }

    void UpdateTimer(float time)
    {
        if (timerText == null) return;
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        timerText.text  = $"{minutes:00}:{seconds:00}";
        timerText.color = time > 0f && time <= 20f ? Color.red : Color.white;
    }

    void UpdateCollectibles(int collected, int total)
    {
        if (collectiblesText == null) return;
        collectiblesText.text = $"Капуста: {collected}/{total}";
    }

    void HandleGameState(GameManager.GameState state)
    {
        winPanel.SetActive(state == GameManager.GameState.Win);
        losePanel.SetActive(state == GameManager.GameState.Lose);

        if (state == GameManager.GameState.Win)
        {
            float remaining = GameManager.Instance.GetTimeRemaining();
            int   min       = Mathf.FloorToInt(remaining / 60f);
            int   sec       = Mathf.FloorToInt(remaining % 60f);
            winTimeText.text = $"Залишилось часу: {min:00}:{sec:00}";
        }
    }

    public void ShowInteractionPrompt(string text)
    {
        if (interactionPrompt != null) interactionPrompt.text = text;
        SetPromptActive(true);
    }

    public void HideInteractionPrompt() => SetPromptActive(false);

    void SetPromptActive(bool active)
    {
        if (interactionPromptRoot != null)
            interactionPromptRoot.SetActive(active);
        else if (interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(active);
    }

    void Restart()
    {
        GameManager.Instance?.RestartGame();
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTimeChanged        -= UpdateTimer;
            GameManager.Instance.OnCollectibleChanged -= UpdateCollectibles;
            GameManager.Instance.OnGameStateChanged   -= HandleGameState;
        }
    }
}
