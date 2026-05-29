# Change: 行为 VM 控制流接入 Excel / Luban 表源

## Why

当前 VM 已经能执行 `BehaviorDefinition`、`BehaviorStep` 和 `BehaviorResultTransition`，但这些定义仍主要由测试或代码直接构造。这样还没有完成“新增行为优先改配置，不改主管线”的目标。

下一步需要把 VM 控制流也接入 Excel / Luban 静态配置表源，让行为定义、step 和 result transition 从表生成，并由 `StaticConfig` 预创建为 VM 可消费的 runtime definition entity。

## What Changes

- 新增行为程序静态配置表源：`BehaviorDefinition`、`BehaviorProgramStep`、`BehaviorResultTransition`。
- 扩展 `IdRegistry`，显式分配 `BehaviorDefinitionId`，并继续让 request id、result reason id 等可扩展概念走 id。
- 将外部启动行为从直接传 `BehaviorDefinition` entity 迁移为传稳定 `BehaviorDefinitionId`。
- 新增生成 catalog：把 Excel / Luban 输出转换为 `BehaviorGeneratedDefinitionCatalog` 或等价静态 runtime 数据。
- 新增 `StaticConfig` bootstrap：预创建 `BehaviorDefinition` entity，写入 `BehaviorStep` / `BehaviorResultTransition` buffer，并建立 `BehaviorDefinitionId -> definition entity` 映射。
- 保持 `Pipeline/Runtime/Program` 只消费 runtime definition entity，不读取 Excel、Luban JSON、字符串表名、反射 metadata 或 editor object。
- 保持 VM 控制流只发 request envelope、等待 result、分支、跳转、结束或失败；不写 resolver output、module contribution、plan、commit fact 或权威世界事实。

## Impact

- Affected specs:
  - `behavior-program-runtime`
- Related active changes:
  - `add-behavior-static-config-tables`
  - `add-behavior-static-config-contract`
- Affected config after approval:
  - `Config/Luban/Defines/behavior_static_config.xml`
  - `Config/Luban/Datas/BehaviorIdRegistry.xlsx`
  - `Config/Luban/Datas/BehaviorDefinition.xlsx`
  - `Config/Luban/Datas/BehaviorProgramStep.xlsx`
  - `Config/Luban/Datas/BehaviorResultTransition.xlsx`
- Affected tooling after approval:
  - `Tool/BehaviorStaticConfig/*`
  - `Tool/gen-behavior-static-config.ps1`
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Control/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Runtime/Program/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
- Affected docs after approval:
  - `Config/Luban/README.md`
  - `docs/Path/Service/Behavior/behavior-vm-runtime-path.md`

## Approval Notes

本 change 只规划 VM 控制流表源、生成 catalog 和 definition bootstrap。提案阶段不写 C# 实现代码。实现阶段必须配套 Unity TestFramework EditMode 测试，并且 Unity 测试只能通过 Unity MCP 运行；如果 Unity MCP 未连接，停止并让用户手动运行对应测试。
