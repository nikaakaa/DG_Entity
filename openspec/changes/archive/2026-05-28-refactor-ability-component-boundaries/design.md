## Context

当前 tag 分类已经完成了一部分：`Service/Gameplay/Tag` 只保存 `GameplayTagId`、`OwnedGameplayTag` 和 `GameplayTagViewQuery`，具体 marker catalog 靠近消费方，例如 RigidBody relation、HealthBody relation 和 Movement semantics。

但旧 `Domain/Ability/Components/AbilityComponents.cs` 仍混放：

```text
PushableTag
PushWeight
PushPower
RopeableTag
Facing / FacingDirection
GridDirection / MoveDirection
PlayerControllerBodySource
```

这些组件横跨 movement 兼容事实、MovePush 请求输入、debug 输入、未来 rope、未来 facing / rotation 和未来 push 参数。继续保留这个文件会让 “Ability” 这个名字承担太多未批准语义。

## Goals / Non-Goals

Goals:

- 让每个组件靠近当前消费方或未来明确模块边界。
- 保留现有 Move / Push 行为、Runtime World Editor 调试和 EditMode 测试语义。
- 让 `PushableTag` 的 legacy 兼容只出现在 Movement semantic query 边界。
- 为后续组合体旋转、绳子链接和 push 参数保留清晰入口，但不在本 change 实现。

Non-Goals:

- 不做完整 GA。
- 不新增 AbilitySystemComponent、EventBus、Motion queue、私有 Commit 或新 TickPipeline。
- 不把 rope / rotation / push weight 塞进 MovePush 或 GE core。
- 不要求立即删除所有历史 layout 中的 `PushableTag` 展示，只收敛运行时代码归属。

## Decisions

### Decision: MoveDirection 属于 MovePush request 输入

`GridDirection` 和 `MoveDirection` 当前只被 MovePush declaration、Runtime World Editor Move 按钮、Debug PlayerControl 和测试使用。它们应该移动到 `Service/Behavior/Modules/Movement/MovePush/Request/Components` 或等价 MovePush request 输入文件。

它们仍然不是 Behavior Request Core，不成为通用移动事实，也不写权威位置。

### Decision: PushableTag 是 Movement semantic compatibility fact

`PushableTag` 仍可保留一段迁移期，因为 Runtime World Editor 和旧测试依赖它。但它不再属于 “Ability”。运行时归属应靠近 Movement semantics，例如 `Service/Behavior/Modules/Movement/Semantics/Components`。

长期 pushability 的正式表达仍是 `Movement.Pushable` gameplay tag，Movement solve 只通过 `MovementCapabilityQuery` 判断。

### Decision: PlayerControllerBodySource 属于 debug input bridge

`PlayerControllerBodySource` 只表达 debug 玩家输入当前控制哪个 source。它应靠近 `Presentation/Debug` 或专门的 debug input components，不进入 Domain Relation，也不成为正式 Ability runtime。

### Decision: Future-only fields 不继续留在旧 Ability 文件

`PushWeight`、`PushPower`、`RopeableTag`、`Facing` 当前没有正式消费链路。处理策略：

- 如果没有运行时引用，优先删除或迁入明确的 future stub 文档，不保留旧 Ability 公共文件。
- 如果测试或调试仍需保留，必须移动到 future owner 附近并在 Path 中标注不是长期领域层。
- `RopeableTag` 不能替代未来 Rope edge relation。
- `Facing` 不能替代未来 rotation / orientation authority；组合体旋转需要独立 OpenSpec。
- `PushWeight` / `PushPower` 不能在本 change 接入 Movement solve；后续需要独立 GE modifier 或 movement parameter boundary。

## Risks / Trade-offs

- 风险：移动组件文件会触发较多 using / asmdef 相关编译问题。
  - Mitigation: 保持同一程序集内移动，优先不改类型名；用 EditMode 编译和相关测试验证。
- 风险：`PushableTag` 仍存在会让人误以为旧 Ability 语义还在。
  - Mitigation: 文件归属和 Path 文档明确它是 legacy compatibility fact，只能由 Movement semantic query 读取。
- 风险：删除未使用 future fields 可能影响未提交实验代码。
  - Mitigation: 实施前用 `rg` 查引用；如果发现外部引用，先迁移到明确 future owner，不直接删除。

## Migration Plan

1. 先移动 `MoveDirection` / `GridDirection` 到 MovePush request module。
2. 再移动 `PushableTag` 到 Movement semantics compatibility module。
3. 再移动 `PlayerControllerBodySource` 到 Presentation debug input boundary。
4. 检查 `PushWeight` / `PushPower` / `RopeableTag` / `Facing` 是否只有旧文件定义；无正式消费者则删除，并在 Path / tasks 标注后续能力必须另开 change。
5. 最后删除或清空旧 `Domain/Ability` 路径，更新 runtime folder layout 和 Path 依赖链。

## Open Questions

- `Facing` 是否已有你想保留的短期调试用途？如果没有，本 change 直接移出旧 Ability 文件并不实现 rotation。
- `PushWeight` / `PushPower` 是否要在未来作为 GE modifier channel，还是作为 movement parameter component？本 change 只保留边界，不做决策。
