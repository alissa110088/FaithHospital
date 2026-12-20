using UnityEngine;

public class PauseManager : MonoBehaviour
{
    private void Start()
    {
        Time.timeScale = 0f;
    }

    public void Return()
    {
        SoundManager.Instance.PlayRandomSFX(SoundManager.Instance.Ui_Click);
        Time.timeScale = 1f;
        GameManager.Instance.UnloadMenuePause();
    }

    public void Menue()
    {
        SoundManager.Instance.PlayRandomSFX(SoundManager.Instance.Ui_Click);
        Time.timeScale = 1f;
        StartCoroutine(GameManager.Instance.LoadMainMenuScene());
    }
}
