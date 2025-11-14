using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;
using UnityEngine.EventSystems;

using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class FurniturePlacementManager : MonoBehaviour
{
   public GameObject SpawnableFurniture;

   public ARSessionOrigin SessionOrigin;
   public ARRaycastManager Raycastmanager;

   public ARPlaneManager PlaneManager;


   private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();

   private void update(){
    if(Input.touchCount > 0 )
    {
        if(Input.GetTouch(0).phase == TouchPhase.Began)
        {
            bool collision = Raycastmanager.Raycast(Input.GetTouch(0).position,raycastHits,TrackableType.PlaneWithinPolygon); 
            
            if(collision && isButtonPressed() == false)
            {
                GameObject _object= Instantiate(SpawnableFurniture);
                _object.transform.position=raycastHits[0].pose.position;
                _object.transform.rotation=raycastHits[0].pose.rotation;
    
            }

            foreach(var planes in PlaneManager.trackables)
            {
                planes.gameObject.SetActive(false);
            }

            PlaneManager.enabled= false;
        }
    }
   }

   public bool isButtonPressed()
   {
    if(EventSystem.current.currentSelectedGameObject?.GetComponent<Button>() == null)
    {
        return false;
    }     
    else
    {
        return true;
    }
   }
    public void switchFurniture(GameObject Furniture)
    {
         SpawnableFurniture = Furniture; 
    }
}
