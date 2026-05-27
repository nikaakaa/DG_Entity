## Context

Runtime World Editor 当前的 layout 序列化是 GE v0 完工前预先写的：那个时候 GE 只有 port，所以把 port 投影成单 enum + 单 string 是最简的写法。GE v0 / GE Port Relation Bridge / Gameplay Pipeline Contract 都已经 archive，GE 已经成为 `Service/Gameplay` 下的通用权威状态。但 layout 还停留在 port 专属表达，最近为了多 port 已经被迫加了 `PortDirectionFlags` + `PortDirections : List<string>` 兼容层；下一种 GE（Rooted、PushWeight、MovementPermission、未来 Attribute / Cooldown 表达）来又得复制一次。

OpenSpec 要避免的就是这种"为每个新 GE 复制一份 layout 投影"的分裂路径。

## Goals / Non-Goals

Goals:

- 让 layout / snapshot 用通用 `GameplayEffectSpecId` 列表表达 entity 当前持有的全部 GE，不再有 GE 专属字段。
- 删除 `RuntimeWorldEditorRuntimeEffectKind` 枚举与 `metadata.PortDirection` / `metadata.RuntimeEffectKind` 字段，让 metadata 只承担 layout fixture 自身属性（`Kind` / `Direction`）。
- 让 PlaceLayout / CopySelectionTo 通过通用 `ApplyGameplayEffect` 入口接入 GE，不再有 `SetRuntimeEffect` 这类按 EffectKind 分支的胶水函数。
- 兼容已落盘的 port layout：`TryLoadLayout` 把旧 `PortDirection` / `PortDirections` / `EffectKind=TemporaryPort` 在加载时映射成 `GameplayPortEffectSpecIds.*`，其它 `EffectKind` 在迁移期忽略并发出 trace。

Non-Goals:

- 不在本 change 引入新的 GE spec（不实现 Rooted / PushWeight / MovementPermission / AutoMove / Immobile）。
- 不改变 GE Apply / Lifecycle / View Rebuild 行为。
- 不改变 ContextMenu Apply Gameplay Effect 路径，只保证 spec id 可被复用。
- 不引入新的 OpenSpec capability，不改变 Runtime World Editor 的 IMGUI / 选区 / 移动 / 删除等功能。
- 不在本 change 做新 layout 文件 schema 的版本号化（保留现状，按字段缺省值兼容）。

## Decisions

### Decision: snapshot / layout entry 直接保存 GameplayEffectSpecId 列表

`RuntimeWorldEditorEntitySnapshot` 加 `ActiveSpecIds : List<GameplayEffectSpecId>`，由 `TrySnapshot` 通过 `ActiveGameplayEffect` query 反查 `Target == entity && State == Active` 重建。

`RuntimeWorldEditorLayoutEntry` 加 `ActiveSpecIds : List<ulong>`，序列化时直接是 spec id 数字数组。

读取语义：spec id 数字本身就是 GE 模型唯一标识；layout 不解释每个 spec id 的含义，只是把 entity 当时的 GE 状态原样回放。

### Decision: 删除 RuntimeWorldEditorRuntimeEffectKind 枚举与 metadata.PortDirection / RuntimeEffectKind

它们目前承担"layout 输入缓冲" + "snapshot 标记"两种角色，且 `TemporaryAutoMove` / `TemporaryImmobile` 仍是占位符，没有 apply 实现。

通用方案不需要这两个 case；`TemporaryPort` 由 spec id 列表替代；`TemporaryPushable` 由 `Kind == PushBox` 时 `CreateEntity` 直接写 `PushableTag` 来替代（`PushableTag` 是 Domain `PushableTag`，本来就不是 GE）。

`RuntimeWorldEditorEntityMetadata` 简化为只有 `Kind` / `Direction`。

### Decision: SetRuntimeEffect 删除，由 ApplyGameplayEffect 通用入口替代

PlaceLayout / CopySelectionTo 在创建 fixture 后遍历 `entry.ActiveSpecIds` 调一次 `RuntimeWorldEditorUtility.ApplyGameplayEffect(entityManager, entity, new GameplayEffectSpecId { Value = id }, label)`。Spec registration（如 `PortEffectSpecRegistration.Register()`）由调用方按需触发：本 change 不引入跨 spec 的统一注册器，而是让 PlaceLayout 在加载已知 port spec id 时调用 `PortEffectSpecRegistration.Register()`，未知 spec id 不报错也不强制注册（作为非 port GE 的预留口子，留待具体 GE 接入时由各自 path 完成 spec 注册）。

### Decision: 旧 layout 兼容路径

`TryLoadLayout` 在反序列化后扫描每条 entry：

