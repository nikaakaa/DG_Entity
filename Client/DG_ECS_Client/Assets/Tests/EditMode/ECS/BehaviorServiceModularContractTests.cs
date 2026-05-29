using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[assembly: RegisterGenericComponentType(typeof(BehaviorResolveScope<BehaviorServiceModularTestScope>))]

public sealed class BehaviorServiceModularContractTests
{
    private const ulong TestRequestTypeValue = 9001;
    private static readonly BehaviorRequestTypeId TestRequestType = new BehaviorRequestTypeId { Value = TestRequestTypeValue };

    private World world;
    private EntityManager entityManager;

    [SetUp]
    public void SetUp()
    {
        world = new World("BehaviorServiceModularContractTests");
        entityManager = world.EntityManager;
    }

    [TearDown]
    public void TearDown()
    {
        world.Dispose();
    }

    [Test]
    public void BehaviorServiceModularContract_RequestDeclarationAddsResolverAndClaimDeclarations()
    {
        var requestGroup = world.CreateSystemManaged<BehaviorRequestDeclarationSystemGroup>();
        requestGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestRequestDeclarationSystem>());
        requestGroup.SortSystems();
        var request = CreateRequest(CreateRequestId(1), target: entityManager.CreateEntity(), priority: 6);
        SetTick(10, TickPipelineFlags.BehaviorVm);

