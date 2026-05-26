using Unity.Collections;
using Unity.Entities;

public abstract partial class IncidentEdgeScopedBodyResolverSystem<TScope, TEdgeTag> : SystemBase
    where TScope : unmanaged, IComponentData
    where TEdgeTag : unmanaged, IComponentData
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
            typeof(BehaviorResolveWithIncidentEdgeScopedBody),
            typeof(BehaviorResolveScope<TScope>),
            typeof(BehaviorResolveEdgeFilter<TEdgeTag>));
        using var requestEntities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            var requestEntity = requestEntities[i];

            if (EntityManager.HasComponent<BehaviorResolveResult>(requestEntity)
                || EntityManager.HasComponent<BehaviorRequestTerminal>(requestEntity)
                || !BehaviorRequestStageFilter.IsReadyForStage(EntityManager, requestEntity))
            {
                continue;
            }

            var request = EntityManager.GetComponentData<BehaviorRequest>(requestEntity);
            ResolveRequest(requestEntity, request);
        }
    }

    private void ResolveRequest(Entity requestEntity, BehaviorRequest request)
    {
        BehaviorResolverOutput.EnsureOutputBuffers(EntityManager, requestEntity);
        var origin = request.Target == Entity.Null ? request.Actor : request.Target;

        if (!EntityLifecycle.CanUse(EntityManager, origin))
        {
            BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.MissingTarget);
            return;
        }

        var originBodyLookup = BehaviorResolverBodyLookup.FindScopedBody<TScope>(EntityManager, origin);

        if (originBodyLookup.IsAmbiguous != 0)
        {
            BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.AmbiguousScopeBody);
            return;
        }

        if (originBodyLookup.Body == Entity.Null || !EntityManager.HasBuffer<BodyMember>(originBodyLookup.Body))
        {
            BehaviorResolverOutput.SetResolveResult(EntityManager, requestEntity, BehaviorResolveStatus.MissingScopeBody);
            return;
        }

        var originMembers = EntityManager.GetBuffer<BodyMember>(originBodyLookup.Body);

        for (int i = 0; i < originMembers.Length; i++)
        {
            var originMember = originMembers[i].Member;

            if (!EntityLifecycle.CanUse(EntityManager, originMember)
                || !EntityManager.HasBuffer<GraphIncidentEdge>(originMember))
            {
                continue;
            }

            ResolveIncidentEdgesFromMember(requestEntity, originMember);
        }

        var bodies = EntityManager.HasBuffer<BehaviorResolvedBody>(requestEntity)
            ? EntityManager.GetBuffer<BehaviorResolvedBody>(requestEntity).Length
            : 0;

        BehaviorResolverOutput.SetResolveResult(
            EntityManager,
            requestEntity,
            bodies > 0 ? BehaviorResolveStatus.Succeeded : BehaviorResolveStatus.NoCandidate);
    }

    private void ResolveIncidentEdgesFromMember(Entity requestEntity, Entity originMember)
    {
        var incidents = EntityManager.GetBuffer<GraphIncidentEdge>(originMember);

        for (int i = 0; i < incidents.Length; i++)
        {
            var edge = incidents[i].Edge;

            if (!BehaviorResolverEdgeFilter.IsSelectedGraphEdge<TEdgeTag>(EntityManager, edge, out var graphEdge))
            {
                continue;
            }

            if (!TryGetOtherEndpoint(graphEdge, originMember, out var candidateMember)
                || !EntityLifecycle.CanUse(EntityManager, candidateMember))
            {
                continue;
            }

            var candidateBodyLookup = BehaviorResolverBodyLookup.FindScopedBody<TScope>(EntityManager, candidateMember);

            if (candidateBodyLookup.IsAmbiguous != 0 || candidateBodyLookup.Body == Entity.Null)
            {
                continue;
            }

            BehaviorResolverOutput.AddBody(EntityManager, requestEntity, candidateBodyLookup.Body);
            BehaviorResolverOutput.AddMembers(EntityManager, requestEntity, candidateBodyLookup.Body);
            BehaviorResolverOutput.AddEdge(EntityManager, requestEntity, edge, originMember, candidateMember, candidateBodyLookup.Body);
        }
    }

    private static bool TryGetOtherEndpoint(GraphEdge edge, Entity origin, out Entity other)
    {
        if (edge.A == origin)
        {
            other = edge.B;
            return true;
        }

        if (edge.B == origin)
        {
            other = edge.A;
            return true;
        }

        other = Entity.Null;
        return false;
    }
}
