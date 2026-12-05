using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the level:
///  - Resets the score to 0 when the level starts (the score asset used to keep
///    its value from the last time you played).
///  - Shows the Game Over panel when the player dies, freezes the game,
///    and handles the Retry and Main Menu buttons.
///  - Counts unlocked chests (each chest's Match Event calls ChestOpened).
///    When all of them are open, the Win panel is shown.
/// </summary>
public class MyGameManager : MonoBehaviour
{
    [Header("Score")]
    [Tooltip("The score asset the orange adds to.")]
    public IntData score;

    [Header("Game Over")]
    [Tooltip("The Game Over panel on the Canvas (starts hidden).")]
    public GameObject gameOverPanel;

    [Tooltip("Text on the panel that shows the final score.")]
    public TextMeshProUGUI finalScoreText;

    [Header("Win")]
    [Tooltip("The Win panel on the Canvas (starts hidden).")]
    public GameObject winPanel;

    [Tooltip("Text on the Win panel that shows the final score.")]
    public TextMeshProUGUI winScoreText;

    [Tooltip("How many chests must be unlocked to win.")]
    public int chestsToWin = 3;

    [Header("Both")]
    [Tooltip("The player, so movement can be turned off on Game Over.")]
    public MySimpleCharacterController player;

    [Tooltip("Scene to load for the Main Menu button (the path makes sure it's YOUR Start scene).")]
    public string mainMenuScene = "Assets/Scenes/UI/Start.unity";

    private bool isGameOver;
    private readonly HashSet<GameObject> openedChests = new HashSet<GameObject>();

    private void Awake()
    {
        Time.timeScale = 1f;
        if (score != null) score.UpdateValue(-score.Value);   // back to 0 (runs before the score text reads it)
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
    }

    /// <summary>Called by PlayerHealth's On Death event.</summary>
    public void ShowGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        if (player != null) player.SetCanMove(false);
        if (finalScoreText != null && score != null) finalScoreText.text = "Score: " + score.Value;
        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        Time.timeScale = 0f;   // freeze enemies and physics
    }

    /// <summary>
    /// Called by each chest's Match Event (when the right key goes in).
    /// A chest is only counted once, even if a key touches it again.
    /// </summary>
    public void ChestOpened(GameObject chest)
    {
        if (isGameOver) return;
        openedChests.Add(chest);
        if (openedChests.Count >= chestsToWin) ShowWin();
    }

    /// <summary>Shows the Win panel and freezes the game.</summary>
    public void ShowWin()
    {
        if (isGameOver) return;
        isGameOver = true;

        if (player != null) player.SetCanMove(false);
        if (winScoreText != null && score != null) winScoreText.text = "Score: " + score.Value;
        if (winPanel != null) winPanel.SetActive(true);

        Time.timeScale = 0f;
    }

    /// <summary>Retry / Play Again button: reloads this level.</summary>
    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Main Menu button: loads the Start scene.</summary>
    public void MainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }
}
