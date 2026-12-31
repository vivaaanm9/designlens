# DesignLens — Simple iPhone Installation Guide (Windows PC Only, NO MacBook)

This guide explains the **simplest, verified, technically possible way** to get **DesignLens** onto your **iPhone** as a normal home-screen app icon — using **only your Windows PC** and your GitHub repository (`https://github.com/vivaaanm9/designlens`), with **NO MacBook, NO Xcode, and NO Unity Pro/Plus subscription**.

---

## 1. Honest Reality Check (Accounts, Costs & Apple Rules)

| Requirement | Cost | Why It Exists (Unavoidable?) |
|---|---|---|
| **GitHub account + Actions** | **\$0** (unlimited free Linux & macOS minutes on a **public** repo; ~200 free macOS min/month on a private repo) | Builds Unity + compiles the Xcode project in the cloud so you never need a Mac. |
| **Unity Personal License** | **\$0** (free for individuals/teams under \$200k/year) | Required by Unity to run `2021.3.37f1` in GameCI or Unity Build Automation. |
| **Sideloadly (Windows tool)** | **\$0** | Signs the cloud-built `.ipa` with your **free Apple ID** over USB and installs it onto your iPhone. |
| **Apple ID (Free)** | **\$0** | **Works for personal testing & academic demo**, BUT Apple restricts free signatures to **7 days** (click Refresh weekly) and max 3 sideloaded apps. |
| **Apple Developer Program** *(Optional)* | **\$99 USD / year** | **Unavoidable ONLY if you want:** TestFlight wireless install (no USB), 90-day/permanent App Store distribution, or sharing with other people's iPhones without 7-day expiry. |

> **Verified Cloud Service Comparison (Unity Personal Compatibility)**
> - **GitHub Actions + GameCI (`game-ci/unity-builder@v4`)** — **Recommended (Configured in this repo!)**: Officially supports **Unity Personal** via `.ulf` license secret; **100% free** on public repos (`ubuntu-latest` exports Xcode project → `macos-latest` compiles `.ipa`).
> - **Unity Build Automation (formerly Cloud Build)** — Also supports **Unity Personal** with a free monthly allowance (pay-as-you-go beyond allowance), good alternative if you prefer Unity's web dashboard instead of GitHub Actions.
> - **Avoid** purchasing a MacBook or Unity Pro — neither is required!

---

## 2. One-Time Setup (Takes ~10 Minutes on Windows)

### Step A: Add Your Free Unity Personal License to GitHub Secrets
1. Get your free Unity `.ulf` file:
   - **If you have Unity Hub on Windows**: Log in → *Preferences → Licenses → Add → Get a free personal license* → copy the full XML text of `C:\ProgramData\Unity\Unity_lic.ulf`.
   - **If you do NOT want Unity Hub installed**: On GitHub, go to **Actions → Request Unity Personal License (.alf) → Run workflow**, download the `.alf` artifact, upload it at https://license.unity3d.com/manual to download your `.ulf` file, and copy its text.
2. Open **`https://github.com/vivaaanm9/designlens` → Settings → Secrets and variables → Actions → New repository secret**, and add:
   - `UNITY_LICENSE` → paste the entire `.ulf` file content.
   - `UNITY_EMAIL` → your Unity account email.
   - `UNITY_PASSWORD` → your Unity account password.

### Step B: Push This Updated Project to GitHub
Push your local commits to `main` on `https://github.com/vivaaanm9/designlens`. GitHub Actions will **automatically** build:
- **`.github/workflows/build-ios.yml`** → **`DesignLens-iOS-Unsigned-IPA`** (`DesignLens-iOS-Unsigned.ipa`)
- **`.github/workflows/build-android.yml`** → **`DesignLens-Android-APK`** (`DesignLens.apk`) & **`DesignLens-Android-AAB`** (`DesignLens.aab`)

---

## 3. Install DesignLens on Your iPhone — Option A: \$0 Free (Recommended for Personal / Demo Use)

