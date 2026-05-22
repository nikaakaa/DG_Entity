# Subject Displacement 路径

## 目的

Subject Displacement 是当前代码里保留的格子位移旧组件命名。这里的 `Subject` 只保留为迁移前字段名；架构上它已经被 Relation Body 方向取代，不再作为独立领域层。

旧设计曾用于解决：

```text
请求只声明一个 Subject 和 Delta
当前实现把 Subject 当作请求入口 entity
当前实现把入口 entity 自动解析为单体或 rigid RelationGroup 成员集合
同一次请求只解析一次 Subject
组合刚体成员按同一个 Delta 原子位移
组内旧格不阻挡自己
外部 GridBlockerTag 阻挡整组
```

本层刻意不命名为 Motion，不实现速度、连续运动、push chain、反弹、多请求仲裁、Behavior VM 或 PlayerControlTag。

收束后的目标语义：

```text
行为统一入口是 request / intent，不是 Subject 层
单个可作用实体和组合刚体都应解析为 Body
Grid 位移应读取 BodyMember
当前代码只保留 SubjectDisplacement request / result 组件；Body lifecycle 已在 Relation 域下实现，后续位移应迁移为 BodyMember request / result。
```

## 当前代码路径

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/ECS/Component/Domain/Subject/SubjectDisplacementComponents.cs
```

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：Subject 位移 request / result 组件需要通过 ECS asmdef 编译。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：SubjectDisplacementResult 仍可作为 transient event component 被测试或表现 cue bridge 读取。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Body\body-path.md：目标迁移方向是删除 Subject 概念，用 Body / BodyMember 表达单体和组合刚体的统一位移对象。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior VM Runtime 和后续 PlayerControlTag 仍需理解当前旧测试切片，直到它迁移为 BodyMember 位移。

## 当前组件

```csharp
public struct SubjectDisplacementRequest : IComponentData
{
    public Entity Subject;
    public int2 Delta;
}

public struct SubjectDisplacementResult : IComponentData
{
    public Entity Subject;
    public bool Succeeded;
    public SubjectDisplacementFailureKind FailureKind;
}
```

失败原因：

```text
None
MissingSubject
MissingGridPosition
BlockedByExternalGridBlocker
```

rigid group 多归属不是普通失败原因，而是派生缓存错误，会直接抛错暴露。

字段语义收束：

```text
Subject = 当前实现里的入口 entity，未来应删除
Delta = 本次格子位移
当前解析 = 隐式 rigid RelationGroup fallback Self
目标解析 = Target resolve to Body，然后读取 BodyMember
```

## 旧流程

```text
SubjectDisplacementRequest
-> TickEndSystemGroup
-> TickPipelineEvent.Flags 包含 ActiveGameplay
-> SubjectDisplacementSystem
-> 检查 Subject 是否 EntityLifecycle.CanUse
-> 解析 SubjectSet
   -> 不在 rigid group 中：SubjectSet = [Subject]
   -> 在唯一 rigid group 中：SubjectSet = RelationGroupMember
   -> 在多个 rigid group 中：直接报错
-> 检查 SubjectSet 每个成员都可用且有 GridPosition
-> 计算每个成员目标格 = GridPosition + Delta
-> 扫描可用的外部 GridBlockerTag
-> blocker 在 SubjectSet 内：忽略
-> blocker 在 SubjectSet 外且占用任一目标格：整组失败
-> 成功：一次性写入所有成员 GridPosition
-> 普通失败：不写任何成员 GridPosition
-> 通过 TransientEventWriter 产生 SubjectDisplacementResult
-> 消费 request
```

当前代码库没有 `SubjectDisplacementSystem` 实现；这段流程只记录迁移前语义，不能作为新增系统依赖。

## 当前边界

```text
旧 SubjectDisplacementSystem 语义不创建或维护 RelationGroup
旧 SubjectDisplacementSystem 语义不直接解释 HardRelationTag
旧 SubjectDisplacementSystem 语义不做多请求排序或仲裁
旧 SubjectDisplacementSystem 语义不处理 PlayerControlTag
旧 SubjectDisplacementSystem 语义不处理 BehaviorRuntime 等待 / 继续执行
旧 SubjectDisplacementSystem 语义不新增事件分发路径
旧 SubjectDisplacementSystem 语义不把 group 当权威事实，只读取 Relation Graph 派生缓存
SubjectDisplacement 不定义 Body lifecycle；当前 Body lifecycle 已由 RelationBodyLifecycleSystem 负责
```

## 下一步

```text
1. 将 SubjectDisplacement request / result 迁移为 BodyMember 位移 request / result。
2. 删除或归档 Subject 命名，避免它扩张成独立领域层。
3. 后续通过独立 proposal 新增 PlayerControlTag，将玩家 8 向输入转换为 Body 位移 request。
4. 后续通过独立 proposal 新增 Behavior VM Runtime，让行为等待 Body 位移 Result 后继续。
5. 后续通过独立 proposal 新增多请求排序、claim / plan 仲裁和完整 Result 回链。
6. 有性能数据后再考虑 Grid occupancy cache，避免每次扫描外部 GridBlockerTag。
```

## 测试清单

```text
SubjectDisplacementRequest_IsConsumedAfterProcessing
SubjectDisplacement_MovesSingleSubjectOnly
SubjectDisplacement_MovesRigidGroupMembers
SubjectDisplacement_ThrowsWhenSubjectBelongsToMultipleRigidGroups
SubjectDisplacement_FailsWhenMemberMissingGridPosition
SubjectDisplacement_DoesNotBlockItself
SubjectDisplacement_ExternalBlockerFailsWholeGroup
SubjectDisplacement_ExternalBlockerBlocksEvenOnOwnOldCell
SubjectDisplacement_MissingSubjectProducesFailureResult
SubjectDisplacement_WaitsWithoutActiveGameplayFlag
```
