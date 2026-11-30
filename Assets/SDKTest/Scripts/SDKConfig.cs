// Cấu hình chung cho màn test SDK.
// Tất cả ID AdMob bên dưới là ID TEST chính thức của Google — an toàn để test, không tính doanh thu.
// https://developers.google.com/admob/unity/test-ads
namespace SDKTest
{
    public static class SDKConfig
    {
        // ---------------- AdMob (Test IDs của Google) ----------------
        public const string AdMobAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string AdMobIOSAppId = "ca-app-pub-3940256099942544~1458002511";

#if UNITY_IOS
        public const string AdMobBannerId = "ca-app-pub-3940256099942544/2934735716";
        public const string AdMobInterstitialId = "ca-app-pub-3940256099942544/4411468910";
        public const string AdMobRewardedId = "ca-app-pub-3940256099942544/1712485313";
#else
        public const string AdMobBannerId = "ca-app-pub-3940256099942544/6300978111";
        public const string AdMobInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string AdMobRewardedId = "ca-app-pub-3940256099942544/5224354917";
#endif

        // ---------------- AppLovin MAX ----------------
        // MAX không có ad unit test công khai: tạo app + ad unit trên dashboard.applovin.com,
        // rồi bật Test Mode cho thiết bị (MAX > Test Mode) hoặc thêm GAID vào MaxTestDeviceIds.
        // SDK Key: AppLovin > Integration Manager (hoặc điền ở đây, menu SDK Test > Setup sẽ ghi vào).
        public const string AppLovinSdkKey = "";
#if UNITY_IOS
        public const string MaxBannerId = "YOUR_IOS_BANNER_AD_UNIT_ID";
        public const string MaxInterstitialId = "YOUR_IOS_INTERSTITIAL_AD_UNIT_ID";
        public const string MaxRewardedId = "YOUR_IOS_REWARDED_AD_UNIT_ID";
#else
        public const string MaxBannerId = "YOUR_ANDROID_BANNER_AD_UNIT_ID";
        public const string MaxInterstitialId = "YOUR_ANDROID_INTERSTITIAL_AD_UNIT_ID";
        public const string MaxRewardedId = "YOUR_ANDROID_REWARDED_AD_UNIT_ID";
#endif
        public static readonly string[] MaxTestDeviceIds = { };

        // ---------------- IAP ----------------
        // Trong Editor dùng Fake Store (sandbox của Unity IAP).
        // Trên thiết bị: tạo các product id này trên Google Play Console / App Store Connect
        // và dùng tài khoản License Tester / Sandbox Tester.
        // true = luôn dùng Fake Store, kể cả khi build ra điện thoại → test mua hàng
        // KHÔNG cần tài khoản Google Play Console / App Store Connect.
        // Đổi thành false khi đã có tài khoản và tạo sản phẩm thật trên store.
        public const bool IapUseFakeStoreOnDevice = true;

        // Giao diện Fake Store khi bấm mua:
        //  Default       → không hiện popup, mua luôn thành công
        //  StandardUser  → popup Buy / Cancel (giống người dùng thật)
        //  DeveloperUser → popup chọn kết quả: thành công hoặc từng loại lỗi (UserCancelled, PaymentDeclined, ...)
        public const UnityEngine.Purchasing.FakeStoreUIMode IapFakeStoreUIMode =
            UnityEngine.Purchasing.FakeStoreUIMode.StandardUser;

        public const string ProductCoins = "com.sdktest.coins100";       // Consumable
        public const string ProductRemoveAds = "com.sdktest.removeads";   // Non-consumable
        public const string ProductVip = "com.sdktest.vip_monthly";       // Subscription

        // ---------------- App ----------------
        public const string PackageName = "com.sdktest.demo";
    }
}
