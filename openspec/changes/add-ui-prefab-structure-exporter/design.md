## Context
这个工具服务于开发期分析，不参与运行时 ECS。输入是 Unity prefab asset，输出是给 AI 阅读的 JSON 文档。它需要尽量覆盖 UI 预制体的结构信息，但不能把这个需求扩展成新的运行时 UI 系统或 Presentation 路径。

## Goals
- 能从指定 UI prefab asset 扫描完整 GameObject 层级。
- 能导出稳定、可读、可 diff 的 JSON。
- 能记录常见 UI 信息：激活状态、Tag / Layer、Transform / RectTransform、Canvas / Graphic / Selectable / Text / TMP / Image / LayoutGroup / ContentSizeFitter / ScrollRect 等组件摘要。
- 能记录脚本组件类型名、序列化字段的安全摘要、对象引用路径 / GUID / fileID / type。
- 能暴露 Editor 菜单，让开发者选择 prefab 并输出 JSON 文件。
- 能通过 EditMode 测试直接验证核心扫描逻辑。

## Non-Goals
- 不实现运行时 UI 解析系统。
- 不把导出结果作为 ECS 权威事实或 Presentation 输入。
- 不新增 EventBus、请求入口、缓存服务、GameObject proxy 或渲染路径。
- 不扫描场景实例作为第一阶段输入。
- 不导出纹理二进制、字体二进制、材质完整参数或任意大数组内容。

## Decisions
- Decision: 核心导出逻辑放在 `Assets/Game/Editor` 的 Editor-only 程序集中。
  Reason: 需要 `AssetDatabase`、`PrefabUtility`、`SerializedObject` 等 Editor API，且工具不应进入 player build。
- Decision: 使用 `PrefabUtility.LoadPrefabContents` 读取 prefab，并在完成后卸载内容。
  Reason: 可以安全读取 prefab asset，不污染当前打开场景。
- Decision: JSON 使用固定 DTO 与 `JsonConvert.SerializeObject(..., Formatting.Indented)` 输出。
  Reason: 项目已经依赖 `com.unity.nuget.newtonsoft-json`；该工具需要递归层级 JSON，使用 Newtonsoft 可以避免 `JsonUtility` 的递归深度 warning。
- Decision: 组件字段摘要通过 `SerializedObject` 枚举有限类型和对象引用。
  Reason: 让 AI 能看到绑定信息，同时避免深拷贝 Unity 对象或输出巨大内部数据。
- Decision: 输出节点顺序按 prefab 层级 sibling order，组件顺序按 Unity 组件顺序。
  Reason: 与编辑器所见结构一致，并保持确定性。

## Risks / Trade-offs
- Risk: Unity 内置组件字段很多，完整导出会很吵。
  Mitigation: 对常见 UI 组件写清晰摘要，通用 serialized properties 只导出基础类型和对象引用摘要。
- Risk: TMP 类型在项目中存在，但测试程序集直接引用可能需要额外 asmdef 引用。
  Mitigation: 实现可通过反射或条件路径识别 TMP 类型；测试优先覆盖 UGUI 和通用逻辑。
- Risk: prefab 中可能有 missing script。
  Mitigation: 节点组件列表显式记录 missing script，不让导出失败。

## Manual Verification
- 在 Unity Editor 中选择一个 UI prefab asset。
- 执行 `DG Entity/Tools/Export Selected UI Prefab Structure JSON`。
- 确认生成的 JSON 文件包含 prefab 路径、节点层级、组件摘要和资源引用。
- 用文本编辑器打开 JSON，确认层级顺序和 Inspector 中一致。
