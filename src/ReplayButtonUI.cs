using System;
using Sunshine;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiscoVoiceReplay;

internal static class ReplayButtonUI
{
    private const string ButtonObjectName = "DiscoVoiceReplay_Button";

    private static GameObject _buttonGo;
    private static RectTransform _buttonRect;
    private static Button _button;
    private static Image _iconImg;
    private static CanvasGroup _canvasGroup;
    private static Canvas _buttonCanvas;
    private static Sprite _bgSprite;
    private static Sprite _iconSprite;
    private static int _lastOnClickFrame = -1;
    private static float _pulseUntilRealtime = -1f;

    internal static bool IsButtonAlive => _buttonGo != null && _button != null;
    internal static bool IsVisibleInHierarchy => _buttonGo != null && _buttonGo.activeInHierarchy;

    internal static void EnsureAttached(ConversationLogger logger)
    {
        if (!Plugin.Enabled.Value || logger == null) return;

        RectTransform parent = ResolveDialogueColumn(logger);
        if (parent == null) return;

        if (_buttonGo != null && _buttonGo.transform.parent == parent)
        {
            SyncCanvasOrder(parent);
            _buttonGo.transform.SetAsLastSibling();
            return;
        }

        if (_buttonGo != null)
        {
            Object.Destroy(_buttonGo);
            _buttonGo = null;
            _buttonRect = null;
            _button = null;
            _iconImg = null;
            _canvasGroup = null;
            _buttonCanvas = null;
        }

        var existing = parent.Find(ButtonObjectName);
        if (existing != null)
        {
            _buttonGo = existing.gameObject;
            _buttonRect = _buttonGo.GetComponent<RectTransform>();
            _button = _buttonGo.GetComponent<Button>();
            _canvasGroup = _buttonGo.GetComponent<CanvasGroup>();
            _buttonCanvas = _buttonGo.GetComponent<Canvas>();
            var iconTf = _buttonGo.transform.Find("Icon");
            _iconImg = iconTf != null ? iconTf.GetComponent<Image>() : null;
            SyncCanvasOrder(parent);
            return;
        }

        BuildButton(parent);
    }

    /// <summary>
    /// Locates the non-masked dark filmstrip dialogue panel ("RIGHT") so the button automatically
    /// follows the dialogue box across any window mode, resolution, or aspect ratio without SoftMask clipping.
    /// </summary>
    private static RectTransform ResolveDialogueColumn(ConversationLogger logger)
    {
        try
        {
            // 1. Prefer the exact non-masked filmstrip container "RIGHT" under Dialogue Panel / FODialogueUI.
            if (logger.FODialogueUI != null)
            {
                var foundRight = FindChildRecursive(logger.FODialogueUI.transform, "RIGHT", 4);
                if (foundRight != null)
                {
                    var rt = foundRight.GetComponent<RectTransform>();
                    if (rt != null) return rt;
                }
            }

            // 2. Fallback: walk up from logRenderer.logPanel, skipping Mask/Viewport containers.
            var lr = logger.logRenderer;
            if (lr != null && lr.logPanel != null)
            {
                RectTransform candidate = null;
                Transform cur = lr.logPanel.transform;
                for (int depth = 0; depth < 8 && cur != null; depth++)
                {
                    var rt = cur.GetComponent<RectTransform>();
                    string name = cur.name ?? "";
                    bool isMask = name.IndexOf("Mask", StringComparison.OrdinalIgnoreCase) >= 0
                               || name.IndexOf("Viewport", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (rt != null && !isMask)
                    {
                        float w = rt.rect.width;
                        float h = rt.rect.height;
                        if (w >= 400f && w <= 950f && h >= 500f)
                        {
                            candidate = rt;
                        }
                    }
                    if (logger.FODialogueUI != null && cur == logger.FODialogueUI.transform)
                        break;
                    cur = cur.parent;
                }
                if (candidate != null) return candidate;
            }
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogWarning($"[VoiceReplay] ResolveDialogueColumn fallback: {ex.Message}");
        }

        return logger.FODialogueUI != null ? logger.FODialogueUI : logger.GetComponent<RectTransform>();
    }

    private static Transform FindChildRecursive(Transform root, string targetName, int maxDepth)
    {
        if (root == null || maxDepth < 0) return null;
        for (int i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (child.name == targetName) return child;
            if (maxDepth > 0)
            {
                var found = FindChildRecursive(child, targetName, maxDepth - 1);
                if (found != null) return found;
            }
        }
        return null;
    }

    internal static void SetVisible(bool visible)
    {
        if (_buttonGo == null) return;
        _buttonGo.SetActive(visible && Plugin.Enabled.Value);
    }

    internal static void RefreshInteractable()
    {
        if (_button == null || _canvasGroup == null) return;
        bool canReplay = VoiceReplayer.HasReplayableVoice;
        _button.interactable = canReplay;
        _canvasGroup.alpha = canReplay ? 0.96f : 0.30f;
    }

    internal static void PulseFeedback()
    {
        _pulseUntilRealtime = Time.realtimeSinceStartup + 0.18f;
        if (_iconImg != null)
            _iconImg.color = new Color(0.88f, 0.33f, 0.21f, 1f); // Disco vermilion flash
    }

    internal static void TickVisuals()
    {
        if (_pulseUntilRealtime > 0f && Time.realtimeSinceStartup >= _pulseUntilRealtime)
        {
            _pulseUntilRealtime = -1f;
            if (_iconImg != null)
                _iconImg.color = Color.white;
        }
    }

    internal static void CheckPointerClickFallback()
    {
        if (_buttonGo == null || !_buttonGo.activeInHierarchy || _buttonRect == null) return;
        if (!Input.GetMouseButtonUp(0)) return;
        if (Time.frameCount == _lastOnClickFrame) return;

        Camera cam = null;
        var rootCanvas = _buttonCanvas != null ? _buttonCanvas.rootCanvas : _buttonGo.GetComponentInParent<Canvas>()?.rootCanvas;
        if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            cam = rootCanvas.worldCamera;

        if (RectTransformUtility.RectangleContainsScreenPoint(_buttonRect, Input.mousePosition, cam))
        {
            Plugin.DebugInfo($"POINTER_FALLBACK_HIT mouse=({Input.mousePosition.x:F0},{Input.mousePosition.y:F0}) cam={(cam != null ? cam.name : "Overlay")} hasVoice={VoiceReplayer.HasReplayableVoice}");
            if (VoiceReplayer.HasReplayableVoice)
            {
                VoiceReplayer.ReplayCurrentVoice("button_pointer");
            }
        }
    }

    private static void SyncCanvasOrder(RectTransform parent)
    {
        if (_buttonGo == null || _buttonCanvas == null || parent == null) return;
        int uiLayer = parent.gameObject.layer;
        _buttonGo.layer = uiLayer;
        if (_iconImg != null) _iconImg.gameObject.layer = uiLayer;

        var parentCanvas = parent.GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            _buttonCanvas.overrideSorting = true;
            _buttonCanvas.sortingLayerID = parentCanvas.sortingLayerID;
            _buttonCanvas.sortingOrder = parentCanvas.sortingOrder + 1; // e.g. 1025 + 1 = 1026: above dialogue filmstrip, below pause overlays
        }
    }

