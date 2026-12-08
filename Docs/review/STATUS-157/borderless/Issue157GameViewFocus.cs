using UnityEditor;

[InitializeOnLoad]
internal static class Issue157GameViewFocus
{
    static Issue157GameViewFocus()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            EditorWindow.GetWindow(gameViewType).Focus();
            UnityEngine.Debug.Log("#157 visual test setup: focused Game View.");
        };
    }
}
