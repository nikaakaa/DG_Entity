using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(GameplayEffectSystemGroup))]
[UpdateAfter(typeof(GameplayEffectLifecycleSystem))]
public partial class GameplayEffectViewRebuildSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0)
        {
            return;
        }

        var dirtyQuery = EntityManager.CreateEntityQuery(typeof(GameplayEffectViewDirty));
        var dirtyTargets = dirtyQuery.ToEntityArray(Allocator.Temp);
        GameplayEffectDiagnostics.Log("ViewRebuild run: dirty=" + dirtyTargets.Length);

        for (int i = 0; i < dirtyTargets.Length; i++)
        {
            RebuildTarget(dirtyTargets[i]);
        }

        dirtyTargets.Dispose();
    }

    private void RebuildTarget(Entity target)
    {
        if (!EntityManager.Exists(target))
        {
            GameplayEffectDiagnostics.Log("ViewRebuild skip: target=" + GameplayEffectDiagnostics.Format(target) + " missing");
            return;
        }

        if (!EntityLifecycle.CanUse(EntityManager, target))
        {
            ClearExistingViews(target);
            EntityManager.RemoveComponent<GameplayEffectViewDirty>(target);
            GameplayEffectDiagnostics.Log("ViewRebuild clear: target=" + GameplayEffectDiagnostics.Format(target) + " not-usable");
            return;
        }

        EnsureViewBuffers(target);

        var tags = EntityManager.GetBuffer<OwnedGameplayTag>(target);
        var aggregates = EntityManager.GetBuffer<GameplayModifierAggregate>(target);
        tags.Clear();
        aggregates.Clear();

        var activeQuery = EntityManager.CreateEntityQuery(typeof(ActiveGameplayEffect));
        var activeEntities = activeQuery.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < activeEntities.Length; i++)
        {
            AddContributions(target, activeEntities[i], tags, aggregates);
        }

        GameplayEffectDiagnostics.Log("ViewRebuild done: target=" + GameplayEffectDiagnostics.Format(target)
            + " activeEffects=" + activeEntities.Length
            + " ownedTags=" + tags.Length);
        activeEntities.Dispose();
        EntityManager.RemoveComponent<GameplayEffectViewDirty>(target);
    }

    private void ClearExistingViews(Entity target)
    {
        if (EntityManager.HasBuffer<OwnedGameplayTag>(target))
        {
            EntityManager.GetBuffer<OwnedGameplayTag>(target).Clear();
        }

        if (EntityManager.HasBuffer<GameplayModifierAggregate>(target))
        {
            EntityManager.GetBuffer<GameplayModifierAggregate>(target).Clear();
        }
    }

    private void AddContributions(
        Entity target,
        Entity activeEntity,
        DynamicBuffer<OwnedGameplayTag> tags,
        DynamicBuffer<GameplayModifierAggregate> aggregates)
    {
        var active = EntityManager.GetComponentData<ActiveGameplayEffect>(activeEntity);

        if (active.Target != target
            || active.State != ActiveGameplayEffectState.Active
            || !EntityLifecycle.CanUse(EntityManager, activeEntity))
        {
            return;
        }

        var grantedTags = EntityManager.GetBuffer<ActiveGameplayEffectGrantedTag>(activeEntity);

        for (int i = 0; i < grantedTags.Length; i++)
        {
            AddOrIncrementTag(tags, grantedTags[i].Tag);
        }

        var modifiers = EntityManager.GetBuffer<ActiveGameplayEffectModifier>(activeEntity);

        for (int i = 0; i < modifiers.Length; i++)
        {
            AddModifier(aggregates, active, modifiers[i]);
        }
    }

    private void EnsureViewBuffers(Entity target)
    {
        if (!EntityManager.HasBuffer<OwnedGameplayTag>(target))
        {
            EntityManager.AddBuffer<OwnedGameplayTag>(target);
        }

        if (!EntityManager.HasBuffer<GameplayModifierAggregate>(target))
        {
            EntityManager.AddBuffer<GameplayModifierAggregate>(target);
        }
    }

    private static void AddOrIncrementTag(DynamicBuffer<OwnedGameplayTag> tags, GameplayTagId tag)
    {
        for (int i = 0; i < tags.Length; i++)
        {
            if (tags[i].Tag.Value != tag.Value)
            {
                continue;
            }

            var entry = tags[i];
            entry.Count++;
            tags[i] = entry;
            return;
        }

        tags.Add(new OwnedGameplayTag { Tag = tag, Count = 1 });
    }

    private static void AddModifier(
        DynamicBuffer<GameplayModifierAggregate> aggregates,
        ActiveGameplayEffect active,
        ActiveGameplayEffectModifier modifier)
    {
        var index = FindAggregate(aggregates, modifier.Channel);

        if (index < 0)
        {
            aggregates.Add(new GameplayModifierAggregate { Channel = modifier.Channel });
            index = aggregates.Length - 1;
        }

        var aggregate = aggregates[index];

        if (modifier.Op == GameplayModifierOp.Add)
        {
            aggregate.AddValue += modifier.Value;
        }
        else if (modifier.Op == GameplayModifierOp.Override
                 && IsBetterOverride(aggregate, active, modifier))
        {
            aggregate.HasOverride = 1;
            aggregate.OverrideValue = modifier.Value;
            aggregate.OverridePriority = modifier.Priority;
            aggregate.OverrideSpecId = active.SpecId;
            aggregate.OverrideActiveEffectId = active.ActiveEffectId;
        }

        aggregates[index] = aggregate;
    }

    private static int FindAggregate(
        DynamicBuffer<GameplayModifierAggregate> aggregates,
        GameplayModifierChannelId channel)
    {
        for (int i = 0; i < aggregates.Length; i++)
        {
            if (aggregates[i].Channel.Value == channel.Value)
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsBetterOverride(
        GameplayModifierAggregate current,
        ActiveGameplayEffect active,
        ActiveGameplayEffectModifier modifier)
    {
        if (current.HasOverride == 0)
        {
            return true;
        }

        if (modifier.Priority != current.OverridePriority)
        {
            return modifier.Priority > current.OverridePriority;
        }

        if (active.SpecId.Value != current.OverrideSpecId.Value)
        {
            return active.SpecId.Value < current.OverrideSpecId.Value;
        }

        return active.ActiveEffectId < current.OverrideActiveEffectId;
    }
}
