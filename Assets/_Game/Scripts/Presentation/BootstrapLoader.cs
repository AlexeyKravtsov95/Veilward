using UnityEngine;
using UnityEngine.SceneManagement;

namespace Veilward.Presentation
{
    public sealed class BootstrapLoader : MonoBehaviour
    {
        private const string MainMenuSceneName = "MainMenu";

#if UNITY_ANDROID && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureAndroidDualLandscape()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
#endif

        private void Start()
        {
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                Debug.LogError($"Bootstrap cannot load scene '{MainMenuSceneName}'. Check Build Settings.");
                return;
            }

            SceneManager.LoadScene(MainMenuSceneName, LoadSceneMode.Single);
        }
    }
}
