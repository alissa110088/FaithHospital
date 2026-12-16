using System.Collections;
using UnityEditor;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class IncisionGuide : MonoBehaviour
{
    [Header("Points du chemin (Point A -> Point B)")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private bool showOnStart = true;
    [SerializeField] private bool followPointsInRealtime = true;

    [Header("Réglages Visuels")]
    [SerializeField] private Color normalColor = new Color(0.95f, 0.9f, 0.85f, 1f);
    [SerializeField] private Color activeColor = new Color(0.85f, 0.12f, 0.12f, 1f);
    [SerializeField] private float normalScrollSpeed = -1.5f;
    [SerializeField] private float activeScrollSpeed = -3.5f;
    [SerializeField] private float dashDensityPerMeter = 15f;
    [SerializeField] private Material _material;

    
    [Header("Animation Apparition / Disparition")]
    public float revealDuration = 2f;
    [SerializeField] private AnimationCurve revealCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    private LineRenderer lineRenderer;
    private Material runtimeMat;
    private Coroutine animRoutine;

    private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
    private static readonly int DashCountID = Shader.PropertyToID("_DashCount");
    private static readonly int ScrollSpeedID = Shader.PropertyToID("_ScrollSpeed");
    private static readonly int RevealProgressID = Shader.PropertyToID("_RevealProgress");
    
    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.textureMode = LineTextureMode.Stretch;
        lineRenderer.material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Shaders/M_Incision_DottedLine.mat");
        
        runtimeMat = lineRenderer.material;
        SetHighlighted(false);
    }

    private void Start()
    {
        if (showOnStart && pointA != null && pointB != null)
        {
            ShowPathBetween(pointA.position, pointB.position);
        }
        else
        {
            SetReveal(0f);
        }
    }

    private void Update()
    {
        // Permet de déplacer Point A et Point B à la souris en Play Mode pour tester
        if (followPointsInRealtime && pointA != null && pointB != null && lineRenderer.positionCount >= 2)
        {
            UpdateLinePositions(pointA.position, pointB.position);
        }
    }

    /// <summary>
    /// Trace et fait apparaître le chemin pointillé d'un point A vers un point B.
    /// </summary>
    public void ShowPathBetween(Vector3 startPos, Vector3 endPos)
    {
        UpdateLinePositions(startPos, endPos);
        Reveal();
    }

    /// <summary>
    /// Version avec plusieurs points (pour une incision courbe).
    /// </summary>
    public void ShowPath(Vector3[] worldPoints)
    {
        if (worldPoints == null || worldPoints.Length <= 2) return;

        lineRenderer.positionCount = worldPoints.Length;
        lineRenderer.SetPositions(worldPoints);

        float totalLength = 0f;
        for (int i = 1; i < worldPoints.Length; i++)
            totalLength += Vector3.Distance(worldPoints[i - 1], worldPoints[i]);

        runtimeMat.SetFloat(DashCountID, Mathf.Max(2f, totalLength * dashDensityPerMeter));
        Reveal();
    }

    public void Reveal()
    {
        StartRevealRoutine(0f, 1f);
    }

    public void Hide()
    {
        float current = runtimeMat != null ? runtimeMat.GetFloat(RevealProgressID) : 0f;
        StartRevealRoutine(current, 0f);
    }

    public void SetHighlighted(bool isHighlighted)
    {
        if (runtimeMat == null) return;
        runtimeMat.SetColor(BaseColorID, isHighlighted ? activeColor : normalColor);
        runtimeMat.SetFloat(ScrollSpeedID, isHighlighted ? activeScrollSpeed : normalScrollSpeed);
    }

    private void UpdateLinePositions(Vector3 startPos, Vector3 endPos)
    {
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, startPos);
        lineRenderer.SetPosition(1, endPos);

        float dist = Vector3.Distance(startPos, endPos);
        runtimeMat.SetFloat(DashCountID, Mathf.Max(2f, dist * dashDensityPerMeter));
    }

    private void SetReveal(float value)
    {
        if (runtimeMat != null)
            runtimeMat.SetFloat(RevealProgressID, value);
    }

    private void StartRevealRoutine(float from, float to)
    {
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimateReveal(from, to));
    }

    private IEnumerator AnimateReveal(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < revealDuration)
        {
            elapsed += Time.deltaTime;
            float t = revealCurve.Evaluate(Mathf.Clamp01(elapsed / revealDuration));
            SetReveal(Mathf.Lerp(from, to, t));
            yield return null;
        }
        SetReveal(to);
        animRoutine = null;
    }

    private void OnDestroy()
    {
        if (runtimeMat != null)
            Destroy(runtimeMat);
    }

    [ContextMenu("Test : Rejouer l'apparition A -> B")]
    private void TestReplay()
    {
        if (!Application.isPlaying || pointA == null || pointB == null) return;
        ShowPathBetween(pointA.position, pointB.position);
    }

    [ContextMenu("Test : Cacher la ligne")]
    private void TestHide()
    {
        if (!Application.isPlaying) return;
        Hide();
    }
}