1. On GitHub, open **Actions → Build iOS App (No Mac Required)** → click the latest green run → download **`DesignLens-iOS-Unsigned-IPA`** and unzip **`DesignLens-iOS-Unsigned.ipa`**.
2. Download and install **Sideloadly** (free) on your Windows PC: https://sideloadly.io
   *(Note: Sideloadly requires non-Microsoft-Store Apple iTunes/iCloud drivers on Windows if not installed.)*
3. Plug your **iPhone** into your Windows PC with a USB cable and tap **Trust This Computer** on the iPhone.
4. Open **Sideloadly**:
   - Drag **`DesignLens-iOS-Unsigned.ipa`** into Sideloadly.
   - Enter your **Apple ID** (free account works — many users create a secondary free Apple ID).
   - Click **Start** (enter the Apple 2FA code if prompted).
5. On your **iPhone**:
   - Go to **Settings → General → VPN & Device Management** → tap your Apple ID → **Trust**.
   - On **iOS 16+**, enable **Settings → Privacy & Security → Developer Mode** and restart when asked.
6. **Tap the DesignLens icon on your iPhone home screen!** Grant Camera permission, scan your room, and place true-to-scale 3D furniture in AR.
7. *7-day refresh*: Free Apple ID certificates expire every 7 days. Reconnect briefly once a week (or enable Wi-Fi refresh in Sideloadly) to keep the app active.

---

## 4. Install DesignLens on Your iPhone — Option B: TestFlight / Permanent (\$99/yr Apple Developer, Still NO Mac)

If you decide to enroll in the **Apple Developer Program (\$99/year)** at https://developer.apple.com:
1. Create an App ID `com.designlens.app` and an App Store Distribution Provisioning Profile in Apple Developer Portal.
2. Create an App Store Connect API Key (`.p8`) in App Store Connect.
3. Add these GitHub Secrets:
   - `APPLE_TEAM_ID`
   - `IOS_BUILD_CERTIFICATE_BASE64` (base64 of your `.p12` distribution certificate)
   - `IOS_P12_PASSWORD`
   - `IOS_PROVISIONING_PROFILE_BASE64` (base64 of your `.mobileprovision`)
   - `IOS_PROFILE_NAME` (exact profile name)
   - `KEYCHAIN_PASSWORD` (any random password string)
   - `APP_STORE_CONNECT_API_KEY_ID`
   - `APP_STORE_CONNECT_API_ISSUER_ID`
   - `APP_STORE_CONNECT_API_KEY_CONTENT` (contents of the `.p8` file)
4. On GitHub, go to **Actions → Build iOS App (No Mac Required) → Run workflow** → choose **`testflight`**.
5. Install the **TestFlight** app from the App Store on your iPhone → tap **Install DesignLens**. No USB cable, no 7-day re-signing!

---

## 5. Install DesignLens on Android (Same Shared Codebase)

1. Go to **Actions → Build Android App (APK & AAB)** → latest green run → download **`DesignLens-Android-APK`**.
2. Transfer `DesignLens.apk` to your ARCore-supported Android phone and install it.
3. For Google Play Store uploads, download **`DesignLens-Android-AAB`** (`DesignLens.aab`) and sign with your release keystore.

---

## 6. How to Ship Future Updates (One Click)

1. Push any code/furniture update to `main` (or click **Actions → Run workflow** directly on GitHub.com from your browser).
2. Download the new **`DesignLens-iOS-Unsigned.ipa`** (or open **TestFlight** if using Option B) and the new **`DesignLens.apk`**.
3. Reinstall — your saved room designs & snapshots stay intact.

---

## 7. Honest Verification Status

- All Unity C# code, headless cloud-build automation (`DesignLensCloudBuild.cs`), GitHub Actions workflows (`.github/workflows/`), native iOS Settings bridge (`DesignLensNative.mm`), icons/launch screen generator, and `Info.plist` post-processor are **ready in this repository**.
- **Not yet executed**: Pushing to GitHub, running the first live GitHub Actions cloud build, signing, installing, and testing on a physical iPhone (no GitHub credentials, Unity Editor, Apple ID, or physical iPhone are connected in this environment). Do not consider the iOS app "ready" until the cloud workflow turns green and the installed `.ipa` is tested on a real iPhone.
