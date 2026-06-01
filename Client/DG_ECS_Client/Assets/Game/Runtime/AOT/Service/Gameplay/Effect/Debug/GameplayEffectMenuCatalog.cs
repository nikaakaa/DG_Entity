public readonly struct GameplayEffectMenuEntry
{
    public readonly string Category;
    public readonly string Label;
    public readonly GameplayEffectSpecId SpecId;

    public GameplayEffectMenuEntry(string category, string label, GameplayEffectSpecId specId)
    {
        Category = category ?? "";
        Label = label ?? "";
        SpecId = specId;
    }
}

public static class GameplayEffectMenuCatalog
{
    private static readonly GameplayEffectMenuEntry[] entries =
    {
        new GameplayEffectMenuEntry("BodySource", "Rigid", RigidBodyRelationEffectSpecIds.BodySourceRigid),
        new GameplayEffectMenuEntry("Capability", "Ropeable", RopeConstraintGameplayEffectSpecIds.Ropeable),
        new GameplayEffectMenuEntry("Port", "Right", GameplayPortEffectSpecIds.Right),
        new GameplayEffectMenuEntry("Port", "Down", GameplayPortEffectSpecIds.Down),
        new GameplayEffectMenuEntry("Port", "Left", GameplayPortEffectSpecIds.Left),
        new GameplayEffectMenuEntry("Port", "Up", GameplayPortEffectSpecIds.Up)
    };

    public static int Count => entries.Length;

    public static GameplayEffectMenuEntry Get(int index)
    {
        return entries[index];
    }
}
