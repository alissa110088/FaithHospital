using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    [Header("Scalpel")]
    [SerializeField] private AudioClip select_Tool_Scalpel;
    [SerializeField] private AudioClip inpt_Scalpelle_Process;
    [SerializeField] private AudioClip inpt_Scalpelle_Finish;
    
    [Header("Hammer")]
    [SerializeField] private AudioClip select_Tool_Marteau;
    [SerializeField] private AudioClip Inpt_Marteau_Smash;
    
    [Header("Needle")]
    [SerializeField] private AudioClip select_Tool_Aiguille;
    [SerializeField] private AudioClip inpt_Aiguille_Process;
    [SerializeField] private AudioClip inpt_Aiguille_Finish;
    
    [Header("Hand")]
    [SerializeField] private AudioClip select_Tool_Mains;
    [SerializeField] private AudioClip inpt_Mains;
    
    [Header("Tool box")]
    [SerializeField] private AudioClip slide_Tools_Open;
    [SerializeField] private AudioClip slide_Tools_Close;
    
    [Header("UI")]
    [SerializeField] private AudioClip[] Ui_Click;
    
    [Header("Clock")]
    [SerializeField] private AudioClip clock_Ticktack;
    [SerializeField] private AudioClip clock_Ding;
    
    [Header("Patient")]
    [SerializeField] private AudioClip[] grunt;
    [SerializeField] private AudioClip[] scream;
    
    [Header("Ambient")]
    [SerializeField] private AudioClip ambient;
    
    [Header("Music")]
    [SerializeField] private AudioClip music;
    
    [Header("Audio Source")]
    [SerializeField] private AudioSource audio_source_Music;
    [SerializeField] private AudioSource audio_source_Ambient;
    
    private List<AudioSource> audio_source_SFX = new List<AudioSource>();

    private int poolingStartNum = 5;
    
    public static SoundManager Instance { get; private set; }
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        PoolingSfx();
    }

    private void PoolingSfx()
    {
        for (int i = 0; i < poolingStartNum; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            audio_source_SFX.Add(source);
            source.enabled = false;
        }
    }

    public void PlaySFX(AudioClip clip, bool isLoop = false)
    {
        for (int i = 0; i < audio_source_SFX.Count; i++)
        {
            if (!audio_source_SFX[i].enabled)
            {
                audio_source_SFX[i].enabled = true;
                audio_source_SFX[i].loop = isLoop;
                audio_source_SFX[i].clip = clip;
                audio_source_SFX[i].Play();
                StartCoroutine(StartSFX(audio_source_SFX[i]));
                return;
            }
        }
        AudioSource source = gameObject.AddComponent<AudioSource>();
        audio_source_SFX.Add(source);
        source.loop = isLoop;
        source.clip = clip;
        source.Play();
        StartCoroutine(StartSFX(source));
    }

    public void StopSFX(AudioClip clip)
    {
        for (int i = 0; i < audio_source_SFX.Count; i++)
        {
            if (audio_source_SFX[i].enabled && audio_source_SFX[i].clip == clip)
            {
                audio_source_SFX[i].Stop();
                audio_source_SFX[i].clip = null;
                audio_source_SFX[i].enabled = false;
            }
        }
    }

    public void PlayMusicLoop(AudioClip clip)
    {
        audio_source_Music.clip = clip;
        audio_source_Music.loop = true; 
        audio_source_Music.Play();
    }
    
    public void PlayAmbiantLoop(AudioClip clip)
    {
        audio_source_Ambient.clip = clip;
        audio_source_Ambient.loop = true; 
        audio_source_Ambient.Play();
    }

    public void StopAmbiant()
    {
        audio_source_Ambient.Stop();
        audio_source_Ambient.clip = null;
    }

    public void StopMusic()
    {
        audio_source_Music.Stop();
        audio_source_Music.clip = null;
    }

    public void PlayMusicOnce(AudioClip clip)
    {
        audio_source_Music.clip = clip;
        audio_source_Music.Play();
    }

    public void PlayAmbiantOnce(AudioClip clip)
    {
        audio_source_Ambient.clip = clip;
        audio_source_Ambient.Play();
    }
    
    private IEnumerator StartSFX(AudioSource source)
    {
        while (source.isPlaying)
        {
            yield return null;
        }
        OnSFXEnded(source);
    }
    
    private void OnSFXEnded(AudioSource source)
    {
        source.Stop();
        source.clip = null;
        source.enabled = false;
    }
    
    
}
