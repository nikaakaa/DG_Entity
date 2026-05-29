## 1. OpenSpec

- [x] 1.1 阅读 `openspec/project.md`、当前 active changes 和相关 specs。
- [x] 1.2 阅读当前 Luban 配置、当前手写 Move / Push static catalog 和行为静态配置契约 change。
- [x] 1.3 创建 change `add-behavior-static-config-tables`。
- [x] 1.4 编写 `proposal.md`，明确本 change 是 Excel / Luban 表源和生成 catalog，不是新增运行时管线。
- [x] 1.5 编写 `design.md`，用人话写清楚第一版表里会配什么、不配什么。
- [x] 1.6 编写 `behavior-static-config-tables` spec delta。
- [x] 1.7 运行 `openspec validate add-behavior-static-config-tables --strict --no-interactive`。
- [x] 1.8 获得用户批准后才进入实现阶段。

## 2. Excel 表源

- [x] 2.1 设计 `BehaviorIdRegistry.xlsx` 的 workbook / sheet 名称。
- [x] 2.2 设计 `IdRegistry` 表头：`id`、`kind`、`numericId`、`owner`、`displayName`、`desc`。
- [x] 2.3 写入 Core id 样例：`无输入`、`无策略`、`无claim资源`、`网格位移输入`、`目标刚体范围解析`。
- [x] 2.4 写入 Move / Push id 样例：移动推动模块、移动请求、推动请求。
- [x] 2.5 写入 result reason 样例：现有 `ConsequenceFailed` 的 id。
- [x] 2.6 设计 `BehaviorRequestDeclaration.xlsx` 的 workbook / sheet 名称。
- [x] 2.7 设计 `RequestDeclaration` 表头。
- [x] 2.8 写入 Move request declaration 样例。
- [x] 2.9 写入 Push request declaration 样例。
- [x] 2.10 确认 Excel 表中不出现运行时方向、target entity、blocker、winner 或本次执行数值字段。

## 3. Luban Schema

- [x] 3.1 新增行为静态配置 XML schema 文件。
- [x] 3.2 定义 `IdRegistryRow` bean。
- [x] 3.3 定义 `RequestDeclarationRow` bean。
- [x] 3.4 定义 `TbBehaviorIdRegistry` map 表。
- [x] 3.5 定义 `TbBehaviorRequestDeclaration` map 表。
- [x] 3.6 为 request declaration 引用字段增加 `ref` 校验或等价生成期校验。
- [x] 3.7 在 `luban.conf` 注册新 schema。
- [x] 3.8 保留现有 smoke 表可运行，避免破坏 Luban smoke 验证。

## 4. Python 写表工具

- [x] 4.1 确认项目可用 Python xlsx 库路径。
- [x] 4.2 新增 Python workbook writer 脚本。
- [x] 4.3 脚本创建 `IdRegistry` sheet。
- [x] 4.4 脚本创建 `RequestDeclaration` sheet。
- [x] 4.5 脚本写入 Luban 需要的表头 / 类型行 / 注释行。
- [x] 4.6 脚本写入 Move / Push 初始样例数据。
- [x] 4.7 脚本重复运行时保持输出稳定。
- [x] 4.8 在 `Config/Luban/README.md` 记录如何生成样表。

## 5. 生成 Catalog

- [x] 5.1 运行 Luban 生成行为静态配置数据和代码。
- [x] 5.2 新增生成 catalog 的离线转换边界或 Unity 可消费配置 provider。
- [x] 5.3 将字符串 id 解析为 `IdRegistry.numericId`。
- [x] 5.4 校验 `id` 全局唯一。
- [x] 5.5 校验 `kind + numericId` 唯一。
- [x] 5.6 校验 request declaration 引用的 id kind 正确。
- [x] 5.7 生成 Move declaration 的数字 id catalog。
- [x] 5.8 生成 Push declaration 的数字 id catalog。
- [x] 5.9 确认生成 catalog 不包含运行时方向、target entity、blocker、winner 或本次执行数值。

## 6. 运行时接入

- [x] 6.1 找到当前 `BehaviorMovePushStaticCatalog` 的运行时读取点。
- [x] 6.2 用生成 catalog 替换长期运行时读取点。
- [x] 6.3 保留旧手写常量只作为迁移测试 oracle，或删除旧 catalog 并在测试中内联旧语义期望。
- [x] 6.4 确认 declaration stage 仍写现有 approved declaration components。
- [x] 6.5 确认没有新增 EventBus、隐藏队列、私有 TickPipeline、私有 Commit 或私有 ResultLifecycle。
- [x] 6.6 确认运行时不解析 Excel、Luban 原始文本或反射 metadata。

## 7. 自动测试

- [x] 7.1 新增工具层测试或脚本校验：重复 `id` 失败。
- [x] 7.2 新增工具层测试或脚本校验：重复 `kind + numericId` 失败。
- [x] 7.3 新增工具层测试或脚本校验：缺失 ref 失败。
- [x] 7.4 新增工具层测试或脚本校验：引用 kind 不匹配失败。
- [x] 7.5 新增 Unity EditMode 测试：生成 Move declaration 等价于当前手写语义。
- [x] 7.6 新增 Unity EditMode 测试：生成 Push declaration 等价于当前手写语义。
- [x] 7.7 新增 Unity EditMode 测试：生成 catalog 不携带运行时值。
- [x] 7.8 新增 Unity EditMode 测试：declaration 仍只写 approved declaration components。
- [x] 7.9 新增 Unity EditMode 测试：缺少 catalog 条目的 request 走 approved request-result failure path。
- [x] 7.10 通过 Unity MCP 运行相关 EditMode 测试；如果 Unity MCP 未连接，停止并让用户运行，禁止 batchmode。

## 8. 文档

- [x] 8.1 更新 `Config/Luban/README.md`，记录行为静态配置表和生成步骤。
- [x] 8.2 更新相关 Path 文档，记录 Excel / Luban 表源到生成 catalog 的当前实现路径。
- [x] 8.3 检查相关 Path 的 `依赖了谁` / `被谁依赖` 双向链。
- [x] 8.4 记录旧手写 catalog 是否删除或仅作为测试 oracle。

## 9. 手动验证

- [x] 9.1 手动验证：打开 Excel，确认 Move / Push 只配置静态 declaration 契约。
- [x] 9.2 手动验证：确认 Excel 不配置方向、目标 entity、当前 blocker、winner 或本次执行数值。
- [x] 9.3 手动验证：运行 Python 写表脚本后，样表内容稳定。
- [x] 9.4 手动验证：运行 Luban 后，生成 catalog 的数字 id 来自 `IdRegistry`。
- [x] 9.5 手动验证：在 Unity 中触发 Move request，确认仍走现有 declaration、resolver、movement reducer、Plan Arbitration、Commit、Result Lifecycle。
- [x] 9.6 手动验证：新增一条 request declaration 样例时，只改表和必要模块，不改行为主管线。

## 10. Final Validation

- [x] 10.1 运行 `openspec validate add-behavior-static-config-tables --strict --no-interactive`。
- [x] 10.2 确认所有任务真实完成后再把 checklist 改成 `- [x]`。
