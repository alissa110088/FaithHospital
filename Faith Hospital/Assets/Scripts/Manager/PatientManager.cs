 using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;


[DefaultExecutionOrder(-100)]
public class PatientManager : MonoBehaviour
{
    public List<List<State>> _layers = new List<List<State>>();
    public int _currentLayer = 1;

    [SerializeField] private List<CameraSettings> _cameraSettings;
    [SerializeField] private OrgansSO _organsToPut;
    [SerializeField] private OrganCollector _organCollector;
    [SerializeField] private int _layerCount = 7;
    [SerializeField] private EndScreen endScreen;

    [HideInInspector] public SurgicalGestureGuide[] hand;
    [HideInInspector] public SurgicalGestureGuide hammer;
    [HideInInspector] public SurgicalGestureGuide[] scalpel;
    [HideInInspector] public SurgicalGestureGuide[] stitch;
    [HideInInspector] public SurgicalGestureGuide chiffon;

    [HideInInspector] public Animator playerAnimator;
    public ChoicePatient choicePatient;
    public bool isInAfflction;
    public bool IsTransitioning { get; private set; } = true;

    private OrganLayerPairing currentLayerPairing;
    private int _numToInstantiate;
    private bool CameraWellPlaced = true;
    private CameraSettings _currentCameraSettings;
    private Dictionary<ToolsEnum, Tool> tools = new Dictionary<ToolsEnum, Tool>();
    private ToolsEnum toolInUsed;
    private float timer;
    [HideInInspector] public Canvas canvasOperation;

    public Func<float> OnOperationFinished;

