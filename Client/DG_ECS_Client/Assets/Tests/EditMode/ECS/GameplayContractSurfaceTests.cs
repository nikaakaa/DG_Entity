using NUnit.Framework;
using Unity.Entities;
using Unity.Mathematics;

public sealed class GameplayContractSurfaceTests
{
    private static readonly GameplayEffectSpecId Spec = new GameplayEffectSpecId { Value = 510001 };
    private static readonly GameplayTagId Tag = new GameplayTagId { Value = 510002 };
    private static readonly GameplayModifierChannelId ModifierChannel = new GameplayModifierChannelId { Value = 510003 };

    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("GameplayContractSurfaceTests");
        entityManager = world.EntityManager;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void GameplayEffectCommands_CreateRequestsOnly()
    {
        var target = CreateAuthorityProbe();
        var source = entityManager.CreateEntity();
        var instigator = entityManager.CreateEntity();
        var commands = new GameplayEffectCommands(entityManager);

        var apply = commands.Apply(Spec, target, source, instigator);
        var remove = commands.Remove(Entity.Null);

        var applyRequest = entityManager.GetComponentData<GameplayEffectApplyRequest>(apply);
        Assert.That(applyRequest.SpecId.Value, Is.EqualTo(Spec.Value));
        Assert.That(applyRequest.Target, Is.EqualTo(target));
        Assert.That(applyRequest.Source, Is.EqualTo(source));
        Assert.That(applyRequest.Instigator, Is.EqualTo(instigator));
        Assert.That(entityManager.HasComponent<GameplayEffectRemoveRequest>(remove), Is.True);
        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<OwnedGameplayTag>(), Is.EqualTo(0));
        Assert.That(Count<GameplayModifierAggregate>(), Is.EqualTo(0));
        AssertAuthorityUnchanged(target);
    }

    [Test]
    public void GameplaySemanticQuery_ReadsTagAndModifierViewsOnly()
    {
        var target = CreateAuthorityProbe();
        entityManager.AddBuffer<OwnedGameplayTag>(target).Add(new OwnedGameplayTag { Tag = Tag, Count = 1 });
        entityManager.AddBuffer<GameplayModifierAggregate>(target).Add(new GameplayModifierAggregate
        {
            Channel = ModifierChannel,
            AddValue = 7,
            HasOverride = 1,
            OverrideValue = 11,
            OverridePriority = 2
        });
        var query = new GameplaySemanticQuery(entityManager);

        var hasTag = query.HasTag(target, Tag);
        var hasModifier = query.TryGetModifier(target, ModifierChannel, out var aggregate);

        Assert.That(hasTag, Is.True);
        Assert.That(hasModifier, Is.True);
        Assert.That(aggregate.AddValue, Is.EqualTo(7));
        Assert.That(aggregate.OverrideValue, Is.EqualTo(11));
        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        AssertAuthorityUnchanged(target);
        Assert.That(entityManager.GetBuffer<OwnedGameplayTag>(target).Length, Is.EqualTo(1));
        Assert.That(entityManager.GetBuffer<GameplayModifierAggregate>(target).Length, Is.EqualTo(1));
    }

    [Test]
    public void MovementQuery_IsolatesPushableCompatibilityAndGameplayMarker()
    {
        var legacy = CreateAuthorityProbe();
        entityManager.AddComponentData(legacy, new PushableTag());
        var marker = CreateAuthorityProbe();
        entityManager.AddBuffer<OwnedGameplayTag>(marker).Add(new OwnedGameplayTag
        {
            Tag = MovementGameplayTags.Pushable,
            Count = 1
        });
        var query = new MovementCapabilityQuery(entityManager);

        Assert.That(query.CanBePushed(legacy), Is.True);
        Assert.That(query.CanBePushed(marker), Is.True);
        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        AssertAuthorityUnchanged(legacy);
        AssertAuthorityUnchanged(marker);
    }

    [Test]
    public void RopeQuery_IsolatesRopeableCompatibilityAndGameplayMarker()
    {
        var legacy = CreateAuthorityProbe();
        entityManager.AddComponentData(legacy, new RopeableTag());
        var marker = CreateAuthorityProbe();
        entityManager.AddBuffer<OwnedGameplayTag>(marker).Add(new OwnedGameplayTag
        {
            Tag = RopeConstraintGameplayTags.Ropeable,
            Count = 1
        });
        var query = new RopeConstraintCapabilityQuery(entityManager);

        Assert.That(query.IsRopeable(legacy, Entity.Null), Is.True);
        Assert.That(query.IsRopeable(marker, Entity.Null), Is.True);
        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        AssertAuthorityUnchanged(legacy);
        AssertAuthorityUnchanged(marker);
    }

    [Test]
    public void ContractSurface_DoesNotWriteAuthorityFacts()
    {
        var target = CreateAuthorityProbe();
        var commands = new GameplayEffectCommands(entityManager);
        var semanticQuery = new GameplaySemanticQuery(entityManager);
        var movementQuery = new MovementCapabilityQuery(entityManager);
        var ropeQuery = new RopeConstraintCapabilityQuery(entityManager);

        commands.Apply(Spec, target);
        semanticQuery.HasTag(target, Tag);
        semanticQuery.TryGetModifier(target, ModifierChannel, out _);
        movementQuery.CanBePushed(target);
        ropeQuery.IsRopeable(target, Entity.Null);

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<BodySourceTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
        Assert.That(Count<PresentationNodeState>(), Is.EqualTo(0));
        AssertAuthorityUnchanged(target);
    }

    private Entity CreateAuthorityProbe()
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = new int2(3, 4) });
        entityManager.AddComponentData(entity, new TreeChild { Parent = Entity.Null, NextSibling = Entity.Null });
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = entity, B = Entity.Null });
        entityManager.AddComponentData(entity, new GameplayContractSurfaceGraphProbe { Edge = edge });
        return entity;
    }

    private void AssertAuthorityUnchanged(Entity entity)
    {
        Assert.That(entityManager.GetComponentData<GridPosition>(entity).Value, Is.EqualTo(new int2(3, 4)));
        Assert.That(entityManager.GetComponentData<TreeChild>(entity).Parent, Is.EqualTo(Entity.Null));
        var edge = entityManager.GetComponentData<GameplayContractSurfaceGraphProbe>(entity).Edge;
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(entity));
        Assert.That(entityManager.HasComponent<PendingDestroy>(entity), Is.False);
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }
}

public struct GameplayContractSurfaceGraphProbe : IComponentData
{
    public Entity Edge;
}
