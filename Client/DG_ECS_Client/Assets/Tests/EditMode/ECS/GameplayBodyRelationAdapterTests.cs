using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class GameplayBodyRelationAdapterTests
{
    private World world;
    private EntityManager entityManager;
    private GameplayEffectApplySystem applySystem;
    private GameplayEffectLifecycleSystem lifecycleSystem;
    private GameplayEffectViewRebuildSystem viewSystem;
    private GameplayRigidBodyRelationAdapterSystem rigidAdapterSystem;
    private GameplayHealthBodyRelationAdapterSystem healthAdapterSystem;
    private RigidBodySourceGrantRequestSystem rigidGrantRequestSystem;
    private HealthBodySourceGrantRequestSystem healthGrantRequestSystem;
    private RigidBodySourceGrantResolutionSystem rigidGrantResolutionSystem;
    private HealthBodySourceGrantResolutionSystem healthGrantResolutionSystem;
    private RigidBodySourceCommandSystem rigidSourceCommandSystem;
    private HealthBodySourceCommandSystem healthSourceCommandSystem;
    private GraphLifecycleSystem graphLifecycleSystem;
    private GraphIncidentIndexBuildSystem graphIncidentIndexSystem;
    private RigidBodySourceDirtySystem rigidSourceDirtySystem;
    private RigidBodyGraphDirtySystem rigidGraphDirtySystem;
    private RigidBodyLifecycleSystem rigidLifecycleSystem;
    private HealthBodySourceDirtySystem healthSourceDirtySystem;
    private HealthBodyGraphDirtySystem healthGraphDirtySystem;
    private HealthBodyLifecycleSystem healthLifecycleSystem;

    [SetUp]
    public void SetUp()
    {
        world = new World("GameplayBodyRelationAdapterTests");
        entityManager = world.EntityManager;
        applySystem = world.CreateSystemManaged<GameplayEffectApplySystem>();
        lifecycleSystem = world.CreateSystemManaged<GameplayEffectLifecycleSystem>();
        viewSystem = world.CreateSystemManaged<GameplayEffectViewRebuildSystem>();
        rigidAdapterSystem = world.CreateSystemManaged<GameplayRigidBodyRelationAdapterSystem>();
        healthAdapterSystem = world.CreateSystemManaged<GameplayHealthBodyRelationAdapterSystem>();
        rigidGrantRequestSystem = world.CreateSystemManaged<RigidBodySourceGrantRequestSystem>();
        healthGrantRequestSystem = world.CreateSystemManaged<HealthBodySourceGrantRequestSystem>();
        rigidGrantResolutionSystem = world.CreateSystemManaged<RigidBodySourceGrantResolutionSystem>();
        healthGrantResolutionSystem = world.CreateSystemManaged<HealthBodySourceGrantResolutionSystem>();
        rigidSourceCommandSystem = world.CreateSystemManaged<RigidBodySourceCommandSystem>();
        healthSourceCommandSystem = world.CreateSystemManaged<HealthBodySourceCommandSystem>();
        graphLifecycleSystem = world.CreateSystemManaged<GraphLifecycleSystem>();
        graphIncidentIndexSystem = world.CreateSystemManaged<GraphIncidentIndexBuildSystem>();
        rigidSourceDirtySystem = world.CreateSystemManaged<RigidBodySourceDirtySystem>();
        rigidGraphDirtySystem = world.CreateSystemManaged<RigidBodyGraphDirtySystem>();
        rigidLifecycleSystem = world.CreateSystemManaged<RigidBodyLifecycleSystem>();
        healthSourceDirtySystem = world.CreateSystemManaged<HealthBodySourceDirtySystem>();
        healthGraphDirtySystem = world.CreateSystemManaged<HealthBodyGraphDirtySystem>();
        healthLifecycleSystem = world.CreateSystemManaged<HealthBodyLifecycleSystem>();
        GameplayEffectStaticSpecRegistry.Clear();
        RigidBodyRelationEffectSpecRegistration.Register();
        HealthBodyRelationEffectSpecRegistration.Register();
    }

    [TearDown]
    public void TearDown()
    {
        GameplayEffectStaticSpecRegistry.Clear();
        world.Dispose();
    }

    [Test]
    public void RigidBodySourceGameplayTagMaterializesRigidBody()
    {
        var target = CreateGridEntity(new int2(0, 0));
        CreateApplyRequest(RigidBodyRelationEffectSpecIds.BodySourceRigid, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunGeAndRelation();

        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(target), Is.True);
        var body = GetSingleEntity<BodyTag<RigidBodyScopeTag>>();
        Assert.That(BodyContains(body, target), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<HealthBodyScopeTag>>(target), Is.False);
    }

    [Test]
    public void HealthBodySourceGameplayTagMaterializesHealthBodyOnly()
    {
        var target = CreateGridEntity(new int2(0, 0));
        CreateApplyRequest(HealthBodyRelationEffectSpecIds.BodySourceHealth, target);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        RunGeAndRelation();

        Assert.That(entityManager.HasComponent<BodySourceTag<HealthBodyScopeTag>>(target), Is.True);
        var body = GetSingleEntity<BodyTag<HealthBodyScopeTag>>();
        Assert.That(BodyContains(body, target), Is.True);
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(target), Is.False);
    }

    [Test]
    public void AdapterDoesNotDirectlyWriteAuthorityFacts()
    {
        var target = CreateGridEntity(new int2(0, 0));
        AddOwnedTag(target, RigidBodyRelationTagIds.BodySourceRigid);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        rigidAdapterSystem.Update();

        Assert.That(Count<BodySourceGrantRequest<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BodySourceTag<RigidBodyScopeTag>>(target), Is.False);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(CountBodyMemberBuffers(), Is.EqualTo(0));
        Assert.That(Count<GridPosition>(), Is.EqualTo(1));
    }

    [Test]
    public void HardEdgeMergesOnlyRigidBodyAndHealthEdgeMergesOnlyHealthBody()
    {
        var a = CreateGridEntity(new int2(0, 0));
        var b = CreateGridEntity(new int2(1, 0));
        entityManager.AddComponentData(a, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(b, new BodySourceTag<RigidBodyScopeTag>());
        entityManager.AddComponentData(a, new BodySourceTag<HealthBodyScopeTag>());
        entityManager.AddComponentData(b, new BodySourceTag<HealthBodyScopeTag>());
        var hard = entityManager.CreateEntity();
        entityManager.AddComponentData(hard, new GraphEdge { A = a, B = b });
        entityManager.AddComponentData(hard, new HardEdgeTag());
        AddIncident(a, hard);
        AddIncident(b, hard);
        MarkDirty<RigidBodyScopeTag>();
        MarkDirty<HealthBodyScopeTag>();
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        rigidGraphDirtySystem.Update();
        rigidSourceDirtySystem.Update();
        rigidLifecycleSystem.Update();
        healthGraphDirtySystem.Update();
        healthSourceDirtySystem.Update();
        healthLifecycleSystem.Update();

        Assert.That(Count<BodyTag<RigidBodyScopeTag>>(), Is.EqualTo(1));
        Assert.That(Count<BodyTag<HealthBodyScopeTag>>(), Is.EqualTo(2));

        var health = entityManager.CreateEntity();
        entityManager.AddComponentData(health, new GraphEdge { A = a, B = b });
        entityManager.AddComponentData(health, new HealthEdgeTag());
        AddIncident(a, health);
        AddIncident(b, health);
        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new BodyDirtyTag<HealthBodyScopeTag>());

        healthLifecycleSystem.Update();

        Assert.That(Count<BodyTag<HealthBodyScopeTag>>(), Is.EqualTo(1));
    }

    [Test]
    public void RigidPortAndSourceTagsComposeRigidBodyInOneRelationRun()
    {
        var a = CreateGridEntity(new int2(0, 0));
        var b = CreateGridEntity(new int2(1, 0));
        AddOwnedTag(a, RigidBodyRelationTagIds.BodySourceRigid);
        AddOwnedTag(a, RigidBodyRelationTagIds.PortRight);
        AddOwnedTag(b, RigidBodyRelationTagIds.BodySourceRigid);
        AddOwnedTag(b, RigidBodyRelationTagIds.PortLeft);
        SetTick(10, TickPipelineFlags.ActiveGameplay);

        rigidAdapterSystem.Update();
        rigidGrantRequestSystem.Update();
        rigidGrantResolutionSystem.Update();
        rigidSourceCommandSystem.Update();
        rigidGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        graphIncidentIndexSystem.Update();
        rigidSourceDirtySystem.Update();
        rigidLifecycleSystem.Update();

        var body = GetSingleEntity<BodyTag<RigidBodyScopeTag>>();
        Assert.That(BodyContains(body, a), Is.True);
        Assert.That(BodyContains(body, b), Is.True);
        Assert.That(Count<GraphEdge>(), Is.EqualTo(1));
    }

    private void RunGeAndRelation()
    {
        applySystem.Update();
        lifecycleSystem.Update();
        viewSystem.Update();
        rigidAdapterSystem.Update();
        healthAdapterSystem.Update();
        rigidGrantRequestSystem.Update();
        healthGrantRequestSystem.Update();
        rigidGrantResolutionSystem.Update();
        healthGrantResolutionSystem.Update();
        rigidSourceCommandSystem.Update();
        healthSourceCommandSystem.Update();
        rigidGraphDirtySystem.Update();
        healthGraphDirtySystem.Update();
        graphLifecycleSystem.Update();
        graphIncidentIndexSystem.Update();
        rigidSourceDirtySystem.Update();
        rigidLifecycleSystem.Update();
        healthSourceDirtySystem.Update();
        healthLifecycleSystem.Update();
    }

    private Entity CreateGridEntity(int2 cell)
    {
        var entity = entityManager.CreateEntity();
        entityManager.AddComponentData(entity, new GridPosition { Value = cell });
        entityManager.AddComponentData(entity, new GridPresenceTag());
        entityManager.AddComponentData(entity, new GridBlockerTag());
        entityManager.AddComponentData(entity, new StableEntityId { Value = (ulong)(100 + entity.Index) });
        return entity;
    }

    private void CreateApplyRequest(GameplayEffectSpecId specId, Entity target)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new GameplayEffectApplyRequest
        {
            SpecId = specId,
            Target = target
        });
    }

    private void AddOwnedTag(Entity target, GameplayTagId tag)
    {
        var tags = entityManager.HasBuffer<OwnedGameplayTag>(target)
            ? entityManager.GetBuffer<OwnedGameplayTag>(target)
            : entityManager.AddBuffer<OwnedGameplayTag>(target);
        tags.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
    }

    private void AddIncident(Entity endpoint, Entity edge)
    {
        var incidents = entityManager.HasBuffer<GraphIncidentEdge>(endpoint)
            ? entityManager.GetBuffer<GraphIncidentEdge>(endpoint)
            : entityManager.AddBuffer<GraphIncidentEdge>(endpoint);

        incidents.Add(new GraphIncidentEdge { Edge = edge });
    }

    private void MarkDirty<TScope>()
        where TScope : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(BodyDirtyTag<TScope>));

        if (!query.IsEmptyIgnoreFilter)
        {
            return;
        }

        var dirty = entityManager.CreateEntity();
        entityManager.AddComponentData(dirty, new BodyDirtyTag<TScope>());
    }

    private bool BodyContains(Entity body, Entity member)
    {
        if (!entityManager.HasBuffer<BodyMember>(body))
        {
            return false;
        }

        var members = entityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < members.Length; i++)
        {
            if (members[i].Member == member)
            {
                return true;
            }
        }

        return false;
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

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetSingleton<T>(T value) where T : unmanaged, IComponentData
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));

        if (query.IsEmptyIgnoreFilter)
        {
            var entity = entityManager.CreateEntity();
            entityManager.AddComponentData(entity, value);
            return;
        }

        entityManager.SetComponentData(query.GetSingletonEntity(), value);
    }
}
