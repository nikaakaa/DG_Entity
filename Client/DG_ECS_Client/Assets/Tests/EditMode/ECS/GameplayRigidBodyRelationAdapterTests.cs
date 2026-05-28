using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class GameplayRigidBodyRelationAdapterTests
{
    private World world;
    private EntityManager entityManager;
    private GameplayRigidBodyRelationAdapterSystem adapterSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("GameplayRigidBodyRelationAdapterTests");
        entityManager = world.EntityManager;
        adapterSystem = world.CreateSystemManaged<GameplayRigidBodyRelationAdapterSystem>();
        SetTick(TickPipelineFlags.ActiveGameplay);
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void Adapter_RightLeftAdjacentPortsCreateHardEdgeRequestOnly()
    {
        var a = CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Left);

        adapterSystem.Update();

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(IsSamePair(create.A, create.B, a, b), Is.True);
        Assert.That(entityManager.HasComponent<HardEdgeTag>(request), Is.True);
        AssertAdapterDidNotWriteAuthorityFacts();
    }

    [Test]
    public void RigidSourceTagCreatesGrantRequestOnly()
    {
        var target = CreateTaggedEntity(new int2(0, 0), RigidBodyRelationTagIds.BodySourceRigid);

        adapterSystem.Update();

        var request = GetSingleEntity<BodySourceGrantRequest<RigidBodyScopeTag>>();
        Assert.That(entityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(request).Source, Is.EqualTo(target));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(target), Is.False);
        AssertAdapterDidNotWriteAuthorityFacts();
    }

    [Test]
    public void MissingRigidSourceTagReleasesOnlyAdapterGrant()
    {
        var target = CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var adapterGrant = entityManager.CreateEntity();
        entityManager.AddComponentData(adapterGrant, new BodySourceGrant<RigidBodyScopeTag>
        {
            Source = target,
            Key = new BodySourceGrantKey { Value = 411001 }
        });
        var otherGrant = entityManager.CreateEntity();
        entityManager.AddComponentData(otherGrant, new BodySourceGrant<RigidBodyScopeTag>
        {
            Source = target,
            Key = new BodySourceGrantKey { Value = 999 }
        });

        adapterSystem.Update();

        var request = GetSingleEntity<BodySourceReleaseRequest<RigidBodyScopeTag>>();
        Assert.That(entityManager.GetComponentData<BodySourceReleaseRequest<RigidBodyScopeTag>>(request).Source, Is.EqualTo(target));
        Assert.That(Count<BodySourceGrant<RigidBodyScopeTag>>(), Is.EqualTo(2));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(target), Is.False);
        AssertAdapterDidNotWriteAuthorityFacts();
    }

    [Test]
    public void Adapter_MatchesAllCardinalComplementaryDirections()
    {
        AssertDirection(new int2(1, 0), GameplayPortTagIds.Right, GameplayPortTagIds.Left);
        AssertDirection(new int2(-1, 0), GameplayPortTagIds.Left, GameplayPortTagIds.Right);
        AssertDirection(new int2(0, 1), GameplayPortTagIds.Up, GameplayPortTagIds.Down);
        AssertDirection(new int2(0, -1), GameplayPortTagIds.Down, GameplayPortTagIds.Up);
    }

    [Test]
    public void Adapter_NonAdjacentPortsDoNotCreateRequest()
    {
        CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        CreateTaggedEntity(new int2(2, 0), GameplayPortTagIds.Left);

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Adapter_NonComplementaryPortsDoNotCreateRequest()
    {
        CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Right);

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Adapter_MissingGridPresenceDoesNotCreateRequest()
    {
        CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Left);
        entityManager.RemoveComponent<GridPresenceTag>(b);

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Adapter_PendingDestroyEndpointDoesNotCreateRequest()
    {
        CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Left);
        entityManager.AddComponentData(b, new PendingDestroy());

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void Adapter_ExistingHardEdgePreventsDuplicateRequest()
    {
        var a = CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Left);
        var edge = entityManager.CreateEntity();
        entityManager.AddComponentData(edge, new GraphEdge { A = b, B = a });
        entityManager.AddComponentData(edge, new HardEdgeTag());

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    [Test]
    public void Adapter_PendingHardEdgeRequestPreventsDuplicateRequest()
    {
        var a = CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right);
        var b = CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Left);
        new RelationCrud(entityManager).CreateEdge(b, a).WithEdgeTag<HardEdgeTag>();

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
    }

    private void AssertDirection(int2 offset, GameplayTagId sourceTag, GameplayTagId targetTag)
    {
        ClearPortEntitiesAndRequests();
        var a = CreateTaggedEntity(new int2(10, 10), sourceTag);
        var b = CreateTaggedEntity(new int2(10, 10) + offset, targetTag);

        adapterSystem.Update();

        var request = GetSingleEntity<GraphCreateRequest>();
        var create = entityManager.GetComponentData<GraphCreateRequest>(request);
        Assert.That(IsSamePair(create.A, create.B, a, b), Is.True);
        Assert.That(entityManager.HasComponent<HardEdgeTag>(request), Is.True);
    }

    private Entity CreateTaggedEntity(int2 cell, GameplayTagId tag)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        var tags = entityManager.AddBuffer<OwnedGameplayTag>(entity);
        tags.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
        return entity;
    }

    private void AssertAdapterDidNotWriteAuthorityFacts()
    {
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));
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

    private int CountBodyMemberBuffers()
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyMember));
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
