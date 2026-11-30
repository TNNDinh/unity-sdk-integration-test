# Unity SDK Integration Test

Dự án Unity mẫu tích hợp và kiểm thử 4 SDK phổ biến cho game mobile:

| SDK | Phiên bản | Chức năng test |
|---|---|---|
| **Firebase** (App, Analytics, Remote Config) | 14.2.0 | Init, log event, đọc toàn bộ trường Remote Config, realtime update, tracking IAP |
| **Unity In-App Purchasing** | 4.15.1 | Consumable / Non-consumable / Subscription, Restore, Fake Store (sandbox) |
| **Google AdMob** (Google Mobile Ads) | 11.7.0 | Banner, Interstitial, Rewarded (Test Ads của Google) |
| **AppLovin MAX** | 8.7.0 | Banner, Interstitial, Rewarded, Mediation Debugger |

- Unity **6000.2.6f2** (Unity 6), URP 2D, Input System mới.
- Màn test: `Assets/Scenes/SDKTest.unity` — toàn bộ UI được dựng bằng code (`SDKTestUI.cs`), có log realtime trên màn hình.

---

## 1. Cấu trúc nhánh

Mỗi SDK được tích hợp trên một nhánh riêng. Các nhánh **nối tiếp nhau** (nhánh sau tách từ nhánh trước) vì `IAPManager` gửi tracking sang `FirebaseManager`:

```
main ──●─────────────────────────────────────────────────●── (merge tất cả + README)
        \                                               /
         feature/firebase ── feature/iap ── feature/admob ── feature/applovin ── feature/sdk-test-ui
```

| Nhánh | Nội dung |
|---|---|
| `main` | Project gốc + toàn bộ tính năng đã merge |
| `feature/firebase` | Firebase App/Analytics/Remote Config + External Dependency Manager, `FirebaseManager.cs` |
| `feature/iap` | Unity IAP, `IAPManager.cs` (gửi `begin_checkout` / `purchase` / `iap_purchase_failed` lên Firebase) |
| `feature/admob` | Google Mobile Ads, `AdMobManager.cs`, `GoogleMobileAdsSettings.asset` (App ID test) |
| `feature/applovin` | AppLovin MAX, `AppLovinManager.cs` |
| `feature/sdk-test-ui` | Màn test (`SDKTestUI.cs`), scene `SDKTest.unity`, script tự cấu hình `SDKTestSetup.cs` |

---

## 2. Bắt đầu nhanh (Unity Editor)

1. Clone repo, mở bằng **Unity 6000.2.6f2** (Unity Hub > Add > chọn thư mục).
   Lần đầu Unity sẽ tải package từ các registry (OpenUPM, AppLovin) và file `GooglePackages/*.tgz` (Firebase).
2. **Firebase** — tạo file cấu hình (repo không chứa file này vì có API key):
   1. Vào <https://console.firebase.google.com> → *Create project* (chỉ cần tài khoản Gmail, miễn phí).
   2. *Add app* → **Android**, package name `com.sdktest.demo` → tải `google-services.json` → bỏ vào `Assets/`.
   3. (iOS) *Add app* → **Apple**, bundle ID `com.sdktest.demo` → tải `GoogleService-Info.plist` → bỏ vào `Assets/`.
   4. Unity tự sinh `Assets/StreamingAssets/google-services-desktop.json` để Firebase chạy được trong Editor.
3. Menu **SDK Test > Setup Project** (tự chạy lần đầu): tạo scene, ghi App ID AdMob test, package name, IL2CPP/ARM64.
4. Mở `Assets/Scenes/SDKTest.unity` → **Play**.

### Remote Config
Tạo các tham số sau trên *Firebase Console > Remote Config* rồi **Publish** (app có sẵn giá trị mặc định nếu chưa tạo):