    private static void BuildButton(RectTransform parent)
    {
        if (_bgSprite == null) _bgSprite = CreateCardSprite(64);
        if (_iconSprite == null) _iconSprite = CreateReplayArrowSprite(64);

        int uiLayer = parent.gameObject.layer;

        _buttonGo = new GameObject(ButtonObjectName);
        _buttonGo.layer = uiLayer;
        _buttonGo.transform.SetParent(parent, false);

        _buttonRect = _buttonGo.AddComponent<RectTransform>();
        _buttonRect.anchorMin = new Vector2(1f, 1f);
        _buttonRect.anchorMax = new Vector2(1f, 1f);
        _buttonRect.pivot = new Vector2(1f, 1f);
        _buttonRect.anchoredPosition = new Vector2(Plugin.ButtonOffsetX.Value, Plugin.ButtonOffsetY.Value);
        float size = Mathf.Clamp(Plugin.ButtonSize.Value, 24f, 64f);
        _buttonRect.sizeDelta = new Vector2(size, size);

        var layout = _buttonGo.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;

        _canvasGroup = _buttonGo.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0.30f;
        _canvasGroup.interactable = true;
        _canvasGroup.blocksRaycasts = true;
        _canvasGroup.ignoreParentGroups = true;

        // Render on the exact same UI layer & sortingLayer just above the dialogue canvas (e.g. 1025 + 1 = 1026)
        // so FinalUICamera always draws it above the filmstrip background in every window mode & resolution.
        _buttonCanvas = _buttonGo.AddComponent<Canvas>();
        _buttonGo.AddComponent<GraphicRaycaster>();
        SyncCanvasOrder(parent);

        var bg = _buttonGo.AddComponent<Image>();
        bg.sprite = _bgSprite;
        bg.color = new Color(0.11f, 0.10f, 0.09f, 0.88f);
        bg.raycastTarget = true;

        var iconGo = new GameObject("Icon");
        iconGo.layer = uiLayer;
        iconGo.transform.SetParent(_buttonGo.transform, false);
        var iconRect = iconGo.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.15f, 0.15f);
        iconRect.anchorMax = new Vector2(0.85f, 0.85f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        _iconImg = iconGo.AddComponent<Image>();
        _iconImg.sprite = _iconSprite;
        _iconImg.color = Color.white;
        _iconImg.raycastTarget = false;

        _button = _buttonGo.AddComponent<Button>();
        _button.targetGraphic = _iconImg;
        _button.transition = Selectable.Transition.ColorTint;

        var nav = _button.navigation;
        nav.mode = Navigation.Mode.None;
        _button.navigation = nav;

        var colors = _button.colors;
        colors.normalColor = new Color(0.92f, 0.88f, 0.80f, 1f);
        colors.highlightedColor = new Color(1.00f, 0.97f, 0.90f, 1f);
        colors.pressedColor = new Color(0.86f, 0.32f, 0.20f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.55f, 0.52f, 0.48f, 0.7f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        _button.colors = colors;

        _button.onClick.AddListener((Action)(() =>
        {
            _lastOnClickFrame = Time.frameCount;
            VoiceReplayer.ReplayCurrentVoice("button_onclick");
        }));
        _button.interactable = false;

        _buttonGo.transform.SetAsLastSibling();
        Plugin.DebugInfo($"UI_BUTTON_ATTACHED parent=\"{parent.name}\" layer={uiLayer} sortOrder={_buttonCanvas.sortingOrder} parentRect={parent.rect.width:F0}x{parent.rect.height:F0} size={size} pos=({Plugin.ButtonOffsetX.Value},{Plugin.ButtonOffsetY.Value})");
    }

    private static Sprite CreateCardSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        float radius = size * 0.18f;
        float border = 2.2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Math.Abs(x + 0.5f - half) - (half - radius - 1f);
                float py = Math.Abs(y + 0.5f - half) - (half - radius - 1f);
                float dx = Math.Max(px, 0f);
                float dy = Math.Max(py, 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy) + Math.Min(Math.Max(px, py), 0f) - radius;

                float alpha = Mathf.Clamp01(0.5f - dist);
                if (alpha <= 0.001f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else
                {
                    float borderFactor = Mathf.Clamp01((dist + border) / 1.2f);
                    Color fill = new Color(1f, 1f, 1f, alpha);
                    Color rim = new Color(0.88f, 0.83f, 0.73f, alpha);
                    tex.SetPixel(x, y, Color.Lerp(fill, rim, borderFactor * 0.45f));
                }
            }
        }
        tex.Apply(false, false);
        Object.DontDestroyOnLoad(tex);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateReplayArrowSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float cx = size * 0.5f;
        float cy = size * 0.5f;
        float ringR = size * 0.31f;
        float halfThick = size * 0.060f;