        requestGroup.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(request), Is.True);
        var declaration = entityManager.GetComponentData<BehaviorRequestDeclaration>(request);
        Assert.That(declaration.RequestTypeId.Value, Is.EqualTo(9001));
        Assert.That(declaration.SourceId, Is.EqualTo(1));
        Assert.That(entityManager.HasComponent<BehaviorServiceModularTestResolveStrategy>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorResolveScope<BehaviorServiceModularTestScope>>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorServiceModularTestClaimMapper>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorRequest>(request).Priority, Is.EqualTo(6));
        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorClaimCandidate>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorServiceModularContract_ClaimMappingBuildsCandidatesWithoutChoosingWinnerOrPlan()
    {
        var body = CreateBody();
        var request = CreateRequest(CreateRequestId(11), body, priority: 4);
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.Succeeded,
            IsTerminal = 0
        });
        entityManager.AddComponentData(request, new BehaviorServiceModularTestClaimMapper());
        var claimMappingGroup = world.CreateSystemManaged<BehaviorClaimCandidateBuildSystemGroup>();
        claimMappingGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestClaimMappingSystem>());
        claimMappingGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimCandidateSystem>());
        claimMappingGroup.SortSystems();
        SetTick(11, TickPipelineFlags.BehaviorVm);

        claimMappingGroup.Update();

        Assert.That(entityManager.HasComponent<BehaviorClaimCandidateGenerated>(request), Is.True);
        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.RotationSlot, body), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorClaimArbitrated>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.False);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorServiceModularContract_TestOnlyResolverAndMapperFlowThroughExistingArbitration()
    {
        var body = CreateBody();
        var serviceGroup = CreateServiceGroup();
        var request = CreateRequest(CreateRequestId(2), body, priority: 8);
        SetTick(12, TickPipelineFlags.BehaviorVm);

        serviceGroup.Update();

        Assert.That(entityManager.HasComponent<BehaviorResolveResult>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(entityManager.HasComponent<BehaviorClaimCandidateGenerated>(request), Is.True);
        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.RotationSlot, body), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request), Is.True);
        Assert.That(HasAcceptedIntent(request, BehaviorClaimResourceKind.RotationSlot, body), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
    }

    [Test]
    public void BehaviorServiceModularContract_RuntimeRequestReachesDeclarationResolverClaimAndArbitrationSameTick()
    {
        var body = CreateBody();
        SetSingleton(new BehaviorServiceModularTestDeclarationTarget { Target = body });
        var serviceGroup = CreateServiceGroup();
        var runtime = CreateRuntime(CreateDefinition(new BehaviorStep
        {
            AdvanceMode = BehaviorStepAdvanceMode.WaitRequest,
            RequestTypeId = TestRequestType,
            Priority = 7
        }), runtimeId: 23);
        SetTick(30, TickPipelineFlags.BehaviorVm);

        serviceGroup.Update();

        var request = GetSingleEntity<BehaviorRequest>();
        var behaviorRequest = entityManager.GetComponentData<BehaviorRequest>(request);
        Assert.That(behaviorRequest.Runtime, Is.EqualTo(runtime));
        Assert.That(behaviorRequest.Target, Is.EqualTo(body));
        Assert.That(entityManager.HasComponent<BehaviorRequestDeclaration>(request), Is.True);
        Assert.That(entityManager.GetComponentData<BehaviorResolveResult>(request).Status, Is.EqualTo(BehaviorResolveStatus.Succeeded));
        Assert.That(HasCandidate(request, BehaviorClaimResourceKind.RotationSlot, body), Is.True);
        Assert.That(HasAcceptedIntent(request, BehaviorClaimResourceKind.RotationSlot, body), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));
        Assert.That(entityManager.GetComponentData<BehaviorRuntime>(runtime).State, Is.EqualTo(BehaviorRuntimeState.WaitingForRequest));
    }

    [Test]
    public void BehaviorServiceModularContract_TestOnlyClaimMapperLoserUsesLifecycle()
    {
        var serviceGroup = CreateServiceGroup();
        var body = CreateBody();
        var lowPriority = CreateRequest(CreateRequestId(1), body, priority: 1);
        var highPriority = CreateRequest(CreateRequestId(2), body, priority: 5);
        SetTick(20, TickPipelineFlags.BehaviorVm);

        serviceGroup.Update();

        Assert.That(HasAcceptedIntent(highPriority, BehaviorClaimResourceKind.RotationSlot, body), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(lowPriority), Is.True);
        var terminal = entityManager.GetComponentData<BehaviorRequestTerminal>(lowPriority);
        Assert.That(terminal.ReasonId, Is.EqualTo(BehaviorResultReasons.ArbitrationFailed));
        Assert.That(terminal.Detail.ToString(), Does.StartWith("ResourceKey:"));
        Assert.That(GetSingleBehaviorResult().RequestId.LocalSequence, Is.EqualTo(1));
    }

    [Test]
    public void BehaviorServiceModularContract_ConsequenceModuleEmitsApprovedPlanOnly()
    {
        var body = CreateBody();
        var request = CreateRequest(CreateRequestId(61), body, priority: 3);
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.Succeeded,
            IsTerminal = 0
        });
        entityManager.AddComponentData(request, new BehaviorServiceModularTestConsequencePlanInput());
        var consequenceGroup = world.CreateSystemManaged<BehaviorConsequenceResolveSystemGroup>();
        var inputGroup = world.CreateSystemManaged<BehaviorConsequenceInputSystemGroup>();
        inputGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorConsequenceRequestReadySystem>());
        inputGroup.SortSystems();
        var planBuildGroup = world.CreateSystemManaged<BehaviorConsequencePlanBuildSystemGroup>();
        planBuildGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestConsequencePlanSystem>());
        planBuildGroup.SortSystems();
        consequenceGroup.AddSystemToUpdateList(inputGroup);
        consequenceGroup.AddSystemToUpdateList(planBuildGroup);
        consequenceGroup.SortSystems();
        var arbitration = world.CreateSystemManaged<BehaviorPlanArbitrationSystem>();
        SetTick(61, TickPipelineFlags.BehaviorVm);

        consequenceGroup.Update();

        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorGridDisplacementEffect>(request), Is.True);
        Assert.That(entityManager.HasBuffer<BehaviorPlanConflictKey>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorServiceModularTestConsequenceGenerated>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanGenerated>(request), Is.True);
        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.False);
        Assert.That(Count<GridPosition>(), Is.EqualTo(0));
        Assert.That(Count<TreeChild>(), Is.EqualTo(0));
        Assert.That(Count<GraphEdge>(), Is.EqualTo(0));
        Assert.That(Count<BodyMember>(), Is.EqualTo(0));
        Assert.That(Count<PendingDestroy>(), Is.EqualTo(0));
        Assert.That(Count<DestroyRequest>(), Is.EqualTo(0));
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        arbitration.Update();

        Assert.That(entityManager.GetBuffer<BehaviorConsequencePlan>(request)[0].Status, Is.EqualTo(BehaviorConsequencePlanStatus.Accepted));
        Assert.That(entityManager.HasComponent<BehaviorConsequencePlanArbitrated>(request), Is.True);
    }

    [Test]
    public void BehaviorServiceModularContract_ConsequenceModuleFailureUsesLifecyclePath()
    {
        var body = CreateBody();
        var request = CreateRequest(CreateRequestId(62), body, priority: 3);
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.Succeeded,
            IsTerminal = 0
        });
        entityManager.AddComponentData(request, new BehaviorServiceModularTestConsequenceFailureInput());
        var consequenceGroup = world.CreateSystemManaged<BehaviorConsequenceResolveSystemGroup>();
        var inputGroup = world.CreateSystemManaged<BehaviorConsequenceInputSystemGroup>();
        inputGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorConsequenceRequestReadySystem>());
        inputGroup.SortSystems();
        var ruleGroup = world.CreateSystemManaged<BehaviorConsequenceRuleSystemGroup>();
        ruleGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestConsequenceFailureSystem>());
        ruleGroup.SortSystems();
        consequenceGroup.AddSystemToUpdateList(inputGroup);
        consequenceGroup.AddSystemToUpdateList(ruleGroup);
        consequenceGroup.SortSystems();
        var lifecycle = world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>();
        SetTick(62, TickPipelineFlags.BehaviorVm);

        consequenceGroup.Update();

        Assert.That(entityManager.HasComponent<BehaviorRequestTerminal>(request), Is.True);
        Assert.That(Count<BehaviorResult>(), Is.EqualTo(0));

        lifecycle.Update();

        var result = GetSingleBehaviorResult();
        Assert.That(result.RequestId.LocalSequence, Is.EqualTo(62));
        Assert.That(result.ClassId, Is.EqualTo(BehaviorResultClasses.Failed));
        Assert.That(entityManager.GetComponentData<BehaviorRequestTerminal>(request).ResultEmitted, Is.EqualTo((byte)1));
    }

    [Test]
    public void BehaviorServiceModularContract_ConsequenceContractDoesNotRequireGameplayEffectFacts()
    {
        var body = CreateBody();
        var request = CreateRequest(CreateRequestId(63), body, priority: 3);
        entityManager.AddComponentData(request, new BehaviorResolveResult
        {
            Status = BehaviorResolveStatus.Succeeded,
            IsTerminal = 0
        });
        entityManager.AddComponentData(request, new BehaviorServiceModularTestConsequencePlanInput());
        var consequenceGroup = world.CreateSystemManaged<BehaviorConsequenceResolveSystemGroup>();
        var inputGroup = world.CreateSystemManaged<BehaviorConsequenceInputSystemGroup>();
        inputGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorConsequenceRequestReadySystem>());
        inputGroup.SortSystems();
        var planBuildGroup = world.CreateSystemManaged<BehaviorConsequencePlanBuildSystemGroup>();
        planBuildGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestConsequencePlanSystem>());
        planBuildGroup.SortSystems();
        consequenceGroup.AddSystemToUpdateList(inputGroup);
        consequenceGroup.AddSystemToUpdateList(planBuildGroup);
        consequenceGroup.SortSystems();
        SetTick(63, TickPipelineFlags.BehaviorVm);

        consequenceGroup.Update();

        Assert.That(Count<ActiveGameplayEffect>(), Is.EqualTo(0));
        Assert.That(Count<GameplayEffectRuntimeState>(), Is.EqualTo(0));
        Assert.That(entityManager.HasBuffer<OwnedGameplayTag>(body), Is.False);
        Assert.That(entityManager.HasBuffer<GameplayModifierAggregate>(body), Is.False);
        Assert.That(entityManager.HasBuffer<BehaviorConsequencePlan>(request), Is.True);
    }

    [Test]
    public void BehaviorServiceModularContract_PrimaryStageOrderIsPreserved()
    {
        var serviceGroup = world.CreateSystemManaged<TickServiceSystemGroup>();
        var requestGateGroup = world.CreateSystemManaged<BehaviorRequestGateSystemGroup>();
        var requestGroup = world.CreateSystemManaged<BehaviorRequestDeclarationSystemGroup>();
        var resolverDeclarationGroup = world.CreateSystemManaged<BehaviorResolverDeclarationValidationSystemGroup>();
        var resolverStrategyGroup = world.CreateSystemManaged<BehaviorResolverStrategySystemGroup>();
        var claimGroup = world.CreateSystemManaged<BehaviorClaimCandidateBuildSystemGroup>();
        var consequenceGroup = world.CreateSystemManaged<BehaviorConsequenceResolveSystemGroup>();
        var consequenceRuleGroup = world.CreateSystemManaged<BehaviorConsequenceRuleSystemGroup>();
        var planGroup = world.CreateSystemManaged<BehaviorPlanArbitrationSystemGroup>();
        var commitGroup = world.CreateSystemManaged<BehaviorCommitSystemGroup>();

        requestGateGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularRequestGateStageProbeSystem>());
        requestGateGroup.SortSystems();
        requestGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularRequestDeclarationStageProbeSystem>());
        requestGroup.SortSystems();
        resolverDeclarationGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularResolverDeclarationStageProbeSystem>());
        resolverDeclarationGroup.SortSystems();
        resolverStrategyGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularResolverStrategyStageProbeSystem>());
        resolverStrategyGroup.SortSystems();
        claimGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularClaimCandidateStageProbeSystem>());
        claimGroup.SortSystems();
        consequenceRuleGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularConsequenceStageProbeSystem>());
        consequenceRuleGroup.SortSystems();
        consequenceGroup.AddSystemToUpdateList(consequenceRuleGroup);
        consequenceGroup.SortSystems();
        planGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPlanArbitrationSystem>());
        planGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularPlanArbitrationStageProbeSystem>());
        planGroup.SortSystems();
        commitGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularCommitStageProbeSystem>());
        commitGroup.SortSystems();

        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorProgramRuntimeAdvanceSystem>());
        serviceGroup.AddSystemToUpdateList(requestGateGroup);
        serviceGroup.AddSystemToUpdateList(requestGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>());
        serviceGroup.AddSystemToUpdateList(resolverDeclarationGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPropagationResolverSystem>());
        serviceGroup.AddSystemToUpdateList(resolverStrategyGroup);
        serviceGroup.AddSystemToUpdateList(claimGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimArbitrationSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularClaimArbitrationStageProbeSystem>());
        serviceGroup.AddSystemToUpdateList(consequenceGroup);
        serviceGroup.AddSystemToUpdateList(planGroup);
        serviceGroup.AddSystemToUpdateList(commitGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestResultLifecycleSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularResultLifecycleStageProbeSystem>());
        serviceGroup.SortSystems();
        SetTick(40, TickPipelineFlags.BehaviorVm);
        BehaviorServiceModularTestStageLog.Clear();

        serviceGroup.Update();

        AssertStageBefore(BehaviorServiceModularTestStage.RequestGate, BehaviorServiceModularTestStage.RequestDeclaration);
        AssertStageBefore(BehaviorServiceModularTestStage.RequestDeclaration, BehaviorServiceModularTestStage.ResolverDeclaration);
        AssertStageBefore(BehaviorServiceModularTestStage.ResolverDeclaration, BehaviorServiceModularTestStage.ResolverStrategy);
        AssertStageBefore(BehaviorServiceModularTestStage.ResolverStrategy, BehaviorServiceModularTestStage.ClaimCandidate);
        AssertStageBefore(BehaviorServiceModularTestStage.ClaimCandidate, BehaviorServiceModularTestStage.ClaimArbitration);
        AssertStageBefore(BehaviorServiceModularTestStage.ClaimArbitration, BehaviorServiceModularTestStage.Consequence);
        AssertStageBefore(BehaviorServiceModularTestStage.Consequence, BehaviorServiceModularTestStage.PlanArbitration);
        AssertStageBefore(BehaviorServiceModularTestStage.PlanArbitration, BehaviorServiceModularTestStage.Commit);
        AssertStageBefore(BehaviorServiceModularTestStage.Commit, BehaviorServiceModularTestStage.ResultLifecycle);
    }

    private TickServiceSystemGroup CreateServiceGroup()
    {
        var serviceGroup = world.CreateSystemManaged<TickServiceSystemGroup>();
        var requestGroup = world.CreateSystemManaged<BehaviorRequestDeclarationSystemGroup>();
        var resolverDeclarationGroup = world.CreateSystemManaged<BehaviorResolverDeclarationValidationSystemGroup>();
        var resolverStrategyGroup = world.CreateSystemManaged<BehaviorResolverStrategySystemGroup>();
        var claimMappingGroup = world.CreateSystemManaged<BehaviorClaimCandidateBuildSystemGroup>();

        requestGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestRequestDeclarationSystem>());
        requestGroup.SortSystems();

        resolverDeclarationGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestStrategyDeclarationSystem>());
        resolverDeclarationGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestScopeDeclarationSystem>());
        resolverDeclarationGroup.SortSystems();

        resolverStrategyGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestResolverStrategySystem>());
        resolverStrategyGroup.SortSystems();

        claimMappingGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorServiceModularTestClaimMappingSystem>());
        claimMappingGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorClaimCandidateSystem>());
        claimMappingGroup.SortSystems();

        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorStartRequestSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorControlRequestSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResultResolveSystem>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorProgramRuntimeAdvanceSystem>());
        serviceGroup.AddSystemToUpdateList(requestGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorRequestGateSystemGroup>());
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorResolverDeclarationCountResetSystem>());
        serviceGroup.AddSystemToUpdateList(resolverDeclarationGroup);
        serviceGroup.AddSystemToUpdateList(world.CreateSystemManaged<BehaviorPropagationResolverSystem>());
        serviceGroup.AddSystemToUpdateList(resolverStrategyGroup);
        serviceGroup.AddSystemToUpdateList(claimMappingGroup);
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
        var buffer = entityManager.AddBuffer<BehaviorStep>(definition);

        for (int i = 0; i < steps.Length; i++)
        {
            buffer.Add(steps[i]);
        }

        return definition;
    }

    private Entity CreateRuntime(Entity definition, ulong runtimeId)
    {
        var owner = entityManager.CreateEntity();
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
        entityManager.AddBuffer<BehaviorStackFrame>(runtime);
        return runtime;
    }

    private Entity CreateRequest(
        BehaviorRequestId requestId,
        Entity target,
        int priority)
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
            Priority = priority
        });
        return request;
    }

    private Entity CreateBody()
    {
        var body = entityManager.CreateEntity();
        entityManager.AddComponentData(body, new BodyTag());
        entityManager.AddComponentData(body, new StableEntityId { Value = 123 });
        return body;
    }

    private void SetTick(uint value, TickPipelineFlags flags)
    {
        SetSingleton(new SimulationTick { Value = value });
        SetSingleton(new TickPipelineEvent { Flags = flags, SourceId = 1 });
    }

    private void SetSingleton<T>(T value)
        where T : unmanaged, IComponentData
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

    private bool HasCandidate(Entity request, BehaviorClaimResourceKind kind, Entity resourceEntity)
    {
        if (!entityManager.HasBuffer<BehaviorClaimCandidate>(request))
        {
            return false;
        }

        var candidates = entityManager.GetBuffer<BehaviorClaimCandidate>(request);

        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i].ResourceKind == kind && candidates[i].ResourceEntity == resourceEntity)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasAcceptedIntent(Entity request, BehaviorClaimResourceKind kind, Entity resourceEntity)
    {
        if (!entityManager.HasBuffer<BehaviorAcceptedClaimIntent>(request))
        {
            return false;
        }

        var accepted = entityManager.GetBuffer<BehaviorAcceptedClaimIntent>(request);

        for (int i = 0; i < accepted.Length; i++)
        {
            if (accepted[i].ResourceKind == kind && accepted[i].ResourceEntity == resourceEntity)
            {
                return true;
            }
        }

        return false;
    }

    private BehaviorResult GetSingleBehaviorResult()
    {
        return entityManager.GetComponentData<BehaviorResult>(GetSingleEntity<BehaviorResult>());
    }

    private Entity GetSingleEntity<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        Assert.That(entities.Length, Is.EqualTo(1));
        return entities[0];
    }

    private int Count<T>()
        where T : unmanaged
    {
        using var query = entityManager.CreateEntityQuery(typeof(T));
        using var entities = query.ToEntityArray(Allocator.Temp);
        return entities.Length;
    }

    private static BehaviorRequestId CreateRequestId(uint localSequence)
    {
        return new BehaviorRequestId
        {
            RuntimeId = new BehaviorRuntimeId { Value = 77 },
            LocalSequence = localSequence
        };
    }

    private static void AssertStageBefore(
        BehaviorServiceModularTestStage before,
        BehaviorServiceModularTestStage after)
    {
        var stages = BehaviorServiceModularTestStageLog.Stages;
        Assert.That(stages, Does.Contain(before));
        Assert.That(stages, Does.Contain(after));
        Assert.That(stages.IndexOf(before), Is.LessThan(stages.IndexOf(after)));
    }
}

