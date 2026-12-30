using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesignLens.Data
{
    [Serializable]
    public class WallData
    {
        public string wallId;
        public string label;
        public WallOrientation orientation = WallOrientation.North;
        public float lengthMetres = 4.0f;
        public float heightMetres = 2.8f;
        public float thicknessMetres = 0.15f;
        public SerializableVector3 position;
        public string materialId;
        public SerializableColor paintColor = new SerializableColor(new Color(0.95f, 0.93f, 0.89f, 1f));
    }

    [Serializable]
    public class DoorData
    {
        public string doorId;
        public string label = "Door";
        public WallOrientation wallOrientation = WallOrientation.South;
        public float widthMetres = 0.90f;
        public float heightMetres = 2.10f;
        [Tooltip("Distance from the nearest left/start corner of the wall along its length.")]
        public float distanceFromCornerMetres = 0.50f;
        public float clearanceDepthMetres = 0.90f;
        public bool opensInward = true;
    }

    [Serializable]
    public class WindowData
    {
        public string windowId;
        public string label = "Window";
        public WallOrientation wallOrientation = WallOrientation.North;
        public float widthMetres = 1.20f;
        public float heightMetres = 1.20f;
        public float sillHeightMetres = 0.90f;
        public float distanceFromCornerMetres = 1.0f;
        public float clearanceDepthMetres = 0.45f;
    }

    [Serializable]
    public class CalibrationData
    {
        public bool isCalibrated;
        public float scaleFactor = 1.0f;
        public float measuredArDistanceMetres;
        public float realWorldDistanceMetres;
        public SerializableVector3 referencePointA;
        public SerializableVector3 referencePointB;
        public string calibratedAtIso;

        public void Reset()
        {
            isCalibrated = false;
            scaleFactor = 1.0f;
            measuredArDistanceMetres = 0f;
            realWorldDistanceMetres = 0f;
            referencePointA = new SerializableVector3(Vector3.zero);
            referencePointB = new SerializableVector3(Vector3.zero);
            calibratedAtIso = string.Empty;
        }
    }

    /// <summary>
    /// Complete real-world room specification (metres, 1 Unity unit = 1 metre).
    /// </summary>
    [Serializable]
    public class RoomData
    {
        public string roomName = "Living Room";
        public float lengthMetres = 4.5f;   // Z axis
        public float widthMetres = 3.8f;    // X axis
        public float heightMetres = 2.8f;   // Y axis
        public bool hasUserEnteredDimensions;
        public MeasurementUnit preferredUnit = MeasurementUnit.Metres;

        public string floorMaterialId = "floor_oak";
        public SerializableColor floorTint = new SerializableColor(Color.white);
        public string wallMaterialId = "wall_warm_ivory";
        public SerializableColor wallTint = new SerializableColor(new Color(0.96f, 0.94f, 0.90f, 1f));

        public List<WallData> walls = new List<WallData>();
        public List<DoorData> doors = new List<DoorData>();
        public List<WindowData> windows = new List<WindowData>();
        public CalibrationData calibration = new CalibrationData();

        public float FloorAreaSqMetres => Mathf.Max(0f, widthMetres * lengthMetres);

        public void EnsureDefaultWalls()
        {
            if (walls == null) walls = new List<WallData>();
            if (walls.Count == 4)
            {
                SyncWallsToRoomSize();
                return;
            }

            walls.Clear();
            float halfW = widthMetres * 0.5f;
            float halfL = lengthMetres * 0.5f;

            walls.Add(new WallData
            {
                wallId = "wall_n",
                label = "North Wall",
                orientation = WallOrientation.North,
                lengthMetres = widthMetres,
                heightMetres = heightMetres,
                position = new SerializableVector3(0f, heightMetres * 0.5f, halfL),
                materialId = wallMaterialId,
                paintColor = wallTint
            });
            walls.Add(new WallData
            {
                wallId = "wall_e",
                label = "East Wall",
                orientation = WallOrientation.East,
                lengthMetres = lengthMetres,
                heightMetres = heightMetres,
                position = new SerializableVector3(halfW, heightMetres * 0.5f, 0f),
                materialId = wallMaterialId,
                paintColor = wallTint
            });
            walls.Add(new WallData
            {
                wallId = "wall_s",
                label = "South Wall",
                orientation = WallOrientation.South,
                lengthMetres = widthMetres,
                heightMetres = heightMetres,
                position = new SerializableVector3(0f, heightMetres * 0.5f, -halfL),
                materialId = wallMaterialId,
                paintColor = wallTint
            });
            walls.Add(new WallData
            {
                wallId = "wall_w",
                label = "West Wall",
                orientation = WallOrientation.West,
                lengthMetres = lengthMetres,
                heightMetres = heightMetres,
                position = new SerializableVector3(-halfW, heightMetres * 0.5f, 0f),
                materialId = wallMaterialId,
                paintColor = wallTint
            });
        }

        public void SyncWallsToRoomSize()
        {
            float halfW = widthMetres * 0.5f;
            float halfL = lengthMetres * 0.5f;
            for (int i = 0; i < walls.Count; i++)
            {
                WallData w = walls[i];
                w.heightMetres = heightMetres;
                switch (w.orientation)
                {
                    case WallOrientation.North:
                        w.lengthMetres = widthMetres;
                        w.position = new SerializableVector3(0f, heightMetres * 0.5f, halfL);
                        break;
                    case WallOrientation.South:
                        w.lengthMetres = widthMetres;
                        w.position = new SerializableVector3(0f, heightMetres * 0.5f, -halfL);
                        break;
                    case WallOrientation.East:
                        w.lengthMetres = lengthMetres;
                        w.position = new SerializableVector3(halfW, heightMetres * 0.5f, 0f);
                        break;
                    case WallOrientation.West:
                        w.lengthMetres = lengthMetres;
                        w.position = new SerializableVector3(-halfW, heightMetres * 0.5f, 0f);
                        break;
                }
            }
        }

        public RoomData Clone()
        {
            string json = JsonUtility.ToJson(this);
            return JsonUtility.FromJson<RoomData>(json);
        }
    }
}
