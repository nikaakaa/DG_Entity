#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

public sealed class RuntimeDebugImGuiConsoleAuthoring : MonoBehaviour
{
    public bool StartVisible = true;
    public int MaxEntityRows = 64;

    private void Awake()
    {
        var console = GetComponent<RuntimeDebugImGuiConsole>();

        if (console == null)
        {
            console = gameObject.AddComponent<RuntimeDebugImGuiConsole>();
        }

        console.Visible = StartVisible;
        console.MaxEntityRows = MaxEntityRows;
    }
}
#endif
