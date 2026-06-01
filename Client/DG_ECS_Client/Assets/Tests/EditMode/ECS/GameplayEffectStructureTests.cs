using NUnit.Framework;
using System.IO;
using System.Linq;

public sealed class GameplayEffectStructureTests
{
    private const string GameplayRoot = "Assets/Game/Runtime/AOT/Service/Gameplay";
    private const string EffectRoot = GameplayRoot + "/Effect";

    [Test]
    public void GameplayEffectFolders_SeparateCoreTriggerProviderAndMigration()
    {
        Assert.That(Directory.Exists(EffectRoot + "/RuntimeData"), Is.True);
        Assert.That(Directory.Exists(EffectRoot + "/Spec"), Is.True);
        Assert.That(Directory.Exists(EffectRoot + "/StaticConfig/Generated"), Is.True);
        Assert.That(Directory.Exists(EffectRoot + "/Trigger/Systems"), Is.True);
        Assert.That(Directory.Exists(EffectRoot + "/Systems/Core"), Is.True);
        Assert.That(Directory.Exists(EffectRoot + "/Migration"), Is.True);
        Assert.That(Directory.Exists(GameplayRoot + "/Systems"), Is.True);
        Assert.That(Directory.Exists(EffectRoot + "/Components"), Is.False);
    }

    [Test]
    public void GameplayEffectRuntimeData_DoesNotContainTriggerAdapterOrMigrationRegistry()
    {
        var runtimeFiles = Directory.GetFiles(EffectRoot + "/RuntimeData", "*.cs", SearchOption.AllDirectories);
        var runtimeText = string.Join("\n", runtimeFiles.Select(File.ReadAllText));

        Assert.That(runtimeText, Does.Contain("ActiveGameplayEffect"));
        Assert.That(runtimeText, Does.Contain("GameplayEffectApplyRequest"));
        Assert.That(runtimeText, Does.Not.Contain("GameplayEffectTriggerAdapterSystem"));
        Assert.That(runtimeText, Does.Not.Contain("GameplayEffectStaticSpecRegistry"));
        Assert.That(runtimeText, Does.Not.Contain("GameplayEffectTriggerBindingId"));
    }

    [Test]
    public void GameplayEffectTriggerFolder_OwnsTriggerDataAndAdapter()
    {
        Assert.That(File.Exists(EffectRoot + "/Trigger/GameplayEffectTriggerData.cs"), Is.True);
        Assert.That(File.Exists(EffectRoot + "/Trigger/Systems/GameplayEffectTriggerAdapterSystem.cs"), Is.True);

        var coreFiles = Directory.GetFiles(EffectRoot + "/Systems/Core", "*.cs", SearchOption.AllDirectories);
        var coreText = string.Join("\n", coreFiles.Select(File.ReadAllText));

        Assert.That(coreText, Does.Not.Contain("BehaviorStartRequest"));
        Assert.That(coreText, Does.Not.Contain("GameplayEffectTriggerBinding"));
    }

    [Test]
    public void GameplayEffectProvider_UsesGeneratedBeforeMigrationRegistry()
    {
        var providerText = File.ReadAllText(EffectRoot + "/Spec/GameplayEffectSpecProvider.cs");
        var generatedCatalogText = File.ReadAllText(EffectRoot + "/StaticConfig/Generated/GameplayEffectGeneratedStaticCatalog.cs");
        var generatedIndex = providerText.IndexOf("GameplayEffectGeneratedSpecProvider.TryGet", System.StringComparison.Ordinal);
        var migrationIndex = providerText.IndexOf("GameplayEffectStaticSpecRegistry.TryGet", System.StringComparison.Ordinal);

        Assert.That(generatedIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(migrationIndex, Is.GreaterThan(generatedIndex));
        Assert.That(File.Exists(EffectRoot + "/Migration/GameplayEffectStaticSpecRegistry.cs"), Is.True);
        Assert.That(generatedCatalogText, Does.Contain("Value = 421001UL"));
        Assert.That(generatedCatalogText, Does.Contain("Value = 420001UL"));
        Assert.That(generatedCatalogText, Does.Contain("Value = 422001UL"));
    }

    [Test]
    public void RelationMarkers_MigrationRegistrationAndDebugHelpersAreSplit()
    {
        Assert.That(File.Exists(GameplayRoot + "/Relation/RigidBody/Tags/RigidBodyRelationTags.cs"), Is.True);
        Assert.That(File.Exists(GameplayRoot + "/Relation/RigidBody/Migration/RigidBodyRelationEffectSpecRegistration.cs"), Is.True);
        Assert.That(File.Exists(GameplayRoot + "/Relation/HealthBody/Tags/HealthBodyRelationTags.cs"), Is.True);
        Assert.That(File.Exists(GameplayRoot + "/Relation/HealthBody/Migration/HealthBodyRelationEffectSpecRegistration.cs"), Is.True);
        Assert.That(File.Exists(EffectRoot + "/Debug/GameplayEffectMenuCatalog.cs"), Is.True);
        Assert.That(File.Exists(EffectRoot + "/Debug/GameplayEffectDiagnostics.cs"), Is.True);

        var rigidTagsText = File.ReadAllText(GameplayRoot + "/Relation/RigidBody/Tags/RigidBodyRelationTags.cs");
        var healthTagsText = File.ReadAllText(GameplayRoot + "/Relation/HealthBody/Tags/HealthBodyRelationTags.cs");

        Assert.That(rigidTagsText, Does.Not.Contain("GameplayEffectStaticSpecRegistry"));
        Assert.That(rigidTagsText, Does.Not.Contain("GameplayEffectMenuCatalog"));
        Assert.That(rigidTagsText, Does.Not.Contain("GameplayEffectDiagnostics"));
        Assert.That(healthTagsText, Does.Not.Contain("GameplayEffectStaticSpecRegistry"));
    }

    [Test]
    public void DebugMenu_DoesNotRegisterMigrationSpecs()
    {
        var menuText = File.ReadAllText(EffectRoot + "/Debug/GameplayEffectMenuCatalog.cs");
        var rweText = File.ReadAllText("Assets/Game/Runtime/AOT/Presentation/Debug/MonoBehaviours/RuntimeWorldEditor.cs");

        Assert.That(menuText, Does.Not.Contain("EnsureRegistered"));
        Assert.That(menuText, Does.Not.Contain("EffectSpecRegistration.Register"));
        Assert.That(rweText, Does.Not.Contain("PortEffectSpecRegistration.Register"));
        Assert.That(rweText, Does.Not.Contain("TryEnsurePortSpecRegistered"));
    }

    [Test]
    public void GameplayRelationSystemGroup_IsNotHiddenInEffectCoreSystems()
    {
        Assert.That(File.Exists(GameplayRoot + "/Systems/GameplayRelationUpdateSystemGroup.cs"), Is.True);

        var effectCoreFiles = Directory.GetFiles(EffectRoot + "/Systems/Core", "*.cs", SearchOption.AllDirectories);
        var effectCoreText = string.Join("\n", effectCoreFiles.Select(File.ReadAllText));

        Assert.That(effectCoreText, Does.Not.Contain("GameplayRelationUpdateSystemGroup"));
    }
}
