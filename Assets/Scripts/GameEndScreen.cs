using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Buttons on the end-of-round panel hook into these.
/// </summary>
public class GameEndScreen : MonoBehaviour
{
    public void Restart()
    {
        // The round ends with timeScale at 0. Reload without resetting it and the
        // fresh scene comes up frozen, so this has to happen before the load.
        Time.timeScale = 1f;
        GameTimeManager.gameHasEnded = false;
        PauseMenuManager.isPaused = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
