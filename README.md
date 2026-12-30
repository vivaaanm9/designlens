# DesignLens

**Visualize Your Space Before You Design.**

DesignLens is a mobile-first Augmented Reality interior design application built with **Unity 2021.3.37f1**, **C#**, **AR Foundation 4.2.10**, and **ARCore 4.2.10**. It upgrades and completes the reference `AR-Interior-Design-App-` repository into a modular, fully structured **Scan → Select → Place → Manipulate → Validate → Finalise** studio suitable for Diploma Computer Engineering evaluation and real smartphone demonstration.

---

## Core Features

1. **AR Room Scanner (`DesignLens.AR`)**
   - Runtime camera permission handling (Android `Permission.Camera` & iOS `UserAuthorization.WebCam`).
   - ARCore / ARKit availability verification & installation flow.
   - Horizontal (floor/table) and vertical (wall) plane detection with subtle translucent sage/taupe overlays.
   - Real-time tracking quality, detected surface counts, low-light / insufficient-features / excessive-motion guidance, and Restart Scan control.
   - AR light estimation bridged to the scene directional light.

2. **Manual Room Measurements & 2D Blueprint (`DesignLens.Measurements`)**
   - First-class entry for Room (width, length, height), Walls, Doors (width, height, corner offset, swing clearance), Windows (width, height, sill height, corner offset), and Flooring.
   - Unit switching: **Centimetres (cm)**, **Metres (m)**, and **Feet & Inches (ft / in)** — internal Unity physics always stay at **1 unit = 1 metre**.
   - Live top-down **2D architectural blueprint** drawn dynamically showing walls, doors, windows, floor tint, and placed furniture footprints colour-coded by validation state.

3. **Two-Point AR Scale Calibration (`DesignLens.Calibration`)**
   - Select Points A & B on a detected floor plane, enter the real-world distance between them, compute and apply the calibration factor consistently across furniture and validation.
   - Clearly flags whether measurements are **Calibrated** or **Estimated (uncalibrated 1:1 AR scale)**.

4. **Searchable & Filterable Furniture Catalogue (`DesignLens.Catalogue`)**
   - Reuses the repository's **3 high-detail sofas** (`Assets/Assets/Furnitures/`) and **60+ models from `Assets/BigFurniturePack/Prefabs/`** (sofas, chairs, tables, beds, cabinets, shelving, lighting, mirrors, dining sets, TV units, kitchen, bathroom, decorative accessories).
   - Search, sort (Name A–Z/Z–A, Width ↑/↓, Category), category chips, style/material filters, and "Fits Room" quick filter.
   - Product details modal with real-world dimensions, anchor type, materials, available colours, and Select for AR Placement.

5. **True-to-Scale Placement & Manipulation (`DesignLens.Furniture`)**
   - `TrueScaleNormalizer` computes combined renderer `Bounds`, anchors pivots to floor (`Y = 0`) or wall (`Z = 0`), and enforces uniform true-to-scale sizing without distorting geometry.
   - Surface-validated AR raycasting (`ARAnchorHelper` attaches spatial anchors so objects stay locked while walking around the room).
   - Touch controls: single-finger select/drag, two-finger twist rotate & pinch scale (within validated min/max limits).
   - Precision controls: 15° rotation buttons, exact X/Z/Rotation numeric dialog, Duplicate, Delete, Reset Transform, and **Command Pattern Undo/Redo**.
   - UI-over-touch guard ensures catalogue/toolbar taps never move or spawn furniture accidentally.

6. **Materials & Customization (`DesignLens.Customization`)**
   - Real-time isolated furniture material/colour switching (fabric, leather, wood, metal) with **Restore Original Material**.
   - Room wall finishes (paint, limewash, wallpaper) and flooring finishes (wood, marble, tile).

7. **Spatial Fit & Clearance Validation (`DesignLens.Validation`)**
   - Checks room width/length/height bounds, door swing clearance zones, window clearances, furniture-to-furniture intersections, and narrow walkways.
   - Traffic-light indicators (**Green** Valid, **Amber** Clearance Concern, **Red** Collision / Out of Bounds) with clear explanations and explicit approximate-geometry notices.

8. **Persistent Save, Snapshots & Comparison (`DesignLens.SaveSystem`)**
   - Full JSON design serialization (`Application.persistentDataPath/DesignLens/Designs/`) storing room specs, calibration, placed furniture transforms, scales, material choices, and snapshot metadata.
   - Open, duplicate, delete, and continue recent designs.
   - Capture real PNG layout snapshots (Layout A / B / C), restore prior layouts, and view **side-by-side layout comparisons**.

---

## Project Structure

```
Assets/
├── Assets/                     # Original high-detail sofa prefabs & UI thumbnails (preserved & reused)
├── BigFurniturePack/           # Original 60+ 3D furniture models, prefabs & textures (preserved & reused)
├── scripts/                    # Legacy FurniturePlacementManager (bug-fixed, GUID preserved)
├── prefabs/                    # AR Default Plane prefab (updated border styling)
├── materials/                  # Legacy planemat.mat (fixed visibility from alpha=0 to translucent sage)
├── XR/                         # ARCore & XR Plug-in Management settings
└── DesignLens/
    ├── ARCHITECTURE.md         # Repository audit & technical design overview
    ├── Scripts/
    │   ├── Utilities/          # Theme, UnitConverter, TouchInputHelper, AppLogger
    │   ├── Data/               # ScriptableObjects & serializable models
    │   ├── AR/                 # Session, PlaneVisualizer, RaycastService, Lighting, AnchorHelper
    │   ├── Catalogue/          # CatalogueManager, AssetLoader
    │   ├── Furniture/          # TrueScaleNormalizer, PlacedFurnitureObject, Studio/Placement/Manipulation, UndoRedo
    │   ├── Measurements/       # RoomMeasurementManager, FloorPlanVisualizer
    │   ├── Calibration/        # ScaleCalibrationManager
    │   ├── Customization/      # MaterialCustomizationManager
    │   ├── Validation/         # SpatialValidationManager
    │   ├── SaveSystem/         # DesignPersistenceManager, SnapshotManager
    │   ├── UI/                 # 8 screens, UIComponentFactory, AppNavigationController, AppController
    │   ├── Editor/             # DesignLensSetupWizard (one-click scene/asset generator)
    │   └── DesignLensBootstrap.cs
    ├── Scenes/                 # Generated DesignLens.unity (created by Setup Wizard)
    ├── ScriptableObjects/      # Generated FurnitureItem & MaterialOption assets
    └── Resources/              # Generated DesignLensCatalogue.asset
```

