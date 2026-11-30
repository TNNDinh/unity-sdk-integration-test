using System;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace SDKTest
{
    public class IAPManager : MonoBehaviour, IDetailedStoreListener
    {
        const string Tag = "IAP";
        const string RemoveAdsKey = "sdktest_remove_ads";
        const string CoinsKey = "sdktest_coins";

        IStoreController controller;
        IExtensionProvider extensions;

        public SdkState State { get; private set; }
        public event Action StateChanged;

        public int Coins => PlayerPrefs.GetInt(CoinsKey, 0);
        public bool AdsRemoved => PlayerPrefs.GetInt(RemoveAdsKey, 0) == 1;

        public async void Initialize()
        {
            if (State == SdkState.Initializing || State == SdkState.Ready) return;
            SetState(SdkState.Initializing);

            try
            {
                var options = new InitializationOptions().SetEnvironmentName("production");
                await UnityServices.InitializeAsync(options);
                SDKLog.Info(Tag, "Unity Gaming Services: " + UnityServices.State);
            }
            catch (Exception e)
            {
                // IAP vẫn chạy được (Fake Store) dù UGS lỗi, chỉ log lại.
                SDKLog.Error(Tag, "UnityServices.InitializeAsync lỗi: " + e.Message);
            }

            var module = StandardPurchasingModule.Instance();
            module.useFakeStoreUIMode = FakeStoreUIMode.StandardUser; // popup xác nhận mua
            module.useFakeStoreAlways = SDKConfig.IapUseFakeStoreOnDevice;
            SDKLog.Info(Tag, module.useFakeStoreAlways || Application.isEditor
                ? "Chế độ: Fake Store (sandbox, không cần tài khoản store)."
                : "Chế độ: store thật (Google Play / App Store).");
            var builder = ConfigurationBuilder.Instance(module);
            builder.AddProduct(SDKConfig.ProductCoins, ProductType.Consumable);
            builder.AddProduct(SDKConfig.ProductRemoveAds, ProductType.NonConsumable);
            builder.AddProduct(SDKConfig.ProductVip, ProductType.Subscription);

            SDKLog.Info(Tag, "UnityPurchasing.Initialize...");
            UnityPurchasing.Initialize(this, builder);
        }

        public void Buy(string productId)
        {
            if (controller == null)
            {
                SDKLog.Error(Tag, "Store chưa sẵn sàng.");
                return;
            }
            var product = controller.products.WithID(productId);
            if (product == null || !product.availableToPurchase)
            {
                SDKLog.Error(Tag, $"Sản phẩm '{productId}' không khả dụng.");
                return;
            }
            SDKLog.Info(Tag, $"Mua {productId} ({product.metadata.localizedPriceString})...");
            FirebaseManager.Instance?.TrackIapCheckout(productId, product.metadata.localizedPrice,
                                                       product.metadata.isoCurrencyCode);
            controller.InitiatePurchase(product);
        }

        public void RestorePurchases()
        {
            if (extensions == null)
            {
                SDKLog.Error(Tag, "Store chưa sẵn sàng.");
                return;
            }

            Action<bool, string> callback = (ok, msg) =>
            {
                if (ok) SDKLog.Ok(Tag, "Restore xong. " + msg);
                else SDKLog.Error(Tag, "Restore lỗi: " + msg);
            };

            if (Application.platform == RuntimePlatform.IPhonePlayer ||
                Application.platform == RuntimePlatform.OSXPlayer)
                extensions.GetExtension<IAppleExtensions>().RestoreTransactions(callback);
            else if (Application.platform == RuntimePlatform.Android)
                extensions.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions(callback);
            else
                SDKLog.Info(Tag, "Restore chỉ cần trên iOS/Android (Fake Store tự khôi phục non-consumable khi init).");
        }

        public void LogProducts()
        {
            if (controller == null) { SDKLog.Error(Tag, "Store chưa sẵn sàng."); return; }
            foreach (var p in controller.products.all)
                SDKLog.Info(Tag, $"{p.definition.id} | {p.definition.type} | {p.metadata.localizedPriceString} | owned receipt: {p.hasReceipt}");
        }

        // ---------------- IDetailedStoreListener ----------------

        public void OnInitialized(IStoreController c, IExtensionProvider e)
        {
            controller = c;
            extensions = e;
            SDKLog.Ok(Tag, $"Khởi tạo OK, {c.products.all.Length} sản phẩm.");
            SetState(SdkState.Ready);
        }

        public void OnInitializeFailed(InitializationFailureReason error) => OnInitializeFailed(error, null);

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            SDKLog.Error(Tag, $"Khởi tạo lỗi: {error} {message}");
            SetState(SdkState.Failed);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            var p = args.purchasedProduct;
            string id = p.definition.id;
            switch (id)
            {
                case SDKConfig.ProductCoins:
                    // Số coin nhận được lấy từ Remote Config 'coin_reward' (mặc định 100).
                    long reward = FirebaseManager.Instance != null ? FirebaseManager.Instance.GetLong("coin_reward") : 100;
                    PlayerPrefs.SetInt(CoinsKey, Coins + (int)reward);
                    SDKLog.Info(Tag, $"+{reward} coins (coin_reward từ Remote Config)");
                    break;
                case SDKConfig.ProductRemoveAds:
                    PlayerPrefs.SetInt(RemoveAdsKey, 1);
                    break;
            }
            PlayerPrefs.Save();
            SDKLog.Ok(Tag, $"Mua thành công: {id}. Coins = {Coins}, RemoveAds = {AdsRemoved}");

            bool fake = SDKConfig.IapUseFakeStoreOnDevice || Application.isEditor;
            FirebaseManager.Instance?.TrackIapPurchase(id, p.definition.type.ToString(),
                p.metadata.localizedPrice, p.metadata.isoCurrencyCode, p.transactionID, fake);
            StateChanged?.Invoke();
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription d)
        {
            SDKLog.Error(Tag, $"Mua lỗi {product.definition.id}: {d.reason} {d.message}");
            FirebaseManager.Instance?.TrackIapFailed(product.definition.id, d.reason.ToString());
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            SDKLog.Error(Tag, $"Mua lỗi {product.definition.id}: {reason}");
            FirebaseManager.Instance?.TrackIapFailed(product.definition.id, reason.ToString());
        }

        void SetState(SdkState s)
        {
            State = s;
            StateChanged?.Invoke();
        }
    }
}
