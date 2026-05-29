# Change: 收口 ResultReason 静态 id 与模块所有权

## Why

行为入口、VM 和输入边界已经走向配置驱动，但 `BehaviorResultReasons` 仍在 Pipeline common 中暴露 `PushRequestCreated` 这种 MovePush 具体原因。这样后续每新增一个行为模块，都容易继续把模块 result reason 加进共享 Pipeline 常量，配置驱动会退回“主管线认识所有业务原因”。

## What Changes

- 将 MovePush 专属 result reason 的 C# 访问位置迁到 MovePush 模块侧，例如 `PushRequestCreated`。
- 保留真正通用的 Pipeline / stage reason，例如 `None`、resolver / claim / arbitration / commit / plan / tag / consequence 等共享阶段失败原因。
- 让 generated catalog 和 VM transition 继续消费 `IdRegistry` 解析出的数字 `ResultReasonId`，不通过字符串、enum 或旧桥接路径分支。
- 更新测试，证明 Pipeline common 不再引用 MovePush 专属 reason，MovePush 仍能用同一个数字 id 完成 downstream push 与 VM branch。

## Non-Goals

- 不改 `BehaviorResultClassId` 粗分类。
- 不改 request-result lifecycle 的 result entity、terminal writer、ready tick、cleanup 或 conflict 语义。
- 不引入 runtime handler registry、反射扫描、EventBus、私有 result path 或第二套 result fact。
- 不在本 change 中泛化 Debug command executor。
- 不新增非 movement final effect / commit adapter。

## Impact

- Affected specs: `behavior-static-config`, `behavior-service-modular-contracts`, `behavior-move-push`, `behavior-request-lifecycle`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Pipeline/Request/Lifecycle/Components/BehaviorRequestLifecycleComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Modules/Movement/MovePush/...`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/StaticConfig/Generated/...`
  - `Tool/BehaviorStaticConfig/...`
  - 相关 EditMode 测试与 Path 文档
