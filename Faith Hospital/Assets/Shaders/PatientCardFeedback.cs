using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PatientCardFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Modules actifs (Options réutilisables sur toute UI)")]
    [SerializeField] private bool enableHighlight = true;
    [SerializeField] private bool enableEchoWave = true;
    [SerializeField] private bool enableHoverAndClick = true;
    [SerializeField] private bool enableImpatience = false;

    [Header("Cibles (laisser vide = cible cet objet automatiquement)")]
    [SerializeField] private GameObject[] outlineTargets;

    [Header("1. Mise en valeur (Silhouette nette creuse, sans Material)")]
    [SerializeField] private Color outlineColorA = new Color(1.00f, 0.96f, 0.86f, 1.00f); // Parchemin lumineux (#FFF5DB)
    [SerializeField] private Color outlineColorB = new Color(0.00f, 0.00f, 0.00f, 1.00f); // Noir encré (#000000)
    [SerializeField] private Vector2 outlineScale = new Vector2(1.035f, 1.07f);
    [SerializeField] private float outlineBreathSpeed = 3.2f;
    [Range(0f, 0.06f)]
    [SerializeField] private float outlineBreathScale = 0.015f;

    [Header("2. Onde d'appel au clic (Echo net creux)")]
    [SerializeField] private Color echoColor = new Color(1.00f, 0.96f, 0.86f, 0.80f);
    [SerializeField] private float echoInterval = 1.6f;
    [SerializeField] private float echoDuration = 0.7f;
    [Range(0.02f, 0.25f)]
    [SerializeField] private float echoExpandAmount = 0.11f;

    [Header("3. Réaction Survol & Clic")]
    [SerializeField] private bool animateCardTransform = true; // Décocher si un Animator anime déjà la racine
    [SerializeField] private float hoverScale = 1.04f;
    [SerializeField] private float hoverTiltAngle = -1.5f;
    [SerializeField] private Color hoverOutlineColor = new Color(1f, 0.98f, 0.92f, 1f);
    [SerializeField] private float clickPunchScale = 0.94f;
    [SerializeField] private float clickPunchDuration = 0.15f;
    [SerializeField] private float transitionSpeed = 12f;

    [Header("4. Patient Impatient / Mécontent (Optionnel)")]
    [Range(0f, 1f)]
    [SerializeField] private float impatienceLevel = 0f;
    [SerializeField] private Color impatientOutlineColor = new Color(0.86f, 0.08f, 0.08f, 1f);
    [SerializeField] private float impatientBreathSpeedMultiplier = 2.4f;
    [SerializeField] private float impatientTiltTremor = 2.4f;
    [SerializeField] private float impatientScalePulse = 0.018f;

    private const int MaxSilhouetteResolution = 768;
    private const float GeneratedPPU = 100f;

    private RectTransform cardRect;
    private RectTransform uiOutlinesRoot;
    private Vector3 initialCardScale;
    private Quaternion initialCardRot;

    private readonly List<SilhouettePair> silhouettes = new List<SilhouettePair>();
    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    private Button childButton;
    private bool isHovered;
    private float punchScaleMultiplier = 1f;
    private float echoTimer;
    private float breathPhase;
    private float breathValue;
    private float echoProgress = -1f;
    private Coroutine punchRoutine;

    private Color currentBaseColor;
    private Color currentEchoColor;

    private Vector2 lastBuiltOutlineScale = Vector2.zero;
    private float lastBuiltBreathScale = -1f;

    private class SilhouettePair
    {
        public RectTransform sourceRect;
        public Image sourceImage;
        public RawImage sourceRawImage;
        public SpriteRenderer sourceSpriteRenderer;

        public Image baseUiImage;
        public RectTransform baseRect;
        public Image echoUiImage;
        public RectTransform echoRect;

        public SpriteRenderer baseSpriteRenderer;
        public SpriteRenderer echoSpriteRenderer;

        public Sprite lastSourceSprite;
        public Texture lastSourceTexture;
        public Rect lastSourceUvRect;

        public Texture2D hollowTex;
        public Sprite hollowSprite;
        public int texW;
        public int texH;
        public float bakedScaleX = 1.05f;
        public float bakedScaleY = 1.08f;

        public void DisposeGenerated()
        {
            if (hollowSprite != null) Destroy(hollowSprite);
            if (hollowTex != null) Destroy(hollowTex);
            hollowSprite = null;
            hollowTex = null;
        }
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
        List<GameObject> targetsToUse = new List<GameObject>();
        if (outlineTargets != null && outlineTargets.Length > 0)
        {
            foreach (GameObject go in outlineTargets)
            {
                if (go != null) targetsToUse.Add(go);
            }
        }

        if (targetsToUse.Count == 0)
            targetsToUse.Add(gameObject);

        foreach (GameObject targetObj in targetsToUse)
        {
            if (!TryCreatePairFromObject(targetObj))
            {
                foreach (Transform child in targetObj.transform)
                {
                    if (TryCreatePairFromObject(child.gameObject))
                        break;
                }
            }
        }

        if (uiOutlinesRoot != null)
            uiOutlinesRoot.SetSiblingIndex(0);

        RefreshSilhouettesIfNeeded(force: true);
    }

    private bool TryCreatePairFromObject(GameObject obj)
    {
        SpriteRenderer sprRend = obj.GetComponent<SpriteRenderer>();
        if (sprRend != null)
        {
            SilhouettePair sprPair = new SilhouettePair
            {
                sourceSpriteRenderer = sprRend,
                baseSpriteRenderer = CreateChildSpriteRenderer($"{obj.name}_Outline", obj.transform),
                echoSpriteRenderer = CreateChildSpriteRenderer($"{obj.name}_Echo", obj.transform)
            };

            silhouettes.Add(sprPair);
            return true;
        }

        Image img = obj.GetComponent<Image>();
        RawImage rawImg = obj.GetComponent<RawImage>();
        if (img == null && rawImg == null)
            return false;

        RectTransform uiRoot = GetOrCreateUiOutlinesRoot();
        Image echoImg = CreateUiImage($"{obj.name}_Echo", uiRoot);
        Image baseImg = CreateUiImage($"{obj.name}_Outline", uiRoot);

        SilhouettePair uiPair = new SilhouettePair
        {
            sourceRect = obj.GetComponent<RectTransform>(),
            sourceImage = img,
            sourceRawImage = rawImg,
            echoUiImage = echoImg,
            echoRect = echoImg.rectTransform,
            baseUiImage = baseImg,
            baseRect = baseImg.rectTransform
        };

        silhouettes.Add(uiPair);
        return true;
    }

    private RectTransform GetOrCreateUiOutlinesRoot()
    {
        if (uiOutlinesRoot != null) return uiOutlinesRoot;

        GameObject rootObj = new GameObject("Outlines_Behind", typeof(RectTransform), typeof(LayoutElement));
        rootObj.layer = gameObject.layer;

        LayoutElement le = rootObj.GetComponent<LayoutElement>();
        le.ignoreLayout = true;

        uiOutlinesRoot = rootObj.GetComponent<RectTransform>();
        uiOutlinesRoot.SetParent(transform, false);
        uiOutlinesRoot.SetSiblingIndex(0);
        uiOutlinesRoot.anchorMin = Vector2.zero;
        uiOutlinesRoot.anchorMax = Vector2.one;
        uiOutlinesRoot.pivot = new Vector2(0.5f, 0.5f);
        uiOutlinesRoot.offsetMin = Vector2.zero;
        uiOutlinesRoot.offsetMax = Vector2.zero;
        uiOutlinesRoot.localPosition = Vector3.zero;
        uiOutlinesRoot.localRotation = Quaternion.identity;
        uiOutlinesRoot.localScale = Vector3.one;

        spawnedObjects.Add(rootObj);
        return uiOutlinesRoot;
    }

    private Image CreateUiImage(string objName, Transform parent)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform), typeof(Image));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        Image img = obj.GetComponent<Image>();
        img.material = null; // UI/Default natif (ZWrite Off, 0 Material requis)
        img.type = Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    private SpriteRenderer CreateChildSpriteRenderer(string objName, Transform parent)
    {
        GameObject obj = new GameObject(objName, typeof(SpriteRenderer));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = Vector3.zero;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>(); // Sprites/Default natif
        spawnedObjects.Add(obj);
        return sr;
    }

    private void RefreshSilhouettesIfNeeded(bool force)
    {
        bool settingsChanged = force
            || lastBuiltOutlineScale != outlineScale
            || !Mathf.Approximately(lastBuiltBreathScale, outlineBreathScale);

        foreach (SilhouettePair pair in silhouettes)
        {
            if (TryGetSourceInfo(pair, out Texture srcTex, out Sprite srcSpr, out Rect uvRect, out int nativeW, out int nativeH))
            {
                bool changed = settingsChanged
                    || pair.hollowSprite == null
                    || pair.lastSourceTexture != srcTex
                    || pair.lastSourceSprite != srcSpr
                    || pair.lastSourceUvRect != uvRect;

                if (changed)
                    BuildCrispHollowSilhouette(pair, srcTex, srcSpr, uvRect, nativeW, nativeH);
            }
        }

        lastBuiltOutlineScale = outlineScale;
        lastBuiltBreathScale = outlineBreathScale;
    }

    private static bool TryGetSourceInfo(
        SilhouettePair pair,
        out Texture tex,
        out Sprite spr,
        out Rect uvRect,
        out int nativeW,
        out int nativeH)
    {
        tex = null;
        spr = null;
        uvRect = new Rect(0f, 0f, 1f, 1f);
        nativeW = 256;
        nativeH = 256;

        if (pair.sourceSpriteRenderer != null && pair.sourceSpriteRenderer.sprite != null)
        {
            spr = pair.sourceSpriteRenderer.sprite;
            tex = spr.texture;
            if (tex == null || tex.width <= 0 || tex.height <= 0) return false;

            Rect r = spr.packed ? spr.textureRect : spr.rect;
            uvRect = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            nativeW = Mathf.Max(8, Mathf.RoundToInt(r.width));
            nativeH = Mathf.Max(8, Mathf.RoundToInt(r.height));
            return true;
        }

        if (pair.sourceImage != null && pair.sourceImage.sprite != null)
        {
            spr = pair.sourceImage.sprite;
            tex = spr.texture;
            if (tex == null || tex.width <= 0 || tex.height <= 0) return false;

            Rect r = spr.packed ? spr.textureRect : spr.rect;
            uvRect = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            nativeW = Mathf.Max(8, Mathf.RoundToInt(r.width));
            nativeH = Mathf.Max(8, Mathf.RoundToInt(r.height));
            return true;
        }

        if (pair.sourceRawImage != null && pair.sourceRawImage.texture != null)
        {
            tex = pair.sourceRawImage.texture;
            uvRect = pair.sourceRawImage.uvRect;
            nativeW = Mathf.Max(8, Mathf.RoundToInt(tex.width * Mathf.Abs(uvRect.width)));
            nativeH = Mathf.Max(8, Mathf.RoundToInt(tex.height * Mathf.Abs(uvRect.height)));
            return true;
        }

        return false;
    }

    private void BuildCrispHollowSilhouette(
        SilhouettePair pair,
        Texture sourceTex,
        Sprite sourceSpr,
        Rect uvRect,
        int nativeW,
        int nativeH)
    {
        pair.DisposeGenerated();

        int maxSide = Mathf.Max(nativeW, nativeH);
        float downscale = maxSide > MaxSilhouetteResolution ? (float)MaxSilhouetteResolution / maxSide : 1f;
        int texW = Mathf.Max(16, Mathf.RoundToInt(nativeW * downscale));
        int texH = Mathf.Max(16, Mathf.RoundToInt(nativeH * downscale));

        // Échelle dilatée exacte (garde tous les angles nets du sprite sans arrondi)
        float breathAdd = Mathf.Clamp(outlineBreathScale, 0f, 0.06f);
        float bakedSx = Mathf.Max(1.005f, outlineScale.x + breathAdd);
        float bakedSy = Mathf.Max(1.005f, outlineScale.y + breathAdd);

        // 1. Extrait le sprite en haute résolution (fonctionne même sans Read/Write)
        Color32[] srcPixels = SampleTextureRegion(sourceTex, uvRect, texW, texH);
        if (srcPixels == null) return;

        // 2. Construit la silhouette dilatée blanche et ÉVIDE exactement la forme d'origine au centre
        Color32[] outPixels = new Color32[texW * texH];
        float invW = 1f / texW;
        float invH = 1f / texH;

        for (int y = 0; y < texH; y++)
        {
            float v = (y + 0.5f) * invH;
            float vOrig = (v - 0.5f) * bakedSy + 0.5f;
            int rowOffset = y * texW;

            for (int x = 0; x < texW; x++)
            {
                float outerA = srcPixels[rowOffset + x].a * (1f / 255f);
                if (outerA <= 0.002f)
                {
                    outPixels[rowOffset + x] = new Color32(255, 255, 255, 0);
                    continue;
                }

                float u = (x + 0.5f) * invW;
                float uOrig = (u - 0.5f) * bakedSx + 0.5f;

                float origA = SampleBilinearAlpha(srcPixels, texW, texH, uOrig, vOrig);

                // Intérieur strictement vide (alpha = 0) pour que rien sur la carte ne soit jamais masqué
                float hollowMask = 1f - SmoothStep(0.12f, 0.52f, origA);
                float finalA = Mathf.Clamp01(outerA * hollowMask);

                outPixels[rowOffset + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(finalA * 255f));
            }
        }

        Texture2D outTex = new Texture2D(texW, texH, TextureFormat.RGBA32, false)
        {
            name = "CrispHollowSilhouetteTex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        outTex.SetPixels32(outPixels);
        outTex.Apply(false, true);

        Sprite outSprite = Sprite.Create(
            outTex,
            new Rect(0, 0, texW, texH),
            new Vector2(0.5f, 0.5f),
            GeneratedPPU,
            0,
            SpriteMeshType.FullRect
        );

        pair.hollowTex = outTex;
        pair.hollowSprite = outSprite;
        pair.texW = texW;
        pair.texH = texH;
        pair.bakedScaleX = bakedSx;
        pair.bakedScaleY = bakedSy;
        pair.lastSourceSprite = sourceSpr;
        pair.lastSourceTexture = sourceTex;
        pair.lastSourceUvRect = uvRect;

        if (pair.baseUiImage != null) pair.baseUiImage.sprite = outSprite;
        if (pair.echoUiImage != null) pair.echoUiImage.sprite = outSprite;
        if (pair.baseSpriteRenderer != null) pair.baseSpriteRenderer.sprite = outSprite;
        if (pair.echoSpriteRenderer != null) pair.echoSpriteRenderer.sprite = outSprite;
    }

    private static float SampleBilinearAlpha(Color32[] pixels, int w, int h, float u, float v)
    {
        if (u < 0f || u > 1f || v < 0f || v > 1f)
            return 0f;

        float fx = u * w - 0.5f;
        float fy = v * h - 0.5f;
        int x0 = Mathf.FloorToInt(fx);
        int y0 = Mathf.FloorToInt(fy);
        int x1 = x0 + 1;
        int y1 = y0 + 1;
        float tx = fx - x0;
        float ty = fy - y0;

        float a00 = GetPixelAlpha(pixels, w, h, x0, y0);
        float a10 = GetPixelAlpha(pixels, w, h, x1, y0);
        float a01 = GetPixelAlpha(pixels, w, h, x0, y1);
        float a11 = GetPixelAlpha(pixels, w, h, x1, y1);

        float top = a00 + (a10 - a00) * tx;
        float bottom = a01 + (a11 - a01) * tx;
        return top + (bottom - top) * ty;
    }

    private static float GetPixelAlpha(Color32[] pixels, int w, int h, int x, int y)
    {
        if (x < 0 || x >= w || y < 0 || y >= h) return 0f;
        return pixels[y * w + x].a * (1f / 255f);
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        if (Mathf.Approximately(edge0, edge1)) return x < edge0 ? 0f : 1f;
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static Color32[] SampleTextureRegion(Texture sourceTex, Rect uvRect, int width, int height)
    {
        RenderTexture rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        RenderTexture prev = RenderTexture.active;
        Texture2D tempTex = null;

        try
        {
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            Graphics.Blit(sourceTex, rt, uvRect.size, uvRect.position);

            tempTex = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            tempTex.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            tempTex.Apply(false, false);
            return tempTex.GetPixels32();
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            if (tempTex != null) Destroy(tempTex);
        }
    }

    private void OnEnable()
    {
        isHovered = false;
        punchScaleMultiplier = 1f;
        echoTimer = 0f;
    }

    private void Update()
    {
        RefreshSilhouettesIfNeeded(force: false);

        float stress = enableImpatience ? Mathf.Clamp01(impatienceLevel) : 0f;
        bool activeHover = enableHoverAndClick && isHovered;
        if (!enableHoverAndClick) isHovered = false;

        if (animateCardTransform)
        {
            float t = Time.unscaledDeltaTime * transitionSpeed;
            float stressPulse = stress > 0.01f
                ? 1f + Mathf.Sin(Time.unscaledTime * 14f) * (impatientScalePulse * stress)
                : 1f;

            float hoverMult = activeHover ? hoverScale : 1f;
            float clickMult = enableHoverAndClick ? punchScaleMultiplier : 1f;
            Vector3 targetScale = initialCardScale * hoverMult * clickMult * stressPulse;

            float tremorAngle = stress > 0.01f
                ? (Mathf.PerlinNoise(Time.unscaledTime * 28f, 3.1f) * 2f - 1f) * impatientTiltTremor * stress
                : 0f;

            float baseAngle = (activeHover ? hoverTiltAngle : 0f) + tremorAngle;
            Quaternion targetRot = initialCardRot * Quaternion.Euler(0f, 0f, baseAngle);

            Transform targetTr = cardRect != null ? (Transform)cardRect : transform;
            targetTr.localScale = Vector3.Lerp(targetTr.localScale, targetScale, t);
            targetTr.localRotation = Quaternion.Slerp(targetTr.localRotation, targetRot, t);
        }

        if (silhouettes.Count == 0) return;

        float currentBreathSpeed = outlineBreathSpeed * Mathf.Lerp(1f, impatientBreathSpeedMultiplier, stress);
        breathPhase += Time.unscaledDeltaTime * currentBreathSpeed;
        breathValue = (Mathf.Sin(breathPhase) + 1f) * 0.5f;

        if (activeHover)
        {
            currentBaseColor = hoverOutlineColor;
        }
        else if (enableHighlight)
        {
            Color activeColorA = Color.Lerp(outlineColorA, impatientOutlineColor, stress);
            currentBaseColor = Color.Lerp(activeColorA, outlineColorB, breathValue);
        }
        else if (stress > 0.01f)
        {
            currentBaseColor = Color.Lerp(impatientOutlineColor, outlineColorB, breathValue * 0.65f);
            currentBaseColor.a *= stress;
        }
        else
        {
            currentBaseColor = new Color(outlineColorA.r, outlineColorA.g, outlineColorA.b, 0f);
        }

        echoProgress = -1f;
        bool canRunEcho = enableEchoWave && (enableHighlight || stress > 0.01f) && !activeHover;
        if (canRunEcho)
        {
            float currentEchoInterval = echoInterval * Mathf.Lerp(1f, 0.65f, stress);
            echoTimer += Time.unscaledDeltaTime;
            if (echoTimer >= currentEchoInterval) echoTimer -= currentEchoInterval;

            if (echoTimer <= echoDuration)
                echoProgress = echoTimer / Mathf.Max(0.01f, echoDuration);
        }

        Color activeEchoCol = enableHighlight
            ? Color.Lerp(echoColor, impatientOutlineColor, stress)
            : new Color(impatientOutlineColor.r, impatientOutlineColor.g, impatientOutlineColor.b, echoColor.a * stress);

        activeEchoCol.a = echoProgress >= 0f ? activeEchoCol.a * (1f - echoProgress) : 0f;
        currentEchoColor = activeEchoCol;
    }

    private void LateUpdate()
    {
        if (silhouettes.Count == 0) return;

        if (uiOutlinesRoot != null && uiOutlinesRoot.GetSiblingIndex() != 0)
            uiOutlinesRoot.SetSiblingIndex(0);

        float stress = enableImpatience ? Mathf.Clamp01(impatienceLevel) : 0f;
        bool activeHover = enableHoverAndClick && isHovered;

        // Respire sans jamais créer de jour entre le contour et la bordure de la carte
        float breathSpan = Mathf.Min(outlineBreathScale, 0.018f);
        float baseScaleMult = Mathf.Lerp(1f - breathSpan, 1f, breathValue);

        float easedEcho = echoProgress >= 0f ? 1f - Mathf.Pow(1f - echoProgress, 2f) : 0f;
        float echoScaleMult = 1f + (easedEcho * echoExpandAmount);

        bool showBase = enableHighlight || activeHover || stress > 0.01f;
        bool showEcho = enableEchoWave && (enableHighlight || stress > 0.01f) && !activeHover && echoProgress >= 0f;

        foreach (SilhouettePair pair in silhouettes)
        {
            if (pair.hollowSprite == null) continue;

            if (pair.sourceSpriteRenderer != null)
            {
                SyncSpriteSilhouette(pair, pair.baseSpriteRenderer, baseScaleMult, -1, showBase, currentBaseColor);
                SyncSpriteSilhouette(pair, pair.echoSpriteRenderer, echoScaleMult, -2, showEcho, currentEchoColor);
            }
            else
            {
                SyncUiSilhouette(pair, pair.baseUiImage, pair.baseRect, baseScaleMult, showBase, currentBaseColor);
                SyncUiSilhouette(pair, pair.echoUiImage, pair.echoRect, echoScaleMult, showEcho, currentEchoColor);
            }
        }
    }

    private static void SyncUiSilhouette(
        SilhouettePair pair,
        Image dstImg,
        RectTransform dstRect,
        float scaleMult,
        bool visible,
        Color col)
    {
        if (pair.sourceRect == null || dstImg == null) return;

        bool sourceEnabled = pair.sourceRect.gameObject.activeInHierarchy
            && ((pair.sourceImage != null && pair.sourceImage.enabled && pair.sourceImage.sprite != null)
             || (pair.sourceRawImage != null && pair.sourceRawImage.enabled && pair.sourceRawImage.texture != null));

        dstImg.enabled = visible && sourceEnabled && col.a > 0.001f;
        if (!dstImg.enabled) return;

        dstImg.color = col;

        Vector2 rectSize = pair.sourceRect.rect.size;
        Vector2 drawSize = rectSize;
        Vector2 localOffset = Vector2.zero;

        if (pair.sourceImage != null && pair.sourceImage.preserveAspect && pair.sourceImage.sprite != null)
        {
            float sprRatio = pair.sourceImage.sprite.rect.width / Mathf.Max(1f, pair.sourceImage.sprite.rect.height);
            float rectRatio = rectSize.x / Mathf.Max(0.0001f, rectSize.y);
            if (rectRatio > sprRatio)
                drawSize.x = rectSize.y * sprRatio;
            else
                drawSize.y = rectSize.x / sprRatio;

            localOffset = new Vector2(
                (rectSize.x - drawSize.x) * (pair.sourceRect.pivot.x - 0.5f),
                (rectSize.y - drawSize.y) * (pair.sourceRect.pivot.y - 0.5f)
            );
        }

        Transform root = dstRect.parent;
        Vector3 rootLossy = root.lossyScale;
        Vector3 srcLossy = pair.sourceRect.lossyScale;
        float sx = Mathf.Abs(rootLossy.x) > 0.0001f ? Mathf.Abs(srcLossy.x / rootLossy.x) : 1f;
        float sy = Mathf.Abs(rootLossy.y) > 0.0001f ? Mathf.Abs(srcLossy.y / rootLossy.y) : 1f;

        Vector3 localCenter = (Vector3)pair.sourceRect.rect.center + (Vector3)localOffset;
        Vector3 worldCenter = pair.sourceRect.TransformPoint(localCenter);

        dstRect.localPosition = root.InverseTransformPoint(worldCenter);
        dstRect.rotation = pair.sourceRect.rotation;
        dstRect.sizeDelta = new Vector2(drawSize.x * sx * pair.bakedScaleX, drawSize.y * sy * pair.bakedScaleY);
        dstRect.localScale = new Vector3(scaleMult, scaleMult, 1f);
    }

    private static void SyncSpriteSilhouette(
        SilhouettePair pair,
        SpriteRenderer dst,
        float scaleMult,
        int orderOffset,
        bool visible,
        Color col)
    {
        SpriteRenderer src = pair.sourceSpriteRenderer;
        if (dst == null || src == null || src.sprite == null) return;

        dst.enabled = visible && src.enabled && col.a > 0.001f;
        if (!dst.enabled) return;

        dst.color = col;
        dst.flipX = src.flipX;
        dst.flipY = src.flipY;
        dst.sortingLayerID = src.sortingLayerID;
        dst.sortingOrder = src.sortingOrder + orderOffset;

        Bounds b = src.sprite.bounds;
        Vector3 center = b.center;
        if (src.flipX) center.x = -center.x;
        if (src.flipY) center.y = -center.y;

        float unscaledW = pair.texW / GeneratedPPU;
        float unscaledH = pair.texH / GeneratedPPU;
        float sx = unscaledW > 0.0001f ? (b.size.x * pair.bakedScaleX) / unscaledW : 1f;
        float sy = unscaledH > 0.0001f ? (b.size.y * pair.bakedScaleY) / unscaledH : 1f;

        dst.transform.localPosition = new Vector3(center.x, center.y, 0f);
        dst.transform.localRotation = Quaternion.identity;
        dst.transform.localScale = new Vector3(sx * scaleMult, sy * scaleMult, 1f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (enableHoverAndClick) isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;

    // --- Méthodes publiques pour le gameplay ---

    public void SetHighlightActive(bool active) => enableHighlight = active;
    public void SetImpatienceEnabled(bool enabled) => enableImpatience = enabled;
    public void SetImpatience(float normalized01) => impatienceLevel = Mathf.Clamp01(normalized01);

    public void SetModulesActive(bool highlight, bool echoWave, bool hoverAndClick, bool impatience)
    {
        enableHighlight = highlight;
        enableEchoWave = echoWave;
        enableHoverAndClick = hoverAndClick;
        enableImpatience = impatience;
        if (!hoverAndClick) isHovered = false;
    }

    public void PlayClickPunch()
    {
        if (!enableHoverAndClick || !gameObject.activeInHierarchy) return;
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

        for (int i = 0; i < silhouettes.Count; i++)
            silhouettes[i].DisposeGenerated();

        for (int i = 0; i < spawnedObjects.Count; i++)
        {
            if (spawnedObjects[i] != null)
                Destroy(spawnedObjects[i]);
        }
    }

    [ContextMenu("Test : Simuler un clic")]
    private void TestClick() => PlayClickPunch();

    [ContextMenu("Test : Patient impatient (100%)")]
    private void TestImpatientMax()
    {
        enableImpatience = true;
        SetImpatience(1f);
    }

    [ContextMenu("Test : Patient calme (0%)")]
    private void TestImpatientReset() => SetImpatience(0f);
}