    public static PatientManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        State._countGrouped = 0;
    }


    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DebugManager.instance.enableRuntimeUI = false;
        for (int i = 0; i < _layerCount; i++)
            _layers.Add(new List<State>());
    }

    void Start()
    {
        ChooseBody();
        Controller.OnInputValidate += UnlockNextLayer;
        Controller.OnInputValidateOrgan += UnlockNextLayer;
        StartCoroutine(WaitBeforeStart());
    }

    private IEnumerator WaitBeforeStart()
    {
        yield return new WaitForSeconds(0.5f);
        StartCoroutine(UpdateLayers());
    }

    private void Update()
    {
    }

    private void OnDisable()
    {
        Controller.OnInputValidate -= UnlockNextLayer;
        Controller.OnInputValidateOrgan -= UnlockNextLayer;
    }

    private void ChooseBody()
    {
        Bodies bodies = Bodies.Instance;
        
        if (bodies != null)
        {
            int ranIdx = Random.Range(0, bodies.bodies.Length - 1);
            GameObject body = bodies.bodies[ranIdx];
            body.SetActive(true);
            playerAnimator = bodies.animatorsBodies[ranIdx];
        }
    }
    
    public void AddTool(Tool tool, ToolsEnum type)
    {
        tools[type] = tool;
    }

    public void AddLayer(int pIndex, State pState)
    {
        if (pIndex < 0 || pIndex >= _layers.Count) return;
        if (_layers[pIndex].Contains(pState)) return;

        _layers[pIndex].Add(pState);

        pState.enabled = pIndex == _currentLayer - 1;
    }

    public void CheckTools()
    {
        foreach (KeyValuePair<ToolsEnum, Tool> tool in tools)
        {
            tool.Value.IsTurn = tool.Key == toolInUsed;
        }
    }

    public void RefreshCurrentTool()
    {
        isInAfflction = false;
        Controller.Instance.SwitchState(toolInUsed);
    }

    private IEnumerator UpdateLayers(bool isAfterAffliction = false)
    {
        IsTransitioning = true;
        foreach (CameraSettings camSettings in _cameraSettings)
        {
            if (camSettings.layer == _currentLayer)
            {
                _currentCameraSettings = camSettings;
                Camera.main.DOFieldOfView(_currentCameraSettings.fieldOfView, 1f);
                CameraWellPlaced = false;
                yield return StartCoroutine(CameraMovement());
                break;
            }
        }
        
        for (int i = 0; i < _layers.Count; i++)
        {
            if (_layers[i].Count == 0 && i == _currentLayer - 1)
            {
                toolInUsed = ToolsEnum.touch;
                Grab.AppearVisual("Layer"+_currentLayer);
            }
            else
            {
                foreach (State lObject in _layers[i])
                {
                    if (lObject == null)
                        continue;

                    if (i != _currentLayer - 1)
                    {
                        lObject.enabled = false;
                    }
                    else
                    {
                        lObject.toolImage = tools[lObject._tool].normalSprite;
                        lObject.enabled = true;
                        toolInUsed = lObject._tool;
                    }
                }
            }

            CheckTools();
            Controller.Instance.Refresh();
        }

        _organCollector.isNew = false;

        if (_organsToPut.organLayerPairings.Length == 0)
        {
            IsTransitioning = false;
            yield break;
        }

        foreach (OrganLayerPairing organs in _organsToPut.organLayerPairings)
        {
            if (organs.layer == _currentLayer)
            {
                if (isAfterAffliction)
                {
                    _organCollector.isNew = true;
                    IsTransitioning = false;
                    yield break;
                }

                currentLayerPairing = organs;
                _numToInstantiate = organs.num;
                _organCollector.InstantiateOrgan(organs.organ, organs.nameOrgan, organs.Nextlayer);
                IsTransitioning = false;
                yield break;
            }
        }
        
        IsTransitioning = false;
    }

    private IEnumerator CameraMovement()
    {
        timer += Time.deltaTime;
        
        while (!CameraWellPlaced && _currentCameraSettings != null)
        {
            Transform cam = Camera.main.transform;
            cam.localPosition = Vector3.MoveTowards(cam.localPosition, _currentCameraSettings.Position, Time.deltaTime * 5);

            if (Vector3.Distance(cam.localPosition, _currentCameraSettings.Position) < 0.01f)
            {
                cam.localPosition = _currentCameraSettings.Position;
                CameraShake.Instance.UpdatePos(cam.transform.position);
                CameraWellPlaced = true;
            }

            yield return null;
        }
    }
    
    public void AfflictionInterruption(DrawShape drawShape)
    {
        for (int i = 0; i < _layers.Count; i++)
        {
            foreach (State lObject in _layers[i])
            {
                if (lObject == null)
                    continue;
                lObject.enabled = false;
            }
        }

        isInAfflction = true;
        drawShape._state.enabled = true;
    }

    private void UnlockNextLayer(bool pIsGrouped, State _state = null)
    {
        if (pIsGrouped)
            return;

        if (_state._drawShape._nextLayer == -1)
        {
            _state.enabled = false;
            StartCoroutine(UpdateLayers(true));
            return;
        }

        currentLayerPairing = null;
        _currentLayer = _state._drawShape._nextLayer;
        StartCoroutine(UpdateLayers());
    }

    private void UnlockNextLayer(int pNextLayer)
    {
        if (currentLayerPairing != null && _numToInstantiate > 0)
        {
            _numToInstantiate--;
            _organCollector.InstantiateOrgan(currentLayerPairing.organ, currentLayerPairing.nameOrgan,
                currentLayerPairing.Nextlayer);
            return;
        }

        currentLayerPairing = null;
        _currentLayer = pNextLayer;
        StartCoroutine(UpdateLayers());
    }

    public bool HasRemainingGrouped(State current)
    {
        foreach (State s in _layers[_currentLayer - 1])
        {
            if (s != null && s != current && s._drawShape._groupped && !s.IsValidated)
                return true;
        }
        return false;
    }
    
    public IEnumerator OnSurgeryOver()
    {
        float toLoose = OnOperationFinished.Invoke();
        endScreen.gameObject.SetActive(true);
        yield return endScreen.Open(toLoose,  Mathf.RoundToInt(timer), GameManager.Instance.GetMoneyWon()) ;
    }
}