using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class Trace : State
{
    private const float ReachThreshold = 0.1f;
    private float _currentDistance;

    private Vector2 _currentPos = Vector2.zero;
    private bool _start;
    private int _currentIndex = 1;

    private TraceSettings _traceSettings;
    private Camera _cam;
    private static bool inUse;

    private Camera Cam
    {
        get
        {
            if (_cam == null)
                _cam = Camera.main;
            return _cam;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        unlockState += OnStart;
        StartCoroutine(WaitBeforeShow());
    }

    private IEnumerator WaitBeforeShow()
    {
        if (_patternValidated) yield break;
        yield return new WaitForSeconds(0.4f);
        if (!_drawShape.RebuildPointsUI()) yield break;
        if (!isActiveAndEnabled) yield break;

        for (int i = 0; i < PatientManager.Instance.hand.Length; i++)
        {
            if (!PatientManager.Instance.hand[i].isPlaying)
            {
                _guide = PatientManager.Instance.hand[i];
                break;
            }
        }


        List<Vector3> pointsTem = new List<Vector3>();
        foreach (Vector3 point in _drawShape.pointsUI)
        {
            pointsTem.Add(new Vector3(point.x, point.z, 0));
        }

        _guide.SetWaypoints(pointsTem.ToArray());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (_guide != null)
            _guide.HideGuide();

        OnEndTouch();
        DisableImage(false, this);
        unlockState -= OnStart;
        _canStart = false;
        _start = false;
        Unsubscribe();
    }

    protected override void Start()
    {
        base.Start();
        _cam = Camera.main;

        if (!_drawShape.isActiveAndEnabled)
            return;

        Controller.OnInputValidate += DisableImage;
        _points = _drawShape.points;
        SetPosition(_points[0]);
        _traceSettings = _inputSettings as TraceSettings;
    }

    protected override void OnStart(InputManager pInputManager, ToolsEnum pTool)
    {
        base.OnStart(pInputManager, pTool);

        if (_patternValidated)
        {
            DisableImage(false, this);
        }

        if (pTool == _tool && !_patternValidated)
        {
            if (inputManager != null)
                return;

            inputManager = pInputManager;
            inputManager.onTouchingPos += OnTouchingScreen;
            inputManager.onToucheStart += OnTouchedScreen;
            inputManager.onToucheEnd += OnEndTouch;

            if (_drawShape == null) return;

            _points = _drawShape.points;
            CalculateTotalDistance();


            if (!_drawShape.isActiveAndEnabled)
            {
                return;
            }

            ResetToStart();
        }
        else if (inputManager != null)
        {
            _canStart = false;
            _start = false;
            Unsubscribe();
        }
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (inputManager == null)
            return;

        inputManager.onTouchingPos -= OnTouchingScreen;
        inputManager.onToucheStart -= OnTouchedScreen;
        inputManager.onToucheEnd -= OnEndTouch;

        _currentPoint = Vector3.zero;
        inputManager = null;
    }

    protected override void Update()
    {
        base.Update();
        if (_start)
            FollowPattern(_currentPos);
    }

    private void CalculateTotalDistance()
    {
        _totalDistance = 0f;
        _currentDistance = 0f;
        for (int i = 1; i < _points.Count; i++)
            _totalDistance += Vector3.Distance(Flat(_points[i - 1]), Flat(_points[i]));
    }

    private void OnTouchedScreen() => _start = true;

    private void OnTouchingScreen(Vector2 pCurrentPos) => _currentPos = pCurrentPos;

    private void OnEndTouch()
    {
        if(SoundManager.Instance != null &&  SoundManager.Instance.IsPlaying(SoundManager.Instance.inpt_Mains))
        {
            SoundManager.Instance.StopSFX(SoundManager.Instance.inpt_Mains);
        }
        inUse = false;
        _start = false;
        _canStart = false;
        _currentPos = Vector2.positiveInfinity;
        _currentErrorMargin = 0;
        ResetToStart();
    }

    private bool ScreenToCursorPlane(Vector2 screenPos, out Vector3 result)
    {
        Ray ray = Cam.ScreenPointToRay(screenPos);
        Plane plane = new Plane(Vector3.up, transform.position);

        if (plane.Raycast(ray, out float enter))
        {
            result = ray.GetPoint(enter);
            return true;
        }

        result = default;
        return false;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void FollowPattern(Vector2 pPosition)
    {
        if (_patternValidated || float.IsInfinity(pPosition.x) || float.IsInfinity(pPosition.y) ||
            !_drawShape.isActiveAndEnabled)
            return;

        if (!ScreenToCursorPlane(pPosition, out Vector3 worldPos))
            return;
        
        if( SoundManager.Instance != null &&!SoundManager.Instance.IsPlaying(SoundManager.Instance.inpt_Mains))
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.inpt_Mains);
        }

        Vector3 pos = transform.position;

        if (!_canStart && CheckIfInRange(worldPos, pos) && FlatDistance(pos, _points[0]) < ReachThreshold && !inUse)
        {
            if (flickerCor != null)
            {
                StopCoroutine(flickerCor);
                flickerCor = null;
            }

            predictImage.gameObject.SetActive(false);
            _canStart = true;
            inUse = true;
        }


        if (!_canStart)
            return;

        if (!CheckIfInRange(worldPos, pos))
        {
            Controller.OnInputNotValidate.Invoke();

            if (_currentErrorMargin < _errorMargin)
            {
                _currentErrorMargin++;
            }
            else
            {
                _currentErrorMargin = 0;
                ResetToStart();
                return;
            }
        }

        if (FlatDistance(pos, _points[_currentIndex]) < ReachThreshold)
        {
            if (_currentIndex >= _points.Count - 1)
            {
                EndPattern();
                return;
            }

            _currentIndex++;
            _currentPoint = _points[_currentIndex - 1];
            _nextPoint = _points[_currentIndex];
            _currentDistance += FlatDistance(_points[_currentIndex - 1], _points[_currentIndex]);
        }

        Vector3 target = new Vector3(_points[_currentIndex].x, transform.position.y, _points[_currentIndex].z);
        transform.position =
            Vector3.MoveTowards(transform.position, target, _traceSettings.speedMoving * Time.deltaTime);

        float progress = CalculateDistance(pos, _currentDistance);
        Controller.OnInputStepFinished?.Invoke(this, Vector3.zero, progress);
    }

    private void EndPattern()
    {
        _patternValidated = true;

        _drawShape.OnFinishPlayParticle();
        _drawShape.OnFinishStopParticle();

        if (CheckOperationEnded())
        {
            _guide?.HideGuide();
            return;
        }

        if (_drawShape._groupped && PatientManager.Instance.HasRemainingGrouped(this))
        {
            _guide.HideGuide();
            _patternValidated = true;
            Controller.OnInputValidate?.Invoke(true, this);
            _drawShape.OnFinishPlayParticle();
            _drawShape.OnFinishStopParticle();
            return;
        }

        _guide?.HideGuide();
        Controller.OnInputValidate.Invoke(false, this);
    }

    private void ResetToStart()
    {
        if (_points == null || _points.Count < 2)
            return;

        _currentIndex = 1;
        _currentPoint = _points[0];
        _nextPoint = _points[1];
        _currentDistance = 0f;
        SetPosition(_points[0]);
    }


    private void SetPosition(Vector3 p)
    {
        transform.position = new Vector3(p.x, transform.position.y, p.z);
    }

    private void DisableImage(bool lol, State state)
    {
        if (state != this || _drawShape == null)
            return;

        foreach (SpriteRenderer i in _drawShape.visualFeedBack)
            i.enabled = false;
    }
}