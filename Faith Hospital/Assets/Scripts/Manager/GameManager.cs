    using System;
    using System.Collections;
    using System.Collections.Generic;
    using TMPro.SpriteAssetUtilities;
    using Unity.VisualScripting;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.SceneManagement;
    using Random = UnityEngine.Random;

    public class GameManager : MonoBehaviour
    {
        [HideInInspector] public int energyToLoose;
        [SerializeField] private int minSecBetweenPatients;
        [SerializeField] private int maxSecBetweenPatients;
        public float howLongPerPatient;
        [SerializeField] private OperationDay operationDaySource;
        [SerializeField] private IrisTransition irisTransition;
        
        private Timer timer;


        [HideInInspector] public OperationDay operationDay;
        [HideInInspector] public PatientBloodLevel currentPatientBlood;

        [HideInInspector] public static List<OperationsSO> remainingSurgery = new List<OperationsSO>();
        [HideInInspector] public List<PatientBloodLevel> patientsBloodLevelList = new List<PatientBloodLevel>();

        public Action OnTimerEnded;

        private int debt;
        private float timeBeforeNext = Mathf.Infinity;
        private OperationsSO currentOperation;
        private MetaManager metaManager;
        private bool clicked;
        private SoundManager soundManager;
        public static GameManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)

            {
                Destroy(Instance.gameObject);
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);                  

            DebugManager.instance.enableRuntimeUI = false;
            OnTimerEnded += OnTimerDone;
            StartCoroutine(WaitTransi());
            
            soundManager = SoundManager.Instance;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
        }

        private IEnumerator WaitTransi()
        {
            clicked = true;
            yield return new WaitForSeconds(0.3f);
            yield return StartCoroutine(irisTransition.OpenEyes(false));
            clicked = false;
        }

        public void OnClickStart()
        {
            if(clicked) return;
            clicked = true;
            StartCoroutine(OnClickGameManager());
        }

        public IEnumerator OnClickGameManager()
        {
            yield return StartCoroutine(irisTransition.TransitionToMetaGame());
            yield return StartCoroutine(LoadScene("MetaGame", true));
            yield return StartCoroutine(irisTransition.OpenEyes(false));

            clicked = false;
        }

        public void StartGame()
        {
            PatientBloodLevel.onBloodDead += OnPatientDie;
            operationDay = Instantiate(operationDaySource);
            metaManager = MetaManager.Instance;
            metaManager.quotaManager.SetQuota(0);
            MetaManager.currentDay = 0;
            timer = metaManager.timer;
            timer.OnMetaLoaded();
            timer.StartTimer();
            soundManager.PlayAmbiantLoop(soundManager.ambient);                     
            StartCoroutine(metaManager.ChangeDay(remainingSurgery, patientsBloodLevelList));
        }

        public int GetMoneyWon()
        {
            return currentOperation.moneyWon;
        }

        public void HideTimer()
        {
            timer.gameObject.SetActive(false);
        }
        
        public void AppearTimer()
        {
            timer.gameObject.SetActive(true);
        }
        
        public void LoadMenuePause()
        {
            SceneManager.LoadScene("PauseMenue", LoadSceneMode.Additive);
        }

        public void UnloadMenuePause()
        {
            SceneManager.UnloadSceneAsync("PauseMenue");
        }
        

        public IEnumerator LoadMainMenuScene()
        {
            enabled = false; 
            StopAllCoroutines();
            PatientBloodLevel.onBloodDead -= OnPatientDie;

            remainingSurgery.Clear();
            patientsBloodLevelList.Clear();

            if (CanvasTImer.instance != null) CanvasTImer.instance.DestroyTimer();
            
            yield return StartCoroutine(irisTransition.TransitionToMetaGame());
            yield return StartCoroutine(LoadMainMenu());
        }

        private IEnumerator LoadMainMenu()
        {
            AsyncOperation metaLoader = SceneManager.LoadSceneAsync("MainMenue");
            while (!metaLoader.isDone)
            {
                yield return null;
            }
        }        
        
        public void OpEnded()
        {
            StartCoroutine(OperationEnded());
        }

        private IEnumerator OperationEnded()
        {
            debt -= currentOperation.moneyWon;
            remainingSurgery.Remove(currentOperation);
            patientsBloodLevelList.Remove(currentPatientBlood);
            AppearTimer();
            yield return StartCoroutine(irisTransition.TransitionToMetaGame());
            yield return StartCoroutine(LoadScene("MetaGame"));
            yield return StartCoroutine(irisTransition.OpenEyes(false));
            yield return new WaitForSeconds(0.3f);
        }
        
        public void RestartRun()
        {
            StartCoroutine(RestartRoutine());
        }

        private IEnumerator RestartRoutine()
        {
            Time.timeScale = 1f;
            State._countGrouped = 0;
            ResetRunData();  
            AsyncOperation op = SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            while (!op.isDone) yield return null;
            StartGame();
            
        }

        private void ResetRunData()
        {
            patientsBloodLevelList.Clear();
            remainingSurgery.Clear();
            currentPatientBlood = null;
            QuotaManager.Reset();
            operationDay = Instantiate(operationDaySource);
            OnTimerEnded -= OnTimerDone;
            PatientBloodLevel.onBloodDead -= OnPatientDie;
        }

        public IEnumerator StartLevel(OperationsSO operationDay)
        {
            if(clicked) yield break;
            clicked = true;
            int index = remainingSurgery.IndexOf(operationDay);
            currentPatientBlood = patientsBloodLevelList[index];
            currentOperation = operationDay;
            yield return StartCoroutine(irisTransition.TransitionToOperation());
            yield return StartCoroutine(LoadScene(operationDay.operationsSceneName));
        }

        private IEnumerator LoadScene(string pSceneName, bool pFirstLaunch = false)
        {
            AsyncOperation metaLoader = SceneManager.LoadSceneAsync(pSceneName);
            while (!metaLoader.isDone)
            {
                yield return null;
            }

            if (pSceneName == "MetaGame" && pFirstLaunch)
            {
                StartGame();
            }
            else if (pSceneName == "MetaGame")
            {
                timer.OnMetaLoaded();
                metaManager = MetaManager.Instance;
                
                metaManager.quotaManager.UpdateMoney(-debt);
                debt = 0;

                Debug.Log(operationDay.operationsSettings[MetaManager.currentDay - 1].poolOperation.Count == 0 );
                Debug.Log( remainingSurgery.Count == 0);
                Debug.Log( metaManager.quotaManager.QuotaMet());
                
                if ((operationDay.operationsSettings[MetaManager.currentDay - 1].poolOperation.Count == 0 &&
                    remainingSurgery.Count == 0) || metaManager.quotaManager.QuotaMet())
                {
                    Debug.Log("change day");
                    soundManager.StopSFX(soundManager.clock_Ticktack);
                    timer.StartTimer();
                    StartCoroutine(metaManager.ChangeDay(remainingSurgery, patientsBloodLevelList));
                }
                else
                {
                    metaManager.choicePatient.UpdatePanel(remainingSurgery);
                }
            }
            else if (pSceneName == "MainMenue")
            {
                soundManager.StopSFX(soundManager.clock_Ticktack);
                CanvasTImer.instance.DestroyTimer();
                Destroy(this);
            }
            else if (pSceneName == "EndGame")
            {
                soundManager.StopSFX(soundManager.clock_Ticktack);
                yield return StartCoroutine(irisTransition.OpenEyes(false));
            }
            else
            {
                timer.OnOperationLoaded();
                yield return StartCoroutine(irisTransition.OpenEyes(true));
                PatientManager.Instance.choicePatient.UpdatePanel(remainingSurgery);
                clicked = false;
            }
        }

        private void Update()
        {
            if (timeBeforeNext >= 0)
            {
                timeBeforeNext -= Time.deltaTime;
            }

            if (timeBeforeNext <= 0 && remainingSurgery.Count < 3)
            {
                
                List<OperationsSO> poolOperation = operationDay.operationsSettings[MetaManager.currentDay - 1].poolOperation;

                int randomIndex = Random.Range(0, poolOperation.Count);
                OperationsSO patient = poolOperation[randomIndex];
                
                operationDay.operationsSettings[MetaManager.currentDay - 1]
                    .poolOperation.Remove(patient);
                remainingSurgery.Add(patient);
                
                PatientBloodLevel patientBloodLevel = new PatientBloodLevel();
                patientsBloodLevelList.Add(patientBloodLevel);

                if (SceneManager.GetActiveScene().name == "MetaGame")
                {
                    metaManager.choicePatient.UpdatePanel(remainingSurgery);
                }

                else
                    PatientManager.Instance.choicePatient.UpdatePanel(remainingSurgery);

                ChooseTime();
            }

            for (int i = 0; i < patientsBloodLevelList.Count; i++)
            {
                patientsBloodLevelList[i].UpdateBloodLevel(Time.deltaTime);
            }
        }

        public void OnPatientDie(PatientBloodLevel patientBloodLevel = null)
        {
            bool wait = true;
            if (patientBloodLevel == null)
            {
                patientBloodLevel = currentPatientBlood;
                wait = false;
            }
            int index = patientsBloodLevelList.IndexOf(patientBloodLevel);
            patientsBloodLevelList.Remove(patientBloodLevel);
            OperationsSO tem = remainingSurgery[index];
            remainingSurgery.RemoveAt(index);
            int moneyLoss = 0;
            if (tem != null)
            {
                moneyLoss = tem.moneyWon / 3;
            }

            if (SceneManager.GetActiveScene().name == "MetaGame")
            {
                metaManager.quotaManager.UpdateMoney(-moneyLoss);

                if (operationDay.operationsSettings[MetaManager.currentDay - 1].poolOperation.Count == 0 &&
                    remainingSurgery.Count == 0)
                {
                    timer.StartTimer();
                    StartCoroutine(metaManager.ChangeDay(remainingSurgery, patientsBloodLevelList));
                }
                else
                {
                    metaManager.choicePatient.UpdatePanel(remainingSurgery);
                }
            }

            else
            {
                debt = moneyLoss;
                if (tem == currentOperation)
                    StartCoroutine(OnDieInOp(wait));
                else
                {
                    PatientManager.Instance.choicePatient.UpdatePanel(remainingSurgery);
                }
            }
        }

        private IEnumerator OnDieInOp(bool wait = true)
        {
            if(wait)
                yield return new WaitForSeconds(3f);
            yield return StartCoroutine(irisTransition.TransitionToMetaGame());
            yield return StartCoroutine(LoadScene("MetaGame"));
            yield return StartCoroutine(irisTransition.OpenEyes(false));
        }

        private void OnTimerDone()
        {
            soundManager.StopSFX(soundManager.clock_Ticktack);
            if (SceneManager.GetActiveScene().name == "MetaGame")
            {
                timer.StartTimer();
                StartCoroutine(metaManager.ChangeDay(remainingSurgery, patientsBloodLevelList));
            }
            else
                StartCoroutine(WaitForEndLoad());
        }

        private IEnumerator WaitForEndLoad()
        {
            yield return StartCoroutine(irisTransition.TransitionToMetaGame());
            yield return LoadScene("MetaGame");
            yield return StartCoroutine(irisTransition.OpenEyes(false));
            metaManager = MetaManager.Instance;
            StartCoroutine(metaManager.ChangeDay(remainingSurgery, patientsBloodLevelList));
            timer.StartTimer();
        }

        public void LoadFirstPatient()
        {
            OperationsSO patient = operationDay.operationsSettings[MetaManager.currentDay - 1]
                .poolOperation[0];
            operationDay.operationsSettings[MetaManager.currentDay - 1]
                .poolOperation.RemoveAt(0);
            remainingSurgery.Add(patient);

            PatientBloodLevel patientBloodLevel = new PatientBloodLevel();
            patientsBloodLevelList.Add(patientBloodLevel);

            metaManager.choicePatient.UpdatePanel(remainingSurgery);

            ChooseTime();
        }

        public void TheEnd()
        {
            enabled = false;          
            StopAllCoroutines();
            PatientBloodLevel.onBloodDead -= OnPatientDie;
            remainingSurgery.Clear();
            patientsBloodLevelList.Clear();
            if (CanvasTImer.instance != null) CanvasTImer.instance.DestroyTimer();

            StartCoroutine(LoadScene("EndGame"));
        }

        public void ChooseTime()
        {
            if (operationDay.operationsSettings[MetaManager.currentDay - 1].poolOperation.Count > 0)
                timeBeforeNext = Random.Range(minSecBetweenPatients, maxSecBetweenPatients);
            else
            {
                timeBeforeNext = Mathf.Infinity;
            }
        }

        private void OnDestroy()
        {
            OnTimerEnded -= OnTimerDone;
            PatientBloodLevel.onBloodDead -= OnPatientDie;
        }
    }