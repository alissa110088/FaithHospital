using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PatientCardFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Références de la fiche")]
    [SerializeField] private Material outlineMaterial;   // M_Tool_BloodOutline
    [SerializeField] private GameObject[] outlineTargets; // Glisser PatientContainer et PatientUblo

    [Header("Activation")]
    [SerializeField] private bool highlightActive = true;

    [Header("1. Outline lumineux qui respire")]
    [SerializeField] private Color outlineColorA = new Color(1.00f, 0.95f, 0.84f, 0.95f); // Parchemin lumineux (#FFF2D6)
    [SerializeField] private Color outlineColorB = new Color(0.00f, 0.00f, 0.00f, 1.00f); // Noir (#000000)
    [SerializeField] private float hdrGlowMultiplier = 1.5f;
    [SerializeField] private Vector2 outlineScale = new Vector2(1.035f, 1.07f);
    [SerializeField] private float outlineBreathSpeed = 3.2f;
    [SerializeField] private float outlineBreathScale = 0.015f;
    [Tooltip("Décalage en profondeur (+Z) uniquement pour les cibles SpriteRenderer")]
    [SerializeField] private float outlineZOffset = 0.05f;

    [Header("2. Onde d'appel au clic (Echo)")]
    [SerializeField] private bool enableEchoWave = true;
    [SerializeField] private Color echoColor = new Color(1.00f, 0.95f, 0.84f, 0.75f);
    [SerializeField] private float echoInterval = 1.6f;
    [SerializeField] private float echoDuration = 0.7f;
    [SerializeField] private float echoExpandAmount = 0.11f;

    [Header("3. Réaction Survol & Clic")]
    [SerializeField] private bool animateCardTransform = true; // Décocher si un Animator anime déjà Parent
    [SerializeField] private float hoverScale = 1.04f;
    [SerializeField] private float hoverTiltAngle = -1.5f;
    [SerializeField] private Color hoverOutlineColor = new Color(1f, 0.98f, 0.90f, 1f);
    [SerializeField] private float clickPunchScale = 0.94f;
    [SerializeField] private float clickPunchDuration = 0.15f;
    [SerializeField] private float transitionSpeed = 12f;

    [Header("4. Patient Impatient / Mécontent")]
    [Range(0f, 1f)]
    [SerializeField] private float impatienceLevel = 0f;
    [SerializeField] private Color impatientOutlineColor = new Color(0.78f, 0.06f, 0.06f, 1f);
    [SerializeField] private float impatientBreathSpeedMultiplier = 2.4f;
    [SerializeField] private float impatientTiltTremor = 2.4f;

    private RectTransform cardRect;
    private Vector3 initialCardScale;
    private Quaternion initialCardRot;

    private readonly List<SilhouettePair> silhouettes = new List<SilhouettePair>();
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();
    private Material baseOutlineMat;
    private Material echoOutlineMat;

    private Button childButton;
    private bool isHovered;
    private float punchScaleMultiplier = 1f;
    private float echoTimer;
    private float breathPhase;
    private float breathValue;
    private float echoProgress = -1f;
    private Coroutine punchRoutine;

    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");

    private class SilhouettePair
    {
        public Transform sourceTransform;
        public RectTransform sourceRect;
        public Image sourceImage;
        public RawImage sourceRawImage;
        public SpriteRenderer sourceSpriteRenderer;

        public SpriteRenderer baseSpriteRenderer;
        public SpriteRenderer echoSpriteRenderer;

        public Graphic baseGraphic;
        public RectTransform baseRect;
        public Graphic echoGraphic;
        public RectTransform echoRect;
    }

    private void Awake()
    {
        cardRect = GetComponent<RectTransform>();
        if (cardRect != null)
        {
            initialCardScale = cardRect.localScale;
            initialCardRot = cardRect.localRotation;
        }
        else
        {
            initialCardScale = transform.localScale;
            initialCardRot = transform.localRotation;
        }

        childButton = GetComponentInChildren<Button>(true);
        if (childButton != null)
            childButton.onClick.AddListener(PlayClickPunch);

        BuildOutlines();
    }

    private void BuildOutlines()
    {
        if (outlineMaterial == null || outlineTargets == null || outlineTargets.Length == 0)
            return;

        baseOutlineMat = new Material(outlineMaterial);
        echoOutlineMat = new Material(outlineMaterial);

        foreach (GameObject targetObj in outlineTargets)
        {
            if (targetObj == null) continue;

            if (!TryCreatePairFromObject(targetObj))
            {
                foreach (Transform child in targetObj.transform)
                {
                    if (TryCreatePairFromObject(child.gameObject))
                        break;
                }
            }
        }
    }

    private bool TryCreatePairFromObject(GameObject obj)
    {
        SpriteRenderer sprRend = obj.GetComponent<SpriteRenderer>();
        if (sprRend != null)
        {
            float safeZ = Mathf.Max(0.01f, Mathf.Abs(outlineZOffset));
            SilhouettePair sprPair = new SilhouettePair
            {
                sourceTransform = obj.transform,
                sourceSpriteRenderer = sprRend,
                baseSpriteRenderer = CreateChildSpriteRenderer($"{obj.name}_Outline", obj.transform, baseOutlineMat, safeZ),
                echoSpriteRenderer = CreateChildSpriteRenderer($"{obj.name}_Echo", obj.transform, echoOutlineMat, safeZ * 2f)
            };

            silhouettes.Add(sprPair);
            return true;
        }

        Image img = obj.GetComponent<Image>();
        RawImage rawImg = obj.GetComponent<RawImage>();
        if (img == null && rawImg == null)
            return false;

        // L'UI standard renvoie -1 (soit 3000) : on force 2998 et 2999 pour passer strictement DERRIÈRE la fiche (3000)
        Graphic srcGraphic = img != null ? (Graphic)img : rawImg;
        int rawQueue = srcGraphic.materialForRendering != null ? srcGraphic.materialForRendering.renderQueue : -1;
        int targetQueue = rawQueue > 0 ? rawQueue : 3000;

        echoOutlineMat.renderQueue = targetQueue - 2; // 2998
        baseOutlineMat.renderQueue = targetQueue - 1; // 2999

        Transform uiParent = obj.transform.parent != null ? obj.transform.parent : transform;
        bool useRawImage = rawImg != null && img == null;

        Graphic echoGfx = CreateUiGraphicBeforeTarget($"{obj.name}_Echo", uiParent, obj.transform, echoOutlineMat, useRawImage);
        Graphic baseGfx = CreateUiGraphicBeforeTarget($"{obj.name}_Outline", uiParent, obj.transform, baseOutlineMat, useRawImage);

        SilhouettePair uiPair = new SilhouettePair
        {
            sourceTransform = obj.transform,
            sourceRect = obj.GetComponent<RectTransform>(),
            sourceImage = img,
            sourceRawImage = rawImg,
            echoGraphic = echoGfx,
            echoRect = echoGfx.rectTransform,
            baseGraphic = baseGfx,
            baseRect = baseGfx.rectTransform
        };

        silhouettes.Add(uiPair);
        return true;
    }

    private SpriteRenderer CreateChildSpriteRenderer(string objName, Transform parent, Material mat, float zOffset)
    {
        GameObject obj = new GameObject(objName, typeof(SpriteRenderer));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(0f, 0f, zOffset);
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        spawnedObjects.Add(obj);
        return sr;
    }

    private Graphic CreateUiGraphicBeforeTarget(string objName, Transform parent, Transform target, Material mat, bool useRawImage)
    {
        GameObject obj = useRawImage
            ? new GameObject(objName, typeof(RectTransform), typeof(RawImage))
            : new GameObject(objName, typeof(RectTransform), typeof(Image));

        obj.transform.SetParent(parent, false);
        if (target != null && target.parent == parent)
            obj.transform.SetSiblingIndex(target.GetSiblingIndex());

        Graphic graphic = obj.GetComponent<Graphic>();
        graphic.material = mat;
        graphic.raycastTarget = false;
        spawnedObjects.Add(obj);
        return graphic;
    }

    private void OnEnable()
    {
        isHovered = false;
        punchScaleMultiplier = 1f;
        echoTimer = 0f;
    }

    private void Update()
    {
        float stress = Mathf.Clamp01(impatienceLevel);

        if (animateCardTransform)
        {
            float t = Time.unscaledDeltaTime * transitionSpeed;
            float stressPulse = stress > 0.01f
                ? 1f + Mathf.Sin(Time.unscaledTime * 14f) * (0.018f * stress)
                : 1f;

            Vector3 targetScale = initialCardScale * (isHovered ? hoverScale : 1f) * punchScaleMultiplier * stressPulse;

            float tremorAngle = stress > 0.01f
                ? (Mathf.PerlinNoise(Time.unscaledTime * 28f, 3.1f) * 2f - 1f) * impatientTiltTremor * stress
                : 0f;

            float baseAngle = (isHovered ? hoverTiltAngle : 0f) + tremorAngle;
            Quaternion targetRot = initialCardRot * Quaternion.Euler(0f, 0f, baseAngle);

            Transform targetTr = cardRect != null ? (Transform)cardRect : transform;
            targetTr.localScale = Vector3.Lerp(targetTr.localScale, targetScale, t);
            targetTr.localRotation = Quaternion.Slerp(targetTr.localRotation, targetRot, t);
        }

        if (silhouettes.Count == 0) return;

        float currentBreathSpeed = outlineBreathSpeed * Mathf.Lerp(1f, impatientBreathSpeedMultiplier, stress);
        breathPhase += Time.unscaledDeltaTime * currentBreathSpeed;
        breathValue = (Mathf.Sin(breathPhase) + 1f) * 0.5f;

        Color activeColorA = Color.Lerp(outlineColorA, impatientOutlineColor, stress);
        Color baseCol = isHovered
            ? hoverOutlineColor
            : Color.Lerp(activeColorA, outlineColorB, breathValue);

        if (baseOutlineMat != null)
            baseOutlineMat.SetColor(OutlineColorID, ApplyHdr(baseCol, hdrGlowMultiplier));

        echoProgress = -1f;
        if (highlightActive && enableEchoWave && !isHovered)
        {
            float currentEchoInterval = echoInterval * Mathf.Lerp(1f, 0.65f, stress);
            echoTimer += Time.unscaledDeltaTime;
            if (echoTimer >= currentEchoInterval) echoTimer -= currentEchoInterval;

            if (echoTimer <= echoDuration)
                echoProgress = echoTimer / Mathf.Max(0.01f, echoDuration);
        }

        if (echoOutlineMat != null)
        {
            Color activeEchoCol = Color.Lerp(echoColor, impatientOutlineColor, stress);
            activeEchoCol.a = echoProgress >= 0f ? activeEchoCol.a * (1f - echoProgress) : 0f;
            echoOutlineMat.SetColor(OutlineColorID, ApplyHdr(activeEchoCol, hdrGlowMultiplier));
        }
    }

    private void LateUpdate()
    {
        if (silhouettes.Count == 0) return;

        Vector2 currentBaseScale = outlineScale + Vector2.one * (breathValue * outlineBreathScale);
        float easedEcho = echoProgress >= 0f ? 1f - Mathf.Pow(1f - echoProgress, 2f) : 0f;
        Vector2 currentEchoScale = outlineScale + Vector2.one * (easedEcho * echoExpandAmount);

        bool showBase = highlightActive || isHovered || impatienceLevel > 0.01f;
        bool showEcho = highlightActive && enableEchoWave && !isHovered && echoProgress >= 0f;
        float safeZ = Mathf.Max(0.01f, Mathf.Abs(outlineZOffset));

        foreach (SilhouettePair pair in silhouettes)
        {
            if (pair.sourceSpriteRenderer != null)
            {
                SyncSpriteSilhouette(pair.sourceSpriteRenderer, pair.baseSpriteRenderer, currentBaseScale, -1, safeZ, showBase);
                SyncSpriteSilhouette(pair.sourceSpriteRenderer, pair.echoSpriteRenderer, currentEchoScale, -2, safeZ * 2f, showEcho);
            }
            else
            {
                SyncUiSilhouette(pair, pair.baseGraphic, pair.baseRect, currentBaseScale, showBase);
                SyncUiSilhouette(pair, pair.echoGraphic, pair.echoRect, currentEchoScale, showEcho);
            }
        }
    }

    private static void SyncSpriteSilhouette(
        SpriteRenderer src,
        SpriteRenderer dst,
        Vector2 extraScale,
        int orderOffset,
        float zOffset,
        bool visible)
    {
        if (dst == null) return;

        dst.enabled = visible && src.enabled && src.sprite != null;
        if (!dst.enabled) return;

        dst.sprite = src.sprite;
        dst.flipX = src.flipX;
        dst.flipY = src.flipY;
        dst.sortingLayerID = src.sortingLayerID;
        dst.sortingOrder = src.sortingOrder + orderOffset;

        Transform dstTr = dst.transform;
        dstTr.localPosition = new Vector3(0f, 0f, zOffset);
        dstTr.localRotation = Quaternion.identity;
        dstTr.localScale = new Vector3(extraScale.x, extraScale.y, 1f);
    }

    private static void SyncUiSilhouette(
        SilhouettePair pair,
        Graphic dstGraphic,
        RectTransform dstRect,
        Vector2 extraScale,
        bool visible)
    {
        if (pair.sourceImage != null)
        {
            Image dstImg = (Image)dstGraphic;
            dstImg.enabled = visible && pair.sourceImage.enabled && pair.sourceImage.sprite != null;
            if (!dstImg.enabled) return;

            dstImg.sprite = pair.sourceImage.sprite;
            dstImg.preserveAspect = pair.sourceImage.preserveAspect;
            dstImg.type = pair.sourceImage.type;
            CopyRectTransform(pair.sourceRect, dstRect, extraScale);
        }
        else if (pair.sourceRawImage != null)
        {
            RawImage dstRaw = (RawImage)dstGraphic;
            dstRaw.enabled = visible && pair.sourceRawImage.enabled && pair.sourceRawImage.texture != null;
            if (!dstRaw.enabled) return;

            dstRaw.texture = pair.sourceRawImage.texture;
            dstRaw.uvRect = pair.sourceRawImage.uvRect;
            CopyRectTransform(pair.sourceRect, dstRect, extraScale);
        }
    }

    private static void CopyRectTransform(RectTransform src, RectTransform dst, Vector2 extraScale)
    {
        dst.anchorMin = src.anchorMin;
        dst.anchorMax = src.anchorMax;
        dst.pivot = src.pivot;
        dst.sizeDelta = src.sizeDelta;
        dst.anchoredPosition3D = src.anchoredPosition3D;
        dst.localRotation = src.localRotation;
        dst.localScale = new Vector3(src.localScale.x * extraScale.x, src.localScale.y * extraScale.y, src.localScale.z);
    }

    private static Color ApplyHdr(Color col, float multiplier)
    {
        return new Color(col.r * multiplier, col.g * multiplier, col.b * multiplier, col.a);
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
    public void OnPointerExit(PointerEventData eventData) => isHovered = false;
    public void SetHighlightActive(bool active) => highlightActive = active;
    public void SetImpatience(float normalized01) => impatienceLevel = Mathf.Clamp01(normalized01);

    public void PlayClickPunch()
    {
        if (!gameObject.activeInHierarchy) return;
        if (punchRoutine != null) StopCoroutine(punchRoutine);
        punchRoutine = StartCoroutine(ClickPunchCoroutine());
    }

    private IEnumerator ClickPunchCoroutine()
    {
        float half = clickPunchDuration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            punchScaleMultiplier = Mathf.Lerp(1f, clickPunchScale, elapsed / half);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            punchScaleMultiplier = Mathf.Lerp(clickPunchScale, 1f, elapsed / half);
            yield return null;
        }

        punchScaleMultiplier = 1f;
        punchRoutine = null;
    }

    private void OnDestroy()
    {
        if (childButton != null)
            childButton.onClick.RemoveListener(PlayClickPunch);

        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            if (spawnedObjects[i] != null)
                Destroy(spawnedObjects[i]);
        }

        if (baseOutlineMat != null) Destroy(baseOutlineMat);
        if (echoOutlineMat != null) Destroy(echoOutlineMat);
    }

    [ContextMenu("Test : Simuler un clic")]
    private void TestClick() => PlayClickPunch();

    [ContextMenu("Test : Patient impatient (100%)")]
    private void TestImpatientMax() => SetImpatience(1f);

    [ContextMenu("Test : Patient calme (0%)")]
    private void TestImpatientReset() => SetImpatience(0f);
}