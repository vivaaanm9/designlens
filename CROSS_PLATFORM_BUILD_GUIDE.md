# DesignLens — Android & iOS Cross-Platform Build & Deployment Guide

This guide covers building and deploying **DesignLens** from the **single shared Unity `2021.3.37f1` project** to both **Android (ARCore)** and **iOS (ARKit)**.

---

## 1. Shared Package Versions (Verified Compatible Matrix)

| Package | Version | Role |
|---|---|---|
| Unity Editor | `2021.3.37f1` | Shared project editor |
| `com.unity.xr.arfoundation` | `4.2.10` | Common cross-platform AR API |
| `com.unity.xr.arcore` | `4.2.10` | Android ARCore XR provider |
| `com.unity.xr.arkit` | `4.2.10` | iOS ARKit XR provider |
| `com.unity.xr.arsubsystems` | `4.2.10` | Shared AR subsystems (transitive) |
| `com.unity.xr.management` | `4.4.0` | Per-platform XR Plug-in Management (transitive) |

> **Rule**: Keep `arfoundation`, `arcore`, and `arkit` pinned to the exact same minor/patch version (`4.2.10`). Mixing versions causes runtime subsystem registration errors.

---

## 2. One-Time Unity Setup (Windows or macOS)

1. Open `C:\Vivaan\DesignLens\AR-Interior-Design-App-` in **Unity Hub → Unity `2021.3.37f1`**.
   - Ensure modules installed:
     - **Android Build Support** (+ SDK/NDK/OpenJDK)
     - **iOS Build Support** (required to export the Xcode project — even on Windows!)
2. Wait for Unity Package Manager to resolve **`com.unity.xr.arkit: 4.2.10`**.
3. Run: **`DesignLens → Configure Project & Build Assets`**
   - Links all 60+ furniture prefabs, textures, and measured bounds.
   - Generates branded app icons (`1024×1024`) and warm-ivory iOS launch screen.
   - Applies Android & iOS PlayerSettings (`com.designlens.app`, iOS `13.0+`, Android API `24+`).
   - Builds `Assets/DesignLens/Scenes/DesignLens.unity`.
4. Run: **`DesignLens → Configure Cross-Platform XR (Android & iOS)`**
   - Enables **ARCoreLoader** on **Android** only.
   - Enables **ARKitLoader** on **iOS** only.
   - Confirms Standalone desktop has no mobile AR loader active.
5. Open **`DesignLens → Cross-Platform Build Manager`** to visually confirm all 5 green checkmarks (`✓`).

---

## 3. Android Build (APK & Google Play AAB)

### Prerequisites
- Unity `2021.3.37f1` with Android Build Support (SDK, NDK, OpenJDK).
- Physical ARCore-supported Android phone (Android 7.0 / API 24+, Google Play Services for AR installed).

### Configured Settings
- **Package Name**: `com.designlens.app`
- **Minimum API Level**: `24` (Android 7.0)
- **Target API Level**: Automatic (highest installed)
- **Scripting Backend**: `IL2CPP`, **Target Architecture**: `ARM64`
- **Graphics API**: `OpenGLES3` (Vulkan excluded for ARCore compatibility)
- **Texture Compression**: `ETC2`
- **Max Aspect Ratio**: `2.4` (supports tall 20:9 / 21:9 phones without letterboxing)
- **Render Outside Safe Area**: Enabled (DesignLens applies edge-to-edge ivory backdrops + `SafeAreaFitter`)

### Exporting APK (Direct Device Install)
- Menu: **`DesignLens → Build → Android APK`**
- Output: `Builds/Android/DesignLens.apk`
- Install via USB: `adb install -r Builds/Android/DesignLens.apk`

### Exporting AAB (Google Play Store)
1. In **Project Settings → Player → Android → Publishing Settings**, assign your **Release Keystore** and key alias (do NOT commit keystores to git!).
2. Menu: **`DesignLens → Build → Android AAB (Google Play)`**
3. Output: `Builds/Android/DesignLens.aab`
4. Upload to Google Play Console (Internal Testing → Production).

---

## 4. iOS Build (Xcode Project → Physical iPhone / iPad)

> **Important Honesty Note**: Generating the Xcode project can be done on Windows (with iOS Build Support installed), **but compiling, signing, archiving, and deploying to an iPhone/iPad strictly requires macOS with Xcode 14–16** (or a cloud Mac CI service such as Unity Cloud Build / Codemagic / GitHub Actions macOS runner). **iOS has NOT yet been built or verified on a physical Apple device in this Windows environment.**

