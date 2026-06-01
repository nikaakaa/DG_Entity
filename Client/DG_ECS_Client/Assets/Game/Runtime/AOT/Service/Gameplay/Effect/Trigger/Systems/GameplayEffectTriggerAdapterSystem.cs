using Unity.Collections;
using Unity.Entities;

[UpdateInGroup(typeof(TickServiceSystemGroup))]
[UpdateAfter(typeof(GameplayEffectSystemGroup))]
[UpdateBefore(typeof(BehaviorStartRequestSystem))]
public partial class GameplayEffectTriggerAdapterSystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<SimulationTick>();
        RequireForUpdate<TickPipelineEvent>();
    }

    protected override void OnUpdate()
    {
        var tickEvent = SystemAPI.GetSingleton<TickPipelineEvent>();

        if ((tickEvent.Flags & TickPipelineFlags.ActiveGameplay) == 0
            || (tickEvent.Flags & TickPipelineFlags.BehaviorVm) == 0)
        {
            return;
        }

        var tick = SystemAPI.GetSingleton<SimulationTick>().Value;
        using var activeQuery = EntityManager.CreateEntityQuery(typeof(ActiveGameplayEffect));
        using var activeEntities = activeQuery.ToEntityArray(Allocator.Temp);
        using var candidates = new NativeList<GameplayEffectTriggerCandidate>(Allocator.Temp);
        using var emitted = new NativeList<GameplayEffectTriggerEmissionKey>(Allocator.Temp);

        for (int i = 0; i < activeEntities.Length; i++)
        {
            CollectCandidates(activeEntities[i], tick, candidates);
        }

        SortCandidates(candidates);

        for (int i = 0; i < candidates.Length; i++)
        {
            var candidate = candidates[i];
            if (HasEmitted(emitted, candidate.Target, candidate.Binding.TriggerEventId, candidate.Binding.DefinitionId, tick))
            {
                continue;
            }

            if (CreateStartRequest(candidate, tick))
            {
                emitted.Add(new GameplayEffectTriggerEmissionKey
                {
                    Target = candidate.Target,
                    TriggerEventId = candidate.Binding.TriggerEventId,
                    DefinitionId = candidate.Binding.DefinitionId,
                    Tick = tick
                });
            }
        }
    }

    private void CollectCandidates(
        Entity activeEntity,
        uint tick,
        NativeList<GameplayEffectTriggerCandidate> candidates)
    {
        var active = EntityManager.GetComponentData<ActiveGameplayEffect>(activeEntity);

        if (active.State != ActiveGameplayEffectState.Active
            || !EntityLifecycle.CanUse(EntityManager, activeEntity)
            || !EntityLifecycle.CanUse(EntityManager, active.Target)
            || !GameplayEffectGeneratedSpecProvider.TryGetSpecEntry(active.SpecId, out var entry))
        {
            return;
        }

        for (int i = 0; i < entry.TriggerCount; i++)
        {
            var binding = GameplayEffectGeneratedStaticCatalog.GetTriggerBinding(entry.TriggerStart + i);
            if (!ShouldTrigger(active, binding, tick))
            {
                continue;
            }

            candidates.Add(new GameplayEffectTriggerCandidate
            {
                ActiveEffect = active,
                ActiveEntity = activeEntity,
                Target = active.Target,
                Binding = binding
            });
        }
    }

    private static bool ShouldTrigger(
        ActiveGameplayEffect active,
        GameplayEffectTriggerBinding binding,
        uint tick)
    {
        if (binding.TriggerEventId.Value == GameplayEffectTriggerEvents.OnApplied.Value)
        {
            return tick == active.StartTick + binding.DelayTicks;
        }

        if (binding.TriggerEventId.Value != GameplayEffectTriggerEvents.OnActiveTick.Value)
        {
            return false;
        }

        var firstTick = active.StartTick + binding.DelayTicks;
        if (tick < firstTick)
        {
            return false;
        }

        return binding.PeriodTicks == 0 || ((tick - firstTick) % binding.PeriodTicks) == 0;
    }

    private bool CreateStartRequest(GameplayEffectTriggerCandidate candidate, uint tick)
    {
        if (!ResolveBinding(candidate.ActiveEffect, candidate.Binding.OwnerBindingId, out var owner)
            || !ResolveBinding(candidate.ActiveEffect, candidate.Binding.AnchorBindingId, out var anchor))
        {
            return false;
        }

        var request = EntityManager.CreateEntity();
        EntityManager.AddComponentData(request, new BehaviorStartRequest
        {
            Owner = owner,
            Anchor = anchor,
            RuntimeId = new BehaviorRuntimeId { Value = BuildRuntimeId(candidate.Binding, candidate.Target, tick) },
            DefinitionId = candidate.Binding.DefinitionId
        });
        EntityManager.AddComponentData(request, new GameplayEffectTriggerEmission
        {
            Target = candidate.Target,
            TriggerEventId = candidate.Binding.TriggerEventId,
            DefinitionId = candidate.Binding.DefinitionId,
            BindingId = candidate.Binding.BindingId,
            Tick = tick
        });
        return true;
    }

    private bool ResolveBinding(
        ActiveGameplayEffect active,
        GameplayEffectEntityBindingId bindingId,
        out Entity entity)
    {
        if (bindingId.Value == GameplayEffectEntityBindings.EffectTargetAsOwner.Value
            || bindingId.Value == GameplayEffectEntityBindings.EffectTargetAsAnchor.Value
            || bindingId.Value == GameplayEffectEntityBindings.EffectTargetAsTarget.Value)
        {
            entity = active.Target;
        }
        else if (bindingId.Value == GameplayEffectEntityBindings.EffectInstigatorAsOwner.Value
                 || bindingId.Value == GameplayEffectEntityBindings.EffectInstigatorAsAnchor.Value)
        {
            entity = active.Instigator;
        }
        else
        {
            entity = Entity.Null;
            return false;
        }

        return EntityLifecycle.CanUse(EntityManager, entity);
    }

    private static ulong BuildRuntimeId(GameplayEffectTriggerBinding binding, Entity target, uint tick)
    {
        var targetKey = (ulong)(uint)target.Index;
        return (binding.BindingId.Value << 32) ^ ((ulong)tick << 16) ^ targetKey;
    }

    private static bool HasEmitted(
        NativeList<GameplayEffectTriggerEmissionKey> emitted,
        Entity target,
        GameplayEffectTriggerEventId triggerEventId,
        BehaviorDefinitionId definitionId,
        uint tick)
    {
        for (int i = 0; i < emitted.Length; i++)
        {
            var item = emitted[i];
            if (item.Target == target
                && item.TriggerEventId.Value == triggerEventId.Value
                && item.DefinitionId.Value == definitionId.Value
                && item.Tick == tick)
            {
                return true;
            }
        }

        return false;
    }

    private static void SortCandidates(NativeList<GameplayEffectTriggerCandidate> candidates)
    {
        for (int i = 0; i < candidates.Length - 1; i++)
        {
            var selected = i;

            for (int j = i + 1; j < candidates.Length; j++)
            {
                if (Compare(candidates[j], candidates[selected]) < 0)
                {
                    selected = j;
                }
            }

            if (selected == i)
            {
                continue;
            }

            var temp = candidates[i];
            candidates[i] = candidates[selected];
            candidates[selected] = temp;
        }
    }

    private static int Compare(GameplayEffectTriggerCandidate left, GameplayEffectTriggerCandidate right)
    {
        var result = CompareEntity(left.Target, right.Target);
        if (result != 0)
        {
            return result;
        }

        result = CompareUlong(left.Binding.TriggerEventId.Value, right.Binding.TriggerEventId.Value);
        if (result != 0)
        {
            return result;
        }

        result = CompareUlong(left.Binding.DefinitionId.Value, right.Binding.DefinitionId.Value);
        if (result != 0)
        {
            return result;
        }

        result = CompareUlong(left.Binding.BindingId.Value, right.Binding.BindingId.Value);
        if (result != 0)
        {
            return result;
        }

        return CompareUlong(left.ActiveEffect.ActiveEffectId, right.ActiveEffect.ActiveEffectId);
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

    private struct GameplayEffectTriggerCandidate
    {
        public ActiveGameplayEffect ActiveEffect;
        public Entity ActiveEntity;
        public Entity Target;
        public GameplayEffectTriggerBinding Binding;
    }

    private struct GameplayEffectTriggerEmissionKey
    {
        public Entity Target;
        public GameplayEffectTriggerEventId TriggerEventId;
        public BehaviorDefinitionId DefinitionId;
        public uint Tick;
    }
}
