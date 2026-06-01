# Change: 增加 UI Prefab 结构 JSON 导出工具

## Why
当前缺少一个面向 AI 阅读的 UI 预制体结构快照。开发者需要把 UGUI / TMP 预制体的层级、组件、关键布局和资源引用导出成稳定 JSON，方便后续让 AI 理解 UI 结构、命名和绑定信息。

## What Changes
- 新增一个 Editor-only 的 UI prefab 结构导出工具。
- 工具从 prefab asset 读取结构，不进入 Play Mode，不写 ECS 事实，不创建运行时事件、缓存、请求入口或渲染路径。
- JSON 记录 prefab 基本信息、层级节点、Transform / RectTransform、常见 UI 组件、可序列化字段摘要、资源引用、脚本缺失状态和导出元信息。
- 提供可被测试直接调用的导出核心接口，以及 Unity Editor 菜单入口。
- 增加 Unity TestFramework EditMode 测试覆盖结构扫描、组件摘要、引用摘要、确定性输出和失败路径。

## Impact
- Affected specs: `ui-prefab-structure-exporter`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Editor/...`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/...`
  - `docs/Path/...` 中新增或更新编辑器工具路径文档
