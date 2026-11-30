using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SDKTest
{
    /// <summary>
    /// Màn test SDK: tự dựng toàn bộ UI bằng code (Canvas, nút, panel log).
    /// Chỉ cần gắn component này vào 1 GameObject trong scene.
    /// </summary>
    public class SDKTestUI : MonoBehaviour
    {
        [SerializeField] bool autoInitialize = true;

        FirebaseManager firebase;
        IAPManager iap;
        AdMobManager admob;
        AppLovinManager max;

        Font font;
        Text rcText, rcStatus;
        Text logText, firebaseStatus, iapStatus, admobStatus, maxStatus, walletText;
        ScrollRect logScroll;
        bool logDirty;

        static readonly Color BgColor = new Color32(0x14, 0x17, 0x1F, 0xFF);
        static readonly Color CardColor = new Color32(0x22, 0x27, 0x33, 0xFF);
        static readonly Color BtnColor = new Color32(0x3B, 0x6E, 0xF0, 0xFF);
        static readonly Color BtnAltColor = new Color32(0x4A, 0x52, 0x66, 0xFF);

        void Awake()
        {
            // Mặc định Unity khoá 30 FPS trên Android/iOS (targetFrameRate = -1).
            // Chạy theo tần số quét thật của màn hình (60/90/120 Hz).
            QualitySettings.vSyncCount = 0;
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = hz >= 30 ? hz : 60;

            font =Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            firebase = gameObject.AddComponent<FirebaseManager>();
            iap = gameObject.AddComponent<IAPManager>();
            admob = gameObject.AddComponent<AdMobManager>();
            max = gameObject.AddComponent<AppLovinManager>();

            EnsureCamera();
            EnsureEventSystem();
            BuildUI();

            firebase.StateChanged += RefreshStatus;
            iap.StateChanged += RefreshStatus;
            admob.StateChanged += RefreshStatus;
            max.StateChanged += RefreshStatus;
            firebase.RemoteConfigChanged += RefreshStatus;
            SDKLog.Changed += () => logDirty = true;
            RefreshStatus();
            logDirty = true;
        }

        void Start()
        {
            SDKLog.Info("App", $"Platform: {Application.platform}, Unity {Application.unityVersion}, " +
                               $"targetFrameRate: {Application.targetFrameRate} " +
                               $"(màn hình {Screen.currentResolution.refreshRateRatio.value:0} Hz)");
            if (!autoInitialize) return;
            firebase.Initialize();
            iap.Initialize();
            admob.Initialize();
            max.Initialize();
        }

        void LateUpdate()
        {
            if (!logDirty) return;
            logDirty = false;
            var sb = new StringBuilder();
            foreach (var l in SDKLog.Lines) sb.AppendLine(l);
            logText.text = sb.ToString();
            Canvas.ForceUpdateCanvases();
            logScroll.verticalNormalizedPosition = 0f;
        }

        // ============================ UI ============================

        void BuildUI()
        {
            var canvasGo = new GameObject("SDKTestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = NewImage("Background", canvasGo.transform, BgColor);
            Stretch(bg.rectTransform);

            // Vùng an toàn: chừa chỗ banner AdMob (trên) và banner MAX (dưới).
            var safe = NewRect("SafeArea", canvasGo.transform);
            Stretch(safe);
            canvasGo.AddComponent<SafeAreaFitter>().target = safe;

            var root = NewRect("Root", safe);
            Stretch(root, new Vector2(24, 190), new Vector2(-24, -170));
            var rootLayout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            rootLayout.spacing = 16;
            rootLayout.childControlWidth = rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            var title = NewText("Title", root, "SDK TEST", 56, FontStyle.Bold, TextAnchor.MiddleCenter);
            AddLayout(title.gameObject, 80);

            // ----- Danh sách nút (cuộn được) -----
            var listScroll = NewScroll("ButtonList", root, out var content);
            listScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1.6f;
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 16;
            contentLayout.padding = new RectOffset(0, 0, 0, 8);
            contentLayout.childControlWidth = contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var fb = NewCard(content, "Firebase", out firebaseStatus);
            AddButtons(fb,
                ("Init", firebase.Initialize, true),
                ("Log Event", firebase.LogTestEvent, false),
                ("Level Up Event", firebase.LogLevelUp, false));

            var rc = NewCard(content, "Remote Config", out rcStatus);
            rcText = NewText("RCValues", rc, "", 28, FontStyle.Normal, TextAnchor.UpperLeft);
            rcText.supportRichText = true;
            rcText.horizontalOverflow = HorizontalWrapMode.Wrap;
            rcText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            AddButtons(rc,
                ("Fetch & Activate", firebase.FetchRemoteConfig, false),
                ("Show All Keys", firebase.LogAllValues, false),
                ("Realtime ON/OFF", firebase.ToggleRealtime, false));

            var ip = NewCard(content, "In-App Purchase", out iapStatus);
            walletText = NewText("Wallet", ip, "", 30, FontStyle.Normal, TextAnchor.MiddleLeft);
            AddLayout(walletText.gameObject, 40);
            AddButtons(ip,
                ("Init", iap.Initialize, true),
                ("Buy Coins", () => iap.Buy(SDKConfig.ProductCoins), false),
                ("Buy Remove Ads", () => iap.Buy(SDKConfig.ProductRemoveAds), false),
                ("Buy VIP (Sub)", () => iap.Buy(SDKConfig.ProductVip), false),
                ("Restore", iap.RestorePurchases, false),
                ("List Products", iap.LogProducts, false));

            var am = NewCard(content, "Google AdMob", out admobStatus);
            AddButtons(am,
                ("Init", admob.Initialize, true),
                ("Show Banner", admob.ShowBanner, false),
                ("Hide Banner", admob.DestroyBanner, false),
                ("Load Interstitial", admob.LoadInterstitial, false),
                ("Show Interstitial", admob.ShowInterstitial, false),
                ("Load Rewarded", admob.LoadRewarded, false),
                ("Show Rewarded", admob.ShowRewarded, false));

            var mx = NewCard(content, "AppLovin MAX", out maxStatus);
            AddButtons(mx,
                ("Init", max.Initialize, true),
                ("Show Banner", max.ShowBanner, false),
                ("Hide Banner", max.HideBanner, false),
                ("Load Interstitial", max.LoadInterstitial, false),
                ("Show Interstitial", max.ShowInterstitial, false),
                ("Load Rewarded", max.LoadRewarded, false),
                ("Show Rewarded", max.ShowRewarded, false),
                ("Mediation Debugger", max.ShowMediationDebugger, false));

            // ----- Panel log -----
            var logHeader = NewRect("LogHeader", root);
            AddLayout(logHeader.gameObject, 60);
            var logTitle = NewText("LogTitle", logHeader, "LOG", 34, FontStyle.Bold, TextAnchor.MiddleLeft);
            Stretch(logTitle.rectTransform);
            var clearBtn = NewButton(logHeader, "Clear", SDKLog.Clear, BtnAltColor, 28);
            var cr = (RectTransform)clearBtn.transform;
            cr.anchorMin = new Vector2(1, 0); cr.anchorMax = new Vector2(1, 1);
            cr.pivot = new Vector2(1, 0.5f);
            cr.sizeDelta = new Vector2(180, 0);
            cr.anchoredPosition = Vector2.zero;

            logScroll = NewScroll("Log", root, out var logContent);
            logScroll.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            logScroll.GetComponent<Image>().color = new Color32(0x0B, 0x0D, 0x12, 0xFF);
            var logFitter = logContent.gameObject.AddComponent<ContentSizeFitter>();
            logFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var logLayout = logContent.gameObject.AddComponent<VerticalLayoutGroup>();
            logLayout.padding = new RectOffset(16, 16, 12, 12);
            logLayout.childControlWidth = logLayout.childControlHeight = true;
            logLayout.childForceExpandHeight = false;
            logText = NewText("LogText", logContent, "", 26, FontStyle.Normal, TextAnchor.UpperLeft);
            logText.supportRichText = true;
            logText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        RectTransform NewCard(Transform parent, string title, out Text status)
        {
            var card = NewImage(title + "Card", parent, CardColor);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 24);
            layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var header = NewRect("Header", card.transform);
            AddLayout(header.gameObject, 52);
            var t = NewText("Title", header, title, 38, FontStyle.Bold, TextAnchor.MiddleLeft);
            Stretch(t.rectTransform);
            status = NewText("Status", header, "", 30, FontStyle.Bold, TextAnchor.MiddleRight);
            Stretch(status.rectTransform);
            return card.rectTransform;
        }

        void AddButtons(RectTransform card, params (string label, Action action, bool primary)[] buttons)
        {
            var grid = NewRect("Buttons", card);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(320, 96);
            g.spacing = new Vector2(14, 14);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            g.childAlignment = TextAnchor.UpperCenter;
            // Không để lưới tự báo chiều rộng (sẽ kéo ô tràn màn hình) — chiều rộng do ô cha quyết định,
            // FlexibleGrid chia đều thành 3 cột.
            var le = grid.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 0;
            le.preferredWidth = 0;
            grid.gameObject.AddComponent<FlexibleGrid>();
            foreach (var b in buttons)
                NewButton(grid, b.label, b.action, b.primary ? BtnAltColor : BtnColor, 30);
        }

        Button NewButton(Transform parent, string label, Action onClick, Color color, int fontSize)
        {
            var img = NewImage(label + "Button", parent, color);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1, 1, 1, 0.92f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                try { onClick(); }
                catch (Exception e) { SDKLog.Error("UI", $"{label}: {e.GetType().Name} {e.Message}"); }
                RefreshStatus();
            });
            var t = NewText("Label", img.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, new Vector2(6, 4), new Vector2(-6, -4));
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 18;
            t.resizeTextMaxSize = fontSize;
            return btn;
        }

        ScrollRect NewScroll(string name, Transform parent, out RectTransform content)
        {
            var bg = NewImage(name, parent, new Color(0, 0, 0, 0));
            var scroll = bg.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;

            var viewport = NewRect("Viewport", bg.transform);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        void RefreshStatus()
        {
            if (firebaseStatus == null) return;
            SetStatus(firebaseStatus, firebase.State);
            SetStatus(iapStatus, iap.State);
            SetStatus(admobStatus, admob.State);
            SetStatus(maxStatus, max.State);
            rcText.text = firebase.DescribeValues();
            if (firebase.State != SdkState.Ready) SetStatus(rcStatus, firebase.State);
            else
            {
                rcStatus.text = firebase.RealtimeEnabled ? "● REALTIME" : "● READY";
                rcStatus.color = firebase.RealtimeEnabled ? new Color32(0x4A, 0xC8, 0xFF, 0xFF) : new Color32(0x5C, 0xE6, 0x7E, 0xFF);
            }
            walletText.text = $"Coins: {iap.Coins}    Remove Ads: {(iap.AdsRemoved ? "YES" : "no")}";
        }

        static void SetStatus(Text t, SdkState s)
        {
            switch (s)
            {
                case SdkState.Ready: t.text = "● READY"; t.color = new Color32(0x5C, 0xE6, 0x7E, 0xFF); break;
                case SdkState.Initializing: t.text = "● INIT..."; t.color = new Color32(0xFF, 0xC8, 0x4A, 0xFF); break;
                case SdkState.Failed: t.text = "● FAILED"; t.color = new Color32(0xFF, 0x6B, 0x6B, 0xFF); break;
                default: t.text = "● OFF"; t.color = new Color32(0x9A, 0xA0, 0xAE, 0xFF); break;
            }
        }

        // ============================ Helpers ============================

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(string name, Transform parent, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        Text NewText(string name, Transform parent, string text, int size, FontStyle style, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        static void AddLayout(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
        }

        static void Stretch(RectTransform rt) => Stretch(rt, Vector2.zero, Vector2.zero);

        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static void EnsureCamera()
        {
            if (Camera.main != null) return;
            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgColor;
            cam.orthographic = true;
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }

    /// <summary>Chia đều chiều rộng hiện có cho số cột của GridLayoutGroup.</summary>
    [RequireComponent(typeof(GridLayoutGroup))]
    public class FlexibleGrid : MonoBehaviour
    {
        GridLayoutGroup grid;
        RectTransform rt;
        float lastWidth = -1;

        void Awake()
        {
            grid = GetComponent<GridLayoutGroup>();
            rt = (RectTransform)transform;
        }

        void OnRectTransformDimensionsChange() => Apply();
        void Start() => Apply();

        void Apply()
        {
            if (grid == null || rt == null) return;
            float width = rt.rect.width;
            if (width <= 0 || Mathf.Approximately(width, lastWidth)) return;
            lastWidth = width;
            int cols = Mathf.Max(1, grid.constraintCount);
            float cell = (width - grid.padding.horizontal - grid.spacing.x * (cols - 1)) / cols;
            grid.cellSize = new Vector2(Mathf.Floor(cell), grid.cellSize.y);
        }
    }

    /// <summary>Co vùng UI theo Screen.safeArea (tai thỏ, thanh điều hướng).</summary>
    public class SafeAreaFitter : MonoBehaviour
    {
        public RectTransform target;
        Rect last;

        void Update()
        {
            if (target == null || Screen.safeArea == last) return;
            last = Screen.safeArea;
            var min = last.position;
            var max = last.position + last.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            target.anchorMin = min;
            target.anchorMax = max;
            target.offsetMin = target.offsetMax = Vector2.zero;
        }
    }
}
