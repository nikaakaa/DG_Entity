using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyMemberOwnerIndexSystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
        RequireForUpdate<BodyMemberOwnerIndexDirtyTag<TScope>>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        ClearIndex();
        RebuildIndex();
        ClearDirtyTags();
    }

    private void ClearIndex()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BodyMemberOwner<TScope>));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var entity = entities[i];

            if (EntityManager.HasComponent<BodyMemberOwner<TScope>>(entity))
            {
                EntityManager.RemoveComponent<BodyMemberOwner<TScope>>(entity);
            }
        }
    }

    private void RebuildIndex()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        using var bodies = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];

            if (!EntityLifecycle.CanUse(EntityManager, body))
            {
                continue;
            }

            var members = EntityManager.GetBuffer<BodyMember>(body);
            using var memberEntities = members.ToNativeArray(Allocator.Temp);

            for (int j = 0; j < memberEntities.Length; j++)
            {
                SetOwner(memberEntities[j].Member, body);
            }
        }
    }

    private void SetOwner(Entity member, Entity body)
    {
        if (!EntityLifecycle.CanUse(EntityManager, member))
        {
            return;
        }

        if (!EntityManager.HasComponent<BodyMemberOwner<TScope>>(member))
        {
            EntityManager.AddComponentData(member, new BodyMemberOwner<TScope>
            {
                Body = body,
                IsAmbiguous = 0
            });
            return;
        }

        var owner = EntityManager.GetComponentData<BodyMemberOwner<TScope>>(member);

        if (owner.Body == body)
        {
            return;
        }

        owner.IsAmbiguous = 1;
        EntityManager.SetComponentData(member, owner);
    }

    private void ClearDirtyTags()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(BodyMemberOwnerIndexDirtyTag<TScope>));
        using var dirtyTags = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirtyTags.Length; i++)
        {
            EntityManager.DestroyEntity(dirtyTags[i]);
        }
    }
}
