# Change: 行为静态配置接入 Excel / Luban 表源

## Why

当前行为静态配置契约已经把“静态配置只描述契约、运行时值由 request source 提供、聚合点不能绕过”定下来，但 Move / Push 的 request declaration catalog 仍然是手写 C# 常量。

下一步需要把这类静态 catalog 放到 Excel 表里，由 Luban 校验和生成，让新增行为优先改表、分配 id、必要时新增模块策略，而不是修改行为主管线或继续扩大中心 enum。

## What Changes

- 新增行为静态配置表源约定：Excel 是编辑源，Luban schema 描述表结构、引用、list / bean 复合字段和校验规则。
- 新增 `IdRegistry` 表：显式把可扩展字符串 id 分配为运行时数字 id，不使用 hash。
- 新增 Python 写表边界：实现阶段用 Python 创建 / 更新初始 `.xlsx` 样表，避免手工造错 Luban 表头和示例数据。
- 新增最小表组：id 注册、request declaration、模块、输入槽、resolver contract、policy、claim resource、result reason、trace label 等。
- 生成与当前手写 Move / Push static catalog 等价的 catalog 数据，随后替换手写 catalog 的长期使用点，不保留手写和生成两条并行路径。
- 保持运行时只消费数字 id 和已生成 catalog，不解析 Excel、Luban 原始文本、反射 metadata 或编辑器对象。
- 保持行为管线聚合点不变：declaration、resolver、module reducer / solver、Plan Arbitration、Commit、Result Lifecycle 仍是唯一正式路径。

## Impact

- Affected specs:
  - `behavior-static-config-tables`（新增）
- Related active change:
  - `add-behavior-static-config-contract`
- Affected config after approval:
  - `Config/Luban/Defines/*`
  - `Config/Luban/Datas/*.xlsx`
  - `Config/Luban/luban.conf`
- Affected tooling after approval:
  - `Tool/gen-luban.ps1`
  - Python workbook writer / validation script
- Affected code after approval:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Core/*`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/Request/*`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/*`
- Affected docs after approval:
  - `Config/Luban/README.md`
  - `docs/Path/Service/Behavior/*`

## Approval Notes

本 change 只规划导表与生成 catalog 的实现方式。提案阶段不写 C# 实现代码。实现阶段必须用 Unity TestFramework EditMode 测试验证，并且测试只能通过 Unity MCP 运行；如果 Unity MCP 未连接，停止并让用户手动运行对应测试。
