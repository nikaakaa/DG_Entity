## Context
项目里已经有 `Domain/Ability/Components/AbilityComponents.cs`，其中放着 `PushableTag`、`PushWeight`、`PushPower`、`RopeableTag`、`Facing`、`MoveDirection` 等最小能力/玩法输入组件。它还不是完整 Gameplay Ability / GE / Attribute 系统。

现有 `MovePushDebugPlayerControl` 已能读取 WASD / 方向键，并创建标准 Move request，但受控目标由调试 MonoBehaviour 自己用 `ControlledStableId` 或第一个 Actor 猜出来。这个选择不适合继续扩展，因为“谁响应玩家输入”应该是能力/输入侧数据，而不是调试控制器内置规则。

## Goals
- 新增最小 `PlayerControllerBodySource` 组件，放在 Ability 组件文件中。
- 让 Debug PlayerControl 读取 `PlayerControllerBodySource.SourceEntity` 来决定受控目标。
- 支持 source 指向可移动 tile / rigid body member；如果后续需要 source 直接指向 body entity，可通过实现阶段复用现有 body owner / body member 读取规则，但不新增 resolver 或 movement 旁路。
- 输入桥只创建标准 Move request 和可选 Full Tick request。
- 保持 Move / Push、Movement Aggregator、Plan Arbitration 和 Commit 现有边界。

## Non-Goals
- 不实现正式 Ability 生命周期、激活条件、cooldown、cost、GameplayEffect、Attribute 或 Tag Aggregator。
- 不新增 InputSystem package，不新增 EventBus，不新增正式 Player entity 模型。
- 不让 `PlayerControllerBodySource` 替代 `BodySourceTag<RigidBodyScopeTag>`。
- 不让 Debug PlayerControl 直接写 `GridPosition`、`SimulationTick`、`TickPipelineEvent`、Movement contribution、plan 或 PushRequest。
- 不新增第二套 Move / Push 或 Motion 路径。

## Decisions

### Decision: `PlayerControllerBodySource` 放在 Ability 组件中
第一版把它当作“最小技能/能力输入 source”处理，和当前 `PushableTag`、`MoveDirection` 同属 `Domain/Ability/Components/AbilityComponents.cs` 的轻量玩法组件。它不是完整 Ability Runtime，也不是 Relation Body source。

数据语义：

```text
PlayerControllerBodySource
  SourceEntity: Entity
```

`SourceEntity` 表达玩家输入控制的对象，可以是 Runtime World Editor 创建的 Actor / tile / body member。输入桥根据该 source 创建标准 `BehaviorRequest(Move)`，后续由 existing declaration / resolver 找到 rigid body。

### Decision: Debug PlayerControl 是输入桥，不是行为求解
`MovePushDebugPlayerControl` 仍位于 `Presentation/Debug/MonoBehaviours`，只在 Editor / Development Build 编译。它读取键盘输入、选择 `PlayerControllerBodySource`、创建 Move request 和可选 Full Tick request。

它不能：

```text
写 GridPosition
写 Movement contribution / aggregate / outcome
创建 PushRequest
写 SimulationTick / TickPipelineEvent
跳过 BehaviorRequest
```

### Decision: 不把 PlayerControllerBodySource 当成 Relation Body source
`BodySourceTag<RigidBodyScopeTag>` 是 Relation / Body membership 的权威输入，受 Relation Protocol 和 Body lifecycle 管理。`PlayerControllerBodySource` 只是 ability/input 侧“控制谁”的引用，不创建或改变 Body membership。

### Decision: Runtime World Editor 可以给调试控制源赋值
为了最小手动验证，Runtime World Editor 或 setup 菜单可以创建 / 更新一个调试 control source entity，使其 `PlayerControllerBodySource.SourceEntity` 指向当前 Actor。这个 control source entity 属于 debug fixture / ability input bridge，不是正式 Player 系统。

## Risks / Trade-offs
- 风险：`PlayerControllerBodySource` 名字容易和 `BodySourceTag<TScope>` 混淆。缓解：spec 和 Path 文档必须明确它不是 Relation Body membership source。
- 风险：Debug PlayerControl 继续保留 `ControlledStableId` 会形成两个选择规则。缓解：实现阶段要么废弃旧字段，要么只作为编辑器辅助定位 source，最终 Move request target 必须来自 `PlayerControllerBodySource`。
- 风险：把组件放在 Domain/Ability 会被误认为正式 Ability 系统已落地。缓解：proposal 明确 Non-Goals，tasks 要求文档写明这只是最小输入 source 切片。

## Open Questions
- 实现阶段是否保留 `ControlledStableId` 作为迁移兼容字段，还是完全移除？建议不要求删除 public 字段，先让 `PlayerControllerBodySource` 成为主路径。
- 当多个 `PlayerControllerBodySource` 同时存在时，v0 应选择 stable id 最小者、entity index 最小者，还是要求明确配置？建议 v0 用 deterministic lowest stable id / entity index，并在测试中固定。
