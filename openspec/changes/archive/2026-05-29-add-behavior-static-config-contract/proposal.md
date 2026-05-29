# Change: 行为管线静态配置与对象级最终仲裁契约

## Why

后续所有行为都要走同一条行为管线，但当前配置讨论仍容易把具体行为样例误当成抽象，例如把 Move / Push 的参数、声明和聚合点直接推广成行为管线模型。
需要先明确静态配置、运行时数据、模块声明和聚合点之间的边界，避免新增行为时改主管线、扩大中心 enum、绕过 reducer / arbitration / commit，或把跨行为作用同一对象的仲裁藏进某个具体模块。

## What Changes

- 新增行为静态配置契约：静态配置只描述稳定 id、输入槽、声明契约、模块归属和结果词表，不保存本次执行的运行时值。
- 明确模块拥有自己的静态声明，构建 / 烘焙阶段汇总成统一 catalog；运行时行为管线只消费统一 catalog，不通过中心 switch 认识具体行为实例。
- 明确业务扩展点默认使用稳定 id；enum 只允许用于长期稳定的管线控制流。
- 明确 `ResultClassId` / `ResultReasonId` 作为配置分支和结果词表主键；具体结果原因不能继续扩成中心 enum。
- 明确 Request Declaration 配置只在 declaration stage 写标准契约，不创建 contribution、plan、result、downstream request 或权威事实。
- 明确聚合点分层：Claim Arbitration 处理显式执行资源，Module Reducer / Solver 处理同类输入聚合，Plan Arbitration 承担同一对象多种最终作用的冲突 / 共存仲裁，Commit 才写权威事实。
- 明确对象级最终仲裁不是某个具体模块的私有职责；跨模块、跨作用类型、同一对象 / fact 的最终冲突必须通过显式 conflict key 进入 Plan Arbitration 或等价 approved final arbitration 边界。

## Impact

- Affected specs:
  - `behavior-static-config`（新增）
  - `behavior-consequence-plan`
- Affected docs:
  - `docs/Goal/Service/Behavior/behavior-pipeline-static-config-goal.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`
  - `docs/Path/Service/Behavior/behavior-consequence-plan-path.md`
  - `docs/Path/Service/Gameplay/gameplay-pipeline-contract-path.md`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Plan/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`

## Approval Notes

本 change 是规划和契约变更。提案阶段不写 C# 实现代码。实现阶段必须先获得用户批准，再按 tasks 逐项完成，并配套 Unity TestFramework EditMode 测试。
