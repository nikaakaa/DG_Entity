using Unity.Entities;
using Unity.Mathematics;

public enum SubjectDisplacementFailureKind
{
    None = 0,
    MissingSubject = 1,
    MissingGridPosition = 2,
    BlockedByExternalGridBlocker = 3
}

public struct SubjectDisplacementRequest : IComponentData
{
    public Entity Subject;
    public int2 Delta;
}

public struct SubjectDisplacementResult : IComponentData
{
    public Entity Subject;
    public bool Succeeded;
    public SubjectDisplacementFailureKind FailureKind;
}
