using System;
using UnityEngine;
using DesignLens.Data;
using DesignLens.Utilities;

namespace DesignLens.Measurements
{
    /// <summary>
    /// First-class manual room measurement manager handling room bounds, walls,
    /// doors, windows, flooring dimensions, unit preference, and strict validation.
    /// All internal dimensions are stored in metres (1 Unity unit = 1 metre).
    /// </summary>
    public class RoomMeasurementManager : MonoBehaviour
    {
        public RoomData CurrentRoom { get; private set; } = new RoomData();

        public event Action<RoomData> OnRoomChanged;

        private void Awake()
        {
            if (CurrentRoom == null) CurrentRoom = new RoomData();
            CurrentRoom.EnsureDefaultWalls();
        }

        public void LoadRoom(RoomData room)
        {
            CurrentRoom = room != null ? room : new RoomData();
            CurrentRoom.EnsureDefaultWalls();
            OnRoomChanged?.Invoke(CurrentRoom);
        }

        public void SetPreferredUnit(MeasurementUnit unit)
        {
            CurrentRoom.preferredUnit = unit;
            OnRoomChanged?.Invoke(CurrentRoom);
        }

        public bool UpdateRoomDimensions(string roomName, float widthMetres, float lengthMetres, float heightMetres, out string error)
        {
            error = string.Empty;
            if (widthMetres < 1.2f || widthMetres > 30f)
            {
                error = "Room width must be between 1.2 m and 30 m.";
                return false;
            }
            if (lengthMetres < 1.2f || lengthMetres > 30f)
            {
                error = "Room length must be between 1.2 m and 30 m.";
                return false;
            }
            if (heightMetres < 1.8f || heightMetres > 8f)
            {
                error = "Room height must be between 1.8 m and 8 m.";
                return false;
            }

            CurrentRoom.roomName = string.IsNullOrWhiteSpace(roomName) ? "My Room" : roomName.Trim();
            CurrentRoom.widthMetres = widthMetres;
            CurrentRoom.lengthMetres = lengthMetres;
            CurrentRoom.heightMetres = heightMetres;
            CurrentRoom.hasUserEnteredDimensions = true;
            CurrentRoom.EnsureDefaultWalls();

            OnRoomChanged?.Invoke(CurrentRoom);
            AppLogger.Info($"Room dimensions updated ({widthMetres:0.00}×{lengthMetres:0.00}×{heightMetres:0.00} m).", true);
            return true;
        }

        public bool AddDoor(
            string label,
            WallOrientation wall,
            float widthMetres,
            float heightMetres,
            float distFromCornerMetres,
            out string error)
        {
            error = string.Empty;
            float wallLen = GetWallLength(wall);

            if (widthMetres < 0.45f || widthMetres > 3.5f)
            {
                error = "Door width must be between 0.45 m and 3.5 m.";
                return false;
            }
            if (heightMetres < 1.5f || heightMetres > CurrentRoom.heightMetres)
            {
                error = "Door height must be between 1.5 m and the room height.";
                return false;
            }
            if (distFromCornerMetres < 0f || distFromCornerMetres + widthMetres > wallLen)
            {
                error = $"Door exceeds the {wall} wall length ({wallLen:0.00} m). Reduce distance from corner or width.";
                return false;
            }

            CurrentRoom.doors.Add(new DoorData
            {
                doorId = Guid.NewGuid().ToString("N"),
                label = string.IsNullOrWhiteSpace(label) ? $"Door {CurrentRoom.doors.Count + 1}" : label.Trim(),
                wallOrientation = wall,
                widthMetres = widthMetres,
                heightMetres = heightMetres,
                distanceFromCornerMetres = distFromCornerMetres,
                clearanceDepthMetres = Mathf.Max(0.8f, widthMetres)
            });

            OnRoomChanged?.Invoke(CurrentRoom);
            AppLogger.Info($"Added door on {wall} wall.", true);
            return true;
        }

        public bool RemoveDoor(string doorId)
        {
            int removed = CurrentRoom.doors.RemoveAll(d => d != null && d.doorId == doorId);
            if (removed > 0)
            {
                OnRoomChanged?.Invoke(CurrentRoom);
                return true;
            }
            return false;
        }

        public bool AddWindow(
            string label,
            WallOrientation wall,
            float widthMetres,
            float heightMetres,
            float sillHeightMetres,
            float distFromCornerMetres,
            out string error)
        {
            error = string.Empty;
            float wallLen = GetWallLength(wall);

            if (widthMetres < 0.3f || widthMetres > 5.0f)
            {
                error = "Window width must be between 0.3 m and 5.0 m.";
                return false;
            }
            if (heightMetres < 0.3f || heightMetres > CurrentRoom.heightMetres)
            {
                error = "Window height must be between 0.3 m and the room height.";
                return false;
            }
            if (sillHeightMetres < 0f || sillHeightMetres + heightMetres > CurrentRoom.heightMetres)
            {
                error = "Window sill + height cannot exceed the room height.";
                return false;
            }
            if (distFromCornerMetres < 0f || distFromCornerMetres + widthMetres > wallLen)
            {
                error = $"Window exceeds the {wall} wall length ({wallLen:0.00} m).";
                return false;
            }

            CurrentRoom.windows.Add(new WindowData
            {
                windowId = Guid.NewGuid().ToString("N"),
                label = string.IsNullOrWhiteSpace(label) ? $"Window {CurrentRoom.windows.Count + 1}" : label.Trim(),
                wallOrientation = wall,
                widthMetres = widthMetres,
                heightMetres = heightMetres,
                sillHeightMetres = sillHeightMetres,
                distanceFromCornerMetres = distFromCornerMetres,
                clearanceDepthMetres = 0.45f
            });

            OnRoomChanged?.Invoke(CurrentRoom);
            AppLogger.Info($"Added window on {wall} wall.", true);
            return true;
        }

        public bool RemoveWindow(string windowId)
        {
            int removed = CurrentRoom.windows.RemoveAll(w => w != null && w.windowId == windowId);
            if (removed > 0)
            {
                OnRoomChanged?.Invoke(CurrentRoom);
                return true;
            }
            return false;
        }

        public float GetWallLength(WallOrientation orientation)
        {
            return (orientation == WallOrientation.North || orientation == WallOrientation.South)
                ? CurrentRoom.widthMetres
                : CurrentRoom.lengthMetres;
        }

        public void NotifyRoomUpdated()
        {
            OnRoomChanged?.Invoke(CurrentRoom);
        }
    }
}