---

## Tech Stack

- **Engine**: Unity `2021.3.37f1` (Built-in Render Pipeline)
- **Language**: C#
- **AR Framework**: AR Foundation `4.2.10` + ARCore XR Plugin `4.2.10`
- **UI**: Unity UI (`uGUI`) with safe-area fitting and responsive `CanvasScaler` (1080×1920 reference)
- **Persistence**: `JsonUtility` (`com.unity.modules.jsonserialize`) + PNG snapshots (`com.unity.modules.screencapture`)

---

## Setup & One-Click Configuration (Unity 2021.3.37f1)

1. Open `C:\Vivaan\DesignLens\AR-Interior-Design-App-` in **Unity Hub → Unity 2021.3.37f1** (with **Android Build Support** + SDK/NDK/OpenJDK installed).
2. Wait for package import and script compilation to finish.
3. From the top menu bar, click:
   **`DesignLens → Configure Project & Build Assets`**
   This automatically:
   - Measures real mesh `Bounds` for all 60+ existing sofa & BigFurniturePack prefabs.
   - Generates `FurnitureItem` and `MaterialOption` ScriptableObjects wired to real repository textures and thumbnails.
   - Builds `Assets/DesignLens/Resources/DesignLensCatalogue.asset`.
   - Configures the translucent AR plane material & `PlayerSettings` (`DesignLens`, `com.designlens.app`, portrait orientation, camera usage description).
   - Creates and registers `Assets/DesignLens/Scenes/DesignLens.unity` as Build Scene `0`.
4. Even before running the wizard, `DesignLensBootstrap` ensures opening `Assets/project.unity` launches the complete DesignLens UI with metadata defaults.

---

## Android Build Procedure

1. Go to **File → Build Settings → Android → Switch Platform**.
2. Confirm **Assets/DesignLens/Scenes/DesignLens.unity** is checked at index `0`.
3. Under **Project Settings → Player → Android**:
   - **Package Name**: `com.designlens.app`
   - **Minimum API Level**: Android 7.0 (API 24)
   - **Target API Level**: Automatic (highest installed)
   - **Scripting Backend**: IL2CPP, **Target Architectures**: ARM64 (checked)
   - **Graphics APIs**: OpenGLES3 (Vulkan removed for ARCore compatibility)
4. Under **Project Settings → XR Plug-in Management → Android**, verify **ARCore** is enabled.
5. Connect an ARCore-supported Android phone with **USB Debugging** enabled and click **Build And Run**.

> **iOS / ARKit note**: The repository currently includes `com.unity.xr.arfoundation` and `com.unity.xr.arcore`. To build for iOS, install **`com.unity.xr.arkit` (`4.2.10`)** via Package Manager on macOS/Xcode and enable ARKit in XR Plug-in Management.

---

## Testing Checklist & Honest Environment Status

This codebase was developed and statically audited in an environment **without Unity Editor, Android SDK, or a physical ARCore/ARKit smartphone installed**. Because of that, the following status applies honestly:

| Test Case | Implementation Status | Hardware/Editor Verification |
|---|---|---|
| Startup, navigation & onboarding | Implemented | Requires Unity Editor / device run |
| Camera permissions (Android/iOS) | Implemented | Requires physical smartphone |
| AR session, plane detection & tracking guidance | Implemented | Requires ARCore/ARKit device |
| Catalogue search, filters, sort & product details | Implemented | Requires running Setup Wizard in Unity |
| Raycast placement, anchoring & true-scale normalization | Implemented | Requires ARCore/ARKit device |
| Move, rotate, scale, numeric dialog, copy, delete, undo/redo | Implemented | Requires Unity Editor / device run |
| Furniture, wall & floor material customization | Implemented | Requires Unity Editor / device run |
| Manual room dimensions, doors, windows & 2D blueprint | Implemented | Requires Unity Editor / device run |
| Two-point AR scale calibration | Implemented | Requires ARCore/ARKit device |
| Clearance, overlap & boundary validation (Green/Amber/Red) | Implemented | Requires Unity Editor / device run |
| JSON save/load/duplicate/delete & PNG snapshot comparison | Implemented | Requires Unity Editor / device run |

## Known Limitations

- **Spatial validation** is a planning aid derived from user-entered rectangular room dimensions, doors, windows, and AR tracking estimates — it is **not** architectural, structural, or building-code certification.
- **Room scanning speed** (target ~3–5 seconds for initial horizontal floor detection) depends heavily on room lighting, floor texture, and device hardware.
- **Live wall/floor material re-texturing** stores room finish choices and updates the 2D blueprint; applying live photo-realistic shaders over real-world physical walls in the camera feed requires AR mesh segmentation/occlusion not enabled in baseline ARCore 4.2 devices.
