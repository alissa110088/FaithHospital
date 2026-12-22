using System;
using System.Collections.Generic;
using UnityEngine;

public class DrawShape : MonoBehaviour
{
    public ToolsEnum _toolUsed;
    [SerializeField] private ControlState _controlState;
    public InputSettings inputSettings;
    
    [HideInInspector] public State _state;
    [SerializeField] private ParticleSystem[] particleToPlayWhenEnd;
    [SerializeField] private ParticleSystem[] particleToStopWhenEnd;
    [SerializeField] private int errorMargin = 25;
    
    public bool left;
    public SpriteRenderer[] visualFeedBack;
    
    public List<Vector3> points = new List<Vector3>();
    public bool isAffliction;
    [Header("ne remplir que si ce n'est pas une affliction")]
    public bool _groupped;
    public int _nextLayer;
    public bool isLast;
    private Camera cam;
    [HideInInspector] public List<Vector3> pointsUI = new List<Vector3>();
    
    private void OnEnable()
    {
        cam = VirtualCamera.Instance.GetComponent<Camera>();
        
        // Ne crée l'état qu'une seule fois
        if (_state == null)
        {
            switch (_controlState)
            {
                case ControlState.SwipeFollow: _state = gameObject.AddComponent<SwipeFollow>(); break;
                case ControlState.trace:       _state = gameObject.AddComponent<Trace>(); break;
                case ControlState.touch:       _state = gameObject.AddComponent<TouchInput>(); break;
            }
            _state._drawShape = this;

            if (_nextLayer == -1)
                _state.enabled = false;
        }

        _state.left = left;
        _state._errorMargin = errorMargin;
        _state._tool = _toolUsed;
        if (isAffliction)
            _nextLayer = -1;
    }

    public bool RebuildPointsUI()
    {
        pointsUI.Clear();
        
        RectTransform canvasRect = PatientManager.Instance.canvasOperation.transform as RectTransform;
        if (cam == null || canvasRect == null || points.Count < 2)
        {
            Debug.LogWarning($"[DrawShape] RebuildPointsUI impossible sur {name} : cam={cam != null} points={points.Count}", this);
            return false;
        }

        foreach (Vector3 point in points)
        {
            if (isAffliction)
            {
                Vector3 screenPosition = cam.WorldToScreenPoint(point);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, null,
                    out Vector2 uiPosition);
                pointsUI.Add(new Vector3(uiPosition.x, 0f, uiPosition.y));
            }
            else
            {
                cam = Camera.main;
                Vector3 screenPosition = cam.WorldToScreenPoint(point);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, null, out Vector2 uiPosition);
                pointsUI.Add(new Vector3(uiPosition.x, 0f, uiPosition.y));
            }
        }
        return true;
    }

    private void Start()
    {
        const string prefix = "Layer";
        string tag = gameObject.tag;

        if (tag.StartsWith(prefix) && int.TryParse(tag.Substring(prefix.Length), out int layer))
        {
            PatientManager.Instance.AddLayer(layer - 1, _state);
        }
    }

    private void OnDrawGizmos()
    {
        if (!(points.Count > 1))
            return;

        for (int i = 1; i < points.Count; i++)
        {
            Gizmos.DrawLine(points[i - 1], points[i]);

        }
    }
    
    public void OnFinishPlayParticle()
    {
        if (particleToPlayWhenEnd.Length > 0 && particleToPlayWhenEnd[0] != null)
        {
            foreach (ParticleSystem particle in particleToPlayWhenEnd)
            {
                particle.Play();
            }
        }
    }

    public void OnFinishStopParticle()
    {
        if (particleToStopWhenEnd.Length > 0 && particleToStopWhenEnd[0] != null)
        {
            foreach (ParticleSystem particle in particleToStopWhenEnd)
            {
                if(particle.isPlaying)
                    particle.Stop();
            }
        }
    }
}