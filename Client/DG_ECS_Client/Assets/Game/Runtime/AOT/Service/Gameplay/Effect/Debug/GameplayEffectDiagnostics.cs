using Unity.Entities;
using Unity.Mathematics;

public static class GameplayEffectDiagnostics
{
    public const string Prefix = "GameplayEffect";
    public static bool Enabled;

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    public static void Log(string message)
    {
        if (!Enabled)
        {
            return;
        }

        UnityEngine.Debug.Log(Prefix + " " + message);
    }

    public static string Format(Entity entity)
    {
        return entity == Entity.Null ? "null" : entity.Index + ":" + entity.Version;
    }

    public static string Format(int2 cell)
    {
        return "(" + cell.x + "," + cell.y + ")";
    }

    public static string Format(GameplayEffectSpecId specId)
    {
        return specId.Value.ToString();
    }

    public static string Format(GameplayTagId tagId)
    {
        return tagId.Value.ToString();
    }
}
