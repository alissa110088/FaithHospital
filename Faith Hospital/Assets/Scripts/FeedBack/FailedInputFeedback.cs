    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.Serialization;
    using UnityEngine.UI;
    using Random = UnityEngine.Random;

    public class FailedInputFeedback
        : MonoBehaviour
    {
        [FormerlySerializedAs("_failedSlider")] [SerializeField]
        private BloodGaugeFeedback failedSlider;

        [SerializeField] private int numEventDuringGame;
        [SerializeField] private DrawShape[] afflictions;
        [SerializeField] private List<ListObject> visualAffliction;

        private List<float> afflictionStage = new List<float>();
        private int afflictionIndex = 0;
        private CameraShake cam;
        public bool isInAfflictionStage = false;
        private int energyLostFromStart = 0;
        public PatientBloodLevel currentPatientBlood;
        private Animator playerAnimator;
        private String[] failTrigger = new[] { "TriggerTwitch", "TriggerSpasm", "TriggerEasterEgg" };
        private string deathTrigger = "TriggerDeath";
        private SoundManager soundManager;
        private float timer;

        private void Start()
        {
            soundManager = SoundManager.Instance;
            PatientManager.Instance.OnOperationFinished += OnOperationEnded;
            Controller.OnInputValidate += OnAfflictionFinished;
            
            failedSlider.PlayAppearAnimation();

            if (afflictions.Length > 0)
            {
                for (int i = 0; i < numEventDuringGame; i++)
                {
                    float num = Random.Range(0.1f, 0.99f); 
                    afflictionStage.Add(num);
                }
            }

            // if (afflictions.Length > 0)
            // {
            //     foreach (DrawShape affliction in afflictions)
            //     {
            //         affliction.enabled = false;
            //     }
            // }

            Controller.OnInputNotValidate += OnFailed;
            cam = Camera.main.GetComponent<CameraShake>();
            playerAnimator = PatientManager.Instance.playerAnimator;

            if (GameManager.Instance != null)
            {
                currentPatientBlood = GameManager.Instance.currentPatientBlood;
            }
            
            PatientBloodLevel.onBloodDead += OnDead;

            if (cam == null)
                Debug.Log("NO CAMERE SHAKE FOUND");
        }

        private void OnDestroy()
        {
            PatientManager.Instance.OnOperationFinished -= OnOperationEnded;
            Controller.OnInputValidate -= OnAfflictionFinished;
            Controller.OnInputNotValidate -= OnFailed;
            PatientBloodLevel.onBloodDead -= OnDead;
        }

        private void Update()
        {
            if (currentPatientBlood != null)
            {
                timer += Time.deltaTime;
                if (timer >= 5)
                {
                    timer = 0;
                    int rdm = Random.Range(1, 3);
                    if (rdm == 1)
                    {
                        soundManager.PlayRandomSFX(soundManager.grunt);
                    }
                }

                failedSlider.SetBloodNormalized(currentPatientBlood.currentBloodLevel);

                if (isInAfflictionStage || PatientManager.Instance.IsTransitioning)
                    return;

                if (afflictionStage == null)
                    return;
                for (int i = 0; i < afflictionStage.Count; i++)
                {
                    if (afflictionStage[i] >=  currentPatientBlood.currentBloodLevel - 0.05f &&
                        afflictionStage[i] <=currentPatientBlood.currentBloodLevel + 0.05f)
                    {
                        afflictionIndex = Random.Range(0, afflictions.Length);
                        afflictionStage.RemoveAt(i);

                        soundManager.PlayRandomSFX(soundManager.scream);
                        int numRandom = Random.Range(0, 2);
                        playerAnimator.SetTrigger(failTrigger[numRandom]);
                        
                        DrawShape affliction = afflictions[afflictionIndex];
                        affliction.enabled = true;
                        affliction.gameObject.SetActive(true);
                        affliction._state._errorMargin = 100;
                        State._countGrouped = 0;
                        affliction._state.ResetState();

                        affliction.enabled = true;
                        affliction.gameObject.SetActive(true);

                        if (visualAffliction[afflictionIndex].afflictionsVisual[0] != null)
                        {
                            foreach (GameObject visual in visualAffliction[afflictionIndex].afflictionsVisual)
                            {
                                
                                Debug.Log(visual.name);
                                visual.SetActive(true);
                            }
                        }

                        PatientManager.Instance.AfflictionInterruption(affliction);
                        isInAfflictionStage = true;
                        Controller.Instance.SwitchState(ToolsEnum.all);
                        break;
                    }
                }
            }
        }

        private void OnAfflictionFinished(bool pIsGrouped, State _state = null)
        {
            if (_state._drawShape._nextLayer == -1)
            {
                isInAfflictionStage = false;
                PatientManager.Instance.RefreshCurrentTool();

                if (visualAffliction[afflictionIndex].afflictionsVisual[0] != null)
                {
                    foreach (GameObject visual in visualAffliction[afflictionIndex].afflictionsVisual)
                    {
                        visual.SetActive(false);
                    }
                }
            }
        }

        private void OnFailed()
        {
            // if (isInAfflictionStage)
            //     return;

            if (currentPatientBlood != null)
                currentPatientBlood.OnFail();
            
            int numRandom =  Random.Range(0, 100);
            if(numRandom == 99)
                playerAnimator.SetTrigger(failTrigger[2]);
            else
            {
                numRandom = Random.Range(0, 2);
                playerAnimator.SetTrigger(failTrigger[numRandom]);
            }
            
            cam.StartShake();
            failedSlider.PlayDamageFeedback();
            
            foreach (AudioClip audio in soundManager.scream)
            {
                if (soundManager.IsPlaying(audio))
                {
                    return;
                }
            }
            
            soundManager.PlayRandomSFX(soundManager.scream);
        }

        private void OnDead(PatientBloodLevel bloodLevel)
        {
            if (bloodLevel == currentPatientBlood)
            {
                playerAnimator.SetTrigger(deathTrigger);
                if (isInAfflictionStage)
                {
                    foreach (GameObject visual in visualAffliction[afflictionIndex].afflictionsVisual)
                    {
                        visual.SetActive(false);
                    }
                    afflictions[afflictionIndex].gameObject.SetActive(false);
                }
            }
        }

        private float OnOperationEnded()
        {
            currentPatientBlood.BlockDownfall();
            return 1-currentPatientBlood.currentBloodLevel;
        }
    }