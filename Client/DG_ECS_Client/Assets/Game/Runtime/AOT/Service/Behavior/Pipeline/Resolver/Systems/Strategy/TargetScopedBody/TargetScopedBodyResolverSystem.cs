using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

public abstract partial class TargetScopedBodyResolverSystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
{
    private EntityQuery tickQuery;
    private EntityQuery requestQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        requestQuery = GetEntityQuery(
            typeof(BehaviorRequest),
            typeof(BehaviorResolveWithTargetScopedBody),
            typeof(BehaviorResolveScope<TScope>));
        RequireForUpdate(tickQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var requestEntities = requestQuery.ToEntityArray(Allocator.Temp);
        var requests = new NativeList<TargetScopedBodyResolverRequestSnapshot>(requestEntities.Length, Allocator.TempJob);
        var members = new NativeList<TargetScopedBodyResolverMemberSnapshot>(Allocator.TempJob);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            CollectRequest(requestEntities[i], requests, members);
        }

        if (requests.Length == 0)
        {
            members.Dispose();
            requests.Dispose();
            requestEntities.Dispose();
            return;
        }

        var results = new NativeArray<TargetScopedBodyResolverJobResult>(requests.Length, Allocator.TempJob);
        var resolvedMembers = new NativeList<TargetScopedBodyResolverResolvedMemberRecord>(members.Length, Allocator.TempJob);
        var job = new TargetScopedBodyResolverJob
        {
            Requests = requests.AsArray(),
            Members = members.AsArray(),
            Results = results,
            ResolvedMembers = resolvedMembers
        };

        job.Schedule().Complete();

        ApplyResults(results, resolvedMembers);

        resolvedMembers.Dispose();
        results.Dispose();
        members.Dispose();
        requests.Dispose();
        requestEntities.Dispose();
    }

    private void CollectRequest(
        Entity requestEntity,
        NativeList<TargetScopedBodyResolverRequestSnapshot> requests,
        NativeList<TargetScopedBodyResolverMemberSnapshot> members)
    {
        if (EntityManager.HasComponent<BehaviorResolveResult>(requestEntity)
            || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
            || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
        {
            return;
        }

        var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
        var targetAvailable = EntityLifecycle.CanUse(EntityManager, request.Target) ? (byte)1 : (byte)0;
        var body = Entity.Null;
        var isAmbiguous = (byte)0;
        var memberStart = members.Length;

        if (targetAvailable != 0
            && EntityManager.HasComponent<BodyMemberOwner<TScope>>(request.Target))
        {
            var owner = EntityManager.GetComponentData<BodyMemberOwner<TScope>>(request.Target);
            body = owner.Body;
            isAmbiguous = owner.IsAmbiguous;

            if (isAmbiguous == 0
                && body != Entity.Null
                && EntityManager.HasBuffer<BodyMember>(body))
            {
                CollectMembers(body, members);
            }
        }

        requests.Add(new TargetScopedBodyResolverRequestSnapshot
        {
            RequestEntity = requestEntity,
            Target = request.Target,
            TargetAvailable = targetAvailable,
            Body = body,
            IsAmbiguous = isAmbiguous,
            MemberStart = memberStart,
            MemberCount = members.Length - memberStart
        });
    }

    private void CollectMembers(
        Entity body,
        NativeList<TargetScopedBodyResolverMemberSnapshot> members)
    {
        var bodyMembers = EntityManager.GetBuffer<BodyMember>(body);

        for (int i = 0; i < bodyMembers.Length; i++)
        {
            var member = bodyMembers[i].Member;
            members.Add(new TargetScopedBodyResolverMemberSnapshot
            {
                Body = body,
                Member = member,
                MemberAvailable = EntityLifecycle.CanUse(EntityManager, member) ? (byte)1 : (byte)0
            });
        }
    }

    private void ApplyResults(
        NativeArray<TargetScopedBodyResolverJobResult> results,
        NativeList<TargetScopedBodyResolverResolvedMemberRecord> resolvedMembers)
    {
        for (int i = 0; i < results.Length; i++)
        {
            var result = results[i];

            if (result.Status == BehaviorResolveStatus.Succeeded)
            {
                BehaviorResolverOutput.AddBody(EntityManager, result.RequestEntity, result.Body);

                for (int j = 0; j < result.MemberCount; j++)
                {
                    var member = resolvedMembers[result.MemberStart + j];
                    BehaviorResolverOutput.AddMember(EntityManager, result.RequestEntity, member.Body, member.Member);
                }
            }

            BehaviorResolverOutput.SetResolveResult(EntityManager, result.RequestEntity, result.Status);
        }
    }
}

public struct TargetScopedBodyResolverRequestSnapshot
{
    public Entity RequestEntity;
    public Entity Target;
    public byte TargetAvailable;
    public Entity Body;
    public byte IsAmbiguous;
    public int MemberStart;
    public int MemberCount;
}

public struct TargetScopedBodyResolverMemberSnapshot
{
    public Entity Body;
    public Entity Member;
    public byte MemberAvailable;
}

public struct TargetScopedBodyResolverResolvedMemberRecord
{
    public Entity Body;
    public Entity Member;
}

public struct TargetScopedBodyResolverJobResult
{
    public Entity RequestEntity;
    public BehaviorResolveStatus Status;
    public Entity Body;
    public int MemberStart;
    public int MemberCount;
}

[BurstCompile]
public struct TargetScopedBodyResolverJob : IJob
{
    [ReadOnly] public NativeArray<TargetScopedBodyResolverRequestSnapshot> Requests;
    [ReadOnly] public NativeArray<TargetScopedBodyResolverMemberSnapshot> Members;
    public NativeArray<TargetScopedBodyResolverJobResult> Results;
    public NativeList<TargetScopedBodyResolverResolvedMemberRecord> ResolvedMembers;

    public void Execute()
    {
        for (int i = 0; i < Requests.Length; i++)
        {
            var request = Requests[i];
            var result = new TargetScopedBodyResolverJobResult
            {
                RequestEntity = request.RequestEntity,
                Status = ResolveStatus(request),
                Body = request.Body
            };

            if (result.Status == BehaviorResolveStatus.Succeeded)
            {
                result.MemberStart = ResolvedMembers.Length;

                for (int j = 0; j < request.MemberCount; j++)
                {
                    var member = Members[request.MemberStart + j];

                    if (member.MemberAvailable == 0)
                    {
                        continue;
                    }

                    ResolvedMembers.Add(new TargetScopedBodyResolverResolvedMemberRecord
                    {
                        Body = member.Body,
                        Member = member.Member
                    });
                }

                result.MemberCount = ResolvedMembers.Length - result.MemberStart;
            }

            Results[i] = result;
        }
    }

    private static BehaviorResolveStatus ResolveStatus(TargetScopedBodyResolverRequestSnapshot request)
    {
        if (request.TargetAvailable == 0)
        {
            return BehaviorResolveStatus.MissingTarget;
        }

        if (request.IsAmbiguous != 0)
        {
            return BehaviorResolveStatus.AmbiguousScopeBody;
        }

        if (request.Body == Entity.Null)
        {
            return BehaviorResolveStatus.MissingScopeBody;
        }

        return BehaviorResolveStatus.Succeeded;
    }
}
