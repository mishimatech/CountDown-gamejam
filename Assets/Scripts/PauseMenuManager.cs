using UnityEngine;

public class PauseMenuManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject pauseMenuUI;

    // A static variable means any other script can easily check if the game is paused 
    // by calling PauseMenuManager.isPaused
    public static bool isPaused = false;

    void Update()
    {
        // Once the round is over the game stays over - otherwise pausing and
        // resuming would set timeScale back to 1 and quietly restart play.
        if (GameTimeManager.gameHasEnded) return;

        // Check for the Escape key
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void ResumeGame()
    {
        pauseMenuUI.SetActive(false); // Hide the menu
        Time.timeScale = 1f;          // Unfreeze time
        isPaused = false;
    }

    public void PauseGame()
    {
        pauseMenuUI.SetActive(true);  // Show the menu
        Time.timeScale = 0f;          // Freeze time
        isPaused = true;
    }
}