using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class SwipeFollow : State
{
    private bool _touching = false;

    private Vector3 _lastPos;
    private Vector3 _pos;
    private float _currentDistance;
    private bool isAffliction;

    private SwipeSettings _swipeSettings;

    public Vector3 pos
    {
        get => _pos;
        set
        {
            _lastPos = _pos;
            _pos = value;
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
        yield return new WaitForSeconds(0.4f);

        if (!_drawShape.RebuildPointsUI()) yield break;

        if (_drawShape.isAffliction)
        {
            if (PatientManager.Instance.chiffon.isPlaying)
                PatientManager.Instance.chiffon.HideGuide();
            _guide = PatientManager.Instance.chiffon;
        }
        else if (_tool == ToolsEnum.scalpel)
        {
            for (int i = 0; i < PatientManager.Instance.scalpel.Length; i++)
            {
                if (!PatientManager.Instance.scalpel[i].isPlaying)
                {
                    _guide = PatientManager.Instance.scalpel[i];
                    break;
                }
            }
        }
        else
        {
            bool allPlaying = true;
            for (int i = 0; i < PatientManager.Instance.stitch.Length; i++)
            {
                if (!PatientManager.Instance.stitch[i].isPlaying)
                {
                    _guide = PatientManager.Instance.stitch[i];
                    allPlaying = false;
                    break;
                }
            }

            if (allPlaying)
            {
                PatientManager.Instance.stitch[0].HideGuide();
                _guide = PatientManager.Instance.stitch[0];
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
        unlockState -= OnStart;
        Controller.OnInputValidate -= DisableImage;
        _canStart = false;
        if (inputManager != null)
        {
            inputManager.onToucheStart -= TouchStarted;
            inputManager.onToucheEnd -= TouchEnded;
            inputManager.onTouchingPos -= OnSwipeStarted;
            inputManager = null;
        }

        DisableImage(false, this);
    }

    protected override void Start()
    {
        base.Start();
        Controller.OnInputValidate += DisableImage;

        _swipeSettings = _inputSettings as SwipeSettings;
    }

    protected override void OnStart(InputManager pInputManager, ToolsEnum pTool)
    {
        base.OnStart(pInputManager, pTool);

        if (_patternValidated)
        {
            DisableImage(false, this);
        }

        if (pTool == _tool || pTool == ToolsEnum.all && !_patternValidated)
        {
            if (pTool == ToolsEnum.all && !_drawShape.isAffliction)
            {
                return;
            }

            if (inputManager != null)
            {
                return;
            }

            if (_drawShape._groupped)
            {
                _countGrouped++;
            }

            inputManager = pInputManager;
            inputManager.onToucheStart += TouchStarted;
            inputManager.onToucheEnd += TouchEnded;
            inputManager.onTouchingPos += OnSwipeStarted;

            if (_drawShape.isActiveAndEnabled)
            {
                _points = _drawShape.points;

                _drawShape.RebuildPointsUI();
                if (_drawShape.isAffliction)
                    _points = _drawShape.pointsUI;

                isAffliction = _drawShape.isAffliction;
                
                CalculateTotalDistance();
            }


            TouchStarted();
        }
        else if (inputManager != null)
        {
            _canStart = false;
            inputManager.onToucheStart -= TouchStarted;
            inputManager.onToucheEnd -= TouchEnded;
            inputManager.onTouchingPos -= OnSwipeStarted;
            inputManager = null;
            _points = null;
        }
    }

    private void CalculateTotalDistance()
    {
        _totalDistance = 0f;
        _currentDistance = 0f;
        Debug.Log(_points.Count);
        for (int i = 1; i < _points.Count; i++)
        {
            _totalDistance += Vector3.Distance(Flat(_points[i - 1]), Flat(_points[i]));
            Debug.Log( Vector3.Distance(Flat(_points[i - 1]), Flat(_points[i])));
        }


        Debug.Log(_totalDistance + "total distance" + gameObject.name);
    }

    public void TouchStarted()
    {
        if (!_drawShape.isActiveAndEnabled)
            return;

        _currentPoint = _points[0];
        _nextPoint = _points[_points.IndexOf(_currentPoint) + 1];
        _touching = true;
    }

    private void TouchEnded()
    {
        if (_tool == ToolsEnum.needle)
        {
            SoundManager.Instance.StopSFX(SoundManager.Instance.inpt_Aiguille_Process);
        }
        else
        {
            SoundManager.Instance.StopSFX(SoundManager.Instance.inpt_Scalpelle_Process);
        }

        if (!_drawShape.isActiveAndEnabled)
            return;

        _touching = false;
        _canStart = false;
        _currentPoint = _points[0];
        _nextPoint = _points[_points.IndexOf(_currentPoint) + 1];
    }

    private static float DistancePointToSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        Vector3 ap = p - a;

        float abLengthSq = ab.sqrMagnitude;

        if (abLengthSq < Mathf.Epsilon)
            return ap.magnitude;

        float t = Vector3.Dot(ap, ab) / abLengthSq;

        if (t < 0f)
        {
            return ap.magnitude;
        }

        if (t > 1f)
        {
            return (p - b).magnitude;
        }

        Vector3 closestPoint = a + t * ab;
        return (p - closestPoint).magnitude;
    }

    private void OnSwipeStarted(Vector2 pPos)
    {
        if (!_touching || float.IsInfinity(pPos.x) || float.IsInfinity(pPos.y) || _patternValidated)
            return;

        Debug.Log("started");
        Vector3 worldPos3;

        if (!isAffliction)
        {
            if (_tool == ToolsEnum.needle &&
                !SoundManager.Instance.IsPlaying(SoundManager.Instance.inpt_Aiguille_Process))
            {
                SoundManager.Instance.PlaySFX(SoundManager.Instance.inpt_Aiguille_Process, true);
            }
            else if (!SoundManager.Instance.IsPlaying(SoundManager.Instance.inpt_Scalpelle_Process) &&
                     _tool == ToolsEnum.scalpel)
            {
                SoundManager.Instance.PlaySFX(SoundManager.Instance.inpt_Scalpelle_Process, true);
            }

            Ray ray = Camera.main.ScreenPointToRay(pPos);
            Plane plane = new Plane(Vector3.up, _drawShape.transform.position);
            if (!plane.Raycast(ray, out float enter))
                return;

            worldPos3 = ray.GetPoint(enter);
        }

        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                PatientManager.Instance.canvasOperation.transform as RectTransform,
                pPos,
                null,
                out Vector2 localPosition
            );

            worldPos3 = new Vector3(
                localPosition.x,
                0f,
                localPosition.y
            );
        }


        Debug.Log(_points == null || _points[0] == null);
        if (_points == null || _points[0] == null)
            return;

        if (!_canStart && CheckIfInRange(worldPos3, _points[0]))
        {
            if (flickerCor != null)
            {
                StopCoroutine(flickerCor);
                flickerCor = null;
            }

            predictImage.gameObject.SetActive(false);
            _canStart = true;
            _pos = _lastPos = worldPos3;
            _currentErrorMargin = 0;
        }

        else if (!_canStart)
        {
            return;
        }

        Debug.Log(Flat(worldPos3 - _pos).sqrMagnitude < 0.01f);
        if (Flat(worldPos3 - _pos).sqrMagnitude < 0.01f)
            return;

        pos = worldPos3;
        Vector3 dir = Flat(_lastPos - pos).normalized;
        Vector3 dirPoints = Flat(_points[_points.IndexOf(_currentPoint) + 1] - _currentPoint).normalized;

        dir = new Vector3(Mathf.Abs(dir.x), 0f, Mathf.Abs(dir.z));
        dirPoints = new Vector3(Mathf.Abs(dirPoints.x), 0f, Mathf.Abs(dirPoints.z));


        float dot = Vector3.Dot(dir, dirPoints);
        bool sameDirection = dot > _swipeSettings.DirectionRange;
        float distancePointToSegment =
            DistancePointToSegment(Flat(_points[_points.IndexOf(_currentPoint) + 1]), Flat(_currentPoint), Flat(pos));

        Debug.Log("MATHHH");
        //Checks if went to first point
        if (sameDirection && Mathf.Abs((worldPos3.x - _points[_points.IndexOf(_currentPoint) + 1].x)) < _range &&
            Mathf.Abs((worldPos3.z - _points[_points.IndexOf(_currentPoint) + 1].z)) < _range &&
            distancePointToSegment < _swipeSettings.howFarFromSegmentMax)
        {
            if (_currentPoint == _points[^2])
            {
                Debug.Log("Finish");
                if (CheckOperationEnded())
                {
                    _guide.HideGuide();
                    Controller.OnInputValidate?.Invoke(true, this);
                    _patternValidated = true;
                    return;
                }

                if (_drawShape._groupped)
                {
                    _countGrouped--;
                    if (_countGrouped > 0)
                    {
                        _guide.HideGuide();
                        Controller.OnInputValidate.Invoke(true, this);
                        _drawShape.OnFinishPlayParticle();
                        _drawShape.OnFinishStopParticle();
                        _patternValidated = true;
                        return;
                    }
                }

                _guide.HideGuide();
                _drawShape.OnFinishPlayParticle();
                _drawShape.OnFinishStopParticle();
                Controller.OnInputValidate.Invoke(false, this);
                _patternValidated = true;
            }
            else
            {
                Debug.Log("point atteint");
                _currentDistance += Vector3.Distance(_currentPoint, _points[_points.IndexOf(_currentPoint) + 1]);
                _currentPoint = _points[_points.IndexOf(_currentPoint) + 1];
                _nextPoint = _points[_points.IndexOf(_currentPoint) + 1];
            }
        }
        else if (sameDirection && distancePointToSegment < _swipeSettings.howFarFromSegmentMax)
        {
            Debug.Log("continue");
            Debug.Log(_totalDistance);
            float progress = CalculateDistance(worldPos3, _currentDistance);
            Debug.Log(progress);


            Controller.OnInputStepFinished?.Invoke(this, Vector3.zero, progress);
            return;
        }
        //Checks if goes to the wrong direction 
        else if (_currentErrorMargin == _errorMargin)
        {
            Debug.Log("reset");
            Controller.OnInputNotValidate?.Invoke();
            _currentPoint = _points[0];
            _nextPoint = _points[_points.IndexOf(_currentPoint) + 1];
            _currentErrorMargin = 0;
            TouchEnded();
        }
        else
        {
            Debug.Log("erreur");
            Controller.OnInputNotValidate?.Invoke();
            _currentErrorMargin++;
        }
    }

    public override void ResetState()
    {
        base.ResetState();
        _touching = false;
        _currentDistance = 0f;
    }

    private void DisableImage(bool pBool, State state)
    {
        if (state != this)
            return;

        foreach (SpriteRenderer i in _drawShape.visualFeedBack)
        {
            if (i != null)
                i.enabled = false;
        }
    }
}