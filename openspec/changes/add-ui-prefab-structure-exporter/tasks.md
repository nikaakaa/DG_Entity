## 1. OpenSpec
- [x] 1.1 阅读项目 OpenSpec 指南和现有 capability 列表。
- [x] 1.2 创建 `add-ui-prefab-structure-exporter` change。
- [x] 1.3 编写 proposal，说明 Editor-only 工具边界。
- [x] 1.4 编写 design，明确不新增运行时路径。
- [x] 1.5 编写 spec delta，并为每个 requirement 添加 `#### Scenario:`。
- [x] 1.6 运行 `openspec validate add-ui-prefab-structure-exporter --strict --no-interactive`。

## 2. 代码实现
- [x] 2.1 确认 `DG_ECS_Client.Editor` asmdef 是否能承载工具代码。
- [x] 2.2 新建 UI prefab 结构导出 DTO。
- [x] 2.3 新建 prefab 加载 / 卸载包装逻辑。
- [x] 2.4 实现 prefab asset 输入校验。
- [x] 2.5 实现根节点扫描。
- [x] 2.6 实现子节点递归扫描。
- [x] 2.7 实现节点路径生成。
- [x] 2.8 实现 activeSelf / tag / layer / static / prefab source 信息导出。
- [x] 2.9 实现 Transform 摘要导出。
- [x] 2.10 实现 RectTransform 摘要导出。
- [x] 2.11 实现 Canvas 摘要导出。
- [x] 2.12 实现 CanvasGroup 摘要导出。
- [x] 2.13 实现 Graphic / Image 摘要导出。
- [x] 2.14 实现 Text 摘要导出。
- [x] 2.15 实现 TMP 组件摘要导出。
- [x] 2.16 实现 Selectable / Button / Toggle / Slider / ScrollRect 摘要导出。
- [x] 2.17 实现 LayoutGroup / ContentSizeFitter 摘要导出。
- [x] 2.18 实现通用组件类型名和 enabled 状态导出。
- [x] 2.19 实现 missing script 记录。
- [x] 2.20 实现 SerializedObject 基础字段摘要导出。
- [x] 2.21 实现 UnityEngine.Object 引用摘要导出。
- [x] 2.22 实现字段数量和字符串长度上限。
- [x] 2.23 实现稳定 JSON 输出。
- [x] 2.24 实现 Editor 菜单入口。
- [x] 2.25 实现默认输出路径和文件写入。
- [x] 2.26 实现导出成功 / 失败日志，不删除现有日志。

## 3. EditMode 测试
- [x] 3.1 确认测试程序集能引用 Editor 工具程序集。
- [x] 3.2 新建测试用 prefab 创建 / 清理辅助逻辑。
- [x] 3.3 测试空 prefab 能导出基础信息。
- [x] 3.4 测试父子层级顺序和节点路径稳定。
- [x] 3.5 测试 RectTransform 布局字段导出。
- [x] 3.6 测试 Image / Text / Button 等常见 UGUI 组件摘要。
- [x] 3.7 测试对象引用摘要包含 asset path / guid / type。
- [x] 3.8 测试非 prefab asset 返回失败。
- [x] 3.9 测试两次导出 JSON 内容稳定。
- [x] 3.10 通过 UnityMCP 运行相关 EditMode 测试。

## 4. 文档
- [x] 4.1 新增或更新编辑器工具 Path 文档。
- [x] 4.2 在 Path 文档记录依赖了谁。
- [x] 4.3 在 Path 文档记录被谁依赖。
- [x] 4.4 记录手动端到端验证步骤。

## 5. 手动验证
- [ ] 5.1 在 Unity Editor 选择一个 UI prefab。
- [ ] 5.2 执行 `DG Entity/Tools/Export Selected UI Prefab Structure JSON`。
- [ ] 5.3 打开生成 JSON，确认 prefab 基本信息正确。
- [ ] 5.4 对照 Inspector 确认层级、组件和关键引用被记录。
- [ ] 5.5 确认没有进入 Play Mode，且没有新增运行时 ECS 事实或 Presentation 路径。
