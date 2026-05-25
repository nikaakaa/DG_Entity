# Change: 新增 Behavior Program Runtime Foundation

## Why

当前 `behavior-runtime-kernel` 只实现了等待 `RequestId` 和 `BehaviorResult` 唤醒，还没有“技能 / 行为实例”的运行栈，也不能按配置推进执行步骤。我们需要先建立 GA-like 的行为程序运行时：一个 runtime entity 承载一次技能 / 行为执行，运行栈保存在 runtime entity 上，步骤由配置驱动，执行过程中可以 yield 请求或等待 tick，再由 result 恢复。

这里的 `Behavior Program` 不是默认行为树。绝大多数行为更像技能：由 Luban 配置的线性或少量跳转步骤驱动；复杂 AI / 行为树以后可以作为上层通用树系统或复合 program 复用同一 runtime / stack / request / result 接口。

## What Changes

- 新增 `behavior-program-runtime` 能力，定义技能 / 行为程序运行时基础。
- 明确 Behavior Runtime 是 GA-like 执行层；GE-like effect / commit 不属于本层。
- 明确一个 Owner 可以同时拥有多个 runtime；并发和互斥后续由 slot / claim / arbitration 表达。
- 新增 runtime entity 的执行现场模型：由 `BehaviorStartRequest` 携带的 `BehaviorRuntimeId`、第一版 ECS entity + buffer 形态的 definition/config 引用、`BehaviorStackFrame` buffer、request sequence。
- 新增配置驱动推进策略：同 tick 继续、下一 tick、等待 N tick、等待 request、finish、fail，并受确定性预算限制。
- 新增确定性 `BehaviorRequestId` 方案：`RuntimeId + LocalSequence`，可附带创建 tick 用于排序 / 调试。
- 新增最小 `BehaviorRequest` 入口：runtime 执行到 request/yield step 时创建请求并进入等待。
- 明确 `BehaviorResult` 是跨 tick 状态，不依赖 transient event 存活；result 恢复后是否同 tick 继续由配置和预算决定，Result cleanup 后续单独开 `behavior-result-lifecycle`。
- 明确本 change 不实现行为树语义、if 条件求解、resolver、arbitration、Plan / Motion、effect / commit、玩家输入绑定或可玩场景端到端。

## Impact

- Affected specs: `behavior-program-runtime`
- Related specs: `behavior-runtime-kernel`, `event-infrastructure`, `relation-protocol`, `relation-body`, `relation-graph`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Service/Behavior/Runtime`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Service/Behavior/Request`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Service/Behavior/Result`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Service/Behavior/Runtime`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/System/Service/Behavior/Request`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS`
- Documentation:
  - 更新 `docs/Goal/Service/Behavior/behavior-vm-runtime-goal.md`
  - 更新 `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - 按需要新增或更新 Behavior Program Runtime Path 文档
  - 递归检查 Tick / Event / Relation / Behavior 相关 Path 双向依赖
