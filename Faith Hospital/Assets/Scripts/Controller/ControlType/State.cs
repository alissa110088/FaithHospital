using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public abstract class State : MonoBehaviour
{
    public static Action<InputManager, ToolsEnum> unlockState;

    public ToolsEnum _tool = ToolsEnum.all;
    
    protected static int _countGrouped = 0;

    public InputManager inputManager;
    public DrawShape _drawShape;

    protected bool _patternValidated;
    protected bool _canStart;
    private bool _registered;

    protected int _errorMargin = 25;
    protected int _currentErrorMargin = 0;

    protected Vector3 _currentPoint;
    protected Vector3 _nextPoint;
    protected float _totalDistance;
    
    protected List<Vector3> _points;

    protected float _range = 1f;
    
    protected InputSettings _inputSettings;

    protected virtual void Start()
    {
        if (_drawShape != null)
        {
            Debug.Log("Here " + gameObject.name);
            _tool = _drawShape._toolUsed;
            _inputSettings = _drawShape.inputSettings;
            _range = _inputSettings.MaxDistanceFromPoint;
        }
        else
        {
            Debug.Log("Wesh " + gameObject.name);
        }
    }

    //TODO jsp
    protected virtual void OnEnable()
    {
        if (_drawShape == null)
            return;
        
        foreach (SpriteRenderer i in _drawShape.visualFeedBack)
        {
            i.enabled = true;
        }
    }
    
    protected virtual void Update()
    {
    }

    protected bool CheckIfInRange(Vector3 pPosition, Vector3 pPoint)
    {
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
            Debug.Log("Operation Ended");
            StartCoroutine(PatientManager.Instance.OnSurgeryOver());
            return true;
        }

        return false;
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