using Unity.Entities;

public struct BehaviorResolveWithTargetScopedBody : IComponentData
{
}

public struct BehaviorResolveWithIncidentEdgeScopedBody : IComponentData
{
}

public struct BehaviorResolveScope<TScope> : IComponentData
    where TScope : unmanaged, IComponentData
{
}

public struct BehaviorResolveEdgeFilter<TEdgeTag> : IComponentData
    where TEdgeTag : unmanaged, IComponentData
{
}

public struct BehaviorResolveStrategyDeclarationCount : IComponentData
{
    public byte Value;
}

public struct BehaviorResolveScopeDeclarationCount : IComponentData
{
    public byte Value;
}

public struct BehaviorResolveEdgeFilterDeclarationCount : IComponentData
{
    public byte Value;
}

public struct BehaviorResolveRequiresEdgeFilter : IComponentData
{
}

public enum BehaviorResolveStatus : byte
{
    Unresolved = 0,
    Succeeded = 1,
    MissingTarget = 2,
    MissingScopeBody = 3,
    NoCandidate = 4,
    MissingStrategy = 5,
    AmbiguousStrategy = 6,
    MissingScope = 7,
    AmbiguousScope = 8,
    AmbiguousScopeBody = 9,
    AmbiguousEdgeFilter = 10
}

public struct BehaviorResolveResult : IComponentData
{
    public BehaviorResolveStatus Status;
    public byte IsTerminal;
}

public struct BehaviorResolvedBody : IBufferElementData
{
    public Entity Body;
}

public struct BehaviorResolvedMember : IBufferElementData
{
    public Entity Body;
    public Entity Member;
}

public struct BehaviorResolvedEdge : IBufferElementData
{
    public Entity Edge;
    public Entity OriginMember;
    public Entity CandidateMember;
    public Entity CandidateBody;
}
