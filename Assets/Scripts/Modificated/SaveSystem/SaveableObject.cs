using System;
using UnityEngine;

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
        if (string.IsNullOrWhiteSpace(_saveId))
            _saveId = Guid.NewGuid().ToString("N");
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

        // Restore the transform while the object is still in its current active state.
        transform.SetPositionAndRotation(state.Position, state.Rotation);
        transform.localScale = state.LocalScale;

        if (TryGetComponent(out Rigidbody rb) && state.HasRigidbody)
        {
            rb.isKinematic = true;
            rb.position = state.Position;
            rb.rotation = state.Rotation;
            rb.constraints = state.Constraints;
            rb.useGravity = state.UseGravity;
            rb.linearVelocity = state.LinearVelocity;
            rb.angularVelocity = state.AngularVelocity;
            rb.isKinematic = state.IsKinematic;
        }

        if (gameObject.activeSelf != state.IsActive)
            gameObject.SetActive(state.IsActive);
    }
}