public enum BehaviorServiceModularTestStage : byte
{
    RequestGate,
    RequestDeclaration,
    ResolverDeclaration,
    ResolverStrategy,
    ClaimCandidate,
    ClaimArbitration,
    Consequence,
    PlanArbitration,
    Commit,
    ResultLifecycle
}

public static class BehaviorServiceModularTestStageLog
{
    public static readonly List<BehaviorServiceModularTestStage> Stages = new List<BehaviorServiceModularTestStage>();

    public static void Clear()
    {
        Stages.Clear();
    }

    public static void Record(BehaviorServiceModularTestStage stage)
    {
        Stages.Add(stage);
    }
}

[UpdateInGroup(typeof(BehaviorRequestGateSystemGroup))]
public partial class BehaviorServiceModularRequestGateStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.RequestGate;
}

[UpdateInGroup(typeof(BehaviorRequestDeclarationSystemGroup))]
public partial class BehaviorServiceModularRequestDeclarationStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.RequestDeclaration;
}

[UpdateInGroup(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class BehaviorServiceModularResolverDeclarationStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.ResolverDeclaration;
}

[UpdateInGroup(typeof(BehaviorResolverStrategySystemGroup))]
public partial class BehaviorServiceModularResolverStrategyStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.ResolverStrategy;
}

