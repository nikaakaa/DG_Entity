using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BootstrapSceneLoader : MonoBehaviour
{
    public string TargetSceneName = "MovePushDebug";

    private void Start()
    {
        if (!string.IsNullOrWhiteSpace(TargetSceneName)
            && SceneManager.GetActiveScene().name != TargetSceneName)
        {
            SceneManager.LoadScene(TargetSceneName);
        }
    }
}
