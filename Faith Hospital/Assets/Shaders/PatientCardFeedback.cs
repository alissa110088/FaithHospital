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
    [Tooltip("Léger décalage en profondeur (+Z) derrière le visuel d'origine")]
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

    private RectTransform cardRect;
    private RectTransform uiOutlinesRoot;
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

        // Pour cibles SpriteRenderer (rendu natif 2D sans conflit de tri Canvas)
        public SpriteRenderer baseSpriteRenderer;
        public SpriteRenderer echoSpriteRenderer;

        // Pour cibles UI (Image / RawImage)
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
            SilhouettePair sprPair = new SilhouettePair
            {
                sourceTransform = obj.transform,
                sourceSpriteRenderer = sprRend,
                baseSpriteRenderer = CreateChildSpriteRenderer($"{obj.name}_Outline", obj.transform, baseOutlineMat),
                echoSpriteRenderer = CreateChildSpriteRenderer($"{obj.name}_Echo", obj.transform, echoOutlineMat)
            };

            silhouettes.Add(sprPair);
            return true;
        }

        Image img = obj.GetComponent<Image>();
        RawImage rawImg = obj.GetComponent<RawImage>();
        if (img == null && rawImg == null)
            return false;

        RectTransform uiRoot = GetOrCreateUiOutlinesRoot();
        bool useRawImage = rawImg != null && img == null;

        SilhouettePair uiPair = new SilhouettePair
        {
            sourceTransform = obj.transform,
            sourceRect = obj.GetComponent<RectTransform>(),
            sourceImage = img,
            sourceRawImage = rawImg,
            echoGraphic = CreateUiGraphic($"{obj.name}_Echo", uiRoot, echoOutlineMat, useRawImage),
            baseGraphic = CreateUiGraphic($"{obj.name}_Outline", uiRoot, baseOutlineMat, useRawImage)
        };

        uiPair.echoRect = uiPair.echoGraphic.rectTransform;
        uiPair.baseRect = uiPair.baseGraphic.rectTransform;

        silhouettes.Add(uiPair);
        return true;
    }

    private SpriteRenderer CreateChildSpriteRenderer(string objName, Transform parent, Material mat)
    {
        GameObject obj = new GameObject(objName, typeof(SpriteRenderer));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(0f, 0f, outlineZOffset);
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        sr.sharedMaterial = mat;
        spawnedObjects.Add(obj);
        return sr;
    }

    private RectTransform GetOrCreateUiOutlinesRoot()
    {
        if (uiOutlinesRoot != null) return uiOutlinesRoot;

        GameObject outlinesRoot = new GameObject("Outlines_Auto", typeof(RectTransform));
        uiOutlinesRoot = outlinesRoot.GetComponent<RectTransform>();
        uiOutlinesRoot.SetParent(transform, false);
        uiOutlinesRoot.SetSiblingIndex(0);
        uiOutlinesRoot.anchorMin = Vector2.zero;
        uiOutlinesRoot.anchorMax = Vector2.one;
        uiOutlinesRoot.offsetMin = Vector2.zero;
        uiOutlinesRoot.offsetMax = Vector2.zero;
        uiOutlinesRoot.localPosition = new Vector3(0f, 0f, outlineZOffset);

        spawnedObjects.Add(outlinesRoot);
        return uiOutlinesRoot;
    }

    private Graphic CreateUiGraphic(string objName, Transform parent, Material mat, bool useRawImage)
    {
        GameObject obj = useRawImage
            ? new GameObject(objName, typeof(RectTransform), typeof(RawImage))
            : new GameObject(objName, typeof(RectTransform), typeof(Image));

        obj.transform.SetParent(parent, false);

        Graphic graphic = obj.GetComponent<Graphic>();
        graphic.material = mat;
        graphic.raycastTarget = false;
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
        if (animateCardTransform)
        {
            float t = Time.unscaledDeltaTime * transitionSpeed;
            Vector3 targetScale = initialCardScale * (isHovered ? hoverScale : 1f) * punchScaleMultiplier;
            Quaternion targetRot = isHovered
                ? initialCardRot * Quaternion.Euler(0f, 0f, hoverTiltAngle)
                : initialCardRot;

            Transform targetTr = cardRect != null ? (Transform)cardRect : transform;
            targetTr.localScale = Vector3.Lerp(targetTr.localScale, targetScale, t);
            targetTr.localRotation = Quaternion.Slerp(targetTr.localRotation, targetRot, t);
        }

        if (silhouettes.Count == 0) return;

        breathValue = (Mathf.Sin(Time.unscaledTime * outlineBreathSpeed) + 1f) * 0.5f;
        Color baseCol = isHovered
            ? hoverOutlineColor
            : Color.Lerp(outlineColorA, outlineColorB, breathValue);

        if (baseOutlineMat != null)
            baseOutlineMat.SetColor(OutlineColorID, ApplyHdr(baseCol, hdrGlowMultiplier));

        echoProgress = -1f;
        if (highlightActive && enableEchoWave && !isHovered)
        {
            echoTimer += Time.unscaledDeltaTime;
            if (echoTimer >= echoInterval) echoTimer -= echoInterval;

            if (echoTimer <= echoDuration)
                echoProgress = echoTimer / Mathf.Max(0.01f, echoDuration);
        }

        if (echoOutlineMat != null)
        {
            Color eCol = echoColor;
            eCol.a = echoProgress >= 0f ? echoColor.a * (1f - echoProgress) : 0f;
            echoOutlineMat.SetColor(OutlineColorID, ApplyHdr(eCol, hdrGlowMultiplier));
        }
    }

    private void LateUpdate()
    {
        if (silhouettes.Count == 0) return;

        Vector2 currentBaseScale = outlineScale + Vector2.one * (breathValue * outlineBreathScale);
        float easedEcho = echoProgress >= 0f ? 1f - Mathf.Pow(1f - echoProgress, 2f) : 0f;
        Vector2 currentEchoScale = outlineScale + Vector2.one * (easedEcho * echoExpandAmount);

        bool showBase = highlightActive || isHovered;
        bool showEcho = highlightActive && enableEchoWave && !isHovered && echoProgress >= 0f;

        foreach (SilhouettePair pair in silhouettes)
        {
            if (pair.sourceSpriteRenderer != null)
            {
                SyncSpriteSilhouette(pair.sourceSpriteRenderer, pair.baseSpriteRenderer, currentBaseScale, -1, outlineZOffset, showBase);
                SyncSpriteSilhouette(pair.sourceSpriteRenderer, pair.echoSpriteRenderer, currentEchoScale, -2, outlineZOffset * 2f, showEcho);
            }
            else
            {
                SyncUiSilhouette(pair, pair.baseGraphic, pair.baseRect, currentBaseScale, 0f, showBase);
                SyncUiSilhouette(pair, pair.echoGraphic, pair.echoRect, currentEchoScale, outlineZOffset, showEcho);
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
        float extraZ,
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
            CopyRectTransform(pair.sourceRect, dstRect, extraScale, extraZ);
        }
        else if (pair.sourceRawImage != null)
        {
            RawImage dstRaw = (RawImage)dstGraphic;
            dstRaw.enabled = visible && pair.sourceRawImage.enabled && pair.sourceRawImage.texture != null;
            if (!dstRaw.enabled) return;

            dstRaw.texture = pair.sourceRawImage.texture;
            dstRaw.uvRect = pair.sourceRawImage.uvRect;
            CopyRectTransform(pair.sourceRect, dstRect, extraScale, extraZ);
        }
    }

    private static void CopyRectTransform(RectTransform src, RectTransform dst, Vector2 extraScale, float extraZ)
    {
        dst.anchorMin = src.anchorMin;
        dst.anchorMax = src.anchorMax;
        dst.pivot = src.pivot;
        dst.sizeDelta = src.sizeDelta;
        dst.anchoredPosition3D = src.anchoredPosition3D + new Vector3(0f, 0f, extraZ);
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
}