[UpdateInGroup(typeof(BehaviorClaimCandidateBuildSystemGroup))]
public partial class BehaviorServiceModularClaimCandidateStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.ClaimCandidate;
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorClaimArbitrationSystem))]
[UpdateBefore(typeof(BehaviorConsequenceResolveSystemGroup))]
public partial class BehaviorServiceModularClaimArbitrationStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.ClaimArbitration;
}

[UpdateInGroup(typeof(BehaviorConsequenceRuleSystemGroup))]
public partial class BehaviorServiceModularConsequenceStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.Consequence;
}

[UpdateInGroup(typeof(BehaviorPlanArbitrationSystemGroup))]
[UpdateAfter(typeof(BehaviorPlanArbitrationSystem))]
public partial class BehaviorServiceModularPlanArbitrationStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.PlanArbitration;
}

[UpdateInGroup(typeof(BehaviorCommitSystemGroup))]
public partial class BehaviorServiceModularCommitStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.Commit;
}

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(BehaviorRequestResultLifecycleSystem))]
public partial class BehaviorServiceModularResultLifecycleStageProbeSystem : BehaviorServiceModularStageProbeSystem
{
    protected override BehaviorServiceModularTestStage Stage => BehaviorServiceModularTestStage.ResultLifecycle;
}

