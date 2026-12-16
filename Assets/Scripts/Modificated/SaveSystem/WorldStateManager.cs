using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Captures and restores marked scene objects. This class deliberately does not
/// own scene transitions or component-specific gameplay state.
/// </summary>
public static class WorldStateManager
{
    public static WorldStateCollection Capture(Scene scene)
    {
        var collection = new WorldStateCollection();
        var objects = FindSaveableObjects(scene);
        var usedIds = new HashSet<string>();

        foreach (var saveable in objects)
        {
            if (string.IsNullOrWhiteSpace(saveable.SaveId))
            {
                Debug.LogError($"SaveableObject on '{saveable.name}' has an empty Save ID.", saveable);
                continue;
            }

            if (!usedIds.Add(saveable.SaveId))
            {
                Debug.LogError($"Duplicate Save ID '{saveable.SaveId}' in scene '{scene.name}'. Object '{saveable.name}' was skipped.", saveable);
                continue;
            }

            collection.Objects.Add(saveable.Capture(scene.name));
        }

        return collection;
    }

    public static void Restore(Scene scene, WorldStateCollection collection)
    {
        if (collection == null || collection.Objects == null || collection.Objects.Count == 0)
            return;

        var saveables = FindSaveableObjects(scene);
        var byId = new Dictionary<string, SaveableObject>();
        var duplicateIds = new HashSet<string>();

        foreach (var saveable in saveables)
        {
            string id = saveable.SaveId;
            if (string.IsNullOrWhiteSpace(id))
                continue;

            if (duplicateIds.Contains(id))
                continue;

            if (byId.ContainsKey(id))
            {
                byId.Remove(id);
                duplicateIds.Add(id);
                Debug.LogError($"Duplicate Save ID '{id}' in scene '{scene.name}'. Restore skipped for this ID.", saveable);
                continue;
            }

            byId.Add(id, saveable);
        }

        // Parents first: child world transforms are then restored relative to the
        // already-restored hierarchy.
        collection.Objects.Sort((a, b) => GetDepth(byId, a.Id).CompareTo(GetDepth(byId, b.Id)));

        foreach (var state in collection.Objects)
        {
            if (state == null || state.SceneName != scene.name || duplicateIds.Contains(state.Id))
                continue;

            if (!byId.TryGetValue(state.Id, out var saveable))
            {
                Debug.LogWarning($"No SaveableObject with ID '{state.Id}' was found in scene '{scene.name}'.");
                continue;
            }

            saveable.Restore(state);
        }

        Physics.SyncTransforms();
    }

    private static List<SaveableObject> FindSaveableObjects(Scene scene)
    {
        var result = new List<SaveableObject>();
        if (!scene.IsValid() || !scene.isLoaded)
            return result;

        // Includes inactive scene objects. Filter out prefab assets and objects
        // belonging to other loaded scenes.
        foreach (var saveable in Resources.FindObjectsOfTypeAll<SaveableObject>())
        {
            if (saveable == null || saveable.gameObject.scene != scene)
                continue;

            result.Add(saveable);
        }

        return result;
    }

    private static int GetDepth(Dictionary<string, SaveableObject> objects, string id)
    {
        if (!objects.TryGetValue(id, out var saveable))
            return int.MaxValue;

        int depth = 0;
        Transform parent = saveable.transform.parent;
        while (parent != null)
        {
            depth++;
            parent = parent.parent;
        }

        return depth;
    }
}