using UnityEngine;
using System.Collections;
using System.Collections.Generic;
public class TouchInput : State
{
    private const float RayLength = 100f;

    [Header("Debug Raycast")]
    [SerializeField] private bool _drawTouchRay = true;
    [SerializeField] private float _touchRayDuration = 0.5f;

    private bool _touchStarted;
    private bool _firtPos;
    public int[] countPoints;
    
    
    protected override void OnEnable()
    {
        base.OnEnable();
        unlockState += OnStart;
        StartCoroutine(WaitBeforeShow());
    }
    
    private IEnumerator WaitBeforeShow()
    {
        yield return new WaitForSeconds(0.4f);
        if (!isActiveAndEnabled || _patternValidated) yield break;
        if (!_drawShape.RebuildPointsUI()) yield break;
        _guide = PatientManager.Instance.hammer;


        List<Vector3> pointsTem = new List<Vector3>();
        foreach (Vector3 point in _drawShape.pointsUI)
        {
            pointsTem.Add(new Vector3(point.x, point.z, 0));
        }

        if (pointsTem.Count == 1)
        {
            pointsTem.Add(new Vector3(_drawShape.pointsUI[0].x, _drawShape.pointsUI[0].z, 0));
        }

        _guide.SetWaypoints(pointsTem.ToArray());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (_guide != null)
        _guide.HideGuide();
        unlockState -= OnStart;
        if (inputManager != null)
        {
            inputManager.onToucheStart -= TouchStarted;
            inputManager.onTouchingPos -= GetFirstPos;
            inputManager.onToucheEnd -= TouchEnded;

            inputManager = null;
        }

        DisableImage(false, this);
    }

    protected override  void Start()
    {
        base.Start();
        Controller.OnInputValidate += DisableImage;
        
    }

    protected override void OnStart(InputManager pInputManager, ToolsEnum pTool)
    {
        base.OnStart(pInputManager, pTool);
        if (pTool == _tool && !_patternValidated)
        {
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
            inputManager.onTouchingPos += GetFirstPos;
            inputManager.onToucheEnd += TouchEnded;
            if (!_drawShape.isActiveAndEnabled)
                return;

            _points = _drawShape.points;

            if (countPoints == null || countPoints.Length < _points.Count)
                countPoints = new int[_points.Count];
        }
        else if (inputManager != null)
        {
            inputManager.onToucheStart -= TouchStarted;
            inputManager.onTouchingPos -= GetFirstPos;
            inputManager.onToucheEnd -= TouchEnded;
            _points = null;
            inputManager = null;
        }
    }

    private void TouchStarted()
    {
        _touchStarted = true;
    }

    private void TouchEnded()
    {
        _touchStarted = false;
        _firtPos = false;
    }

    private void DrawTouchRay(Vector2 screenPos)
    {
        if (!_drawTouchRay || float.IsInfinity(screenPos.x) || float.IsInfinity(screenPos.y)|| _patternValidated)
            return;

        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        bool hit = Physics.Raycast(ray, out RaycastHit hitInfo, RayLength);
        Vector3 end = hit ? hitInfo.point : ray.origin + ray.direction * RayLength;
        Debug.DrawLine(ray.origin, end, hit ? Color.green : Color.red, _touchRayDuration);

        if (hit)
        {
            Debug.DrawLine(end + Vector3.left * 0.2f, end + Vector3.right * 0.2f, Color.yellow, _touchRayDuration);
            Debug.DrawLine(end + Vector3.up * 0.2f, end + Vector3.down * 0.2f, Color.yellow, _touchRayDuration);
        }
    }

    private void GetFirstPos(Vector2 pPosition)
    {
        DrawTouchRay(pPosition);

        if (!_touchStarted || _firtPos || float.IsInfinity(pPosition.x) || float.IsInfinity(pPosition.y) ||
            !_drawShape.isActiveAndEnabled)
            return;

        if (_points == null || _points.Count < 1)
            _points = _drawShape.points;

        if (_points == null || _points.Count < 1)
            return;

        if (countPoints == null || countPoints.Length != _points.Count)
            countPoints = new int[_points.Count];

        if(SoundManager.Instance != null && !SoundManager.Instance.IsPlaying(SoundManager.Instance.Inpt_Marteau_Smash))
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.Inpt_Marteau_Smash);
        }
        
        Camera cam = Camera.main;
        Ray ray = cam.ScreenPointToRay(pPosition);
        
        Plane plane = new Plane(-cam.transform.forward, _points[0]);
        
        plane.Raycast(ray, out float enter);
        
        Vector3 worldPos3 = ray.GetPoint(enter);

        _firtPos = true;
        
        int hitIndex = -1;
        
        for (int i = 0; i < _points.Count; i++)
        {
            if (!CheckIfInRange(worldPos3, _points[i])) continue;

            if (flickerCor != null)
            {
                StopCoroutine(flickerCor);
                flickerCor = null;
            }
            
            if (countPoints[i] == 0)
            {
                hitIndex = i;
                break;
            }

            if (hitIndex == -1) hitIndex = i;
        }

        if (hitIndex == -1) return;

        Controller.OnInputStepFinished.Invoke(this, pPosition, hitIndex);
        countPoints[hitIndex]++;

        foreach (int value in countPoints)
            if (value == 0)
                return;

        if (CheckOperationEnded())
        {
            if (_guide != null) _guide.HideGuide();
            _patternValidated = true;
            return;
        }

        _drawShape.OnFinishPlayParticle();
        _drawShape.OnFinishStopParticle();
        if (_drawShape._groupped)
        {
            _countGrouped--;
            if (_countGrouped > 0)
            {
                Controller.OnInputValidate.Invoke(true, this);
                _patternValidated = true;
                if (_guide != null) _guide.HideGuide();
                return;
            }
        }
        if (_guide != null) _guide.HideGuide();
        _patternValidated = true;
        Controller.OnInputValidate.Invoke(false, this);
    }

    private void DisableImage(bool pBool, State state)
    {
        if (state != this)
            return;

        foreach (SpriteRenderer i in _drawShape.visualFeedBack)
        {
            i.enabled = false;
        }
    }
}