public abstract partial class BehaviorServiceModularStageProbeSystem : SystemBase
{
    protected abstract BehaviorServiceModularTestStage Stage { get; }

    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        BehaviorServiceModularTestStageLog.Record(Stage);
    }
}

public struct BehaviorServiceModularTestResolveStrategy : IComponentData
{
}

public struct BehaviorServiceModularTestScope : IComponentData
{
}

public struct BehaviorServiceModularTestClaimMapper : IComponentData
{
}

public struct BehaviorServiceModularTestDeclarationTarget : IComponentData
{
    public Entity Target;
}

public struct BehaviorServiceModularTestConsequencePlanInput : IComponentData
{
}

public struct BehaviorServiceModularTestConsequenceFailureInput : IComponentData
{
}

public struct BehaviorServiceModularTestConsequenceGenerated : IComponentData
{
    public uint Tick;
}

[UpdateInGroup(typeof(BehaviorRequestDeclarationSystemGroup))]
public partial class BehaviorServiceModularTestRequestDeclarationSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorRequest));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];
            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (request.RequestTypeId.Value != 9001
                || EntityManager.HasComponent<BehaviorRequestDeclaration>(requestEntity))
            {
                continue;
            }

            request.Target = ReadDeclarationTarget(request.Target);
            EntityManager.SetComponentData(requestEntity, request);

            EntityManager.AddComponentData(requestEntity, new BehaviorRequestDeclaration
            {
                RequestTypeId = request.RequestTypeId,
                SourceId = tickEvent.SourceId
            });
            EntityManager.AddComponentData(requestEntity, new BehaviorServiceModularTestResolveStrategy());
            EntityManager.AddComponentData(requestEntity, new BehaviorResolveScope<BehaviorServiceModularTestScope>());
            EntityManager.AddComponentData(requestEntity, new BehaviorServiceModularTestClaimMapper());
        }
    }

    private Entity ReadDeclarationTarget(Entity fallback)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BehaviorServiceModularTestDeclarationTarget));

        if (query.IsEmptyIgnoreFilter)
        {
            return fallback;
        }

        return EntityManager.GetComponentData<BehaviorServiceModularTestDeclarationTarget>(query.GetSingletonEntity()).Target;
    }
}

