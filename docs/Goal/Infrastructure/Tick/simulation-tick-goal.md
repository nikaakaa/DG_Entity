# Simulation Tick 鐩爣

## 鐩爣

寤虹珛涓€濂楀簳灞?tick 璇箟锛岀敤鏉ユ敮鎾戣緭鍏ラ┍鍔ㄣ€佽妭濂忓湴鐗㈠紡鎺ㄨ繘銆佸浐瀹氶鐜囨帹杩涖€佸欢杩熸彁浜ゃ€佺‘瀹氭€ф祴璇曪紝浠ュ強鏈潵缃戠粶鏉冨▉纭銆?
杩欎唤鏂囨。鍙畾涔夌洰鏍囧拰杈圭晫锛屼笉瀹炵幇瀹屾暣缃戠粶銆佸洖婊氬拰琛ㄧ幇灞?tick銆?
## 涓夊眰鍛藉悕

```text
FrameTick
SimulationTick
AuthorityTick
```

鍚箟锛?
```text
FrameTick锛氳〃鐜板眰 / Unity frame / 娓叉煋鍒锋柊
SimulationTick锛氭湰鍦扮帺娉曚笘鐣屾帹杩涘埌绗嚑涓鏁ｉ€昏緫姝?AuthorityTick锛氬閮ㄦ潈濞佺‘璁ゅ埌绗嚑涓€昏緫姝?```

褰撳墠浼樺厛瀹炵幇 `SimulationTick` 鐨勭绾垮拰 `AuthorityTick` 鐨勬渶灏忔暟鎹竟鐣岋紝`FrameTick` 鏆備笉杩涘叆 ECS銆?
## SimulationTick 鐢ㄦ潵鍋氫粈涔?
`SimulationTick` 琛ㄧず鐜╂硶浜嬪疄宸茬粡鎺ㄨ繘鍒扮鍑犱釜绂绘暎閫昏緫姝ャ€?
瀹冧笉鏄?Unity 娓叉煋甯э紝涔熶笉鏄幇瀹炴椂闂淬€?
瀹冪敤浜庯細

```text
缁欒姹傚垎鎵?缁欑郴缁熺绾垮畾椤哄簭
缁欎簨瀹炲彉鍖栨墦鏃堕棿鎴?淇濊瘉鍚?tick 鍐呯‘瀹氭€ф帓搴?鏀拺寤惰繜鎻愪氦
鏀拺 EditMode 鍗曟娴嬭瘯
缁欐湭鏉ュ洖婊氥€侀娴嬨€侀噸鏀鹃鐣欏潗鏍?```

## Tick Pipeline 鐢ㄦ潵鍋氫粈涔?
`TickPipelineEvent` 琛ㄧず鈥滆繖涓€娆?ECS tick 绠＄嚎琚墦寮€鈥濓紝浣嗕笉涓€瀹氳〃绀?`SimulationTick.Value` 鍓嶈繘銆?
闃舵鐢?`TickPipelineFlags` 琛ㄧず锛?
```text
Cleanup锛氬厑璁告竻鐞?/ 寤惰繜鎻愪氦
PassiveSimulation锛氶鐣欑粰琚姩妯℃嫙
ActiveGameplay锛氬厑璁?Domain 涓诲姩鐜╂硶璇锋眰
BehaviorVm锛氶鐣欑粰琛屼负铏氭嫙鏈轰富鍔ㄦ帹杩?Commit锛氶鐣欑粰鎻愪氦 / delta / trace
AdvanceSimulation锛氭帹杩?SimulationTick.Value
```

鍏抽敭杈圭晫锛?
```text
绠＄嚎鍙互杩愯锛屼絾 SimulationTick 涓嶄竴瀹氬墠杩?SimulationTick.Value 鍙湁鍦?AdvanceSimulation flag 涓嬮€掑
绯荤粺蹇呴』鎸夎嚜宸辨秷璐圭殑 flag 鍒ゆ柇鏄惁澶勭悊璇锋眰
tick 鏁板瓧鍙粠 SimulationTick.Value 璇诲彇
TickPipelineEvent 鍙惡甯?Flags / SourceId锛屼笉鎼哄甫 tick 鏁板瓧
```

