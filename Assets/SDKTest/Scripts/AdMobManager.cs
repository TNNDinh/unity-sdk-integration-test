using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace SDKTest
{
    public class AdMobManager : MonoBehaviour
    {
        const string Tag = "AdMob";

        BannerView banner;
        InterstitialAd interstitial;
        RewardedAd rewarded;

        public SdkState State { get; private set; }
        public event Action StateChanged;

        public void Initialize()
        {
            if (State == SdkState.Initializing || State == SdkState.Ready) return;
            SetState(SdkState.Initializing);
            SDKLog.Info(Tag, "MobileAds.Initialize...");

            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(status =>
            {
                if (status == null)
                {
                    SDKLog.Error(Tag, "Khởi tạo lỗi (status null).");
                    SetState(SdkState.Failed);
                    return;
                }
                foreach (var kv in status.getAdapterStatusMap())
                    SDKLog.Info(Tag, $"Adapter {kv.Key}: {kv.Value.InitializationState}");
                SDKLog.Ok(Tag, "Khởi tạo OK (dùng Test Ad Unit của Google).");
                SetState(SdkState.Ready);
            });
        }

        // ---------------- Banner ----------------
        public void ShowBanner()
        {
            if (!EnsureReady()) return;
            DestroyBanner();
            banner = new BannerView(SDKConfig.AdMobBannerId, AdSize.Banner, AdPosition.Top);
            banner.OnBannerAdLoaded += () => SDKLog.Ok(Tag, "Banner loaded.");
            banner.OnBannerAdLoadFailed += e => SDKLog.Error(Tag, "Banner load lỗi: " + e.GetMessage());
            banner.OnAdPaid += v => SDKLog.Info(Tag, $"Banner paid: {v.Value} {v.CurrencyCode}");
            SDKLog.Info(Tag, "Banner load...");
            banner.LoadAd(new AdRequest());
        }

        public void DestroyBanner()
        {
            if (banner == null) return;
            banner.Destroy();
            banner = null;
            SDKLog.Info(Tag, "Banner destroyed.");
        }

        // ---------------- Interstitial ----------------
        public void LoadInterstitial()
        {
            if (!EnsureReady()) return;
            interstitial?.Destroy();
            interstitial = null;
            SDKLog.Info(Tag, "Interstitial load...");

            InterstitialAd.Load(SDKConfig.AdMobInterstitialId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    SDKLog.Error(Tag, "Interstitial load lỗi: " + error?.GetMessage());
                    return;
                }
                interstitial = ad;
                ad.OnAdFullScreenContentOpened += () => SDKLog.Info(Tag, "Interstitial opened.");
                ad.OnAdFullScreenContentClosed += () => SDKLog.Ok(Tag, "Interstitial closed.");
                ad.OnAdFullScreenContentFailed += e => SDKLog.Error(Tag, "Interstitial show lỗi: " + e.GetMessage());
                SDKLog.Ok(Tag, "Interstitial loaded.");
            });
        }

        public void ShowInterstitial()
        {
            if (interstitial != null && interstitial.CanShowAd()) interstitial.Show();
            else SDKLog.Error(Tag, "Interstitial chưa sẵn sàng — bấm Load trước.");
        }

        // ---------------- Rewarded ----------------
        public void LoadRewarded()
        {
            if (!EnsureReady()) return;
            rewarded?.Destroy();
            rewarded = null;
            SDKLog.Info(Tag, "Rewarded load...");

            RewardedAd.Load(SDKConfig.AdMobRewardedId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    SDKLog.Error(Tag, "Rewarded load lỗi: " + error?.GetMessage());
                    return;
                }
                rewarded = ad;
                ad.OnAdFullScreenContentClosed += () => SDKLog.Info(Tag, "Rewarded closed.");
                ad.OnAdFullScreenContentFailed += e => SDKLog.Error(Tag, "Rewarded show lỗi: " + e.GetMessage());
                SDKLog.Ok(Tag, "Rewarded loaded.");
            });
        }

        public void ShowRewarded()
        {
            if (rewarded != null && rewarded.CanShowAd())
                rewarded.Show(r => SDKLog.Ok(Tag, $"Nhận thưởng: {r.Amount} {r.Type}"));
            else
                SDKLog.Error(Tag, "Rewarded chưa sẵn sàng — bấm Load trước.");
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
            banner?.Destroy();
            interstitial?.Destroy();
            rewarded?.Destroy();
        }
    }
}