[UpdateInGroup(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class BehaviorServiceModularTestStrategyDeclarationSystem
    : BehaviorResolveStrategyDeclarationSystem<BehaviorServiceModularTestResolveStrategy>
{
}

[UpdateInGroup(typeof(BehaviorResolverDeclarationValidationSystemGroup))]
public partial class BehaviorServiceModularTestScopeDeclarationSystem
    : BehaviorResolveScopeDeclarationSystem<BehaviorServiceModularTestScope>
{
}

[UpdateInGroup(typeof(BehaviorResolverStrategySystemGroup))]
public partial class BehaviorServiceModularTestResolverStrategySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorServiceModularTestResolveStrategy),
            typeof(BehaviorResolveScope<BehaviorServiceModularTestScope>));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];

            if (EntityManager.HasComponent<BehaviorResolveResult>(requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.Succeeded);

            if (request.Target != Entity.Null)
            {
                BehaviorResolverOutput.AddBody(EntityManager, requestEntity, request.Target);
            }
        }
    }
}

[UpdateInGroup(typeof(BehaviorClaimCandidateBuildSystemGroup))]
[UpdateBefore(typeof(BehaviorClaimCandidateSystem))]
public partial class BehaviorServiceModularTestClaimMappingSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveResult),
            typeof(BehaviorServiceModularTestClaimMapper));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];

            if (EntityManager.HasComponent<BehaviorClaimCandidateGenerated>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
            {
                continue;
            }

            var resolveResult = EntityManager.GetComponentData<BehaviorResolveResult>(requestEntity);

            if (resolveResult.Status != BehaviorResolveStatus.Succeeded)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);

            if (request.Target == Entity.Null)
            {
                continue;
            }

            var candidates = EnsureCandidates(requestEntity);

            if (HasCandidate(candidates, BehaviorClaimResourceKind.RotationSlot, request.Target))
            {
                continue;
            }

            candidates.Add(new BehaviorClaimCandidate
            {
                RequestId = request.RequestId,
                ResourceKind = BehaviorClaimResourceKind.RotationSlot,
                ResourceEntity = request.Target,
                ResourceCell = default,
                Priority = request.Priority,
                CreatedTick = request.CreatedTick,
                StableSortKey = ReadStableSortKey(request.Target, request)
            });
        }
    }

    private DynamicBuffer<BehaviorClaimCandidate> EnsureCandidates(Entity requestEntity)
    {
        if (!EntityManager.HasBuffer<BehaviorClaimCandidate>(requestEntity))
        {
            EntityManager.AddBuffer<BehaviorClaimCandidate>(requestEntity);
        }

        return EntityManager.GetBuffer<BehaviorClaimCandidate>(requestEntity);
    }

    private static bool HasCandidate(
        DynamicBuffer<BehaviorClaimCandidate> candidates,
        BehaviorClaimResourceKind kind,
        Entity entity)
    {
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i].ResourceKind == kind && candidates[i].ResourceEntity == entity)
            {
                return true;
            }
        }

        return false;
    }

    private ulong ReadStableSortKey(Entity entity, BehaviorRequest request)
    {
        if (EntityManager.HasComponent<StableEntityId>(entity))
        {
            return EntityManager.GetComponentData<StableEntityId>(entity).Value;
        }

        return 0;
    }
}

