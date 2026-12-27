using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    
    public const string MASTER = "MasterVolume";

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private GameObject killButton;
    
    private void Start()
    {
        Time.timeScale = 0f;
        if (SceneManager.GetActiveScene().name != "MainMenue" && SceneManager.GetActiveScene().name != "MetaGame")
        {
            killButton.SetActive(true);
        }
    }
    
    public void Return()
    {
        SoundManager.Instance.PlayRandomSFX(SoundManager.Instance.Ui_Click);
        Time.timeScale = 1f;
        GameManager.Instance.UnloadMenuePause();
    }
    
    public void SetVolume(Slider slider)
    {
        float value = slider.value;
        float db = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;
        mixer.SetFloat(MASTER, db);
        PlayerPrefs.SetFloat(MASTER, value);
    }

    public void KillPatient()
    {
        SoundManager.Instance.PlayRandomSFX(SoundManager.Instance.Ui_Click);
        Time.timeScale = 1f;
        GameManager.Instance.OnPatientDie();
        GameManager.Instance.UnloadMenuePause();
    }


    public void Menue()
    {
        SoundManager.Instance.PlayRandomSFX(SoundManager.Instance.Ui_Click);
        SoundManager.Instance.StopSFX(SoundManager.Instance.clock_Ticktack);
        Time.timeScale = 1f;
        StartCoroutine(GameManager.Instance.LoadMainMenuScene());
    }
}
