using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImHuman.EditorTools
{
    public static class TimedPreviewTools
    {
        [MenuItem("I'm Human/Test timed holograms %#F11")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
            { Debug.LogWarning("Stop Play Mode and save your current scene before opening the timed hologram test."); return; }
            EditorSceneManager.OpenScene("Assets/Scenes/TimedRoundPreview.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