- 若 `ActiveSpecIds` 非空：直接使用。
- 若 `ActiveSpecIds` 为空且 `EffectKind == "TemporaryPort"`：把 `PortDirections` / 旧 `PortDirection` 按方向映射为 `GameplayPortEffectSpecIds.{Right/Down/Left/Up}.Value`，写入 `ActiveSpecIds`。
- 若 `ActiveSpecIds` 为空且 `EffectKind` 非空但不是 `TemporaryPort`（例如 `TemporaryAutoMove` / `TemporaryImmobile`）：忽略 effect 部分，仅按 `Kind` 复原 fixture（这两个 case 之前也没真正 apply）。

老字段在反序列化期保留为可读但不再被写出；下一次 Save 出来的 layout 只含 `ActiveSpecIds`。

### Decision: 不引入新的 OpenSpec capability，仅 MODIFIED / REMOVED 现有 requirement

把 `runtime-world-editor` 的两条 scenario：

- `Saved layout records fixture input`
- `Selected entity inspection shows Move Push facts`
- `Copy recreates selected fixture kinds at target anchor`

`MODIFIED` 为基于 spec id 列表的语义；同时 `REMOVED` 整个 `Runtime World Editor Layout Port Metadata Remains Debug Input` requirement，以及 `Saved layout records port metadata only` / `Placed layout must use approved apply path for active port` 两条 scenario，因为它们的语义已经被通用 `ActiveSpecIds` + `ApplyGameplayEffect` 路径吸收（"layout 不写 GE 状态，加载时通过 ApplyRequest 走 GE 路径"是通用契约的一部分，无需再以 port 专门 requirement 表达）。

`Runtime World Editor Applies Port GE` requirement 保留——它描述的是 ContextMenu apply port 入口，仍然存在。

## Risks / Trade-offs

- 风险：旧 layout 文件加载时如果遇到未知 spec id（例如未来手工编辑过的 layout），无法判断 spec 是否已注册。
  Mitigation：`PlaceLayout` 在 apply 前检查 `GameplayEffectStaticSpecRegistry.TryGet(specId, out _)`；未注册的 spec id 跳过 apply 并通过 `GameplayPortDiagnostics.Log` 记录，不影响 fixture 创建。

- 风险：删除 `RuntimeEffectKind` 后，未来需要手动控制 fixture "暂时变成 immobile"等需求没有标记位。
  Mitigation：`TemporaryAutoMove` / `TemporaryImmobile` 当前是占位符，删除不影响任何已落地行为；将来真做 immobile / auto-move 应通过具体 GE spec id（如 `RootedGameplayEffectSpecId`），不再走 enum 投影。

- 风险：现存的 `debug-selection.dgentitylayout.json` / `infinite-push.dgentitylayout.json` 不含 `ActiveSpecIds`。
  Mitigation：兼容路径见上。`PushableTag` 由 `Kind = PushBox` 重建，与旧文件等价。

## Migration Plan

1. 加 `RuntimeWorldEditorEntitySnapshot.ActiveSpecIds` 与 `RuntimeWorldEditorLayoutEntry.ActiveSpecIds` 字段；保留旧字段。
2. `TrySnapshot` 通过 `ActiveGameplayEffect` query 填充 `ActiveSpecIds`；删除对 `OwnedGameplayTag` port 4 个 tag 的专门读取。
3. `ToLayoutDocument` 写出 `ActiveSpecIds`，旧 `EffectKind` / `PortDirection` / `PortDirections` 继续写默认值（保持 schema 兼容）。
4. `TryLoadLayout` 增加兼容映射逻辑，按 Decision 4 把旧字段转 `ActiveSpecIds`。
5. `PlaceLayout` / `CopySelectionTo` 改为遍历 `entry.ActiveSpecIds` 调 `ApplyGameplayEffect`；删除 `SetRuntimeEffect` 与 `ApplyPortDirectionsAsGameplayEffects`。
6. 删除 `RuntimeWorldEditorRuntimeEffectKind` 枚举、`metadata.RuntimeEffectKind`、`metadata.PortDirection`、`HasAutoMove` / `HasPort` / `HasImmobile` / `PortDirection` / `PortDirections` 字段；`ResolveRuntimeEffectKind` / `BuildOwnedPortDirections` 调整或删除。
7. inspection 路径 `OwnedPortDirections` 标签生成依赖 `OwnedGameplayTag` 不变。
8. 旧 `Saved layout records port metadata only` / `Placed layout must use approved apply path for active port` requirement 在 `runtime-world-editor` spec 中 `REMOVED`。
9. 重写 EditMode 测试：所有 layout 相关断言基于 `ActiveSpecIds`，新增非 port spec id round-trip 测试（用 `GameplayEffectStaticSpecRegistry.Register` 注册一个 test-only spec）。
10. 更新 `docs/Path/Presentation/runtime-world-editor-path.md` 与 `docs/Path/Service/Gameplay/Effect/gameplay-effect-path.md`。
11. 运行 path 双向依赖检查、`openspec validate --strict --no-interactive`。

## Open Questions

- 无。
