using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(GameplayEffectSystemGroup))]
public partial class GameplayEffectApplySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<SimulationTick>();
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            GameplayPortDiagnostics.Log("ApplySystem skip: flags=" + tickEvent.Flags + " (no ActiveGameplay)");
            return;
        }

        var tick = SystemAPI.GetSingleton<SimulationTick>().Value;
        var query = EntityManager.CreateEntityQuery(typeof(GameplayEffectApplyRequest));
        var requestEntities = query.ToEntityArray(Allocator.Temp);
        GameplayPortDiagnostics.Log("ApplySystem run: tick=" + tick + " requests=" + requestEntities.Length);
        SortApplyRequests(requestEntities);

        for (int i = 0; i < requestEntities.Length; i++)
        {
            ConsumeRequest(requestEntities[i], tick);
        }

        requestEntities.Dispose();
    }

    private void ConsumeRequest(Entity requestEntity, uint tick)
    {
        var request = EntityManager.GetComponentData<GameplayEffectApplyRequest>(requestEntity);
        var hasSpec = GameplayEffectStaticSpecRegistry.TryGet(request.SpecId, out var spec);
        var targetUsable = EntityLifecycle.CanUse(EntityManager, request.Target);
        GameplayPortDiagnostics.Log("ApplySystem consume: request=" + GameplayPortDiagnostics.Format(requestEntity)
            + " spec=" + GameplayPortDiagnostics.Format(request.SpecId)
            + " target=" + GameplayPortDiagnostics.Format(request.Target)
            + " hasSpec=" + hasSpec
            + " targetUsable=" + targetUsable);

        if (hasSpec && targetUsable)
        {
            CreateActiveEffect(request, spec, tick);
            MarkTargetDirty(request.Target);
            GameplayPortDiagnostics.Log("ApplySystem applied: request=" + GameplayPortDiagnostics.Format(requestEntity)
                + " target=" + GameplayPortDiagnostics.Format(request.Target)
                + " grantedTags=" + (spec.GrantedTags == null ? 0 : spec.GrantedTags.Length));
        }

        EntityManager.DestroyEntity(requestEntity);
    }

    private void CreateActiveEffect(GameplayEffectApplyRequest request, GameplayEffectSpec spec, uint tick)
    {
        var activeEntity = EntityManager.CreateEntity();
        var activeEffectId = NextActiveEffectId();
        EntityManager.AddComponentData(activeEntity, new ActiveGameplayEffect
        {
            ActiveEffectId = activeEffectId,
            SpecId = spec.Id,
            Source = request.Source,
            Instigator = request.Instigator,
            Target = request.Target,
            StartTick = tick,
            ExpireTick = spec.DurationTicks == 0 ? 0 : tick + spec.DurationTicks,
            State = ActiveGameplayEffectState.Active
        });

        var tags = EntityManager.AddBuffer<ActiveGameplayEffectGrantedTag>(activeEntity);
        var grantedTags = spec.GrantedTags;

        if (grantedTags != null)
        {
            for (int i = 0; i < grantedTags.Length; i++)
            {
                tags.Add(new ActiveGameplayEffectGrantedTag { Tag = grantedTags[i] });
            }
        }

        var modifiers = EntityManager.AddBuffer<ActiveGameplayEffectModifier>(activeEntity);
        var modifierSpecs = spec.Modifiers;

        if (modifierSpecs != null)
        {
            for (int i = 0; i < modifierSpecs.Length; i++)
            {
                modifiers.Add(new ActiveGameplayEffectModifier
                {
                    Channel = modifierSpecs[i].Channel,
                    Op = modifierSpecs[i].Op,
                    Value = modifierSpecs[i].Value,
                    Priority = spec.Priority
                });
            }
        }
    }

    private ulong NextActiveEffectId()
    {
        var stateEntity = EnsureRuntimeState();
        var state = EntityManager.GetComponentData<GameplayEffectRuntimeState>(stateEntity);
        var next = state.NextActiveEffectId == 0 ? 1 : state.NextActiveEffectId;
        state.NextActiveEffectId = next + 1;
        EntityManager.SetComponentData(stateEntity, state);
        return next;
    }

    private Entity EnsureRuntimeState()
    {
        using var query = EntityManager.CreateEntityQuery(typeof(GameplayEffectRuntimeState));

        if (!query.IsEmptyIgnoreFilter)
        {
            return query.GetSingletonEntity();
        }

        var entity = EntityManager.CreateEntity();
        EntityManager.AddComponentData(entity, new GameplayEffectRuntimeState { NextActiveEffectId = 1 });
        return entity;
    }

    private void MarkTargetDirty(Entity target)
    {
        if (target != Entity.Null
            && EntityManager.Exists(target)
            && !EntityManager.HasComponent<GameplayEffectViewDirty>(target))
        {
            EntityManager.AddComponent<GameplayEffectViewDirty>(target);
        }
    }

    private void SortApplyRequests(NativeArray<Entity> entities)
    {
        for (int i = 0; i < entities.Length - 1; i++)
        {
            var selected = i;

            for (int j = i + 1; j < entities.Length; j++)
            {
                if (CompareApplyRequest(entities[j], entities[selected]) < 0)
                {
                    selected = j;
                }
            }

            if (selected != i)
            {
                var temp = entities[i];
                entities[i] = entities[selected];
                entities[selected] = temp;
            }
        }
    }

    private int CompareApplyRequest(Entity leftEntity, Entity rightEntity)
    {
        var left = EntityManager.GetComponentData<GameplayEffectApplyRequest>(leftEntity);
        var right = EntityManager.GetComponentData<GameplayEffectApplyRequest>(rightEntity);
        var result = CompareUlong(left.SpecId.Value, right.SpecId.Value);

        if (result != 0)
        {
            return result;
        }

        result = CompareEntity(left.Target, right.Target);

        if (result != 0)
        {
            return result;
        }

        result = CompareEntity(left.Source, right.Source);

        if (result != 0)
        {
            return result;
        }

        result = CompareEntity(left.Instigator, right.Instigator);

        if (result != 0)
        {
            return result;
        }

        return CompareEntity(leftEntity, rightEntity);
    }

    private static int CompareEntity(Entity left, Entity right)
    {
        if (left.Index != right.Index)
        {
            return left.Index < right.Index ? -1 : 1;
        }

        if (left.Version != right.Version)
        {
            return left.Version < right.Version ? -1 : 1;
        }

        return 0;
    }

    private static int CompareUlong(ulong left, ulong right)
    {
        if (left == right)
        {
            return 0;
        }

        return left < right ? -1 : 1;
    }
}
