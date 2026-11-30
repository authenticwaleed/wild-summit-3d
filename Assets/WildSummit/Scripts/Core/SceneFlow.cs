using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WildSummit.Core
{
    /// <summary>
    /// Scene transitions (Core owns them, master §10). Persistent Boot → MainMenu, or
    /// Gameplay shell (single) + level content (additive, set active for lighting) (Guide §5.2).
    /// </summary>
    public sealed class SceneFlow
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Gameplay = "Gameplay";

        public string ActiveLevelScene { get; private set; }
        public bool IsLoading { get; private set; }
        public event Action<string> LevelSceneLoaded;

        public IEnumerator LoadMainMenu()
        {
            IsLoading = true;
            ActiveLevelScene = null;
            yield return SceneManager.LoadSceneAsync(MainMenu, LoadSceneMode.Single);
            IsLoading = false;
        }

        /// <summary>Loads the gameplay shell (if needed) and the level scene additively; unloads the previous level.</summary>
        public IEnumerator LoadLevel(string levelScene)
        {
            if (string.IsNullOrEmpty(levelScene)) throw new ArgumentException("levelScene");
            IsLoading = true;

            if (SceneManager.GetActiveScene().name != Gameplay && !SceneManager.GetSceneByName(Gameplay).isLoaded)
                yield return SceneManager.LoadSceneAsync(Gameplay, LoadSceneMode.Single);

            if (!string.IsNullOrEmpty(ActiveLevelScene))
            {
                var old = SceneManager.GetSceneByName(ActiveLevelScene);
                if (old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
            }

            yield return SceneManager.LoadSceneAsync(levelScene, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName(levelScene);
            if (scene.IsValid()) SceneManager.SetActiveScene(scene); // RenderSettings come from the active scene
            ActiveLevelScene = levelScene;
            IsLoading = false;
            LevelSceneLoaded?.Invoke(levelScene);
        }
    }
}
