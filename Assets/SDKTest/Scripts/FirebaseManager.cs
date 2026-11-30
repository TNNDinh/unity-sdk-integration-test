using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using UnityEngine;

namespace SDKTest
{
    public class FirebaseManager : MonoBehaviour
    {
        const string Tag = "Firebase";
        const string RcTag = "RemoteConfig";
        const string IapTag = "IAP-Track";

        public static FirebaseManager Instance { get; private set; }

        public SdkState State { get; private set; }
        public event Action StateChanged;

        /// <summary>Gọi khi giá trị Remote Config thay đổi (sau fetch/activate hoặc realtime update).</summary>
        public event Action RemoteConfigChanged;

        public bool RealtimeEnabled { get; private set; }

        // Các trường Remote Config mà app dùng + giá trị mặc định (khi chưa fetch / không có trên server).
        // Tạo các key trùng tên trên Firebase Console > Remote Config để ghi đè.
        public static readonly Dictionary<string, object> RemoteDefaults = new Dictionary<string, object>
        {
            { "welcome_message", "Hello from defaults" },
            { "show_ads", true },
            { "coin_reward", 100 },
            { "interstitial_cooldown_sec", 30 },
            { "theme_color", "#3B6EF0" },
        };

        void Awake() => Instance = this;

        public void Initialize()
        {
            if (State == SdkState.Initializing || State == SdkState.Ready) return;
            SetState(SdkState.Initializing);
            SDKLog.Info(Tag, "CheckAndFixDependenciesAsync...");

            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    SDKLog.Error(Tag, "Check dependencies lỗi: " + task.Exception?.GetBaseException().Message);
                    SetState(SdkState.Failed);
                    return;
                }

                var status = task.Result;
                if (status != DependencyStatus.Available)
                {
                    SDKLog.Error(Tag, "Dependency không khả dụng: " + status);
                    SetState(SdkState.Failed);
                    return;
                }

