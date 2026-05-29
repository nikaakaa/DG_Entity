using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public sealed class BehaviorTagPolicyTests
{
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = 701 };
    private static readonly BehaviorTagId BlockTag = new BehaviorTagId { Value = 11 };
    private static readonly BehaviorTagId InterruptTag = new BehaviorTagId { Value = 12 };
    private static readonly BehaviorTagId GrantedTag = new BehaviorTagId { Value = 13 };
    private static readonly BehaviorTagId RemovedTag = new BehaviorTagId { Value = 14 };
    private ulong nextDefinitionId = 910000;

    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorTagPolicyTests");
        entityManager = world.EntityManager;
        nextDefinitionId = 910000;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorTagPolicy_VocabularyBuffersStaySeparate()
    {
        var definition = CreateDefinition();
        AddPolicy(definition);
        AddTag(entityManager.AddBuffer<BehaviorGrantedTag>(definition), GrantedTag);
        AddTag(entityManager.AddBuffer<BehaviorBlockedByTag>(definition), BlockTag);
        AddTag(entityManager.AddBuffer<BehaviorInterruptByTag>(definition), InterruptTag);
        AddTag(entityManager.AddBuffer<BehaviorRemovedTag>(definition), RemovedTag);

        Assert.That(entityManager.GetBuffer<BehaviorGrantedTag>(definition)[0].Tag.Value, Is.EqualTo(GrantedTag.Value));
        Assert.That(entityManager.GetBuffer<BehaviorBlockedByTag>(definition)[0].Tag.Value, Is.EqualTo(BlockTag.Value));
        Assert.That(entityManager.GetBuffer<BehaviorInterruptByTag>(definition)[0].Tag.Value, Is.EqualTo(InterruptTag.Value));
        Assert.That(entityManager.GetBuffer<BehaviorRemovedTag>(definition)[0].Tag.Value, Is.EqualTo(RemovedTag.Value));
    }

    [Test]
    public void BehaviorTagPolicy_DefinitionPolicyCopiesToRuntimeAndRequest()
    {
        var startSystem = world.CreateSystemManaged<BehaviorStartRequestSystem>();
        var advanceSystem = world.CreateSystemManaged<BehaviorProgramRuntimeAdvanceSystem>();
        var owner = entityManager.CreateEntity();
        var definition = CreateDefinition(new BehaviorStep
        {
            AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
            RequestTypeId = TestRequestType
        });
        AddPolicy(definition);
        AddTag(entityManager.AddBuffer<BehaviorGrantedTag>(definition), GrantedTag);
        AddTag(entityManager.AddBuffer<BehaviorBlockedByTag>(definition), BlockTag);
        AddTag(entityManager.AddBuffer<BehaviorInterruptByTag>(definition), InterruptTag);
        AddTag(entityManager.AddBuffer<BehaviorRemovedTag>(definition), RemovedTag);
        CreateStartRequest(owner, definition, 81);
        SetTick(1, TickPipelineFlags.BehaviorVm);

        startSystem.Update();
        var runtime = FindRuntime(81);
        advanceSystem.Update();
        var request = GetSingleEntity<BehaviorRequest>();

        AssertPolicySource(runtime, definition);
        AssertPolicySource(request, definition);
        Assert.That(entityManager.GetBuffer<BehaviorGrantedTag>(request)[0].Tag.Value, Is.EqualTo(GrantedTag.Value));
        Assert.That(entityManager.GetBuffer<BehaviorBlockedByTag>(request)[0].Tag.Value, Is.EqualTo(BlockTag.Value));
        Assert.That(entityManager.GetBuffer<BehaviorInterruptByTag>(request)[0].Tag.Value, Is.EqualTo(InterruptTag.Value));
        Assert.That(entityManager.GetBuffer<BehaviorRemovedTag>(request)[0].Tag.Value, Is.EqualTo(RemovedTag.Value));
    }

    [Test]
    public void BehaviorTagPolicy_BlockedTagMarksRequestTerminalBeforeResolver()
    {
        var serviceGroup = CreateServiceGroup(includeRuntime: true);
        var owner = entityManager.CreateEntity();
        AddObservedTag(owner, BlockTag);
        var definition = CreateDefinition(new BehaviorStep
        {
            AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
            RequestTypeId = TestRequestType
        });
        AddPolicy(definition);
        AddTag(entityManager.AddBuffer<BehaviorBlockedByTag>(definition), BlockTag);
        var runtime = CreateRuntime(owner, definition, 82);
        SetTick(2, TickPipelineFlags.BehaviorVm);

        serviceGroup.Update();

        var request = GetSingleEntity<BehaviorRequest>();
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(request);
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
        Assert.That(terminal.ResultClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.TagBlocked));
        Assert.That(terminal.Detail.ToString(), Is.EqualTo("TagBlocked:11"));
        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(request), Is.False);
    }

    [Test]
    public void BehaviorTagPolicy_BlockedRequestUsesRequestResultLifecycle()
    {
        var serviceGroup = CreateServiceGroup(includeRuntime: true);
        var owner = entityManager.CreateEntity();
        AddObservedTag(owner, BlockTag);
        var definition = CreateDefinition(new BehaviorStep
        {
            AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
            RequestTypeId = TestRequestType
        });
        AddPolicy(definition);
        AddTag(entityManager.AddBuffer<BehaviorBlockedByTag>(definition), BlockTag);
        CreateRuntime(owner, definition, 83);
        SetTick(3, TickPipelineFlags.BehaviorVm);

        serviceGroup.Update();

        var result = entityManager.GetComponentData<BehaviorResult>(GetSingleEntity<BehaviorResult>());
        Assert.That(result.ClassId, Is.EqualTo(BehaviorResultClasses.Blocked));
        Assert.That(result.Reason.ToString(), Is.EqualTo("TagBlocked:11"));
        Assert.That(result.ReadyTick, Is.EqualTo(4));
    }

    [Test]
    public void BehaviorTagPolicy_InterruptTagDrivesControlRequest()
    {
        var interruptSystem = world.CreateSystemManaged<BehaviorRuntimeInterruptPolicySystem>();
        var controlSystem = world.CreateSystemManaged<BehaviorControlRequestSystem>();
        var owner = entityManager.CreateEntity();
        AddObservedTag(owner, InterruptTag);
        var runtime = CreateRuntime(owner, CreateDefinition(), 84);
        AddPolicy(runtime);
        AddTag(entityManager.AddBuffer<BehaviorInterruptByTag>(runtime), InterruptTag);
        SetTick(4, TickPipelineFlags.BehaviorVm);

        interruptSystem.Update();
        Assert.That(Count<BehaviorControlRequest>(), Is.EqualTo(1));

        controlSystem.Update();

        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.Interrupted));
        Assert.That(Count<BehaviorControlRequest>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorTagPolicy_RemovedTagIsRecordedOnly()
    {
        var request = CreateRequest(CreateRequestId(1));
        AddPolicy(request, BehaviorTagPolicySourceKind.RequestOverride, request);
        AddTag(entityManager.AddBuffer<BehaviorRemovedTag>(request), RemovedTag);
        SetTick(5, TickPipelineFlags.BehaviorVm);

        world.CreateSystemManaged<BehaviorRequestTagGateSystem>().Update();

        Assert.That(entityManager.HasBuffer<BehaviorRemovedTag>(request), Is.True);
        Assert.That(entityManager.GetBuffer<BehaviorRemovedTag>(request)[0].Tag.Value, Is.EqualTo(RemovedTag.Value));
        Assert.That(Count<BehaviorRequestTerminal>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorTagPolicyObservedTag>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorTagPolicy_GrantedTagDoesNotWriteAuthoritativeFacts()
    {
        var request = CreateRequest(CreateRequestId(2));
        AddPolicy(request, BehaviorTagPolicySourceKind.RequestOverride, request);
        AddTag(entityManager.AddBuffer<BehaviorGrantedTag>(request), GrantedTag);
        SetTick(6, TickPipelineFlags.BehaviorVm);

        world.CreateSystemManaged<BehaviorRequestTagGateSystem>().Update();

        Assert.That(entityManager.HasBuffer<BehaviorGrantedTag>(request), Is.True);
        Assert.That(Count<BehaviorTagPolicyObservedTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorRequestTerminal>(), Is.EqualTo(0));
        AssertNoWorldFactsWritten();
    }

    [Test]
    public void BehaviorTagPolicy_DoesNotWriteWorldFactsDirectly()
    {
        var target = entityManager.CreateEntity();
        var parent = entityManager.CreateEntity();
        var edge = entityManager.CreateEntity();
        var gridPosition = new int2(2, 9);
        entityManager.AddComponentData(target, new GridPosition { Value = gridPosition });
        entityManager.AddComponentData(target, new TreeChild { Parent = parent, NextSibling = Entity.Null });
        entityManager.AddComponentData(edge, new GraphEdge { A = target, B = parent });
        var body = entityManager.CreateEntity();
        entityManager.AddBuffer<BodyMember>(body).Add(new BodyMember { Member = target });
        var bodyMemberCount = Count<BodyMember>();
        AddObservedTag(target, BlockTag);
        var request = CreateRequest(CreateRequestId(3), target);
        AddPolicy(request, BehaviorTagPolicySourceKind.RequestOverride, request);
        AddTag(entityManager.AddBuffer<BehaviorBlockedByTag>(request), BlockTag);
        SetTick(7, TickPipelineFlags.BehaviorVm | TickPipelineFlags.Cleanup);

        world.CreateSystemManaged<BehaviorRequestTagGateSystem>().Update();

        Assert.That(entityManager.GetComponentData<GridPosition>(target).Value, Is.EqualTo(gridPosition));
        Assert.That(entityManager.GetComponentData<TreeChild>(target).Parent, Is.EqualTo(parent));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).A, Is.EqualTo(target));
        Assert.That(entityManager.GetComponentData<GraphEdge>(edge).B, Is.EqualTo(parent));
        Assert.That(Count<BodyMember>(), Is.EqualTo(bodyMemberCount));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorConsequencePlanGenerated>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorCommitApplied>(), Is.EqualTo(0));
    }

    private TickServiceSystemGroup CreateServiceGroup(bool includeRuntime)
    {
        var serviceGroup = world.CreateSystemManaged<TickServiceSystemGroup>();
        var policyGroup = world.CreateSystemManaged<BehaviorRequestGateSystemGroup>();
        policyGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestTagGateSystem>());
        policyGroup.SortSystems();

        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorStartRequestSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRuntimeInterruptPolicySystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorControlRequestSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResultResolveSystem>());

        if (includeRuntime)
        {
            serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorProgramRuntimeAdvanceSystem>());
        }

        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestDeclarationSystemGroup>());
        serviceGroup.AddSystemToUpdateList(policyGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationValidationSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPropagationResolverSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverStrategySystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimCandidateBuildSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimArbitrationSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestResultRetirementSystem>());
        serviceGroup.SortSystems();
        return serviceGroup;
    }

    private Entity CreateDefinition(params BehaviorStep[] steps)
    {
        var definition = entityManager.CreateEntity();
        entityManager.AddComponentData(definition, new BehaviorDefinition { RuntimeMaxStepsPerTick = 16 });
        entityManager.AddComponentData(definition, new BehaviorDefinitionId { Value = nextDefinitionId++ });
        var buffer = entityManager.AddBuffer<BehaviorStep>(definition);

        for (int i = 0; i < steps.Length; i++)
        {
            buffer.Add(steps[i]);
        }

        return definition;
    }

    private Entity CreateRuntime(Entity owner, Entity definition, ulong runtimeId)
    {
        var runtime = entityManager.CreateEntity();
        entityManager.AddComponentData(runtime, new BehaviorRuntime
        {
            Owner = owner,
            Anchor = owner,
            State = BehaviorRuntimeState.Running
        });
        entityManager.AddComponentData(runtime, new BehaviorRuntimeId { Value = runtimeId });
        entityManager.AddComponentData(runtime, new BehaviorDefinitionRef { Definition = definition });
        entityManager.AddComponentData(runtime, new BehaviorRequestSequence { Next = 0 });
        entityManager.AddBuffer<BehaviorStackFrame>(runtime).Add(new BehaviorStackFrame
        {
            Program = definition,
            StepIndex = 0,
            ReturnStepIndex = -1,
            LocalBase = 0
        });
        BehaviorTagPolicyCopy.CopyDefinitionPolicy(entityManager, definition, runtime);
        return runtime;
    }

    private void CreateStartRequest(Entity owner, Entity definition, ulong runtimeId)
    {
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorStartRequest
        {
            Owner = owner,
            Anchor = owner,
            RuntimeId = new BehaviorRuntimeId { Value = runtimeId },
            DefinitionId = entityManager.GetComponentData<BehaviorDefinitionId>(definition)
        });
    }

    private Entity CreateRequest(BehaviorRequestId requestId, Entity target = default)
    {
        var runtime = entityManager.CreateEntity();
        var request = entityManager.CreateEntity();
        entityManager.AddComponentData(request, new BehaviorRequest
        {
            RequestId = requestId,
            Runtime = runtime,
            Owner = Entity.Null,
            Anchor = Entity.Null,
            Actor = Entity.Null,
            Target = target,
            RequestTypeId = TestRequestType,
            CreatedTick = 1,
            Priority = 0
        });
        return request;
    }

    private void AddPolicy(
        Entity entity,
        BehaviorTagPolicySourceKind source = BehaviorTagPolicySourceKind.DefinitionDefault,
        Entity sourceEntity = default)
    {
        entityManager.AddComponentData(entity, new BehaviorTagPolicy
        {
            Source = source,
            SourceEntity = sourceEntity == Entity.Null ? entity : sourceEntity
        });
    }

    private void AddObservedTag(Entity entity, BehaviorTagId tag)
    {
        var tags = entityManager.HasBuffer<BehaviorTagPolicyObservedTag>(entity)
            ? entityManager.GetBuffer<BehaviorTagPolicyObservedTag>(entity)
            : entityManager.AddBuffer<BehaviorTagPolicyObservedTag>(entity);
        tags.Add(new BehaviorTagPolicyObservedTag { Tag = tag });
    }

    private static void AddTag(DynamicBuffer<BehaviorGrantedTag> tags, BehaviorTagId tag)
    {
        tags.Add(new BehaviorGrantedTag { Tag = tag });
    }

    private static void AddTag(DynamicBuffer<BehaviorBlockedByTag> tags, BehaviorTagId tag)
    {
        tags.Add(new BehaviorBlockedByTag { Tag = tag });
    }

    private static void AddTag(DynamicBuffer<BehaviorInterruptByTag> tags, BehaviorTagId tag)
    {
        tags.Add(new BehaviorInterruptByTag { Tag = tag });
    }

    private static void AddTag(DynamicBuffer<BehaviorRemovedTag> tags, BehaviorTagId tag)
    {
        tags.Add(new BehaviorRemovedTag { Tag = tag });
    }

    private void AssertPolicySource(Entity entity, Entity definition)
    {
        var policy = entityManager.GetComponentData<BehaviorTagPolicy>(entity);
        Assert.That(policy.Source, Is.EqualTo(BehaviorTagPolicySourceKind.DefinitionDefault));
        Assert.That(policy.SourceEntity, Is.EqualTo(definition));
    }

    private void AssertNoWorldFactsWritten()
    {
        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<TransientEventTag>(), Is.EqualTo(0));
    }

    private Entity FindRuntime(ulong runtimeId)
    {
        using var query = entityManager.CreateEntityQuery(typeof(BehaviorRuntimeId));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            if (entityManager.GetComponentData<BehaviorRuntimeId>(entities[i]).Value == runtimeId)
            {
                return entities[i];
            }
        }

        Assert.Fail($"Runtime {runtimeId} was not created.");
        return Entity.Null;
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
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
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

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 91 },
            LocalSequence = localSequence
        };
    }
}