杩欎娇寰楁殏鍋滅帺娉曟椂浠嶅彲浠ヨ窇 cleanup-only 绠＄嚎锛?
```text
TickPipelineEvent(Cleanup)
-> DeferredDestroy 鍙互娓呯悊鍒版湡瀵硅薄
-> Tree / Behavior VM 涓嶆秷璐逛富鍔ㄧ帺娉曡姹?-> SimulationTick.Value 涓嶅墠杩?```

## Tick Driver

`SimulationTick` 鐨勮涔変笉缁戝畾鏌愪竴绉嶆帹杩涙柟寮忋€?
绗竴闃舵鍏佽杩欎簺 driver锛?
```text
ManualTickDriver锛氭祴璇曘€佽皟璇曘€佸崟姝?InputSteppedTickDriver锛氭敹鍒版湁鏁堟帹杩涜緭鍏ュ悗鎵撳紑 ActiveGameplay + AdvanceSimulation
FixedRateTickDriver锛氭寜鍥哄畾 Hz 鎵撳紑 AdvanceSimulation 绠＄嚎
CleanupTickDriver锛氭殏鍋滄垨鏃犺緭鍏ユ椂鎸佺画鎵撳紑 Cleanup-only 绠＄嚎
```

鎵€鏈?driver 瀵瑰缁熶竴鍐欏叆锛?
```text
TickDriverRequest(Flags, SourceId)
```

`SimulationTickDriverSystem` 姣忔 update 閮戒細鍒涘缓涓€涓唴閮?`TickPipelineRequest`銆?
娌℃湁 driver 璇锋眰鏃讹紝榛樿鐢熸垚锛?
```text
TickPipelineRequest(Flags = Cleanup, SourceId = 0)
```

driver 璇锋眰鍙敼鍙樻湰娆?pipeline 鐨勮涔夛紝涓嶅喅瀹?pipeline 鏄惁瀛樺湪銆?
鍚堝苟瑙勫垯锛?
```text
Flags 浣跨敤 OR 鍚堝苟
SourceId 鍙栬緝灏忚€?鍚屼竴 Unity update 鍙敓鎴愪竴涓?TickPipelineRequest
```

`SimulationTickSystem` 鍙秷璐瑰唴閮?`TickPipelineRequest`锛屼笉璐熻矗涓氬姟鏉ユ簮浠茶銆?
鑺傚鍦扮墷寮忔垨浠ョ帺瀹惰緭鍏ヤ负鍑嗙殑鐜╂硶锛屽簲浼樺厛浣跨敤 `InputSteppedTickDriver`銆?
娌℃湁鏈夋晥鎺ㄨ繘杈撳叆鏃讹細

```text
SimulationTick 涓嶅墠杩?鐜╂硶鏉冨▉浜嬪疄涓嶅彉鍖?FrameTick 鍙互缁х画椹卞姩 idle銆乁I銆佺矑瀛愬拰琛ㄧ幇
榛樿 Cleanup-only 绠＄嚎缁х画澶勭悊鍩虹璁炬柦娓呯悊
```

濡傛灉闇€瑕佺帺瀹朵笉鍔ㄤ絾涓栫晫缁х画鍔紝搴旀樉寮忓紩鍏ョ瓑寰?/ 鑷姩鎺ㄨ繘 driver锛岃€屼笉鏄涓栫晫鍋峰伔鎸?frame 鏇存柊銆?
## 褰撳墠娑堣垂鑰呰鍒?
```text
TreeLifecycleSystem
-> 娑堣垂 ActiveGameplay
-> 鏃?ActiveGameplay 鏃?Tree 璇锋眰淇濈暀

DeferredDestroySystem
-> 娑堣垂 Cleanup
-> 鏃?Cleanup 鏃?DestroyRequest / PendingDestroy 淇濈暀
-> RequestedTick / DestroyOnTick / EntityDestroyedEvent.Tick 璇诲彇 SimulationTick.Value

Behavior VM Runtime
-> 鏈潵娑堣垂 BehaviorVm
-> Cleanup-only / PassiveSimulation 涓嶄富鍔ㄦ帹杩涜涓?```

## AuthorityTick

`AuthorityTick` 琛ㄧず澶栭儴鏉冨▉纭鍒板摢涓€涓€昏緫姝ャ€?
鍗曟満鎴栨湇鍔″櫒鏉冨▉ World 涓細

```text
AuthorityTick 鍙互绛変簬 SimulationTick
```

瀹㈡埛绔娴?World 涓細

