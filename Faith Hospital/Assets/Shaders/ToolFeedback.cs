using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ToolFeedback : MonoBehaviour
{
    public enum ToolState
    {
        None,       // Repos : posé sur le plateau
        Suggested,  // À sélectionner : s'illumine + silhouette rouge sang qui pulse
        Selected    // Sélectionné : soulevé, agrandi + silhouette noire nette
    }

    [Header("Matériau de silhouette (M_Tool_BloodOutline)")]
    [SerializeField] private Material silhouetteMaterial;

    [Header("Conversion UI")]
    [Tooltip("1 unité d'offset = X pixels du Canvas. Les valeurs ci-dessous sont multipliées par ça.")]
    [SerializeField] private float offsetUnit = 100f;

    [Header("État : Repos (None)")]
    [SerializeField] private Color idleToolTint = new Color(0.72f, 0.70f, 0.68f, 1f);
    [SerializeField] private bool showShadowWhenIdle = false;
    [SerializeField] private Color idleShadowColor = Color.black; // #000000
    [SerializeField] private Vector2 idleShadowOffset = new Vector2(0.06f, -0.06f);

    [Header("État : À sélectionner (Suggested - Sang)")]
    [SerializeField] private Color suggestedSilhouetteColor = new Color(91f / 255f, 7f / 255f, 7f / 255f, 1f); // #5B0707
    [SerializeField] private Vector2 suggestedShadowOffset = new Vector2(-0.31f, -0.52f);
    [SerializeField] private float suggestedSilhouetteScale = 0.95f;
    [SerializeField] private float suggestedPulseSpeed = 5.5f;
    [SerializeField] private float suggestedPulseAmount = 0.05f;
    [SerializeField] private float suggestedWobbleAngle = 2.5f;
    [SerializeField] private Vector2 suggestedLiftOffset = new Vector2(0f, 0.12f);

    [Header("État : Sélectionné (Selected - En main)")]
    [SerializeField] private Color selectedSilhouetteColor = Color.black; // #000000
    [SerializeField] private Vector2 selectedShadowOffset = new Vector2(-0.32f, 0.59f);
    [SerializeField] private float selectedSilhouetteScale = 1.06f;
    [SerializeField] private float selectedScaleMultiplier = 1.22f;
    [SerializeField] private Vector2 selectedLiftOffset = new Vector2(0f, 0.6f);

    [Header("Réglages généraux")]
    [SerializeField] private float transitionSpeed = 12f;
    [SerializeField] private ToolState currentState = ToolState.None;

    private RectTransform rect;
    private Image toolImage;
    private RectTransform silRect;
    private Image silImage;
    private Material runtimeMat;

    private Vector2 initialPos;
    private Vector3 initialScale;
    private Quaternion initialRot;
    private Color currentSilhouetteColor;

    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");

    private void Awake()
    {
        rect = (RectTransform)transform;
        toolImage = GetComponent<Image>();

        initialPos = rect.anchoredPosition;
        initialScale = rect.localScale;
        initialRot = rect.localRotation;

        CreateSilhouette();
        currentSilhouetteColor = idleShadowColor;
    }

    private void CreateSilhouette()
    {
        var go = new GameObject("Silhouette_Auto", typeof(RectTransform), typeof(Image));
        silRect = (RectTransform)go.transform;
        silRect.SetParent(rect.parent, false);
        
        silRect.SetSiblingIndex(rect.GetSiblingIndex());

        silRect.anchorMin = rect.anchorMin;
        silRect.anchorMax = rect.anchorMax;
        silRect.pivot = rect.pivot;
        silRect.sizeDelta = rect.sizeDelta;
        silRect.anchoredPosition = initialPos;
        silRect.localScale = initialScale;

        silImage = go.GetComponent<Image>();
        silImage.sprite = toolImage.sprite;
        silImage.type = toolImage.type;
        silImage.preserveAspect = toolImage.preserveAspect;
        silImage.raycastTarget = false;
        silImage.enabled = false;

        if (silhouetteMaterial != null)
        {
            runtimeMat = new Material(silhouetteMaterial);
            silImage.material = runtimeMat;
        }
    }

    private void OnEnable()
    {
        if (silRect != null) silRect.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (silRect != null) silRect.gameObject.SetActive(false);
    }

    private void Update()
    {
        silImage.sprite = toolImage.sprite;
        silRect.sizeDelta = rect.sizeDelta;

        Vector2 targetPos = initialPos;
        Vector3 targetScale = initialScale;
        Quaternion targetRot = initialRot;
        Color targetToolTint = idleToolTint;

        Color targetSilColor = idleShadowColor;
        Vector2 targetSilOffset = idleShadowOffset;
        float targetSilScale = 1f;

        if (currentState == ToolState.Suggested)
        {
            float beat = (Mathf.Sin(Time.time * suggestedPulseSpeed) + 1f) * 0.5f;

            targetToolTint = Color.white;
            targetPos += suggestedLiftOffset * offsetUnit;
            targetScale *= 1.04f + (beat * suggestedPulseAmount);

            float wobble = Mathf.Sin(Time.time * suggestedPulseSpeed * 1.3f) * suggestedWobbleAngle;
            targetRot = initialRot * Quaternion.Euler(0f, 0f, wobble);

            targetSilColor = suggestedSilhouetteColor;
            targetSilOffset = suggestedShadowOffset * (1f + beat * 0.8f);
            targetSilScale = suggestedSilhouetteScale + (beat * 0.05f);
        }
        else if (currentState == ToolState.Selected)
        {
            targetToolTint = Color.white;
            targetPos += selectedLiftOffset * offsetUnit;
            targetScale *= selectedScaleMultiplier;

            targetSilColor = selectedSilhouetteColor;
            targetSilOffset = selectedShadowOffset;
            targetSilScale = selectedSilhouetteScale;
        }

        float t = Time.deltaTime * transitionSpeed;
        
        rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, targetPos, t);
        rect.localScale = Vector3.Lerp(rect.localScale, targetScale, t);
        rect.localRotation = Quaternion.Slerp(rect.localRotation, targetRot, t);
        toolImage.color = Color.Lerp(toolImage.color, targetToolTint, t);
        
        silImage.enabled = showShadowWhenIdle || currentState != ToolState.None;

        Vector2 silTarget = rect.anchoredPosition + targetSilOffset * offsetUnit;
        silRect.anchoredPosition = Vector2.Lerp(silRect.anchoredPosition, silTarget, t);
        silRect.localScale = Vector3.Lerp(silRect.localScale, rect.localScale * targetSilScale, t);
        silRect.localRotation = rect.localRotation;

        currentSilhouetteColor = Color.Lerp(currentSilhouetteColor, targetSilColor, t);

        if (runtimeMat != null)
            runtimeMat.SetColor(OutlineColorID, currentSilhouetteColor);
        else
            silImage.color = currentSilhouetteColor; 
    }

    public void SetState(ToolState newState) => currentState = newState;
    public void SetNormal() => SetState(ToolState.None);
    public void SetSuggested() => SetState(ToolState.Suggested);
    public void SetSelected() => SetState(ToolState.Selected);

    private void OnDestroy()
    {
        if (runtimeMat != null) Destroy(runtimeMat);
        if (silRect != null) Destroy(silRect.gameObject);   
    }

    [ContextMenu("Test : Repos (None)")]
    private void TestNone() => SetNormal();

    [ContextMenu("Test : À sélectionner (Suggested - Sang)")]
    private void TestSuggested() => SetSuggested();

    [ContextMenu("Test : Sélectionné (Selected - En main)")]
    private void TestSelected() => SetSelected();
}