| Key | Kiểu | Mặc định trong app | Dùng để |
|---|---|---|---|
| `welcome_message` | String | `Hello from defaults` | Hiển thị |
| `show_ads` | Boolean | `true` | Bật/tắt quảng cáo |
| `coin_reward` | Number | `100` | **Số coin nhận khi mua gói Coins (IAP)** |
| `interstitial_cooldown_sec` | Number | `30` | Khoảng cách giữa 2 interstitial |
| `theme_color` | String | `#3B6EF0` | Màu chủ đạo |

Test đổi giá trị: Play → bấm **Realtime ON/OFF** → đổi `coin_reward` trên Console → *Publish* → vài giây sau log hiện `Realtime update` và bảng đổi giá trị; bấm **Buy Coins** sẽ nhận số coin mới. Cột `[REMOTE]` / `[DEFAULT]` cho biết giá trị lấy từ server hay mặc định.

### IAP (sandbox)
- `SDKConfig.IapUseFakeStoreOnDevice = true` (mặc định): dùng **Fake Store** của Unity cả trong Editor lẫn trên điện thoại → test mua hàng **không cần** tài khoản Google Play Console / App Store Connect.
- Mỗi giao dịch gửi lên Firebase Analytics: `begin_checkout` → `purchase` (currency, value, transaction_id, item_id, store) hoặc `iap_purchase_failed`.

### AdMob
Dùng **Test Ad Unit chính thức của Google** (`ca-app-pub-3940256099942544/...`) — chạy được ngay, không cần tài khoản AdMob.

### AppLovin MAX
- **Editor:** MAX hiển thị quảng cáo giả (stub) với mọi ID → test được không cần tài khoản.
- **Thiết bị:** cần tài khoản <https://dash.applovin.com>:
  1. *AppLovin > Integration Manager* → nhập **SDK Key**.
  2. Tạo ad unit Banner / Interstitial / Rewarded → điền ID vào `Assets/SDKTest/Scripts/SDKConfig.cs`.
  3. Bật **Test Mode** cho thiết bị (*MAX > Test Mode*) hoặc thêm GAID vào `SDKConfig.MaxTestDeviceIds`.
  4. Dùng nút **Mediation Debugger** để kiểm tra adapter.

---

## 3. Build Android

**Yêu cầu:** Unity Android Build Support (+ OpenJDK, Android SDK & NDK) cài qua Unity Hub.

1. *File > Build Profiles* → **Android** → *Switch Platform*.
2. Kiểm tra *Player Settings* (đã được `SDKTestSetup` cấu hình):
   - Package Name `com.sdktest.demo` (phải trùng với app trên Firebase).
   - Scripting Backend **IL2CPP**, Target Architectures **ARM64** (+ ARMv7).
   - Minimum API Level **23** trở lên. Target API Level: *Automatic (highest installed)*.
3. *Assets > External Dependency Manager > Android Resolver > **Force Resolve*** (tải các thư viện Android của Firebase/AdMob/MAX vào Gradle).
4. Bật **Development Build** nếu muốn xem log bằng `adb logcat -s Unity`.
5. *Build And Run* (cắm điện thoại, bật USB debugging).

**Xem event Firebase trên Console (DebugView):**
```bash
adb shell setprop debug.firebase.analytics.app com.sdktest.demo
# tắt: adb shell setprop debug.firebase.analytics.app .none.
```
Sau đó mở *Firebase Console > Analytics > DebugView*. Lưu ý: trong Unity Editor, Analytics **không** gửi event thật lên server — chỉ log ra màn hình.

**IAP với Google Play thật** (khi đã có Play Console): đặt `IapUseFakeStoreOnDevice = false` → tạo 3 sản phẩm `com.sdktest.coins100` (consumable), `com.sdktest.removeads` (non-consumable), `com.sdktest.vip_monthly` (subscription) → upload bản build lên *Internal testing* → thêm email vào *License testing*.

---

## 4. Build iOS

**Yêu cầu:** máy **macOS** + **Xcode** (bản mới), **CocoaPods** (`brew install cocoapods` hoặc `sudo gem install cocoapods`), Unity iOS Build Support, tài khoản Apple (Personal Team miễn phí đủ để chạy trên máy thật).

