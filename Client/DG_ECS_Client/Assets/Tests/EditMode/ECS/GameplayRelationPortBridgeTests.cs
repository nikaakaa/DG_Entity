using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class GameplayRelationPortBridgeTests
{
    private World world;
    private EntityManager entityManager;
    private GameplayRelationPortBridgeSystem bridgeSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("GameplayRelationPortBridgeTests");
        entityManager = world.EntityManager;
        bridgeSystem = world.CreateSystemManaged<GameplayRelationPortBridgeSystem>();
        SetTick(TickPipelineFlags.ActiveGameplay);
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void Bridge_RightLeftAdjacentCreatesHardEdgeRequestOnly()
    {
        var a = CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreatePortEntity(new int2(1, 0), GameplayPortTagIds.Left);

        bridgeSystem.Update();

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(IsSamePair(create.A, create.B, a, b), Is.True);
        Assert.That(entityManager.HasComponent<HardEdgeTag>(request), Is.True);
        AssertBridgeDidNotWriteAuthorityFacts();
    }

    [Test]
    public void Bridge_MatchesAllCardinalComplementaryDirections()
    {
        AssertDirection(new int2(1, 0), GameplayPortTagIds.Right, GameplayPortTagIds.Left);
        AssertDirection(new int2(-1, 0), GameplayPortTagIds.Left, GameplayPortTagIds.Right);
        AssertDirection(new int2(0, 1), GameplayPortTagIds.Up, GameplayPortTagIds.Down);
        AssertDirection(new int2(0, -1), GameplayPortTagIds.Down, GameplayPortTagIds.Up);
    }

    [Test]
    public void Bridge_NonAdjacentPortsDoNotCreateRequest()
    {
        CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        CreatePortEntity(new int2(2, 0), GameplayPortTagIds.Left);

        bridgeSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Bridge_NonComplementaryPortsDoNotCreateRequest()
    {
        CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        CreatePortEntity(new int2(1, 0), GameplayPortTagIds.Right);

        bridgeSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Bridge_MissingGridPresenceDoesNotCreateRequest()
    {
        CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreatePortEntity(new int2(1, 0), GameplayPortTagIds.Left);
        entityManager.RemoveComponent<GridPresenceTag>(b);

        bridgeSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Bridge_PendingDestroyEndpointDoesNotCreateRequest()
    {
        CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreatePortEntity(new int2(1, 0), GameplayPortTagIds.Left);
        entityManager.AddComponentData(b, new PendingDestroy());

        bridgeSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Bridge_ExistingHardEdgePreventsDuplicateRequest()
    {
        var a = CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreatePortEntity(new int2(1, 0), GameplayPortTagIds.Left);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = b, B = a });
        entityManager.AddComponentData(edge, new HardEdgeTag());

        bridgeSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    [Test]
    public void Bridge_PendingHardEdgeRequestPreventsDuplicateRequest()
    {
        var a = CreatePortEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreatePortEntity(new int2(1, 0), GameplayPortTagIds.Left);
        new RelationCrud(entityManager).CreateEdge(b, a).WithEdgeTag<HardEdgeTag>();

        bridgeSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
    }

    private void AssertDirection(int2 offset, GameplayTagId sourceTag, GameplayTagId targetTag)
    {
        ClearPortEntitiesAndRequests();
        var a = CreatePortEntity(new int2(10, 10), sourceTag);
        var b = CreatePortEntity(new int2(10, 10) + offset, targetTag);

        bridgeSystem.Update();

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(IsSamePair(create.A, create.B, a, b), Is.True);
        Assert.That(entityManager.HasComponent<HardEdgeTag>(request), Is.True);
    }

    private Entity CreatePortEntity(int2 cell, GameplayTagId tag)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        var tags = entityManager.AddBuffer<OwnedGameplayTag>(entity);
        tags.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
        return entity;
    }

    private void AssertBridgeDidNotWriteAuthorityFacts()
    {
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<BodyDirtyTag<RigidBodyScopeTag>>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequest>(), Is.EqualTo(0));
    }

    private void ClearPortEntitiesAndRequests()
    {
        DestroyAll<OwnedGameplayTag>();
        DestroyAll<GraphCreateRequest>();
    }

    private void DestroyAll<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);

        if (entities.Length > 0)
        {
            entityManager.DestroyEntity(entities);
        }
    }

    private Entity GetSingleEntity<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private int Count<T>() where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        return query.CalculateEntityCount();
    }

    private void SetTick(TickPipelineFlags flags)
    {
        var tick = entityManager.CreateEntity();
        entityManager.AddComponentData(tick, new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private static bool IsSamePair(Entity leftA, Entity leftB, Entity rightA, Entity rightB)
    {
        return (leftA == rightA && leftB == rightB)
            || (leftA == rightB && leftB == rightA);
    }
}
