using UnityEngine;

[System.Serializable]
public class WorldObjectState
{
    public string Id;
    public string SceneName;

    public Vector3 Position;
    public Quaternion Rotation;
    public Vector3 LocalScale;
    public bool IsActive;

    public bool HasRigidbody;
    public bool IsKinematic;
    public bool UseGravity;
    public Vector3 LinearVelocity;
    public Vector3 AngularVelocity;
    public RigidbodyConstraints Constraints;
}