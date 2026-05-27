# Runtime Folder Layout 璺緞

## 鐩殑

璁板綍 AOT 杩愯鏃朵唬鐮佺殑褰撳墠鐩綍甯冨眬锛岃浠ｇ爜鐩綍浼樺厛琛ㄨ揪瑁呰浇杈圭晫鍜屽洓灞傛灦鏋勮竟鐣岋紝鑰屼笉鏄紭鍏堣〃杈?DOTS 鐨?Component / System / Authoring / Baker 鎶€鏈舰鎬併€?
## 褰撳墠浠ｇ爜璺緞

```text
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/DG_ECS_Client.ECS.asmdef
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Infrastructure
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Domain
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Service
Client/DG_ECS_Client/Assets/Game/Runtime/AOT/Presentation
```

## 褰撳墠缁撴瀯

```text
Runtime/AOT
  Infrastructure
    Math
    Tick
      Components
      Systems
    Event
      Components
      Systems
    Destroy
      Components
      Systems

  Domain
    Core
      Components
    Grid
      Components
      Systems
    Relation
      Tree
        Components
        Systems
      Graph
        Components
        Systems
      Body
        Components
        Systems
      Protocol
        Components
        Systems

  Service
    Behavior
      Pipeline
        Runtime
        Request
        Policy
        Resolver
        Claim
        Consequence
        Plan
        Commit
        Result
        Presentation
        Systems
      Modules
        Movement
          Core
          Grid
        MovePush
    Gameplay
      Effect
        Components
        Spec
        Systems

  Presentation
    Materialization
      Components
      Systems
    Debug
      Components
      Systems
      Authoring
      MonoBehaviours
    PrefabCatalog
      Authoring
      Bakers
```

## 杈圭晫瑙勫垯

```text
瑁呰浇杈圭晫 -> 棰嗗煙灞?-> 棰嗗煙妯″潡 -> 瀹炵幇褰㈡€?```

`ECS` 鏄綋鍓嶇▼搴忛泦鍜屽疄鐜版妧鏈紝涓嶅啀浣滀负 AOT 杩愯鏃朵唬鐮佺殑椤跺眰鐩綍銆?
Behavior 褰撳墠鎶婄ǔ瀹氫富閾捐矾鏀惧湪 `Service/Behavior/Pipeline`锛屾妸鍏蜂綋琛屼负鏃忔斁鍦?`Service/Behavior/Modules`銆俙Pipeline` 缁х画鎷ユ湁 Runtime / Request / Policy / Resolver / Claim / Consequence / Plan / Commit / Result / Presentation / Systems 绛夌粺涓€濂戠害锛沗Request/Lifecycle` 淇濈暀 request terminal 鍒?result 鐨勭敓鍛藉懆鏈熺郴缁燂紝`Result` 淇濆瓨璺?tick result 鐘舵€佸拰 runtime resume 绯荤粺銆俙Modules` 鍙兘浣滀负鍏蜂綋琛屼负鏃忕殑 adapter / producer / handler 鎺ュ叆鍏变韩 Pipeline锛屼笉鑳芥柊澧炵鏈?Commit銆佺鏈?ResultLifecycle銆丮otion queue銆丒ventBus 鎴栫嫭绔?TickPipeline 鍏ュ彛銆?
Movement 褰撳墠鍙垱寤?`Modules/Movement/Core`銆乣Modules/Movement/Grid` 鍜?`Modules/Movement/MovePush`銆俉ind / Conveyor 绛夊悗缁?movement source 鍙湪 Goal / Path 涓綔涓烘墿灞曟柟鍚戣褰曪紝娌℃湁鍒涘缓绌鸿繍琛屾椂浠ｇ爜鐩綍銆?
HotUpdate 褰撳墠鍙綔涓烘湭鏉ヨ杞借竟鐣岄鐣欍€傚畠鍙互鍦ㄦ湭鏉ユ彁渚涢厤缃€佽鍒欒〃銆乂M 鎸囦护鏁版嵁鍜岃〃鐜伴厤缃紝浣嗕笉鑳界粫杩?AOT 鐨?Request / Resolver / Claim / Plan / Commit / Domain Fact 閾捐矾鐩存帴鍐欐潈濞佷簨瀹炪€?
Gameplay Effect 当前位于 `Service/Gameplay/Effect`，与 `Service/Behavior` 并列。GE 是持续玩法状态路径，不放进 Behavior Pipeline 或 Modules，也不创建第二套 TickPipeline 入口。GE port 具体 catalog 位于 `Service/Gameplay/Port`，GE 到 Relation 的批准 bridge 位于 `Service/Gameplay/RelationBridge`，只作为 Service/Gameplay adapter 接入 Relation Protocol。

## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：目录布局需要保持 `DG_ECS_Client.ECS` 程序集身份和测试程序集引用稳定。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：SimulationTick 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\math-utility-path.md：Runtime Math Utility 当前代码路径遵守 AOT 四层目录布局，并位于 `Infrastructure/Math`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Transient Event 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Deferred Destroy 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Grid Spatial Index 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Relation Tree 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Relation Graph 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Relation Body 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Contribution Reducer 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 约束 Service/Gameplay、Service/Behavior、Domain/Relation 和 Presentation 的连接方式，并遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Effect`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\relation-port-bridge-path.md：GE Port Relation Bridge 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Port` 与 `Service/Gameplay/RelationBridge`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation Layer 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug Utility 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 位于 `Runtime/AOT/Presentation/Debug/MonoBehaviours`，遵守 AOT 四层目录布局。
## 依赖了谁

- D:\Unity_Project_1\DG_Entity\docs\Path\Build\ecs-assembly-reference-path.md：目录布局需要保持 `DG_ECS_Client.ECS` 程序集身份和测试程序集引用稳定。

## 被谁依赖

- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Tick\simulation-tick-path.md：SimulationTick 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\math-utility-path.md：Runtime Math Utility 当前代码路径遵守 AOT 四层目录布局，并位于 `Infrastructure/Math`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Event\transient-event-path.md：Transient Event 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Infrastructure\Destroy\deferred-destroy-path.md：Deferred Destroy 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Grid\grid-spatial-index-path.md：Grid Spatial Index 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\tree-path.md：Relation Tree 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-graph-path.md：Relation Graph 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\body-path.md：Relation Body 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Domain\Relation\relation-protocol-path.md：Relation Protocol 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-vm-runtime-path.md：Behavior Runtime 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-consequence-plan-path.md：Behavior Consequence Plan 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-movement-reducer-path.md：Movement Reducer 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\behavior-commit-path.md：Behavior Commit 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Behavior\move-push-business-path.md：Move / Push 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\gameplay-pipeline-contract-path.md：Gameplay Pipeline Contract 约束 Service/Gameplay、Service/Behavior、Domain/Relation 和 Presentation 的连接方式，并遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Service\Gameplay\Effect\gameplay-effect-path.md：Gameplay Effect 当前代码路径遵守 AOT 四层目录布局，并位于 `Service/Gameplay/Effect`。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\presentation-layer-path.md：Presentation Layer 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\runtime-debug-imgui-console-path.md：Runtime Debug Utility 当前代码路径遵守 AOT 四层目录布局。
- D:\Unity_Project_1\DG_Entity\docs\Path\Presentation\debug-player-control-path.md：Debug PlayerControl 位于 `Runtime/AOT/Presentation/Debug/MonoBehaviours`，遵守 AOT 四层目录布局。
## 楠岃瘉鏂瑰紡

```text
1. Unity Project 绐楀彛涓?Runtime/AOT 椤跺眰鍖呭惈 Infrastructure / Domain / Service / Presentation銆?2. Runtime/AOT 涓嬩笉鍐嶄娇鐢?ECS/Component銆丒CS/System銆丒CS/Authoring銆丒CS/Baker 浣滀负涓昏鍏ュ彛銆?3. `Service/Behavior` 涓嬪彧淇濈暀 `Pipeline` 鍜?`Modules` 涓や釜杩愯鏃朵唬鐮佸叆鍙ｃ€?4. `Service/Behavior/Pipeline` 涓嬭兘鐪嬪埌 Runtime / Request / Policy / Resolver / Claim / Consequence / Plan / Commit / Result / Presentation / Systems銆?5. `Service/Behavior/Modules/Movement` 涓嬭兘鐪嬪埌 Core / Grid / MovePush锛屼笖娌℃湁 Wind / Conveyor 绌虹洰褰曘€?6. DG_ECS_Client.ECS 绋嬪簭闆嗗悕淇濇寔涓嶅彉锛孍ditMode 娴嬭瘯绋嬪簭闆嗕粛鑳藉紩鐢ㄨ繍琛屾椂浠ｇ爜銆?7. 鍏ㄩ噺 EditMode 娴嬭瘯閫氳繃銆?```
