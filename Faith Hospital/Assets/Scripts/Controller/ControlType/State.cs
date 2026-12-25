using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;
using UnityEngine.UI;

public abstract class State : MonoBehaviour
{
    public static Action<InputManager, ToolsEnum> unlockState;

    public ToolsEnum _tool = ToolsEnum.all;

    public static int _countGrouped = 0;

    public InputManager inputManager;
    public DrawShape _drawShape;

    public bool IsValidated => _patternValidated;
    protected bool _patternValidated;
    public bool _canStart;
    private bool _registered;

    public int _errorMargin = 25;
    protected int _currentErrorMargin = 0;

    protected Vector3 _currentPoint;
    protected Vector3 _nextPoint;

    private float zFeedback = 4f;
    protected float _totalDistance;
    private float positionFeedback = -0.45f;
    
    public List<Vector3> _points;

    protected float _range = 1f;
    protected SurgicalGestureGuide _guide;
    
    protected InputSettings _inputSettings;

    protected SpriteRenderer predictImage;

    protected Coroutine flickerCor;

    public Sprite toolImage;

    public bool left;
    
    protected virtual void Start()
    {
        if (_drawShape != null)
        {
            _tool = _drawShape._toolUsed;
            _inputSettings = _drawShape.inputSettings;
            _range = _inputSettings.MaxDistanceFromPoint;
        }
    }

    //TODO jsp
    protected virtual void OnEnable()
    {
        if (predictImage == null)
        {
            GameObject image = new GameObject("FeedbackPrevisualisation");
            predictImage = image.AddComponent<SpriteRenderer>();
            predictImage.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            predictImage.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
            predictImage.gameObject.SetActive(false);
            predictImage.transform.SetParent(gameObject.transform);
        }

        if (_drawShape == null)
            return;

        _currentErrorMargin = 0;
        _canStart = false;

        if (_drawShape.visualFeedBack.Length > 0 && _drawShape.visualFeedBack[0] != null)
        {
            foreach (SpriteRenderer i in _drawShape.visualFeedBack)
            {
                i.enabled = true;
            }
        }
    }
    
    protected virtual void Update()
    {
    }

    public void ShowPredict()
    {
        // if (predictImage.sprite == null)
        // {
        //     predictImage.sprite = toolImage;
        // }
        //
        // Vector3 point = _drawShape.points[0];
        // predictImage.transform.position = point;
        // predictImage.transform.position = new Vector3(transform.position.x - Vector3.right.x * positionFeedback, zFeedback, transform.position.z);
        //
        // if (flickerCor != null)
        // {
        //     predictImage.gameObject.SetActive(false);
        //     StopCoroutine(flickerCor);
        //     flickerCor = null;
        // }
        //
        // predictImage.gameObject.SetActive(true);
        //
        // flickerCor = StartCoroutine(Flicker());
    }

    private IEnumerator Flicker()
    {
        predictImage.DOColor(new Color(1, 1, 1, 0), 0.5f);
        yield return new WaitForSeconds(0.5f);
        predictImage.DOColor(new Color(1, 1, 1, 1), 0.5f);
        yield return new WaitForSeconds(0.5f);
        flickerCor = null;
        flickerCor = StartCoroutine(Flicker());
    }

    protected bool CheckIfInRange(Vector3 pPosition, Vector3 pPoint)
    {
        
        Debug.Log(Mathf.Abs((pPosition.x - pPoint.x)) + "range" + _range);
        if (Mathf.Abs((pPosition.x - pPoint.x)) < _range && Mathf.Abs((pPosition.z - pPoint.z)) < _range)
        {
            return true;
        }

        return false;
    }

    //A faire un truc
    protected virtual void OnStart(InputManager pInputManager, ToolsEnum pTool)
    {
    }

    protected bool CheckOperationEnded()
    {
        if (_drawShape.isLast)
        {
            StartCoroutine(PatientManager.Instance.OnSurgeryOver());
            return true;
        }

        return false;
    }

    public virtual void ResetState()
    {
        _patternValidated = false;
        _canStart = false;
        _currentErrorMargin = 0;
        _points = null;
    }
    
    protected float CalculateDistance(Vector3 worldPos3, float _currentDistance)
    {
        float segLen = Vector3.Distance(Flat(_currentPoint),  Flat(_nextPoint));
        float remainingOnSeg = Vector3.Distance( Flat(worldPos3), Flat(_nextPoint));
        float doneOnSeg = Mathf.Clamp(segLen - remainingOnSeg, 0f, segLen);
        float progress = (_currentDistance + doneOnSeg) / _totalDistance;
        return progress;
    }
    
    protected Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}