using Unity.Collections;
using Unity.Entities;

public abstract partial class ScopedBodyMemberOwnerIndexSystem<TScope> : SystemBase
    where TScope : unmanaged, IComponentData
{
    private EntityQuery tickQuery;
    private EntityQuery ownerQuery;
    private EntityQuery bodyQuery;
    private EntityQuery dirtyQuery;
    private EntityQuery affectedSetQuery;

    protected override void OnCreate()
    {
        tickQuery = GetEntityQuery(typeof(TickPipelineEvent));
        ownerQuery = GetEntityQuery(typeof(BodyMemberOwner<TScope>));
        bodyQuery = GetEntityQuery(typeof(BodyTag<TScope>), typeof(BodyMember));
        dirtyQuery = GetEntityQuery(typeof(BodyMemberOwnerIndexDirtyTag<TScope>));
        affectedSetQuery = GetEntityQuery(
            typeof(BodyMemberOwnerAffectedBody<TScope>),
            typeof(BodyMemberOwnerAffectedMember<TScope>));
        RequireForUpdate(tickQuery);
        RequireForUpdate(dirtyQuery);
    }

    protected override void OnUpdate()
    {
        var tickEvent = tickQuery.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & (TickPipelineFlags.ActiveGameplay | TickPipelineFlags.Cleanup)) == 0)
        {
            return;
        }

        if (BodyMemberOwnerAffectedSet.HasAny<TScope>(EntityManager, affectedSetQuery))
        {
            PatchAffectedIndex();
            BodyMemberOwnerAffectedSet.Clear<TScope>(EntityManager, affectedSetQuery);
        }
        else
        {
            ClearIndex();
            RebuildIndex();
        }

        ClearDirtyTags();
    }

    private void PatchAffectedIndex()
    {
        using var affectedSets = affectedSetQuery.ToEntityArray(Allocator.Temp);
        var affectedMembers = new NativeList<Entity>(Allocator.Temp);
        var affectedBodies = new NativeList<Entity>(Allocator.Temp);

        for (int i = 0; i < affectedSets.Length; i++)
        {
            var affectedSet = affectedSets[i];

            if (EntityManager.HasBuffer<BodyMemberOwnerAffectedMember<TScope>>(affectedSet))
            {
                var members = EntityManager.GetBuffer<BodyMemberOwnerAffectedMember<TScope>>(affectedSet);

                for (int j = 0; j < members.Length; j++)
                {
                    affectedMembers.Add(members[j].Member);
                }
            }

            if (EntityManager.HasBuffer<BodyMemberOwnerAffectedBody<TScope>>(affectedSet))
            {
                var bodies = EntityManager.GetBuffer<BodyMemberOwnerAffectedBody<TScope>>(affectedSet);

                for (int j = 0; j < bodies.Length; j++)
                {
                    affectedBodies.Add(bodies[j].Body);
                }
            }
        }

        for (int i = 0; i < affectedMembers.Length; i++)
        {
            RemoveOwner(affectedMembers[i]);
        }

        for (int i = 0; i < affectedBodies.Length; i++)
        {
            SetBodyMembersOwner(affectedBodies[i]);
        }

        affectedBodies.Dispose();
        affectedMembers.Dispose();
    }

    private void ClearIndex()
    {
        using var entities = ownerQuery.ToEntityArray(Allocator.Temp);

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
        using var bodies = bodyQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < bodies.Length; i++)
        {
            var body = bodies[i];

            SetBodyMembersOwner(body);
        }
    }

    private void SetBodyMembersOwner(Entity body)
    {
        if (!EntityLifecycle.CanUse(EntityManager, body)
            || !EntityManager.HasComponent<BodyTag<TScope>>(body)
            || !EntityManager.HasBuffer<BodyMember>(body))
        {
            return;
        }

        var members = EntityManager.GetBuffer<BodyMember>(body);
        using var memberEntities = members.ToNativeArray(Allocator.Temp);

        for (int i = 0; i < memberEntities.Length; i++)
        {
            SetOwner(memberEntities[i].Member, body);
        }
    }

    private void RemoveOwner(Entity member)
    {
        if (member != Entity.Null
            && EntityManager.Exists(member)
            && EntityManager.HasComponent<BodyMemberOwner<TScope>>(member))
        {
            EntityManager.RemoveComponent<BodyMemberOwner<TScope>>(member);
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
        using var dirtyTags = dirtyQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < dirtyTags.Length; i++)
        {
            EntityManager.DestroyEntity(dirtyTags[i]);
        }
    }
}