1. Bỏ `GoogleService-Info.plist` vào `Assets/`.
2. *File > Build Profiles* → **iOS** → *Switch Platform*.
3. *Player Settings > Other Settings*:
   - Bundle Identifier `com.sdktest.demo`.
   - **Target minimum iOS Version: 15.0** (Firebase 14 yêu cầu).
4. *Assets > External Dependency Manager > iOS Resolver > Settings*: bật *Podfile Generation*, chọn **Xcode Workspace** (*Add Cocoapods to Xcode workspace*), bật *Link frameworks statically*.
5. *Build* → Unity tự chạy `pod install`.
6. Mở **`Unity-iPhone.xcworkspace`** (không phải `.xcodeproj`) → *Signing & Capabilities* → chọn Team → *Run*.
7. IAP thật trên iOS: `IapUseFakeStoreOnDevice = false`, thêm capability **In-App Purchase**, tạo sản phẩm trên App Store Connect, đăng nhập **Sandbox Tester** trong *Settings > App Store* của iPhone.

Firebase DebugView trên iOS: *Product > Scheme > Edit Scheme > Run > Arguments* → thêm `-FIRDebugEnabled`.

---

## 5. Các trường hợp build lỗi (Build Failed) & cách xử lý

### Chung / Unity Editor

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Could not locate google-services.json or GoogleService-Info.plist` | Chưa có file cấu hình Firebase (repo không chứa) | Làm bước 2 ở mục *Bắt đầu nhanh* |
| Firebase báo **FAILED** khi Play trong Editor | Thiếu `google-services-desktop.json` | Bỏ `google-services.json` vào `Assets/` rồi chờ Unity import lại, hoặc *Assets > Reimport* file đó |
| `Unable to add package ... com.google.ads.mobile / com.applovin...` | Không truy cập được scoped registry (mạng, proxy) | Kiểm tra *Project Settings > Package Manager > Scoped Registries*, thử lại; tắt VPN/proxy |
| `error CS0246: The type or namespace 'Firebase' could not be found` | File `GooglePackages/*.tgz` bị thiếu/hỏng | Kiểm tra thư mục `GooglePackages/` đủ 3 file; xoá `Library/` rồi mở lại project |
| Remote Config luôn `[DEFAULT]` | Chưa *Publish* trên Console, hoặc key sai chính tả | Publish lại, so khớp tên key; bấm **Fetch & Activate** |

### Android

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Gradle build failed` + `Duplicate class ... found in modules` | Thư viện Android bị trùng (thường kotlin-stdlib, play-services) | *Android Resolver > Delete Resolved Libraries* → *Force Resolve*. Đảm bảo *Project Settings > Player > Publishing Settings* bật **Custom Main Gradle Template** và **Custom Gradle Properties Template** |
| `Android Resolver failed` / `JAVA_HOME not set` | EDM không tìm thấy JDK | *Preferences > External Tools*: tick dùng **OpenJDK installed with Unity** |
| `Manifest merger failed : uses-sdk:minSdkVersion 22 cannot be smaller than 23` | Min API quá thấp | *Player > Minimum API Level* ≥ **23** |
| App crash ngay khi mở: `The Google Mobile Ads SDK was initialized incorrectly` / `Missing application ID` | Chưa có AdMob App ID | *Assets > Google Mobile Ads > Settings* điền App ID (chạy *SDK Test > Setup Project* để tự điền ID test) |
| `Failed to find Build Tools` / `SDK Platform not installed` | Thiếu Android SDK component | Cài lại *Android Build Support* trong Unity Hub (gồm SDK & NDK) |
| `CommandInvokationFailure: Gradle build failed` + `Execution failed for task ':launcher:minifyReleaseWithR8'` | R8 cắt mất class của SDK | Tắt *Minify* (Player > Publishing Settings) hoặc thêm keep rules vào `proguard-user.txt` |
| `Path too long` / lỗi đường dẫn khi build trên Windows | Đường dẫn project dài hoặc có ký tự đặc biệt | Đặt project ở thư mục ngắn (vd. `D:\sdk_test`), bật *Long Paths* của Windows |
| Upload Play Console bị từ chối: `must target API level 35` / `64-bit` | Target API thấp hoặc thiếu ARM64 | Target API *Automatic (highest)*, IL2CPP + **ARM64** |
| Firebase báo `DependencyStatus: UnavailableMissing` trên máy | Máy không có/không cập nhật Google Play Services | Cập nhật Google Play Services, dùng emulator có Google Play |
| MAX: `AppLovin SDK key not set` / không load được quảng cáo | Chưa nhập SDK key hoặc ad unit chưa duyệt | Nhập SDK key trong Integration Manager, bật Test Mode |

### iOS

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `iOS framework addition failed due to a CocoaPods installation failure` | CocoaPods chưa cài hoặc spec repo cũ | `brew install cocoapods` → trong thư mục build chạy `pod install --repo-update` |
| `Undefined symbols for architecture arm64: _OBJC_CLASS_$_FIR...` | Mở `.xcodeproj` thay vì `.xcworkspace` | Mở **`Unity-iPhone.xcworkspace`** |
| `The iOS deployment target is set to 12.0, but the range of supported deployment target versions is 15.0...` | Min iOS version quá thấp | *Player > Target minimum iOS Version* = **15.0**, build lại |
| `Signing for "Unity-iPhone" requires a development team` | Chưa chọn Team | Xcode > *Signing & Capabilities* > chọn Team, bật *Automatically manage signing* |
| Crash khi mở: `GADApplicationIdentifier` missing / `The Google Mobile Ads SDK was initialized without an application ID` | Chưa điền iOS App ID của AdMob | *Google Mobile Ads > Settings* điền iOS App ID |
| `Swift Compiler Error` / `dyld: Library not loaded: @rpath/libswiftCore.dylib` | Thiếu Swift runtime (AppLovin/Firebase dùng Swift) | Target **UnityFramework** & **Unity-iPhone** → *Always Embed Swift Standard Libraries* = **Yes** (ở Unity-iPhone) |
| `Bitcode bundle could not be generated` | Xcode mới không hỗ trợ Bitcode | *Build Settings > Enable Bitcode* = **No** |
| `Multiple commands produce ...GoogleService-Info.plist` | File plist bị thêm 2 lần | Chỉ để một file `GoogleService-Info.plist` trong `Assets/` |
| IAP: `PurchasingUnavailable` / không lấy được sản phẩm | Chưa có capability, sản phẩm chưa *Ready to Submit*, hoặc chưa đăng nhập Sandbox | Thêm capability *In-App Purchase*, hoàn tất *Agreements, Tax and Banking*, đăng nhập Sandbox Tester |

---

## 6. Cấu trúc mã nguồn

```
Assets/SDKTest/
├── Scripts/
│   ├── SDKConfig.cs        # Mọi ID / product id / cờ cấu hình
│   ├── SDKLog.cs           # Log ra Console + panel trên màn hình
│   ├── FirebaseManager.cs  # Init, Analytics, Remote Config (fetch/realtime/list), tracking IAP
│   ├── IAPManager.cs       # Unity IAP (IDetailedStoreListener), Fake Store
│   ├── AdMobManager.cs     # Banner / Interstitial / Rewarded
│   ├── AppLovinManager.cs  # MAX Banner / Interstitial / Rewarded / Debugger
│   └── SDKTestUI.cs        # Dựng UI bằng code
└── Editor/
    └── SDKTestSetup.cs     # Menu "SDK Test": tạo scene, cấu hình AdMob/AppLovin/Player
GooglePackages/             # Firebase Unity SDK (.tgz) — tải từ developers.google.com/unity/archive
```

## 7. Bảo mật
Các file sau **không** được commit (đã có trong `.gitignore`) vì chứa API key của project Firebase:
`google-services.json`, `GoogleService-Info.plist`, `google-services-desktop.json`, `Plugins/Android/FirebaseApp.androidlib/`.
Mỗi người clone repo cần tự tạo project Firebase và tải file của mình.