```text
SimulationTick 鍙兘宸茬粡棰勬祴鍒?N
AuthorityTick 鍙兘鍙‘璁ゅ埌 N - k
```

鍥犳 Domain 鍜?Service 鐨勬湰鍦版帹杩涗笉鐩存帴绛夊緟 `AuthorityTick`銆?
`AuthorityTick` 鐨勮亴璐ｆ槸锛?
```text
纭
瀵归綈
鍥炴粴
閲嶆斁
鍒嗘妫€娴?```

涓嶆槸鏇夸唬 `SimulationTick`銆?
## DeferredDestroy 瑙勫垯

`DeferredDestroy` 璺熼殢褰撳墠 World 鐨?`SimulationTick`锛屼絾鍙湪 tick pipeline 鍖呭惈 `Cleanup` 鏃舵秷璐广€?
瑙勫垯锛?
```text
DestroyRequest 鍦?SimulationTick N 涓?Cleanup 闃舵琚鐞?-> 鍙?EntityDestroyingEvent(Tick = N)
-> 鐩爣鍔?PendingDestroy
-> 鐩爣鍔?DestroyOnTick(Value = N + 1)
-> 鍒?SimulationTick N + 1 涓?Cleanup 闃舵鏃剁湡姝?DestroyEntity
-> 鍙?EntityDestroyedEvent(Tick = N + 1)
```

杩欎繚璇佸悓 tick 鍙彂閿€姣佸墠閫氱煡锛屼笉鐪熸閿€姣侊紝缁欏閮ㄧ郴缁熺暀涓嬫竻寮曠敤绐楀彛銆?
## 纭畾鎬ц鍒?
鍚屼竴涓?`SimulationTick` 鍐呬笉鑳戒緷璧?ECS query 椤哄簭銆?
鎺ㄨ崘鎺掑簭锛?
```text
Tick asc
Priority desc
StableEntityId asc
RequestSequence asc
```

闅忔満鏁拌鍒欙細

```text
鐜╂硶閫昏緫涓嶇洿鎺ヤ娇鐢?UnityEngine.Random
浣跨敤 MatchSeed + SimulationTick + StableEntityId 娲剧敓闅忔満鏁?```

闅忔満鏁版淳鐢熶笉鏄涓€闃舵瀹炵幇鑼冨洿锛屼絾蹇呴』浣滀负鍚庣画杈圭晫淇濈暀銆?
## Tradeoff

鏀剁泭锛?
```text
鐜╂硶涓栫晫涓嶈 Unity Update / FixedUpdate 闅愬紡椹卞姩
鏆傚仠鐜╂硶鏃朵粛鍙互杩愯 cleanup / 琚姩闃舵
杈撳叆椹卞姩鐜╂硶鍜岃妭濂忓湴鐗㈠紡鎺ㄨ繘鏇磋嚜鐒?璇锋眰銆佷徊瑁併€丆ommit銆乀race 鏈夌粺涓€鏃堕棿鍧愭爣
EditMode 娴嬭瘯鍙互鍗曟鎺ㄨ繘
DeferredDestroy 鍙互鏄庣‘鍖哄垎閫氱煡 tick 鍜屾彁浜?tick
鏈潵棰勬祴銆佸洖婊氥€佹湇鍔″櫒纭鏈夊熀纭€
```

鎴愭湰锛?
```text
绯荤粺涓嶈兘鐪嬪埌璇锋眰灏遍殢鎰忓啓浜嬪疄
闇€瑕佺淮鎶?tick 鐢熷懡鍛ㄦ湡鍜岀郴缁熼樁娈?flag
Unity frame 鍒扮帺娉?tick 涔嬮棿闇€瑕?driver 閫傞厤
琛ㄧ幇灞傝鍜岀帺娉曞眰鍒嗙
瀹炴椂鐜╂硶闇€瑕侀澶栧鐞嗗浐瀹氭闀挎垨杩藉抚
```

缁撹锛?
```text
瀵瑰綋鍓嶉」鐩敹鐩婂ぇ浜庢垚鏈€?Tree銆佽姹傘€佷徊瑁併€佽涓哄悗鏋滄眰瑙ｃ€丆ommit銆乀race 閮介渶瑕佺粺涓€鐨勭鏁ｆ潈濞佸潗鏍囧拰绠＄嚎鎺堟潈銆?```

## 绗竴闃舵 DoD

