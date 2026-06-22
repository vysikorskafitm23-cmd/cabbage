using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Settings")]
    public float timeLimit = 120f;

    private int   totalCollectibles;
    private int   collectedCount;
    private float timeRemaining;
    private GameState currentState;

    // Реєстрація через список — без FindObjects* та без deprecation warnings
    private static readonly List<Collectible> _registered = new List<Collectible>();
    public static void Register(Collectible c)   { if (!_registered.Contains(c)) _registered.Add(c); }
    public static void Unregister(Collectible c) { _registered.Remove(c); }

    // Menu — до натискання «ГРАТИ»; Playing — гра активна; Win/Lose — кінець
    public enum GameState { Menu, Playing, Win, Lose }

    public event System.Action<int, int>  OnCollectibleChanged;
    public event System.Action<float>     OnTimeChanged;
    public event System.Action<GameState> OnGameStateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        // Не запускаємо таймер одразу — MenuManager викличе StartGame() після ГРАТИ
        SetState(GameState.Menu);
    }

    void Update()
    {
        if (currentState != GameState.Playing) return;

        timeRemaining -= Time.deltaTime;
        OnTimeChanged?.Invoke(timeRemaining);

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            SetState(GameState.Lose);
        }
    }

    // ── Публічні методи ────────────────────────────────────────────────────────

    /// <summary>Викликається MenuManager після кнопки «ГРАТИ».</summary>
    public void StartGame()
    {
        totalCollectibles = _registered.Count;
        collectedCount    = 0;
        timeRemaining     = timeLimit;
        _registered.RemoveAll(c => c == null); // прибираємо знищені об'єкти
        totalCollectibles = _registered.Count;
        SetState(GameState.Playing);
        OnCollectibleChanged?.Invoke(0, totalCollectibles);
    }

    public void CollectItem()
    {
        collectedCount++;
        OnCollectibleChanged?.Invoke(collectedCount, totalCollectibles);

        if (collectedCount >= totalCollectibles)
            SetState(GameState.Win);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public bool  IsGameActive()      => currentState == GameState.Playing;
    public float GetTimeRemaining()  => timeRemaining;
    public int   GetCollected()      => collectedCount;
    public int   GetTotal()          => totalCollectibles;

    // ── Внутрішнє ─────────────────────────────────────────────────────────────

    void SetState(GameState state)
    {
        currentState = state;
        OnGameStateChanged?.Invoke(state);

        if (state == GameState.Win || state == GameState.Lose)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
            Time.timeScale   = 0f;
        }
    }
}
