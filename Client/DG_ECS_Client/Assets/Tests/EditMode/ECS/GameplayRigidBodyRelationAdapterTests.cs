using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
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
        Assert.That(CountHardEdgeRequestsForPair(a, b), Is.EqualTo(1));
    }

    [Test]
    public void Adapter_ManyPortTilesCreateOnlyAdjacentComplementaryRequests()
    {
        var tiles = new NativeArray<Entity>(6, Allocator.Temp);

        try
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = CreateTaggedEntity(new int2(i, 0), GameplayPortTagIds.Left, GameplayPortTagIds.Right);
            }

            adapterSystem.Update();

            Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(tiles.Length - 1));

            for (int i = 0; i < tiles.Length - 1; i++)
            {
                Assert.That(CountHardEdgeRequestsForPair(tiles[i], tiles[i + 1]), Is.EqualTo(1));
            }
        }
        finally
        {
            tiles.Dispose();
        }
    }

    [Test]
    public void Adapter_SamePairDiscoveredFromBothPortDirectionsCreatesOneRequest()
    {
        var a = CreateTaggedEntity(new int2(0, 0), GameplayPortTagIds.Right, GameplayPortTagIds.Left);
        var b = CreateTaggedEntity(new int2(1, 0), GameplayPortTagIds.Left, GameplayPortTagIds.Right);

        adapterSystem.Update();

        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(1));
        Assert.That(CountHardEdgeRequestsForPair(a, b), Is.EqualTo(1));
    }

    [Test]
    public void Adapter_MultiTileSceneStillWritesOnlyRelationProtocolRequests()
    {
        var a = CreateTaggedEntity(new int2(0, 0), RigidBodyRelationTagIds.BodySourceRigid, GameplayPortTagIds.Right);
        var b = CreateTaggedEntity(new int2(1, 0), RigidBodyRelationTagIds.BodySourceRigid, GameplayPortTagIds.Left, GameplayPortTagIds.Right);
        var c = CreateTaggedEntity(new int2(2, 0), RigidBodyRelationTagIds.BodySourceRigid, GameplayPortTagIds.Left);

        adapterSystem.Update();

        Assert.That(Count<BodySourceGrantRequest<RigidBodyScopeTag>>(), Is.EqualTo(3));
        Assert.That(Count<GraphCreateRequest>(), Is.EqualTo(2));
        Assert.That(entityManager.GetComponentData<GridPosition>(a).Value, Is.EqualTo(new int2(0, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(b).Value, Is.EqualTo(new int2(1, 0)));
        Assert.That(entityManager.GetComponentData<GridPosition>(c).Value, Is.EqualTo(new int2(2, 0)));
        AssertAdapterDidNotWriteAuthorityFacts();
    }

    [Test]
    public void RigidSourceGrantRequestSkipsExistingAdapterGrantAndPendingRequest()
    {
        var hasGrant = CreateTaggedEntity(new int2(0, 0), RigidBodyRelationTagIds.BodySourceRigid);
        var hasPending = CreateTaggedEntity(new int2(1, 0), RigidBodyRelationTagIds.BodySourceRigid);
        var needsGrant = CreateTaggedEntity(new int2(2, 0), RigidBodyRelationTagIds.BodySourceRigid);
        entityManager.AddComponentData(entityManager.CreateEntity(), new BodySourceGrant<RigidBodyScopeTag>
        {
            Source = hasGrant,
            Key = new BodySourceGrantKey { Value = 411001 }
        });
        entityManager.AddComponentData(entityManager.CreateEntity(), new BodySourceGrantRequest<RigidBodyScopeTag>
        {
            Source = hasPending,
            Key = new BodySourceGrantKey { Value = 411001 }
        });

        adapterSystem.Update();

        Assert.That(Count<BodySourceGrantRequest<RigidBodyScopeTag>>(), Is.EqualTo(2));
        Assert.That(CountGrantRequestsForSource(hasGrant), Is.EqualTo(0));
        Assert.That(CountGrantRequestsForSource(hasPending), Is.EqualTo(1));
        Assert.That(CountGrantRequestsForSource(needsGrant), Is.EqualTo(1));
    }

    [Test]
    public void AdapterJob_IsBurstCompileMarked()
    {
        Assert.That(HasAttribute<GameplayRigidBodyRelationAdapterSystem.AdapterJob>("BurstCompileAttribute"), Is.True);
    }

    [Test]
    public void AdapterJob_OutputsGrantReleaseAndHardEdgeIntents()
    {
        var hasGrant = new Entity { Index = 1, Version = 1 };
        var hasPending = new Entity { Index = 2, Version = 1 };
        var needsGrant = new Entity { Index = 3, Version = 1 };
        var needsRelease = new Entity { Index = 4, Version = 1 };
        var a = new Entity { Index = 5, Version = 1 };
        var b = new Entity { Index = 6, Version = 1 };
        var candidates = new NativeList<GameplayRigidBodyRelationAdapterSystem.CandidateRecord>(2, Allocator.TempJob);
        var cellCandidates = new NativeParallelMultiHashMap<GridCellKey, int>(2, Allocator.TempJob);
        var rigidSources = new NativeHashSet<Entity>(4, Allocator.TempJob);
        var rigidSourceOrder = new NativeList<Entity>(4, Allocator.TempJob);
        var adapterGrants = new NativeHashSet<Entity>(4, Allocator.TempJob);
        var adapterGrantOrder = new NativeList<Entity>(4, Allocator.TempJob);
        var pendingGrantRequests = new NativeHashSet<Entity>(4, Allocator.TempJob);
        var pendingReleaseRequests = new NativeHashSet<Entity>(4, Allocator.TempJob);
        var hardEdgePairs = new NativeHashSet<GameplayRigidBodyRelationAdapterSystem.EntityPairKey>(4, Allocator.TempJob);
        var grantIntents = new NativeList<GameplayRigidBodyRelationAdapterSystem.BodySourceGrantIntent>(4, Allocator.TempJob);
        var releaseIntents = new NativeList<GameplayRigidBodyRelationAdapterSystem.BodySourceReleaseIntent>(4, Allocator.TempJob);
        var hardEdgeIntents = new NativeList<GameplayRigidBodyRelationAdapterSystem.HardEdgeCreateIntent>(4, Allocator.TempJob);

        try
        {
            rigidSources.Add(hasGrant);
            rigidSources.Add(hasPending);
            rigidSources.Add(needsGrant);
            rigidSourceOrder.Add(hasGrant);
            rigidSourceOrder.Add(hasPending);
            rigidSourceOrder.Add(needsGrant);
            adapterGrants.Add(hasGrant);
            adapterGrants.Add(needsRelease);
            adapterGrantOrder.Add(hasGrant);
            adapterGrantOrder.Add(needsRelease);
            pendingGrantRequests.Add(hasPending);
            candidates.Add(new GameplayRigidBodyRelationAdapterSystem.CandidateRecord
            {
                Entity = a,
                Cell = GridSpatialIndexKeys.ToCellKey(new int2(0, 0)),
                PortMask = 1
            });
            candidates.Add(new GameplayRigidBodyRelationAdapterSystem.CandidateRecord
            {
                Entity = b,
                Cell = GridSpatialIndexKeys.ToCellKey(new int2(1, 0)),
                PortMask = 2
            });
            cellCandidates.Add(candidates[0].Cell, 0);
            cellCandidates.Add(candidates[1].Cell, 1);

            var job = new GameplayRigidBodyRelationAdapterSystem.AdapterJob
            {
                Candidates = candidates.AsArray(),
                CellCandidates = cellCandidates,
                RigidSources = rigidSources,
                RigidSourceOrder = rigidSourceOrder.AsArray(),
                AdapterGrants = adapterGrants,
                AdapterGrantOrder = adapterGrantOrder.AsArray(),
                PendingGrantRequests = pendingGrantRequests,
                PendingReleaseRequests = pendingReleaseRequests,
                HardEdgePairs = hardEdgePairs,
                GrantIntents = grantIntents,
                ReleaseIntents = releaseIntents,
                HardEdgeCreateIntents = hardEdgeIntents
            };

            job.Schedule().Complete();

            Assert.That(grantIntents.Length, Is.EqualTo(1));
            Assert.That(grantIntents[0].Source, Is.EqualTo(needsGrant));
            Assert.That(releaseIntents.Length, Is.EqualTo(1));
            Assert.That(releaseIntents[0].Source, Is.EqualTo(needsRelease));
            Assert.That(hardEdgeIntents.Length, Is.EqualTo(1));
            Assert.That(IsSamePair(hardEdgeIntents[0].A, hardEdgeIntents[0].B, a, b), Is.True);
        }
        finally
        {
            hardEdgeIntents.Dispose();
            releaseIntents.Dispose();
            grantIntents.Dispose();
            hardEdgePairs.Dispose();
            pendingReleaseRequests.Dispose();
            pendingGrantRequests.Dispose();
            adapterGrantOrder.Dispose();
            adapterGrants.Dispose();
            rigidSourceOrder.Dispose();
            rigidSources.Dispose();
            cellCandidates.Dispose();
            candidates.Dispose();
        }
    }

    [Test]
    public void AdapterJob_SkipsExistingHardEdgeAndPendingRequests()
    {
        var hasPendingRelease = new Entity { Index = 1, Version = 1 };
        var a = new Entity { Index = 2, Version = 1 };
        var b = new Entity { Index = 3, Version = 1 };
        var candidates = new NativeList<GameplayRigidBodyRelationAdapterSystem.CandidateRecord>(2, Allocator.TempJob);
        var cellCandidates = new NativeParallelMultiHashMap<GridCellKey, int>(2, Allocator.TempJob);
        var rigidSources = new NativeHashSet<Entity>(2, Allocator.TempJob);
        var rigidSourceOrder = new NativeList<Entity>(2, Allocator.TempJob);
        var adapterGrants = new NativeHashSet<Entity>(2, Allocator.TempJob);
        var adapterGrantOrder = new NativeList<Entity>(2, Allocator.TempJob);
        var pendingGrantRequests = new NativeHashSet<Entity>(2, Allocator.TempJob);
        var pendingReleaseRequests = new NativeHashSet<Entity>(2, Allocator.TempJob);
        var hardEdgePairs = new NativeHashSet<GameplayRigidBodyRelationAdapterSystem.EntityPairKey>(2, Allocator.TempJob);
        var grantIntents = new NativeList<GameplayRigidBodyRelationAdapterSystem.BodySourceGrantIntent>(2, Allocator.TempJob);
        var releaseIntents = new NativeList<GameplayRigidBodyRelationAdapterSystem.BodySourceReleaseIntent>(2, Allocator.TempJob);
        var hardEdgeIntents = new NativeList<GameplayRigidBodyRelationAdapterSystem.HardEdgeCreateIntent>(2, Allocator.TempJob);

        try
        {
            adapterGrants.Add(hasPendingRelease);
            adapterGrantOrder.Add(hasPendingRelease);
            pendingReleaseRequests.Add(hasPendingRelease);
            candidates.Add(new GameplayRigidBodyRelationAdapterSystem.CandidateRecord
            {
                Entity = a,
                Cell = GridSpatialIndexKeys.ToCellKey(new int2(0, 0)),
                PortMask = 1
            });
            candidates.Add(new GameplayRigidBodyRelationAdapterSystem.CandidateRecord
            {
                Entity = b,
                Cell = GridSpatialIndexKeys.ToCellKey(new int2(1, 0)),
                PortMask = 2
            });
            cellCandidates.Add(candidates[0].Cell, 0);
            cellCandidates.Add(candidates[1].Cell, 1);
            hardEdgePairs.Add(GameplayRigidBodyRelationAdapterSystem.EntityPairKey.Create(a, b));

            var job = new GameplayRigidBodyRelationAdapterSystem.AdapterJob
            {
                Candidates = candidates.AsArray(),
                CellCandidates = cellCandidates,
                RigidSources = rigidSources,
                RigidSourceOrder = rigidSourceOrder.AsArray(),
                AdapterGrants = adapterGrants,
                AdapterGrantOrder = adapterGrantOrder.AsArray(),
                PendingGrantRequests = pendingGrantRequests,
                PendingReleaseRequests = pendingReleaseRequests,
                HardEdgePairs = hardEdgePairs,
                GrantIntents = grantIntents,
                ReleaseIntents = releaseIntents,
                HardEdgeCreateIntents = hardEdgeIntents
            };

            job.Schedule().Complete();

            Assert.That(grantIntents.Length, Is.EqualTo(0));
            Assert.That(releaseIntents.Length, Is.EqualTo(0));
            Assert.That(hardEdgeIntents.Length, Is.EqualTo(0));
        }
        finally
        {
            hardEdgeIntents.Dispose();
            releaseIntents.Dispose();
            grantIntents.Dispose();
            hardEdgePairs.Dispose();
            pendingReleaseRequests.Dispose();
            pendingGrantRequests.Dispose();
            adapterGrantOrder.Dispose();
            adapterGrants.Dispose();
            rigidSourceOrder.Dispose();
            rigidSources.Dispose();
            cellCandidates.Dispose();
            candidates.Dispose();
        }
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

    private Entity CreateTaggedEntity(int2 cell, params GameplayTagId[] ownedTags)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        var tags = entityManager.AddBuffer<OwnedGameplayTag>(entity);

        for (int i = 0; i < ownedTags.Length; i++)
        {
            tags.Add(new OwnedGameplayTag { Tag = ownedTags[i], Count = 1 });
        }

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

    private int CountHardEdgeRequestsForPair(Entity a, Entity b)
    {
        using var query = entityManager.CreateEntityQuery(typeof(GraphCreateRequest), typeof(HardEdgeTag));
        using var requests = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < requests.Length; i++)
        {
            var request = entityManager.GetComponentData<GraphCreateRequest>(requests[i]);

            if (IsSamePair(request.A, request.B, a, b))
            {
                count++;
            }
        }

        return count;
    }

    private int CountGrantRequestsForSource(Entity source)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodySourceGrantRequest<RigidBodyScopeTag>));
        using var requests = query.ToEntityArray(Allocator.Temp);
        var count = 0;

        for (int i = 0; i < requests.Length; i++)
        {
            var request = entityManager.GetComponentData<BodySourceGrantRequest<RigidBodyScopeTag>>(requests[i]);

            if (request.Source == source && request.Key.Value == 411001)
            {
                count++;
            }
        }

        return count;
    }

    private void SetTick(TickPipelineFlags flags)
    {
        var tick = entityManager.CreateEntity();
        entityManager.AddComponentData(tick, new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }



    private static bool HasAttribute<T>(string attributeName)
    {
        var attributes = System.Attribute.GetCustomAttributes(typeof(T));

        for (int i = 0; i < attributes.Length; i++)
        {
            if (attributes[i].GetType().Name == attributeName)
            {
                return true;
            }
        }

        return false;
    }
    private static bool IsSamePair(Entity leftA, Entity leftB, Entity rightA, Entity rightB)
    {
        return (leftA == rightA && leftB == rightB)
            || (leftA == rightB && leftB == rightA);
    }
}
