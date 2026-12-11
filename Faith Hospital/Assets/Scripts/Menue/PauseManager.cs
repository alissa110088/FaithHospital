using UnityEngine;

public class PauseManager : MonoBehaviour
{
    private void Start()
    {
        Time.timeScale = 0f;
    }

    public void Return()
    {
        Time.timeScale = 1f;
        GameManager.Instance.UnloadMenuePause();
    }

    public void Menue()
    {
        Time.timeScale = 1f;
        StartCoroutine(GameManager.Instance.LoadMainMenuScene());
    }
}
