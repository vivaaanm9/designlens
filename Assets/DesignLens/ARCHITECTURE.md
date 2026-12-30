# DesignLens — Repository Inspection & Technical Architecture

## 1. Original Repository Audit (`Tanishamaulik/AR-Interior-Design-App-`)

| Area | Original State | Status / Action |
|---|---|---|
| Unity Version | `2021.3.37f1` (`3b6005ad5ad6`) | Preserved — all C# & AR APIs target 2021.3.37f1 |
| Render Pipeline | Built-in Render Pipeline (all existing materials use Standard shader) | Preserved (no URP conversion needed, prevents pink shaders) |
| AR Packages | `com.unity.xr.arfoundation: 4.2.10`, `com.unity.xr.arcore: 4.2.10`, XR Plug-in Management | Preserved & fully utilized (`ARSessionOrigin`, `ARPlaneManager`, `ARRaycastManager`, `ARAnchorManager`, `ARPointCloudManager`, `ARCameraManager`) |
| `Assets/scripts/FurniturePlacementManager.cs` | Broken: lowercase `private void update()`, `Raycastmanager` unassigned in `project.unity`, unreliable `currentSelectedGameObject` UI guard, disabled all planes after first tap | Fixed & preserved GUID `9197c4113ef4fcc4eb83179accee816a`, delegates to `DesignLensAppController` |
| `Assets/Assets/Furnitures/` | 3 high-detail sofas (`Brown Sofa`, `Light Brown Sofa`, `White Sofa`) + UI preview PNGs | Reused & linked via `DesignLensSetupWizard` |
| `Assets/BigFurniturePack/` | 60+ real 3D furniture prefabs & FBX models (beds, sofas, chairs, tables, cabinets, racks, lights, mirrors, kitchen, bathroom, vases) + cloth/wood/floor textures | Reused & catalogued via `DesignLensSetupWizard` with measured mesh `Bounds` |
| `Assets/materials/planemat.mat` | Completely transparent (`alpha = 0`), invisible detected planes | Updated to refined translucent sage green (`alpha = 0.20`) |
| `ProjectSettings` | Branded `celestiAR` / `AR interior`, Android Target SDK pinned to 24, empty iOS camera usage string | Updated to `DesignLens`, `com.designlens.app`, Auto Target SDK, camera usage description |
| Duplicate Scene | `Assets/Scenes/scenes.unity` was a byte-identical copy of `Assets/project.unity` | Kept `project.unity` untouched for safety; created clean `Assets/DesignLens/Scenes/DesignLens.unity` via Setup Wizard |

## 2. Modular Architecture

```
Assets/DesignLens/Scripts/
├── Utilities/      # Theme palette, rounded sprite generator, UnitConverter, TouchInputHelper, AppLogger
├── Data/           # Enums, FurnitureItem, MaterialOption, FurnitureCatalogue, RoomData, DesignConfiguration
├── AR/             # ARSessionController, ARPlaneVisualizer, ARRaycastPlacementService, AREnvironmentLighting, ARAnchorHelper
├── Catalogue/      # CatalogueManager (query/filter/sort), AssetLoader (async/cached + fallback box)
├── Furniture/      # TrueScaleNormalizer, PlacedFurnitureObject, FurnitureStudioManager, Placement/Manipulation Controllers, UndoRedoManager
├── Measurements/   # RoomMeasurementManager (walls/doors/windows/validation), FloorPlanVisualizer (2D Texture2D blueprint)
├── Calibration/    # ScaleCalibrationManager (two-point physical reference calibration)
├── Customization/  # MaterialCustomizationManager (isolated furniture + wall + floor finishes)
├── Validation/     # SpatialValidationManager (bounds, door/window clearance, overlap, walkways -> Green/Amber/Red)
├── SaveSystem/     # DesignPersistenceManager (JSON in persistentDataPath), SnapshotManager (PNG + layout comparison)
├── UI/             # UIComponentFactory, AppNavigationController, 8 complete screens, DesignLensAppController
├── Editor/         # DesignLensSetupWizard (one-click scene + asset + catalogue builder)
└── DesignLensBootstrap.cs
```

## 3. Data Flow (Scan → Select → Place → Manipulate → Validate → Finalise)

1. `ARSessionController` requests camera permission, checks ARCore/ARKit availability, and initializes `ARSession` + `ARPlaneManager` (horizontal + vertical) + `ARRaycastManager` + `ARPointCloudManager` + `ARAnchorManager`.
2. `ARPlaneVisualizer` styles detected planes with translucent architectural tints and tracks floor/wall surface counts & estimated area.
3. `RoomMeasurementManager` stores real room dimensions, walls, doors, windows, flooring, and preferred units (cm / m / ft-in), rendering live 2D blueprints via `FloorPlanVisualizer`.
4. `ScaleCalibrationManager` captures physical Points A & B on a detected floor plane, compares AR distance to real-world distance, and applies the calibration factor uniformly without distorting furniture geometry.
5. `CatalogueManager` provides searchable, filterable, sortable metadata backed by `FurnitureItem` ScriptableObjects referencing real repository prefabs.
6. `TrueScaleNormalizer` computes combined renderer `Bounds`, anchors the pivot cleanly to floor (`Y=0`) or wall (`Z=0`), and attaches a `BoxCollider`.
7. `FurniturePlacementController` + `ARRaycastPlacementService` + `ARAnchorHelper` handle validated tap-to-place anchoring.
8. `FurnitureManipulationController` + `UndoRedoManager` handle single-finger select/drag, two-finger twist rotate & pinch scale, numeric transforms, duplicate, delete, reset, and full undo/redo.
9. `MaterialCustomizationManager` swaps furniture materials on isolated per-object instances (with original material restore) and updates room wall/floor finishes.
10. `SpatialValidationManager` continuously validates room bounds, door swings, window clearances, furniture intersections, and walkways with Green / Amber / Red explanations.
11. `DesignPersistenceManager` saves complete JSON `DesignConfiguration` records; `SnapshotManager` captures PNG screenshots alongside serialized layout snapshots for A/B/C comparison and restoration.