                try
                {
                    var app = FirebaseApp.DefaultInstance;
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                    SDKLog.Ok(Tag, $"Khởi tạo OK. Project: {app.Options.ProjectId}, AppId: {app.Options.AppId}");
                    SetState(SdkState.Ready);

                    // Nạp giá trị mặc định ngay để app luôn đọc được config, rồi fetch từ server.
                    FirebaseRemoteConfig.DefaultInstance.SetDefaultsAsync(RemoteDefaults)
                        .ContinueWithOnMainThread(_ => FetchRemoteConfig());
                }
                catch (Exception e)
                {
                    // Thường do thiếu google-services.json / GoogleService-Info.plist trong Assets/.
                    SDKLog.Error(Tag, "Khởi tạo lỗi (thiếu google-services.json?): " + e.Message);
                    SetState(SdkState.Failed);
                }
            });
        }

        // ============================ Analytics ============================

        public void LogTestEvent()
        {
            if (!EnsureReady()) return;
            FirebaseAnalytics.LogEvent("sdk_test_click",
                new Parameter("button", "log_event"),
                new Parameter("timestamp", DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            SDKLog.Ok(Tag, "Đã gửi event 'sdk_test_click' (xem ở Analytics > DebugView).");
        }

        public void LogLevelUp()
        {
            if (!EnsureReady()) return;
            FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventLevelUp,
                new Parameter(FirebaseAnalytics.ParameterLevel, UnityEngine.Random.Range(2, 50)));
            SDKLog.Ok(Tag, "Đã gửi event chuẩn 'level_up'.");
        }

        // ============================ IAP tracking ============================
        // Firebase tự ghi 'in_app_purchase' với giao dịch THẬT từ Google Play / App Store.
        // Fake Store không đi qua store thật nên ta tự log các event chuẩn GA4 dưới đây
        // (begin_checkout → purchase / iap_purchase_failed) để thấy được trong DebugView.

        public void TrackIapCheckout(string productId, decimal price, string currency)
        {
            if (State != SdkState.Ready) return;
            FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventBeginCheckout,
                new Parameter(FirebaseAnalytics.ParameterCurrency, currency),
                new Parameter(FirebaseAnalytics.ParameterValue, (double)price),
                new Parameter("item_id", productId));
            SDKLog.Info(IapTag, $"begin_checkout: {productId} {price} {currency}");
        }

        public void TrackIapPurchase(string productId, string productType, decimal price, string currency,
                                     string transactionId, bool isFakeStore)
        {
            if (State != SdkState.Ready)
            {
                SDKLog.Error(IapTag, "Firebase chưa READY → không gửi được event purchase.");
                return;
            }
            FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventPurchase,
                new Parameter(FirebaseAnalytics.ParameterCurrency, currency),
                new Parameter(FirebaseAnalytics.ParameterValue, (double)price),
                new Parameter("transaction_id", transactionId ?? ""),
                new Parameter("item_id", productId),
                new Parameter("item_category", productType),
                new Parameter("store", isFakeStore ? "fake_store" : Application.platform.ToString()));
            SDKLog.Ok(IapTag, $"purchase: {productId} {price} {currency} (tx: {transactionId})");
        }

        public void TrackIapFailed(string productId, string reason)
        {
            if (State != SdkState.Ready) return;
            FirebaseAnalytics.LogEvent("iap_purchase_failed",
                new Parameter("item_id", productId),
                new Parameter("reason", reason ?? "unknown"));
            SDKLog.Info(IapTag, $"iap_purchase_failed: {productId} ({reason})");
        }

        // ============================ Remote Config ============================

        /// <summary>Fetch giá trị mới nhất từ server (bỏ qua cache) rồi activate.</summary>
        public void FetchRemoteConfig()
        {
            if (!EnsureReady()) return;
            var rc = FirebaseRemoteConfig.DefaultInstance;
            SDKLog.Info(RcTag, "Fetch (cache = 0s)...");

            rc.FetchAsync(TimeSpan.Zero).ContinueWithOnMainThread(fetch =>
            {
                if (fetch.IsFaulted || fetch.IsCanceled)
                {
                    SDKLog.Error(RcTag, "Fetch lỗi: " + fetch.Exception?.GetBaseException().Message);
                    LogAllValues();
                    return;
                }
                rc.ActivateAsync().ContinueWithOnMainThread(activate =>
                {
                    SDKLog.Ok(RcTag, $"Fetch {rc.Info.LastFetchStatus}, activate = {activate.Result} " +
                                     $"(lúc {rc.Info.FetchTime.ToLocalTime():HH:mm:ss}).");
                    LogAllValues();
                    RemoteConfigChanged?.Invoke();
                });
            });
        }

        /// <summary>In ra TẤT CẢ trường Remote Config (cả key chỉ có trên server) kèm nguồn giá trị.</summary>
        public void LogAllValues()
        {
            if (!EnsureReady()) return;
            var all = GetAllValues();
            SDKLog.Info(RcTag, $"Có {all.Count} trường:");
            foreach (var kv in all)
                SDKLog.Info(RcTag, $"  {kv.Key} = \"{kv.Value.value}\"  [{kv.Value.source}]");
        }

        /// <summary>key → (giá trị dạng chuỗi, nguồn: Remote / Default / Static).</summary>
        public SortedDictionary<string, (string value, string source)> GetAllValues()
        {
            var result = new SortedDictionary<string, (string, string)>();
            if (State != SdkState.Ready) return result;
            var rc = FirebaseRemoteConfig.DefaultInstance;
            var keys = rc.AllValues.Keys.Union(RemoteDefaults.Keys);
            foreach (var key in keys)
            {
                var v = rc.GetValue(key);
                result[key] = (v.StringValue, SourceName(v.Source));
            }
            return result;
        }

        public string GetString(string key) =>
            State == SdkState.Ready ? FirebaseRemoteConfig.DefaultInstance.GetValue(key).StringValue
                                    : Convert.ToString(RemoteDefaults.TryGetValue(key, out var d) ? d : "");

        public long GetLong(string key) =>
            State == SdkState.Ready ? FirebaseRemoteConfig.DefaultInstance.GetValue(key).LongValue
                                    : Convert.ToInt64(RemoteDefaults.TryGetValue(key, out var d) ? d : 0);

        public bool GetBool(string key) =>
            State == SdkState.Ready ? FirebaseRemoteConfig.DefaultInstance.GetValue(key).BooleanValue
                                    : Convert.ToBoolean(RemoteDefaults.TryGetValue(key, out var d) ? d : false);

        public string DescribeValues()
        {
            var sb = new StringBuilder();
            foreach (var kv in GetAllValues())
            {
                string color = kv.Value.source == "REMOTE" ? "#7CFC9A" : "#9AA0AE";
                sb.AppendLine($"{kv.Key}: <color={color}>{kv.Value.value}</color> <size=20>[{kv.Value.source}]</size>");
            }
            return sb.Length == 0 ? "(chưa có dữ liệu Remote Config)" : sb.ToString().TrimEnd();
        }

        /// <summary>Bật/tắt nghe realtime: đổi value trên Console → app nhận gần như ngay lập tức.</summary>
        public void ToggleRealtime()
        {
            if (!EnsureReady()) return;
            var rc = FirebaseRemoteConfig.DefaultInstance;
            if (RealtimeEnabled)
            {
                rc.OnConfigUpdateListener -= OnConfigUpdated;
                RealtimeEnabled = false;
                SDKLog.Info(RcTag, "Realtime: OFF");
            }
            else
            {
                rc.OnConfigUpdateListener += OnConfigUpdated;
                RealtimeEnabled = true;
                SDKLog.Ok(RcTag, "Realtime: ON — hãy đổi giá trị trên Firebase Console rồi Publish.");
            }
            StateChanged?.Invoke();
        }

        void OnConfigUpdated(object sender, ConfigUpdateEventArgs args)
        {
            if (args.Error != RemoteConfigError.None)
            {
                SDKLog.Error(RcTag, "Realtime lỗi: " + args.Error);
                return;
            }
            var keys = string.Join(", ", args.UpdatedKeys);
            FirebaseRemoteConfig.DefaultInstance.ActivateAsync().ContinueWithOnMainThread(_ =>
            {
                SDKLog.Ok(RcTag, $"Realtime update, key thay đổi: {keys}");
                LogAllValues();
                RemoteConfigChanged?.Invoke();
            });
        }

        static string SourceName(ValueSource s)
        {
            switch (s)
            {
                case ValueSource.RemoteValue: return "REMOTE";
                case ValueSource.DefaultValue: return "DEFAULT";
                default: return "STATIC";
            }
        }

        bool EnsureReady()
        {
            if (State == SdkState.Ready) return true;
            SDKLog.Error(Tag, "Chưa khởi tạo xong (state: " + State + ").");
            return false;
        }

        void SetState(SdkState s)
        {
            State = s;
            StateChanged?.Invoke();
        }

        void OnDestroy()
        {
            if (RealtimeEnabled && State == SdkState.Ready)
                FirebaseRemoteConfig.DefaultInstance.OnConfigUpdateListener -= OnConfigUpdated;
            if (Instance == this) Instance = null;
        }
    }
}
