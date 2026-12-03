using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VEIL.Core
{
    /// <summary>Scene loading with fade transitions. Bootstrap scene is never unloaded.</summary>
    public class SceneFlow : MonoBehaviour
    {
        [SerializeField] private float fadeDuration = 0.6f;

        private ScreenFader _fader;
        public string CurrentSceneName { get; private set; }
        public bool IsLoading { get; private set; }

        private void Awake()
        {
            _fader = ScreenFader.CreateOverlay(transform, fadeDuration);
            CurrentSceneName = SceneManager.GetActiveScene().name;
        }

        public void LoadScene(string sceneName)
        {
            if (IsLoading) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        public void ReloadCurrentScene() => LoadScene(CurrentSceneName);

        private IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            yield return _fader.FadeTo(1f);
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            if (CurrentSceneName != "Bootstrap")
            {
                var unload = SceneManager.UnloadSceneAsync(CurrentSceneName);
                while (unload != null && !unload.isDone) yield return null;
            }
            CurrentSceneName = sceneName;
            var active = SceneManager.GetSceneByName(sceneName);
            if (active.IsValid()) SceneManager.SetActiveScene(active);
            OnRoomEntered(sceneName);
            yield return _fader.FadeTo(0f);
            IsLoading = false;
        }

        private void OnRoomEntered(string sceneName)
        {
            var node = World.VeilRoomGraph.OnRoomEntered(sceneName);
            if (node == null) return;

            Audio.VeilAudioManager.EnsureExists();
            var director = Audio.VeilMusicDirector.Instance;
            if (director == null) return;
            director.ExitBossState();
            if (node.ChapterId == "epilogue") director.PlayEpilogue();
            else director.PlayRegion(node.MusicTrack);
        }
    }
}