### Configured Settings (Unity-Side)
- **Bundle Identifier**: `com.designlens.app`
- **Version / Build Number**: `1.0.0` (`1`)
- **Target Minimum iOS Version**: `13.0`
- **Target Device**: iPhone & iPad (Universal)
- **Graphics API**: `Metal`
- **Scripting Backend**: `IL2CPP`, **Architecture**: `ARM64`
- **Texture Compression**: `ASTC`
- **XR Plug-in Management (iOS)**: `ARKit` (configured by `CrossPlatformXRConfigurator`)
- **ARKit Support**: Optional by default (so unsupported devices still launch offline planning; toggle **Require ARKit** in Build Manager to restrict App Store distribution to ARKit devices only)
- **Automatic iOS Post-Processing** (`iOSPostBuildProcessor.cs`):
  - Writes `NSCameraUsageDescription`, `NSPhotoLibraryAddUsageDescription`, `NSPhotoLibraryUsageDescription`, `CFBundleDisplayName = DesignLens`, `ITSAppUsesNonExemptEncryption = false`.
  - Sets `ENABLE_BITCODE = NO`, `ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES = YES`, `IPHONEOS_DEPLOYMENT_TARGET = 13.0`.
  - Includes native `Assets/Plugins/iOS/DesignLensNative.mm` for the **Open Settings** button when camera permission is denied.

### Step-by-Step Xcode Export & Device Deployment (on a Mac)
1. Copy the Unity project to macOS (or export `Builds/iOS/DesignLens_Xcode` from Windows using **`DesignLens → Build → iOS Xcode Project`**).
2. Open **`DesignLens_Xcode/Unity-iPhone.xcodeproj`** in **Xcode**.
3. Select the **`Unity-iPhone`** target → **Signing & Capabilities**:
   - Check **Automatically manage signing**.
   - Select your **Apple Developer Team**.
   - Confirm Bundle Identifier: `com.designlens.app` (or change to a unique reverse-DNS ID if already taken on your account).
4. Connect a physical **ARKit-compatible iPhone or iPad** (iPhone 6s / SE 1st gen or newer; LiDAR Pro models offer even faster wall/floor scanning).
   - Enable **Developer Mode** on iOS 16+ (*Settings → Privacy & Security → Developer Mode*).
5. Select your connected device as the run destination (NOT the iOS Simulator — ARKit camera tracking requires physical hardware).
6. Click **Run (`⌘R`)** to install and launch on device.
7. For **TestFlight / App Store**: choose **Product → Archive → Distribute App → App Store Connect**.

---

## 5. Cross-Platform Physical Device Test Matrix

Test both Android and iOS independently and record pass/fail before final submission:

| # | Test Case | Android (ARCore) | iOS (ARKit) |
|---|---|---|---|
| 1 | App launch, branded icon & launch screen | Pending device | Pending Mac/Xcode |
| 2 | Safe area layout (punch-hole / iPhone notch & Dynamic Island) | Pending device | Pending Mac/Xcode |
| 3 | Camera permission prompt & denied → Open Settings flow | Pending device | Pending Mac/Xcode |
| 4 | AR support check & unsupported device fallback message | Pending device | Pending Mac/Xcode |
| 5 | Floor & wall plane detection (subtle translucent overlay) | Pending device | Pending Mac/Xcode |
| 6 | Background/foreground app pause & AR relocalization recovery | Pending device | Pending Mac/Xcode |
| 7 | 3D furniture catalogue search, filter, sort & product details | Pending device | Pending Mac/Xcode |
| 8 | True-to-scale furniture placement & spatial anchoring | Pending device | Pending Mac/Xcode |
| 9 | 1-finger drag, 2-finger rotate/pinch, numeric, duplicate, undo/redo | Pending device | Pending Mac/Xcode |
| 10 | Furniture material/colour, wall & flooring customization | Pending device | Pending Mac/Xcode |
| 11 | Room measurements, doors/windows, units & 2D blueprint | Pending device | Pending Mac/Xcode |
| 12 | Two-point scale calibration | Pending device | Pending Mac/Xcode |
| 13 | Spatial validation & clearance checks (Green/Amber/Red) | Pending device | Pending Mac/Xcode |
| 14 | JSON save/load/duplicate/delete & PNG snapshot comparison | Pending device | Pending Mac/Xcode |
| 15 | 60 fps responsiveness & low-memory stability | Pending device | Pending Mac/Xcode |

## 6. Outstanding Limitations / Remaining Steps
- **No Unity Editor / Android SDK / macOS / Xcode / physical devices** are present in this development environment.
- After opening in Unity `2021.3.37f1`, allow Package Manager to fetch `com.unity.xr.arkit: 4.2.10` and execute the two DesignLens setup menu commands so Unity generates `ARKitLoader.asset` with valid package GUIDs.
- Final **iOS Xcode compilation, signing, TestFlight/device install**, and **physical Android/iOS AR verification** must be executed on real hardware before claiming runtime certification.
