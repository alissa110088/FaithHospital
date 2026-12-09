    using System;
    using System.Collections;
    using System.Collections.Generic;
    using TMPro.SpriteAssetUtilities;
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
        }

        public void OnClickGameManager()
        {
            Debug.Log("OnClickGameManager");
            StartCoroutine(LoadScene("MetaGame", true));
        }

        public void StartGame()
        {
            PatientBloodLevel.onBloodDead += OnPatientDie;
            operationDay = Instantiate(operationDaySource);
            metaManager = MetaManager.Instance;
            metaManager.quotaManager.SetQuota(0);
            MetaManager.currentDay = 0;
            timer = metaManager.timer;
            timer.StartTimer();
            StartCoroutine(metaManager.ChangeDay(remainingSurgery, patientsBloodLevelList));
        }

        public void LoadMenuePause()
        {
            SceneManager.LoadScene("PauseMenue", LoadSceneMode.Additive);
        }

        public void UnloadMenuePause()
        {
            SceneManager.UnloadSceneAsync("PauseMenue");
        }

        public void LoadMainMenuScene()
        {
            enabled = false; 
            StopAllCoroutines();
            PatientBloodLevel.onBloodDead -= OnPatientDie;

            remainingSurgery.Clear();
            patientsBloodLevelList.Clear();

            if (CanvasTImer.instance != null) CanvasTImer.instance.DestroyTimer();

            SceneManager.LoadScene("MainMenue");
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
            yield return StartCoroutine(LoadScene("MetaGame"));
            yield return new WaitForSeconds(0.3f);
        }

        public void StartLevel(OperationsSO operationDay)
        {
            int index = remainingSurgery.IndexOf(operationDay);
            currentPatientBlood = patientsBloodLevelList[index];
            currentOperation = operationDay;
            StartCoroutine(LoadScene(operationDay.operationsSceneName));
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
                metaManager = MetaManager.Instance;
                
                metaManager.quotaManager.UpdateMoney(-debt);
                debt = 0;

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
            else if (pSceneName == "MainMenue")
            {
                CanvasTImer.instance.DestroyTimer();
                Destroy(this);
            }
            else
            {
                PatientManager.Instance.choicePatient.UpdatePanel(remainingSurgery);
            }
        }

        private void Update()
        {
            if (timeBeforeNext >= 0)
            {
                timeBeforeNext -= Time.deltaTime;
            }

            if (timeBeforeNext <= 0)
            {
                OperationsSO patient = operationDay.operationsSettings[MetaManager.currentDay - 1]
                    .poolOperation[
                        Random.Range(0,
                            operationDay.operationsSettings[MetaManager.currentDay - 1].poolOperation.Count - 1)];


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

        private void OnPatientDie(PatientBloodLevel patientBloodLevel)
        {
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
                    StartCoroutine(OnDieInOp());
                else
                {
                    PatientManager.Instance.choicePatient.UpdatePanel(remainingSurgery);
                }
            }
        }

        private IEnumerator OnDieInOp()
        {
            yield return new WaitForSeconds(3f);
            Debug.Log("here");
            yield return StartCoroutine(LoadScene("MetaGame"));
        }

        private void OnTimerDone()
        {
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
            Debug.Log("here");
            yield return LoadScene("MetaGame");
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