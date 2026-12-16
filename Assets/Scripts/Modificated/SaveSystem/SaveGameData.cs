using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveGameData
{
    public float x;
    public float y;
    public float z;
    public bool IsAlive;
    public string CurrentSceneName;
    public bool IsNewGame;
    public bool IntroPlayed;

    public bool HasCameraState;
    public Vector3 CameraOffset;

    // Optional for backward compatibility with saves created before world-state saving.
    public WorldStateCollection WorldState = new WorldStateCollection();
}