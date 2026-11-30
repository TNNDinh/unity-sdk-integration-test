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
- Test sandbox đầy đủ (Fake Store, Google Play, App Store) và checklist từng SDK: xem **[mục 5](#5-hướng-dẫn-test-chi-tiết)**.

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
4. Bật **Development Build** nếu muốn xem log bằng `adb logcat -s Unity`. Có thể dùng menu **SDK Test > Build Android APK** (resolve EDM + build APK development vào `Builds/Android/SDKTest.apk`).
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

## 5. Hướng dẫn test chi tiết

Màn test có sẵn: panel **LOG** ở cuối màn hình (xanh = thành công, đỏ = lỗi) và trạng thái từng SDK (`OFF` / `INIT...` / `READY` / `FAILED`). Mọi log cũng in ra Console (`adb logcat -s Unity` trên Android, Console của Xcode trên iOS).

### 5.1 In-App Purchase — 3 môi trường sandbox

Sản phẩm dùng trong project:

| Product ID | Loại | Khi mua thành công |
|---|---|---|
| `com.sdktest.coins100` | Consumable (mua nhiều lần) | + `coin_reward` coin (Remote Config, mặc định 100) |
| `com.sdktest.removeads` | Non-consumable (mua 1 lần) | `Remove Ads: YES` (lưu PlayerPrefs) |
| `com.sdktest.vip_monthly` | Subscription | Log mua thành công |

#### A. Unity Fake Store — không cần tài khoản store (mặc định)

Dùng được trong **Editor và trên điện thoại** (`SDKConfig.IapUseFakeStoreOnDevice = true`). Chọn kiểu popup bằng `SDKConfig.IapFakeStoreUIMode`:

| Chế độ | Hành vi | Dùng để test |
|---|---|---|
| `Default` | Không popup, mua thành công ngay | Luồng mua nhanh / tự động hoá |
| `StandardUser` *(mặc định)* | Popup **Buy / Cancel** | Mua thành công, người dùng huỷ |
| `DeveloperUser` | Popup chọn kết quả: thành công hoặc từng loại lỗi (`UserCancelled`, `PaymentDeclined`, `ProductUnavailable`, `DuplicateTransaction`, …) | **Mọi nhánh lỗi** của `OnPurchaseFailed` |

Lưu ý: giá trên Fake Store là giá giả (`$0.01`). Fake Store **không** lưu giao dịch qua lần mở app sau; trạng thái `Remove Ads` được giữ nhờ PlayerPrefs của app.

#### B. Google Play — sandbox thật (cần Google Play Console, phí đăng ký 1 lần 25 USD)

1. `SDKConfig.IapUseFakeStoreOnDevice = false`, build **AAB** (*Build Settings > Build App Bundle*), ký bằng keystore riêng (không dùng debug key).
2. Play Console → tạo app `com.sdktest.demo` → *Testing > Internal testing* → upload AAB → thêm email tester → mở link opt-in trên điện thoại.
3. *Monetize > Products*: tạo `com.sdktest.coins100`, `com.sdktest.removeads` (*In-app products*) và `com.sdktest.vip_monthly` (*Subscriptions*, thêm base plan) → **Activate**.
4. *Settings > License testing*: thêm Gmail đang đăng nhập trên điện thoại → tài khoản này mua **không mất tiền**, dialog thanh toán hiện các thẻ test:
   - *Test card, always approves* → mua thành công
   - *Test card, always declines* → `PaymentDeclined`
   - *Slow test card, approves/declines after a few minutes* → giao dịch **pending**, kiểm tra app xử lý khi kết quả đến muộn
5. Subscription của tài khoản test được gia hạn **rất nhanh** (gói 1 tháng gia hạn sau vài phút, tự huỷ sau vài lần) → test gia hạn / hết hạn.
6. Test **Restore**: gỡ app → cài lại → bấm *Restore* (non-consumable & subscription được trả lại).
7. Test **refund**: *Order management* trong Play Console → *Refund* (tick *Revoke entitlement*) → mở lại app.

> Sản phẩm mới tạo có thể mất vài giờ mới truy vấn được. Nếu log báo `ProductUnavailable`: kiểm tra đúng Product ID, sản phẩm đã *Active*, app cài từ link Internal testing (không phải APK cài tay), tài khoản là tester.

#### C. App Store — Sandbox (cần Apple Developer Program)

1. `SDKConfig.IapUseFakeStoreOnDevice = false`. Hoàn tất *Agreements, Tax, and Banking* (Paid Apps) trên App Store Connect — thiếu bước này store **không trả về sản phẩm nào**.
2. App Store Connect → app `com.sdktest.demo` → tạo 3 sản phẩm như bảng trên (Consumable, Non-Consumable, Auto-Renewable Subscription trong 1 subscription group) → trạng thái *Ready to Submit*.
3. *Users and Access > Sandbox > Test Accounts* → tạo **Sandbox Apple Account** (email chưa từng dùng làm Apple ID).
4. Xcode: target **Unity-iPhone** → *Signing & Capabilities* → **+ In-App Purchase** → chạy lên iPhone thật.
5. Trên iPhone: *Settings > App Store > Sandbox Account* → đăng nhập tài khoản sandbox (không cần đăng xuất Apple ID chính). Khi mua, dialog có dòng **[Environment: Sandbox]**.
6. Subscription sandbox gia hạn nhanh (gói 1 tháng gia hạn sau vài phút); có thể chỉnh tốc độ gia hạn / huỷ gói trong *Sandbox Account > Manage*.
7. Test thêm: **Restore** (cài lại app → *Restore*), **Ask to Buy** / **giao dịch bị gián đoạn** (bật trong cài đặt tài khoản sandbox).
8. Test nhanh không cần App Store Connect: Xcode → *File > New > File > StoreKit Configuration File*, thêm 3 sản phẩm, chọn file này trong *Scheme > Run > Options > StoreKit Configuration* → test offline, xem/xoá giao dịch qua *Debug > StoreKit > Manage Transactions*.

#### Checklist test IAP

| # | Ca test | Thao tác | Kết quả mong đợi (LOG) |
|---|---|---|---|
| 1 | Khởi tạo store | Mở app | `[IAP] Khởi tạo OK, 3 sản phẩm.`, ô IAP `READY` |
| 2 | Danh sách sản phẩm | *List Products* | 3 dòng: id, loại, giá |
| 3 | Mua consumable | *Buy Coins* → Buy | `+N coins`, `Mua thành công`, Coins tăng; `[IAP-Track] begin_checkout` rồi `purchase` |
| 4 | Mua lại consumable | Bấm *Buy Coins* lần nữa | Mua được tiếp, Coins cộng dồn |
| 5 | Mua non-consumable | *Buy Remove Ads* | `Remove Ads: YES` |
| 6 | Mua lại non-consumable | *Buy Remove Ads* lần 2 | Store báo đã sở hữu (`DuplicateTransaction`) hoặc trả lại giao dịch cũ |
| 7 | Mua subscription | *Buy VIP (Sub)* | Mua thành công; *List Products* → `owned receipt: True` |
| 8 | Người dùng huỷ | Bấm Cancel trong popup | `Mua lỗi ...: UserCancelled`, `[IAP-Track] iap_purchase_failed` |
| 9 | Thẻ bị từ chối | Google: *always declines* / Fake Store `DeveloperUser` → `PaymentDeclined` | `Mua lỗi ...: PaymentDeclined` |
| 10 | Restore | Cài lại app → *Restore* | `Restore xong.`; non-consumable được trả lại |
| 11 | Remote Config → IAP | Đổi `coin_reward` trên Console → Publish → Fetch/Realtime → *Buy Coins* | Số coin cộng = giá trị mới |
| 12 | Tracking lên Firebase | Bật DebugView (mục 3 / 4) → mua | Thấy `begin_checkout`, `purchase` (có `value`, `currency`, `transaction_id`) trong *Analytics > DebugView* |

### 5.2 Firebase (Analytics & Remote Config)

| # | Ca test | Thao tác | Kết quả mong đợi |
|---|---|---|---|
| 1 | Khởi tạo | Mở app | `Khởi tạo OK. Project: <project-id>`; ô Firebase `READY` |
| 2 | Thiếu file cấu hình | Xoá `google-services.json` rồi chạy | `FAILED` + `Khởi tạo lỗi (thiếu google-services.json?)` |
| 3 | Log event | *Log Event* / *Level Up Event* | Log OK; trên thiết bị: event hiện trong DebugView sau vài giây |
| 4 | Lấy tất cả trường | *Show All Keys* | In đủ các key kèm nguồn `[REMOTE]` / `[DEFAULT]` |
| 5 | Giá trị mặc định | Chạy khi mất mạng | Fetch lỗi, các key hiển thị `[DEFAULT]` |
| 6 | Fetch thủ công | Đổi giá trị trên Console → Publish → *Fetch & Activate* | Bảng cập nhật giá trị mới, nguồn `[REMOTE]` |
| 7 | Realtime | *Realtime ON/OFF* (trạng thái `REALTIME`) → đổi giá trị trên Console → Publish | Vài giây sau: `Realtime update, key thay đổi: ...` |
| 8 | Key chỉ có trên server | Tạo key mới trên Console → Publish → Fetch | Key mới xuất hiện trong bảng |

> Trong **Unity Editor**, Analytics không gửi event lên server (chỉ log). Remote Config hoạt động đầy đủ trong Editor.

### 5.3 Google AdMob (Test Ads)

Project dùng Ad Unit test chính thức của Google → quảng cáo có nhãn **"Test Ad"**, không tính doanh thu, không lo bị khoá tài khoản.

| # | Ca test | Thao tác | Kết quả mong đợi |
|---|---|---|---|
| 1 | Khởi tạo | Mở app | `Khởi tạo OK`, danh sách adapter; ô AdMob `READY` |
| 2 | Banner | *Show Banner* / *Hide Banner* | Banner hiện ở **trên** màn hình, `Banner loaded.`; Hide → biến mất |
| 3 | Interstitial | *Load Interstitial* → *Show Interstitial* | `loaded` → hiện toàn màn hình → đóng → `Interstitial closed.` |
| 4 | Show khi chưa load | *Show Interstitial* ngay khi mở app | `Interstitial chưa sẵn sàng — bấm Load trước.` |
| 5 | Rewarded | *Load Rewarded* → *Show Rewarded* → xem hết | `Nhận thưởng: <số lượng> <loại>` |
| 6 | Không mạng | Tắt mạng → Load | `load lỗi: ...` (No fill / Network error) |

Dùng quảng cáo thật: đổi ID trong `SDKConfig.cs` và App ID trong *Assets > Google Mobile Ads > Settings*. **Không bấm vào quảng cáo thật của chính mình** — thêm thiết bị vào *Test devices* (logcat in ra mã hash thiết bị).

### 5.4 AppLovin MAX

| # | Ca test | Môi trường | Kết quả mong đợi |
|---|---|---|---|
| 1 | Khởi tạo | Editor | `Khởi tạo OK` (SDK giả lập) |
| 2 | Banner / Interstitial / Rewarded | Editor | Quảng cáo giả (stub) của MAX hiện ra, callback chạy đủ |
| 3 | Khởi tạo | Thiết bị, **chưa** có SDK key | `FAILED` — đúng như mong đợi |
| 4 | Khởi tạo | Thiết bị, có SDK key + Test Mode | `Khởi tạo OK ... TestMode: True` |
| 5 | Quảng cáo | Thiết bị, Test Mode | Quảng cáo test của network đã chọn trong Test Mode |
| 6 | Mediation Debugger | Thiết bị | Màn hình liệt kê adapter, trạng thái tích hợp, chạy thử từng network |

### 5.5 Kiểm tra chung

| # | Ca test | Kết quả mong đợi |
|---|---|---|
| 1 | FPS | Dòng log đầu: `targetFrameRate: 60/90/120` theo tần số quét màn hình (Unity mặc định 30 FPS trên mobile) |
| 2 | Màn hình hẹp / tai thỏ | Các ô và nút nằm trong màn hình, không bị che bởi tai thỏ / thanh điều hướng |
| 3 | Banner chồng nhau | AdMob ở trên, MAX ở dưới — không che nút |
| 4 | Ẩn / mở lại app | Chuyển sang app khác rồi quay lại → app không crash, log tiếp tục |

---

## 6. Các trường hợp build lỗi (Build Failed) & cách xử lý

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

## 7. Cấu trúc mã nguồn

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

## 8. Bảo mật
Các file sau **không** được commit (đã có trong `.gitignore`) vì chứa API key của project Firebase:
`google-services.json`, `GoogleService-Info.plist`, `google-services-desktop.json`, `Plugins/Android/FirebaseApp.androidlib/`.
Mỗi người clone repo cần tự tạo project Firebase và tải file của mình.
