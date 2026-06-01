using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(TickEndSystemGroup))]
[UpdateBefore(typeof(EventCleanupSystem))]
public partial class PresentationBodyAnimationSystem : SystemBase
{
    private const string LogPrefix = "[DEBUG-body-animation]";
    private static readonly bool EnableVerboseLogs = true;

    protected override void OnUpdate()
    {
        if (!SystemAPI.TryGetSingleton<PresentationBodyAnimationTimingConfig>(out var config))
        {
            return;
        }

        var tick = ReadSimulationTick();
        Log("update tick=" + tick + " deltaTime=" + SystemAPI.Time.DeltaTime);
        ConsumePendingCues(config, tick);
        SampleActiveAnimations(tick);
        CleanupCompletedAnimations();
    }

    private void ConsumePendingCues(PresentationBodyAnimationTimingConfig config, uint tick)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationBodyMotionCue), typeof(PresentationBodyMotionMember));
        using var cueEntities = query.ToEntityArray(Allocator.Temp);
        Log("consume scan tick=" + tick + " cues=" + cueEntities.Length);

        for (var i = 0; i < cueEntities.Length; i++)
        {
            var cueEntity = cueEntities[i];

            if (EntityManager.HasComponent<PresentationBodyMotionCueConsumed>(cueEntity))
            {
                Log("consume skip cue=" + FormatEntity(cueEntity) + " reason=already-consumed");
                continue;
            }

            var members = EntityManager.GetBuffer<PresentationBodyMotionMember>(cueEntity);
            var cue = EntityManager.GetComponentData<PresentationBodyMotionCue>(cueEntity);
            Log("consume cue=" + FormatEntity(cueEntity)
                + " kind=" + cue.MotionKind
                + " sourceRequest=" + FormatEntity(cue.SourceRequest)
                + " direction=" + FormatInt2(cue.Direction)
                + " members=" + members.Length
                + " fromOrigin=" + FormatInt2(cue.FromOrigin)
                + " toOrigin=" + FormatInt2(cue.ToOrigin)
                + " startTick=" + cue.StartTick
                + " endTick=" + cue.EndTick);

            if (members.Length == 0 || !TryCreateAnimationRoot(cueEntity, members, config, tick, out var root))
            {
                Log("consume cue failed cue=" + FormatEntity(cueEntity)
                    + " reason=" + (members.Length == 0 ? "no-members" : "resolve-members-failed"));
                EntityManager.AddComponentData(cueEntity, new PresentationBodyMotionCueConsumed
                {
                    AnimationRoot = Entity.Null,
                    Tick = tick
                });
                continue;
            }

            EntityManager.AddComponentData(cueEntity, new PresentationBodyMotionCueConsumed
            {
                AnimationRoot = root,
                Tick = tick
            });
            Log("consume cue success cue=" + FormatEntity(cueEntity)
                + " root=" + FormatEntity(root));
        }
    }

    private bool TryCreateAnimationRoot(
        Entity cueEntity,
        DynamicBuffer<PresentationBodyMotionMember> cueMembers,
        PresentationBodyAnimationTimingConfig config,
        uint tick,
        out Entity root)
    {
        root = Entity.Null;
        var cue = EntityManager.GetComponentData<PresentationBodyMotionCue>(cueEntity);

        if (!TryResolveMembers(cue, cueMembers, out var resolvedMembers, out var fromOrigin, out var toOrigin))
        {
            return false;
        }

        root = EntityManager.CreateEntity();
        EntityManager.AddComponentData(root, new PresentationBodyAnimationRoot
        {
            Cue = cueEntity,
            SourceBody = cue.SourceBody,
            SourceRequest = cue.SourceRequest,
            SourceRequestId = cue.SourceRequestId,
            PlanId = cue.PlanId,
            MotionKind = cue.MotionKind,
            Direction = cue.Direction,
            FromOrigin = fromOrigin,
            ToOrigin = cue.MotionKind == PresentationBodyMotionKind.Rebound ? fromOrigin : toOrigin,
            DurationSeconds = cue.MotionKind == PresentationBodyMotionKind.Rebound
                ? PresentationBodyMotionSampler.CalculateReboundDurationSeconds(config)
                : PresentationBodyMotionSampler.CalculateDurationSeconds(cue.StartTick, cue.EndTick, config.SecondsPerTick),
            ElapsedSeconds = 0f,
            StartTick = cue.StartTick,
            EndTick = cue.EndTick,
            EasingKind = RuntimeEasingKind.Sine,
            EasingMode = RuntimeEasingMode.InOut
        });
        EntityManager.AddComponentData(root, LocalTransform.FromPosition(fromOrigin));
        SetWorldTransform(root, fromOrigin);
        var rootMembers = EntityManager.AddBuffer<PresentationBodyAnimationMember>(root);

        for (var i = 0; i < resolvedMembers.Length; i++)
        {
            rootMembers.Add(resolvedMembers[i]);
        }

        var rootMemberCount = rootMembers.Length;

        for (var i = 0; i < resolvedMembers.Length; i++)
        {
            SetOwnership(root, resolvedMembers[i]);
        }

        Log("root created root=" + FormatEntity(root)
            + " cue=" + FormatEntity(cueEntity)
            + " kind=" + cue.MotionKind
            + " direction=" + FormatInt2(cue.Direction)
            + " members=" + rootMemberCount
            + " fromOrigin=" + FormatFloat3(fromOrigin)
            + " toOrigin=" + FormatFloat3(cue.MotionKind == PresentationBodyMotionKind.Rebound ? fromOrigin : toOrigin)
            + " duration=" + EntityManager.GetComponentData<PresentationBodyAnimationRoot>(root).DurationSeconds);

        resolvedMembers.Dispose();
        return true;
    }

    private bool TryResolveMembers(
        PresentationBodyMotionCue cue,
        DynamicBuffer<PresentationBodyMotionMember> cueMembers,
        out NativeList<PresentationBodyAnimationMember> resolvedMembers,
        out float3 fromOrigin,
        out float3 toOrigin)
    {
        resolvedMembers = new NativeList<PresentationBodyAnimationMember>(Allocator.Temp);
        fromOrigin = GridToWorld(cue.FromOrigin);
        toOrigin = GridToWorld(cue.ToOrigin);

        for (var i = 0; i < cueMembers.Length; i++)
        {
            var cueMember = cueMembers[i];
            var presentation = cueMember.PresentationEntity;

            if (presentation == Entity.Null)
            {
                presentation = FindPresentation(cueMember.SourceEntity);
            }

            if (!EntityLifecycle.CanUse(EntityManager, cueMember.SourceEntity)
                || !EntityLifecycle.CanUse(EntityManager, presentation)
                || !EntityManager.HasComponent<LocalTransform>(presentation)
                || EntityManager.HasComponent<PresentationBodyAnimationOwnership>(presentation))
            {
                Log("resolve member failed source=" + FormatEntity(cueMember.SourceEntity)
                    + " presentation=" + FormatEntity(presentation)
                    + " from=" + FormatInt2(cueMember.FromCell)
                    + " to=" + FormatInt2(cueMember.ToCell)
                    + " sourceUsable=" + (EntityLifecycle.CanUse(EntityManager, cueMember.SourceEntity) ? 1 : 0)
                    + " presentationUsable=" + (EntityLifecycle.CanUse(EntityManager, presentation) ? 1 : 0)
                    + " hasTransform=" + (EntityLifecycle.CanUse(EntityManager, presentation) && EntityManager.HasComponent<LocalTransform>(presentation) ? 1 : 0)
                    + " owned=" + (EntityLifecycle.CanUse(EntityManager, presentation) && EntityManager.HasComponent<PresentationBodyAnimationOwnership>(presentation) ? 1 : 0));
                resolvedMembers.Dispose();
                resolvedMembers = default;
                return false;
            }

            var originalPosition = EntityManager.GetComponentData<LocalTransform>(presentation).Position;
            var finalPosition = cue.MotionKind == PresentationBodyMotionKind.Rebound
                ? originalPosition
                : GridToWorld(cueMember.ToCell);

            resolvedMembers.Add(new PresentationBodyAnimationMember
            {
                SourceEntity = cueMember.SourceEntity,
                PresentationEntity = presentation,
                FromCell = cueMember.FromCell,
                ToCell = cueMember.ToCell,
                LocalOffset = GridToWorld(cueMember.FromCell) - fromOrigin,
                OriginalPosition = originalPosition,
                FinalPosition = finalPosition
            });
            Log("resolve member source=" + FormatEntity(cueMember.SourceEntity)
                + " presentation=" + FormatEntity(presentation)
                + " from=" + FormatInt2(cueMember.FromCell)
                + " to=" + FormatInt2(cueMember.ToCell)
                + " localOffset=" + FormatFloat3(GridToWorld(cueMember.FromCell) - fromOrigin)
                + " original=" + FormatFloat3(originalPosition)
                + " final=" + FormatFloat3(finalPosition));
        }

        return resolvedMembers.Length > 0;
    }

    private void SampleActiveAnimations(uint tick)
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationBodyAnimationRoot), typeof(PresentationBodyAnimationMember));
        using var rootEntities = query.ToEntityArray(Allocator.Temp);
        var deltaTime = math.max(0f, SystemAPI.Time.DeltaTime);
        Log("sample scan tick=" + tick + " roots=" + rootEntities.Length + " deltaTime=" + deltaTime);

        for (var i = 0; i < rootEntities.Length; i++)
        {
            var rootEntity = rootEntities[i];

            if (EntityManager.HasComponent<PresentationBodyAnimationCompleted>(rootEntity))
            {
                continue;
            }

            var root = EntityManager.GetComponentData<PresentationBodyAnimationRoot>(rootEntity);
            root.ElapsedSeconds = math.min(root.DurationSeconds, root.ElapsedSeconds + deltaTime);
            EntityManager.SetComponentData(rootEntity, root);

            var progress = root.DurationSeconds <= 0f ? 1f : root.ElapsedSeconds / root.DurationSeconds;
            var pose = PresentationBodyMotionSampler.Sample(
                root.MotionKind,
                root.FromOrigin,
                root.ToOrigin,
                new float2(root.Direction.x, root.Direction.y),
                progress,
                root.EasingKind,
                root.EasingMode,
                ReadReboundDistance());

            SetLocalAndWorldTransform(rootEntity, pose.Position);
            UpdateMemberWorldTransforms(rootEntity, pose.Position);
            var memberCount = EntityManager.GetBuffer<PresentationBodyAnimationMember>(rootEntity).Length;
            Log("sample root=" + FormatEntity(rootEntity)
                + " kind=" + root.MotionKind
                + " direction=" + FormatInt2(root.Direction)
                + " progress=" + progress
                + " position=" + FormatFloat3(pose.Position)
                + " members=" + memberCount);

            if (progress >= 1f)
            {
                CompleteAnimation(rootEntity, tick);
            }
        }
    }

    private void CompleteAnimation(Entity rootEntity, uint tick)
    {
        var root = EntityManager.GetComponentData<PresentationBodyAnimationRoot>(rootEntity);
        var memberBuffer = EntityManager.GetBuffer<PresentationBodyAnimationMember>(rootEntity);
        var members = new NativeList<PresentationBodyAnimationMember>(Allocator.Temp);
        Log("complete root=" + FormatEntity(rootEntity)
            + " kind=" + root.MotionKind
            + " direction=" + FormatInt2(root.Direction)
            + " members=" + memberBuffer.Length
            + " tick=" + tick);

        for (var i = 0; i < memberBuffer.Length; i++)
        {
            members.Add(memberBuffer[i]);
        }

        for (var i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (!EntityLifecycle.CanUse(EntityManager, member.PresentationEntity))
            {
                continue;
            }

            if (EntityManager.HasComponent<LocalTransform>(member.PresentationEntity))
            {
                SetLocalAndWorldTransform(member.PresentationEntity, member.FinalPosition);
            }

            if (EntityManager.HasComponent<PresentationBodyAnimationOwnership>(member.PresentationEntity))
            {
                var ownership = EntityManager.GetComponentData<PresentationBodyAnimationOwnership>(member.PresentationEntity);
                EntityManager.RemoveComponent<PresentationBodyAnimationOwnership>(member.PresentationEntity);

                if (ownership.HadParent != 0)
                {
                    EntityManager.SetComponentData(member.PresentationEntity, new Parent { Value = ownership.PreviousParent });
                }
                else if (EntityManager.HasComponent<Parent>(member.PresentationEntity))
                {
                    EntityManager.RemoveComponent<Parent>(member.PresentationEntity);
                }
            }
        }

        EntityManager.AddComponentData(rootEntity, new PresentationBodyAnimationCompleted { Tick = tick });
        SetLocalAndWorldTransform(rootEntity, root.MotionKind == PresentationBodyMotionKind.Rebound ? root.FromOrigin : root.ToOrigin);
        members.Dispose();
    }

    private void CleanupCompletedAnimations()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(PresentationBodyAnimationCompleted));
        using var roots = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < roots.Length; i++)
        {
            Log("cleanup completed root=" + FormatEntity(roots[i]));
            EntityManager.DestroyEntity(roots[i]);
        }
    }

    private void SetOwnership(Entity root, PresentationBodyAnimationMember member)
    {
        var hadParent = EntityManager.HasComponent<Parent>(member.PresentationEntity);
        var previousParent = hadParent
            ? EntityManager.GetComponentData<Parent>(member.PresentationEntity).Value
            : Entity.Null;

        EntityManager.AddComponentData(member.PresentationEntity, new PresentationBodyAnimationOwnership
        {
            Root = root,
            LocalOffset = member.LocalOffset,
            OriginalPosition = member.OriginalPosition,
            FinalPosition = member.FinalPosition,
            PreviousParent = previousParent,
            HadParent = hadParent ? (byte)1 : (byte)0
        });
        EntityManager.SetComponentData(member.PresentationEntity, LocalTransform.FromPosition(member.LocalOffset));
        SetWorldTransform(member.PresentationEntity, EntityManager.GetComponentData<LocalTransform>(root).Position + member.LocalOffset);

        if (hadParent)
        {
            EntityManager.SetComponentData(member.PresentationEntity, new Parent { Value = root });
        }
        else
        {
            EntityManager.AddComponentData(member.PresentationEntity, new Parent { Value = root });
        }
    }

    private Entity FindPresentation(Entity source)
    {
        using var query = EntityManager.CreateEntityQuery(
            ComponentType.ReadOnly<PresentationSource>(),
            ComponentType.ReadOnly<PresentationNodeState>());
        using var presentations = query.ToEntityArray(Allocator.Temp);

        for (var i = 0; i < presentations.Length; i++)
        {
            var presentation = presentations[i];

            if (EntityManager.GetComponentData<PresentationSource>(presentation).Source == source)
            {
                return presentation;
            }
        }

        return Entity.Null;
    }

    private float ReadReboundDistance()
    {
        return SystemAPI.TryGetSingleton<PresentationBodyAnimationTimingConfig>(out var config)
            ? config.ReboundDistanceCells
            : 0f;
    }

    private void UpdateMemberWorldTransforms(Entity rootEntity, float3 rootPosition)
    {
        var members = EntityManager.GetBuffer<PresentationBodyAnimationMember>(rootEntity);

        for (var i = 0; i < members.Length; i++)
        {
            var member = members[i];

            if (!EntityLifecycle.CanUse(EntityManager, member.PresentationEntity))
            {
                continue;
            }

            SetWorldTransform(member.PresentationEntity, rootPosition + member.LocalOffset);
        }
    }

    private void SetLocalAndWorldTransform(Entity entity, float3 position)
    {
        EntityManager.SetComponentData(entity, LocalTransform.FromPosition(position));
        SetWorldTransform(entity, position);
    }

    private void SetWorldTransform(Entity entity, float3 position)
    {
        var world = new LocalToWorld { Value = float4x4.TRS(position, quaternion.identity, new float3(1f, 1f, 1f)) };

        if (EntityManager.HasComponent<LocalToWorld>(entity))
        {
            EntityManager.SetComponentData(entity, world);
            return;
        }

        EntityManager.AddComponentData(entity, world);
    }

    private uint ReadSimulationTick()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(SimulationTick));

        if (query.IsEmptyIgnoreFilter)
        {
            return 0;
        }

        return EntityManager.GetComponentData<SimulationTick>(query.GetSingletonEntity()).Value;
    }

    private static float3 GridToWorld(int2 cell)
    {
        return new float3(cell.x, 0f, cell.y);
    }

    private static string FormatEntity(Entity entity)
    {
        return entity == Entity.Null ? "Entity.Null" : entity.Index + ":" + entity.Version;
    }

    private static string FormatInt2(int2 value)
    {
        return "(" + value.x + "," + value.y + ")";
    }

    private static string FormatFloat3(float3 value)
    {
        return "(" + value.x + "," + value.y + "," + value.z + ")";
    }

    private static void Log(string message)
    {
        if (EnableVerboseLogs)
        {
            Debug.Log(LogPrefix + " " + message);
        }
    }
}