        float tipAngle = 55f * Mathf.Deg2Rad;
        Vector2 tip = new Vector2(cx + Mathf.Cos(tipAngle) * ringR, cy + Mathf.Sin(tipAngle) * ringR);
        Vector2 fwd = new Vector2(Mathf.Sin(tipAngle), -Mathf.Cos(tipAngle));
        Vector2 outward = new Vector2(Mathf.Cos(tipAngle), Mathf.Sin(tipAngle));

        float headLen = size * 0.195f;
        float headHalfW = size * 0.150f;
        Vector2 p0 = tip + fwd * (headLen * 0.35f);
        Vector2 p1 = tip - fwd * (headLen * 0.65f) + outward * headHalfW;
        Vector2 p2 = tip - fwd * (headLen * 0.65f) - outward * headHalfW;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f;
                float fy = y + 0.5f;
                float dx = fx - cx;
                float dy = fy - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angleDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (angleDeg < 0f) angleDeg += 360f;

                float arcAlpha = 0f;
                if (angleDeg >= 55f || angleDeg <= 10f)
                {
                    float ringDist = Math.Abs(r - ringR) - halfThick;
                    arcAlpha = Mathf.Clamp01(0.5f - ringDist);
                }
                else
                {
                    float tailRad = 10f * Mathf.Deg2Rad;
                    float tx = cx + Mathf.Cos(tailRad) * ringR;
                    float ty = cy + Mathf.Sin(tailRad) * ringR;
                    float capDist = Mathf.Sqrt((fx - tx) * (fx - tx) + (fy - ty) * (fy - ty)) - halfThick;
                    arcAlpha = Mathf.Clamp01(0.5f - capDist);
                }

                float triDist = SignedDistTriangle(new Vector2(fx, fy), p0, p1, p2);
                float headAlpha = Mathf.Clamp01(0.5f - triDist);

                float alpha = Math.Max(arcAlpha, headAlpha);
                tex.SetPixel(x, y, alpha > 0.001f ? new Color(1f, 1f, 1f, alpha) : Color.clear);
            }
        }

        tex.Apply(false, false);
        Object.DontDestroyOnLoad(tex);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float SignedDistTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
        Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
        Vector2 d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
        Vector2 d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));
        Vector2 d = new Vector2(Math.Min(d0.x, Math.Min(d1.x, d2.x)), Math.Min(d0.y, Math.Min(d1.y, d2.y)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }
}
