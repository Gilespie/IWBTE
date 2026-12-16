using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SaveManager : SingletonBase<SaveManager>
{
    InputsActions _inputActions;
    public InputsActions InputActions => _inputActions;

    private SaveSlot<SettingsData> _settings;
    private SaveSlot<ProgressData> _progress;
    private SaveSlot<SaveGameData> _game;

    public SettingsData Settings => _settings.Data;

    private readonly List<ISaveable> _saveables = new();

    public int MaxUnlockedChapter => _progress.Data.MaxUnlockedChapter;
    public static int PendingChapter = -1;

    protected override void Awake()
    {
        base.Awake();

        _settings = new SaveSlot<SettingsData>("settings.json");
        _game = new SaveSlot<SaveGameData>("save.json");
        _progress = new SaveSlot<ProgressData>("progress.json");

        _inputActions = new InputsActions();

        LoadSettings();
        _progress.Load();
        Apply();
        ApplyInputBindings();
    }

    private void OnEnable()
    {
        EventManager.Subscribe(EventType.OnCheckpoint, HandleCheckpoint);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        EventManager.Unsubscribe(EventType.OnCheckpoint, HandleCheckpoint);
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public string GetRespawnScene(string fallback)
    {
        if (_game.Exists) _game.Load();

        var d = _game.Data;

        if (d.IsNewGame || string.IsNullOrEmpty(d.CurrentSceneName))
            return fallback;

        return d.CurrentSceneName;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            LoadGame(scene.name);
    }

    public void LoadGame(string loadedSceneName)
    {
        if (!_game.Exists)
            return;

        _game.Load();

        if (_game.Data.IsNewGame || PendingChapter >= 0)
            return;

        if (!string.IsNullOrEmpty(_game.Data.CurrentSceneName) &&
            _game.Data.CurrentSceneName != loadedSceneName)
            return;

        EnsureWorldStateExists();

        // Restore marked world objects before component-specific saveables such as Character.
        WorldStateManager.Restore(SceneManager.GetActiveScene(), _game.Data.WorldState);

        foreach (var saveable in _saveables)
            saveable.RestoreState(_game.Data);
    }

    private void HandleCheckpoint(params object[] args)
    {
        SaveGame();
    }

    public void Register(ISaveable saveable)
    {
        if (saveable != null && !_saveables.Contains(saveable))
            _saveables.Add(saveable);
    }

    public void Unregister(ISaveable saveable)
    {
        if (saveable != null)
            _saveables.Remove(saveable);
    }

    public bool UnlockChapter(int chapterIndex)
    {
        if (chapterIndex <= _progress.Data.MaxUnlockedChapter) return false;

        _progress.Data.MaxUnlockedChapter = chapterIndex;
        _progress.Save();
        return true;
    }

    public bool IsChapterUnlocked(int chapterIndex)
    {
        return chapterIndex <= _progress.Data.MaxUnlockedChapter;
    }

    public void SaveSettings()
    {
        SaveInputBindings();
        _settings.Save();
    }

    public void LoadSettings()
    {
        if (!_settings.Exists)
        {
            _settings.Save();
            return;
        }
        _settings.Load();
    }

    public void Apply()
    {
        QualitySettings.SetQualityLevel(Settings.QualityIndex);
        QualitySettings.vSyncCount = Settings.VSync;
        Screen.fullScreen = Settings.Fullscreen;
    }

    public void SaveInputBindings() =>
        Settings.InputBindingsOverridesJson = _inputActions.asset.SaveBindingOverridesAsJson();

    public void ApplyInputBindings()
    {
        if (!string.IsNullOrEmpty(Settings.InputBindingsOverridesJson))
            _inputActions.asset.LoadBindingOverridesFromJson(Settings.InputBindingsOverridesJson);
    }

    public void SaveGame()
    {
        _game.Data.IsNewGame = false;

        foreach (var saveable in _saveables)
            saveable.CaptureState(_game.Data);

        EnsureWorldStateExists();
        var activeScene = SceneManager.GetActiveScene();
        _game.Data.CurrentSceneName = activeScene.name;
        _game.Data.WorldState = WorldStateManager.Capture(activeScene);

        _game.Save();
    }

    public void LoadGame()
    {
        LoadGame(SceneManager.GetActiveScene().name);
    }

    private void EnsureWorldStateExists()
    {
        if (_game.Data.WorldState == null)
            _game.Data.WorldState = new WorldStateCollection();
        if (_game.Data.WorldState.Objects == null)
            _game.Data.WorldState.Objects = new List<WorldObjectState>();
    }

    public void StartChapter(bool isNewGame, int chapterIndex)
    {
        IntroSequence.PlayedThisSession = !isNewGame;
        PendingChapter = isNewGame ? -1 : chapterIndex;

        _game.Reset();

        SaveGameData d = _game.Data;
        d.IsNewGame = isNewGame;
        d.IntroPlayed = !isNewGame;
        d.IsAlive = true;

        EnsureWorldStateExists();
        _game.Save();
    }

    public void SetSpawnPosition(Vector3 position, string sceneName = null)
    {
        PendingChapter = -1;

        SaveGameData d = _game.Data;
        d.IsNewGame = false;
        d.IsAlive = true;
        d.x = position.x;
        d.y = position.y;
        d.z = position.z;

        if (!string.IsNullOrEmpty(sceneName))
            d.CurrentSceneName = sceneName;

        // A scene transition spawn is not a checkpoint snapshot. Do not capture
        // the previous scene's objects here.
        d.WorldState = new WorldStateCollection();

        _game.Save();
    }

    public void DeleteGameSave()
    {
        IntroSequence.PlayedThisSession = false;
        PendingChapter = -1;

        if (GameManager.Instance != null)
            GameManager.Instance.ActualCheckpoint = Vector3.zero;

        _game.Delete();
    }
}