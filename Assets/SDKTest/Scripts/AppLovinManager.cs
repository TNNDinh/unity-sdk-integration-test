using System;
using UnityEngine;

namespace SDKTest
{
    public class AppLovinManager : MonoBehaviour
    {
        const string Tag = "MAX";

        bool bannerCreated;
        bool callbacksHooked;

        public SdkState State { get; private set; }
        public event Action StateChanged;

        public void Initialize()
        {
            if (State == SdkState.Initializing || State == SdkState.Ready) return;
            SetState(SdkState.Initializing);
            HookCallbacks();

            if (SDKConfig.MaxTestDeviceIds.Length > 0)
                MaxSdk.SetTestDeviceAdvertisingIdentifiers(SDKConfig.MaxTestDeviceIds);
            MaxSdk.SetVerboseLogging(true);

            SDKLog.Info(Tag, "MaxSdk.InitializeSdk...");
            MaxSdk.InitializeSdk();
        }

        void HookCallbacks()
        {
            if (callbacksHooked) return;
            callbacksHooked = true;

            MaxSdkCallbacks.OnSdkInitializedEvent += cfg =>
            {
                if (cfg.IsSuccessfullyInitialized)
                {
                    SDKLog.Ok(Tag, $"Khởi tạo OK. Country: {cfg.CountryCode}, TestMode: {cfg.IsTestModeEnabled}");
                    SetState(SdkState.Ready);
                }
                else
                {
                    SDKLog.Error(Tag, "Khởi tạo lỗi — kiểm tra SDK Key trong AppLovin > Integration Manager.");
                    SetState(SdkState.Failed);
                }
            };

            // Banner
            MaxSdkCallbacks.Banner.OnAdLoadedEvent += (id, info) => SDKLog.Ok(Tag, $"Banner loaded ({info.NetworkName}).");
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += (id, err) => SDKLog.Error(Tag, $"Banner load lỗi: {err.Code} {err.Message}");

            // Interstitial
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += (id, info) => SDKLog.Ok(Tag, $"Interstitial loaded ({info.NetworkName}).");
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += (id, err) => SDKLog.Error(Tag, $"Interstitial load lỗi: {err.Code} {err.Message}");
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += (id, info) => SDKLog.Info(Tag, "Interstitial displayed.");
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += (id, err, info) => SDKLog.Error(Tag, "Interstitial show lỗi: " + err.Message);
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += (id, info) => SDKLog.Ok(Tag, "Interstitial closed.");

            // Rewarded
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += (id, info) => SDKLog.Ok(Tag, $"Rewarded loaded ({info.NetworkName}).");
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += (id, err) => SDKLog.Error(Tag, $"Rewarded load lỗi: {err.Code} {err.Message}");
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += (id, err, info) => SDKLog.Error(Tag, "Rewarded show lỗi: " + err.Message);
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += (id, reward, info) => SDKLog.Ok(Tag, $"Nhận thưởng: {reward.Amount} {reward.Label}");
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += (id, info) => SDKLog.Info(Tag, "Rewarded closed.");
        }

        // ---------------- Banner ----------------
        public void ShowBanner()
        {
            if (!EnsureReady() || !EnsureAdUnit(SDKConfig.MaxBannerId)) return;
            if (!bannerCreated)
            {
                MaxSdk.CreateBanner(SDKConfig.MaxBannerId,
                    new MaxSdkBase.AdViewConfiguration(MaxSdkBase.AdViewPosition.BottomCenter));
                MaxSdk.SetBannerBackgroundColor(SDKConfig.MaxBannerId, Color.black);
                bannerCreated = true;
            }
            MaxSdk.ShowBanner(SDKConfig.MaxBannerId);
            SDKLog.Info(Tag, "Banner show.");
        }

        public void HideBanner()
        {
            if (!bannerCreated) return;
            MaxSdk.HideBanner(SDKConfig.MaxBannerId);
            SDKLog.Info(Tag, "Banner hide.");
        }

        // ---------------- Interstitial ----------------
        public void LoadInterstitial()
        {
            if (!EnsureReady() || !EnsureAdUnit(SDKConfig.MaxInterstitialId)) return;
            SDKLog.Info(Tag, "Interstitial load...");
            MaxSdk.LoadInterstitial(SDKConfig.MaxInterstitialId);
        }

        public void ShowInterstitial()
        {
            if (!EnsureReady()) return;
            if (MaxSdk.IsInterstitialReady(SDKConfig.MaxInterstitialId)) MaxSdk.ShowInterstitial(SDKConfig.MaxInterstitialId);
            else SDKLog.Error(Tag, "Interstitial chưa sẵn sàng — bấm Load trước.");
        }

        // ---------------- Rewarded ----------------
        public void LoadRewarded()
        {
            if (!EnsureReady() || !EnsureAdUnit(SDKConfig.MaxRewardedId)) return;
            SDKLog.Info(Tag, "Rewarded load...");
            MaxSdk.LoadRewardedAd(SDKConfig.MaxRewardedId);
        }

        public void ShowRewarded()
        {
            if (!EnsureReady()) return;
            if (MaxSdk.IsRewardedAdReady(SDKConfig.MaxRewardedId)) MaxSdk.ShowRewardedAd(SDKConfig.MaxRewardedId);
            else SDKLog.Error(Tag, "Rewarded chưa sẵn sàng — bấm Load trước.");
        }

        public void ShowMediationDebugger()
        {
            if (!EnsureReady()) return;
            MaxSdk.ShowMediationDebugger();
        }

        bool EnsureReady()
        {
            if (State == SdkState.Ready) return true;
            SDKLog.Error(Tag, "Chưa khởi tạo xong (state: " + State + ").");
            return false;
        }

        static bool EnsureAdUnit(string id)
        {
            if (!string.IsNullOrEmpty(id) && !id.StartsWith("YOUR_")) return true;
            // Trong Editor, MAX hiện quảng cáo giả (stub) với mọi ID → test được không cần tài khoản AppLovin.
            if (Application.isEditor) return true;
            SDKLog.Error(Tag, "Chưa điền Ad Unit ID của MAX trong SDKConfig.cs (cần tài khoản AppLovin).");
            return false;
        }

        void SetState(SdkState s)
        {
            State = s;
            StateChanged?.Invoke();
        }
    }
}
