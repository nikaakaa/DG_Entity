# Change: 瘦身 Behavior Param0 边界

## Why
`BehaviorRequest.Payload` 已经不再承担 priority 或 grid displacement direction，但 `BehaviorRequestDeclaration.Param0` 仍把旧 `Payload` 转发到 declaration 阶段，容易让 request declaration 被误用成新的通用参数入口。

## What Changes
- 移除 `BehaviorRequestDeclaration.Param0`。
- Move / Push declaration 不再读取或转发 `BehaviorRequest.Payload`。
- `BehaviorRequest.Payload` 和 `BehaviorStep.Payload` 暂时保留为 legacy / reserved 字段，等待后续 typed params / config params 独立设计。
- 保持现有替代语义：priority 用 `Priority`，Move 方向用 `MoveDirection -> BehaviorGridDisplacementInput`，Push 方向用 `BehaviorPushRequestInput.Direction`。

## Impact
- Affected specs:
  - `behavior-service-modular-contracts`
- Affected code:
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Components/BehaviorRequestComponents.cs`
  - `Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service/Behavior/Request/Core/Systems/BehaviorMovePushRequestDeclarationSystems.cs`
  - `Client/DG_ECS_Client/Assets/Tests/EditMode/ECS/BehaviorServiceModularContractTests.cs`
  - 相关 Path / Goal 文档