```text
瀛樺湪 SimulationTick singleton
瀛樺湪 AuthorityTick 鏈€灏忔暟鎹竟鐣?瀛樺湪 TickPipelineFlags
driver 瀵瑰鍙?TickDriverRequest
SimulationTickDriverSystem 姣忔 update 閮界敓鎴?TickPipelineRequest
娌℃湁 driver 璇锋眰鏃讹紝TickPipelineRequest 榛樿涓?Cleanup
SimulationTickSystem 鍙秷璐?TickPipelineRequest
AdvanceSimulation flag 鎺ㄨ繘 SimulationTick.Value
SimulationTickSystem 鍙?TickPipelineEvent(Flags, SourceId)
TickPipelineEvent 涓嶆惡甯?tick 鏁板瓧
Domain / Service / Commit 绯荤粺鍙湪 TickPipelineEvent 瀛樺湪鏃惰繘鍏?tick group
鍏蜂綋绯荤粺鍐嶆寜 TickPipelineEvent.Flags 鍒ゆ柇鏄惁娑堣垂璇锋眰
DeferredDestroy 涓嶅啀浣跨敤 fallbackTick
DestroyRequest 鍦?N tick 鏍囪锛孨 + 1 tick 鎵嶇湡姝ｉ攢姣?EntityDestroyingEvent / EntityDestroyedEvent 甯?tick
Path 鏂囨。璁板綍 Tick 涓?DeferredDestroy / Tree / Behavior VM 鐨勪緷璧栧叧绯?```

## 鑷姩娴嬭瘯鑼冨洿

浣跨敤 Unity TestFramework锛屼紭鍏?EditMode銆?
寤鸿娴嬭瘯锛?
```text
SimulationTickSystem_CreatesDefaultSimulationTick
AuthorityTick_CanBeStoredSeparatelyFromSimulationTick
SimulationTickSystem_AdvanceFlagIncrementsByOneAndConsumesRequest
SimulationTickSystem_CleanupOnlyRunsPipelineWithoutAdvancingSimulationTick
TickDriverSystem_NoDriverRequest_CreatesCleanupPipelineRequest
TickDriverSystem_MergesDriverRequestsAndCreatesInternalRequest
SimulationTickSystem_MultipleInternalPipelineRequestsAdvanceOnlyOneTick
EventCleanupSystem_DestroysTickPipelineEvent
AttachRequest_DefaultCleanupTickDoesNotConsumeRequest
DeferredDestroySystem_DefaultCleanupPipelineCanMarkPendingDestroy
DeferredDestroySystem_WaitsWithoutCleanupFlag
DestroyRequest_AddsPendingDestroyAtCurrentSimulationTick
PendingDestroy_DoesNotDestroyOnRequestTick
PendingDestroy_DestroysOnDestroyOnTick
EntityDestroyedEvent_UsesDestroyOnTick
```

## 鎵嬪姩绔埌绔獙璇?
```text
1. 鍦ㄦ祴璇曞満鏅垨璋冭瘯鍏ュ彛涓垱寤轰竴涓彲閿€姣佸疄浣?2. 纭褰撳墠 SimulationTick = N
3. 鍙戝嚭 DestroyRequest
4. 鎵撳紑 Cleanup tick pipeline
5. 瑙傚療瀹炰綋浠嶅瓨鍦紝骞跺甫 PendingDestroy / DestroyOnTick(N + 1)
6. 瑙傚療 EntityDestroyingEvent(Tick = N)
7. 鎺ㄨ繘鍒?SimulationTick N + 1 骞舵墦寮€ Cleanup tick pipeline
8. 瑙傚療瀹炰綋琚攢姣?9. 瑙傚療 EntityDestroyedEvent(Tick = N + 1)
10. 鍙?Cleanup-only pipeline锛岀‘璁?SimulationTick 涓嶈嚜鍔ㄥ墠杩?11. 鍦ㄦ棤 ActiveGameplay 鐨勭绾夸笅鍙?TreeAttachRequest锛岀‘璁よ姹備繚鐣?```

## 鏆備笉澶勭悊

```text
瀹屾暣 FrameTick 琛ㄧ幇绯荤粺
瀹屾暣缃戠粶鍗忚
瀹屾暣棰勬祴鍥炴粴
tick overflow
澶嶆潅 fixed timestep accumulator
璺?World tick 鍚屾
鐜╂硶闅忔満鏁板畬鏁村疄鐜?```
