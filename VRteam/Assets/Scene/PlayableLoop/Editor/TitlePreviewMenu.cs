using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TitlePreviewMenu
{
    static TitlePreviewMenu()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("TitlePreviewRequested", false))
            {
                SessionState.SetBool("TitlePreviewRequested", false);
                EditorApplication.ExecuteMenuItem("Window/General/Game");
                Debug.Log("TITLE DESKTOP PREVIEW RUNNING: click START / Enter; Space tests punch input.");
            }
        };
    }
    [MenuItem("VR/Play Title Preview")]
    public static void Play()
    {
        if (EditorApplication.isPlaying) return;
        if (EditorSceneManager.GetActiveScene().isDirty)
        {
            Debug.LogWarning("Save the current scene before starting Title Preview.");
            return;
        }
        EditorSceneManager.OpenScene("Assets/Scene/PlayableLoop/Title.unity");
        SessionState.SetBool("TitlePreviewRequested", true);
        EditorApplication.isPlaying = true;
    }
}
