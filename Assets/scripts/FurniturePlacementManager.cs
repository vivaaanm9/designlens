using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DesignLens.UI;
using DesignLens.Utilities;

/// <summary>
/// Legacy placement manager preserved with its original GUID so Assets/project.unity
/// remains completely valid. Fixes the original lowercase 'update()' bug, adds proper
/// null checks, fixes touch-over-UI raycasting, and delegates to DesignLens when active.
/// </summary>
public class FurniturePlacementManager : MonoBehaviour
{
    public GameObject SpawnableFurniture;
    public ARSessionOrigin SessionOrigin;
    public ARRaycastManager Raycastmanager;
    public ARPlaneManager PlaneManager;

    private readonly List<ARRaycastHit> _raycastHits = new List<ARRaycastHit>();

    private void Awake()
    {
        if (SessionOrigin == null) SessionOrigin = GetComponent<ARSessionOrigin>();
        if (Raycastmanager == null) Raycastmanager = GetComponent<ARRaycastManager>();
        if (PlaneManager == null) PlaneManager = GetComponent<ARPlaneManager>();
    }

    private void Update()
    {
        // When the full DesignLens studio controller is running, it owns all AR input & UI.
        if (DesignLensAppController.Instance != null) return;

        if (SpawnableFurniture == null || Raycastmanager == null) return;
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);
        if (touch.phase != TouchPhase.Began) return;
        if (TouchInputHelper.IsTouchOverUI(touch)) return;

        bool hit = Raycastmanager.Raycast(touch.position, _raycastHits, TrackableType.PlaneWithinPolygon);
        if (hit && _raycastHits.Count > 0)
        {
            Pose pose = _raycastHits[0].pose;
            GameObject spawned = Instantiate(SpawnableFurniture, pose.position, pose.rotation);
            spawned.name = SpawnableFurniture.name;
        }
    }

    public bool isButtonPressed()
    {
        if (Input.touchCount > 0)
        {
            return TouchInputHelper.IsTouchOverUI(Input.GetTouch(0));
        }
        return TouchInputHelper.IsMouseOverUI();
    }

    public void switchFurniture(GameObject Furniture)
    {
        SpawnableFurniture = Furniture;
    }
}