[UpdateInGroup(typeof(BehaviorConsequencePlanBuildSystemGroup))]
public partial class BehaviorServiceModularTestConsequencePlanSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = ReadTick();
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveResult),
            typeof(BehaviorConsequenceReady),
            typeof(BehaviorServiceModularTestConsequencePlanInput));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];

            if (EntityManager.HasComponent<BehaviorServiceModularTestConsequenceGenerated>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
            {
                continue;
            }

            var resolveResult = EntityManager.GetComponentData<BehaviorResolveResult>(requestEntity);

            if (resolveResult.Status != BehaviorResolveStatus.Succeeded)
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            var planId = new BehaviorConsequencePlanId
            {
                RequestId = request.RequestId,
                LocalSequence = 1
            };
            var plans = EntityManager.AddBuffer<BehaviorConsequencePlan>(requestEntity);
            plans.Add(new BehaviorConsequencePlan
            {
                PlanId = planId,
                RequestId = request.RequestId,
                PlanKindId = BehaviorMovementGridPlanStaticIds.GridDisplacementPlan,
                Status = BehaviorConsequencePlanStatus.Proposed,
                Priority = request.Priority,
                CreatedTick = tick,
                StableSortKey = request.RequestId.Value
            });
            var effects = EntityManager.AddBuffer<BehaviorGridDisplacementEffect>(requestEntity);
            effects.Add(new BehaviorGridDisplacementEffect
            {
                PlanId = planId,
                RequestId = request.RequestId,
                Target = request.Target,
                FromCell = default,
                ToCell = default
            });
            var conflictKeys = EntityManager.AddBuffer<BehaviorPlanConflictKey>(requestEntity);
            conflictKeys.Add(new BehaviorPlanConflictKey
            {
                PlanId = planId,
                RequestId = request.RequestId,
                KeyKindId = BehaviorMovementGridPlanStaticIds.MoveTargetKey,
                FactKindId = BehaviorMovementGridPlanStaticIds.GridPositionFact,
                EffectKindId = BehaviorMovementGridPlanStaticIds.MoveTargetEffect,
                TargetEntity = request.Target,
                TargetCell = default
            });
            EntityManager.AddComponentData(requestEntity, new BehaviorConsequencePlanGenerated { Tick = tick });
            EntityManager.AddComponentData(requestEntity, new BehaviorServiceModularTestConsequenceGenerated { Tick = tick });
        }
    }

    private uint ReadTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}

[UpdateInGroup(typeof(BehaviorConsequenceRuleSystemGroup))]
public partial class BehaviorServiceModularTestConsequenceFailureSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = ReadTick();
        using var query = EntityManager.CreateEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveResult),
            typeof(BehaviorConsequenceReady),
            typeof(BehaviorServiceModularTestConsequenceFailureInput));
        using var requests = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requests.Length; i++)
        {
            var requestEntity = requests[i];

            if (EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity))
            {
                continue;
            }

            var resolveResult = EntityManager.GetComponentData<BehaviorResolveResult>(requestEntity);

            if (resolveResult.Status != BehaviorResolveStatus.Succeeded)
            {
                continue;
            }

            EntityManager.AddComponentData(requestEntity, new BehaviorRequestTerminal
            {
                ResultClassId = BehaviorResultClasses.Failed,
                ReasonId = BehaviorResultReasons.ConsequenceFailed,
                Detail = new FixedString64Bytes("TestConsequenceFailed"),
                ResultEmitted = 0,
                TerminalTick = tick
            });
        }
    }

    private uint ReadTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }
}

