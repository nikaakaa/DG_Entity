## ADDED Requirements
### Requirement: UI Prefab Structure Export
系统 SHALL 提供一个 Editor-only 工具，从指定 UI prefab asset 读取层级结构并导出稳定 JSON，供 AI 阅读和分析。

#### Scenario: Prefab asset exports hierarchy JSON
- **GIVEN** 开发者提供一个有效的 UI prefab asset path
- **WHEN** 导出工具扫描该 prefab
- **THEN** JSON 包含 prefab asset path、asset GUID、导出时间、根节点和完整子节点层级
- **AND** 节点顺序与 prefab hierarchy 的 sibling order 一致

#### Scenario: Export stays editor only
- **GIVEN** 工具代码已经实现
- **WHEN** 检查程序集和调用入口
- **THEN** 工具位于 Editor-only 程序集
- **AND** 不进入 player build，不要求 Play Mode，不写 ECS authority facts

### Requirement: UI Node Metadata
导出 JSON SHALL 为每个 GameObject 节点记录 AI 理解 UI 结构所需的基础元数据和布局摘要。

#### Scenario: Node metadata includes identity and transform
- **GIVEN** prefab 中存在一个 UI GameObject
- **WHEN** 导出该节点
- **THEN** JSON 记录节点名、层级路径、activeSelf、tag、layer、static 状态和组件类型列表
- **AND** JSON 记录 Transform 的 localPosition、localRotation、localScale

#### Scenario: RectTransform metadata is explicit
- **GIVEN** 节点包含 RectTransform
- **WHEN** 导出该节点
- **THEN** JSON 记录 anchorMin、anchorMax、pivot、anchoredPosition、sizeDelta、offsetMin、offsetMax
- **AND** AI 不需要从 Transform 数值反推基础 UI 布局

### Requirement: UI Component Summaries
导出 JSON SHALL 对常见 UI 组件提供结构化摘要，并对其他组件提供有限的序列化字段摘要。

#### Scenario: Common UGUI components are summarized
- **GIVEN** prefab 节点包含 Canvas、CanvasGroup、Image、Text、Button、Toggle、Slider、ScrollRect、LayoutGroup 或 ContentSizeFitter
- **WHEN** 导出组件摘要
- **THEN** JSON 记录组件类型、enabled 状态和该组件的关键 UI 字段
- **AND** 对象引用字段以引用摘要表示，而不是嵌入对象内容

#### Scenario: TMP components are summarized when present
- **GIVEN** prefab 节点包含 TextMeshPro UI 组件
- **WHEN** 导出组件摘要
- **THEN** JSON 记录 TMP 文本、字体引用、字号、颜色、对齐信息和 raycast target 信息
- **AND** 没有 TMP 组件时导出工具不依赖 TMP 场景实例

#### Scenario: Generic component properties are bounded
- **GIVEN** prefab 节点包含非内置 UI 组件
- **WHEN** 导出通用字段摘要
- **THEN** JSON 只记录有限数量的基础类型字段、枚举、颜色、向量和 UnityEngine.Object 引用摘要
- **AND** 字符串长度和字段数量有上限，避免输出不可读的大 JSON

### Requirement: Asset Reference Summary
导出 JSON SHALL 对 Unity 对象引用输出可追踪的 asset reference 摘要。

#### Scenario: Asset references include stable identifiers
- **GIVEN** UI 组件引用 Sprite、Material、Font、Prefab、ScriptableObject 或其他 asset
- **WHEN** 导出该引用
- **THEN** JSON 记录引用对象名、类型、asset path、GUID 和 local file id
- **AND** 不导出二进制资源内容

#### Scenario: Scene-only or missing references are explicit
- **GIVEN** 一个字段引用为空、missing 或无法解析到 asset path
- **WHEN** 导出该字段
- **THEN** JSON 明确记录 null、missing 或 unresolved 状态
- **AND** 导出过程不因该引用失败

### Requirement: Safe Failure Behavior
导出工具 SHALL 对无效输入和异常 prefab 状态给出明确失败结果，并避免污染当前场景。

#### Scenario: Non-prefab input is rejected
- **GIVEN** 开发者提供的 asset path 不是 prefab asset
- **WHEN** 调用导出接口
- **THEN** 工具返回失败结果并说明原因
- **AND** 不创建 JSON 文件

#### Scenario: Missing scripts do not stop export
- **GIVEN** prefab 中存在 missing script 组件
- **WHEN** 导出工具扫描组件
- **THEN** JSON 在对应节点记录 missing script
- **AND** 其他节点和组件继续导出

#### Scenario: Prefab loading does not dirty open scenes
- **GIVEN** Unity Editor 当前打开了任意场景
- **WHEN** 工具读取 prefab asset
- **THEN** 工具通过 prefab contents 读取并在完成后卸载
- **AND** 不向当前场景添加 GameObject
