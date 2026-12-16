using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Marks a scene object as part of checkpoint world-state saving.
/// The ID must remain unique and stable between game sessions.
/// </summary>
[DisallowMultipleComponent]
public class SaveableObject : MonoBehaviour
{
    [SerializeField] private string _saveId;

    public string SaveId => _saveId;

    private void OnValidate()
    {
#if UNITY_EDITOR
        // Do not generate an ID on a prefab asset: every instance would inherit
        // the same value. Scene prefab instances receive their own override.
        if (PrefabUtility.IsPartOfPrefabAsset(gameObject))
            return;

        var source = PrefabUtility.GetCorrespondingObjectFromSource(this);
        if (source != null && _saveId == source._saveId)
            _saveId = Guid.NewGuid().ToString("N");
        else if (string.IsNullOrWhiteSpace(_saveId))
            _saveId = Guid.NewGuid().ToString("N");
#else
        if (string.IsNullOrWhiteSpace(_saveId))
            _saveId = Guid.NewGuid().ToString("N");
#endif
    }

    [ContextMenu("Generate New Save ID")]
    private void GenerateNewSaveId()
    {
        _saveId = Guid.NewGuid().ToString("N");
    }

    public WorldObjectState Capture(string sceneName)
    {
        var state = new WorldObjectState
        {
            Id = _saveId,
            SceneName = sceneName,
            Position = transform.position,
            Rotation = transform.rotation,
            LocalScale = transform.localScale,
            IsActive = gameObject.activeSelf
        };

        if (TryGetComponent(out Rigidbody rb))
        {
            state.HasRigidbody = true;
            state.IsKinematic = rb.isKinematic;
            state.UseGravity = rb.useGravity;
            state.LinearVelocity = rb.linearVelocity;
            state.AngularVelocity = rb.angularVelocity;
            state.Constraints = rb.constraints;
        }

        return state;
    }

    public void Restore(WorldObjectState state)
    {
        if (state == null || state.Id != _saveId)
            return;

        transform.SetPositionAndRotation(state.Position, state.Rotation);
        transform.localScale = state.LocalScale;

        if (TryGetComponent(out Rigidbody rb) && state.HasRigidbody)
        {
            rb.isKinematic = true;
            rb.position = state.Position;
            rb.rotation = state.Rotation;
            rb.constraints = state.Constraints;
            rb.useGravity = state.UseGravity;
            rb.isKinematic = state.IsKinematic;

            if (state.IsKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            else
            {
                rb.linearVelocity = state.LinearVelocity;
                rb.angularVelocity = state.AngularVelocity;
            }
        }

        if (gameObject.activeSelf != state.IsActive)
            gameObject.SetActive(state.IsActive);
    }
}