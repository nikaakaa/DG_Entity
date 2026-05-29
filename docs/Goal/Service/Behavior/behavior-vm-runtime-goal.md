# 琛屼负 VM 杩愯鏃剁洰鏍?
## 鐩爣

寤虹珛涓€濂楃敤浜庤涓烘墽琛岀殑杩愯鏃舵ā鍨嬨€?
杩欏妯″瀷鐨勬湰璐ㄤ笉鏄厛鍋氬鏉傚瓧鑺傜爜锛岃€屾槸锛?
```text
鍙殏鍋?鍙仮澶?鍙瓑寰呬笘鐣岀粨鏋?鍙鎵撴柇
鍙褰曡皟鐢ㄦ爤
鏈潵鍙簭鍒楀寲鍜屽洖鏀?```

涓€鍙ヨ瘽瀹氫箟锛?
```text
琛屼负杩愯鏃舵槸 GA-like 鐨勬妧鑳?/ 琛屼负绋嬪簭鍗忕▼鐘舵€佹満銆?```

瀹冭礋璐ｈ〃杈锯€滆涓烘墽琛屽埌鍝噷浜嗏€濓紝涓嶈礋璐ｇ洿鎺ユ敼涓栫晫浜嬪疄銆?
## 褰撳墠宸茬‘璁ゅ喅绛?
```text
BehaviorRuntime 绫讳技 UE GAS 涓?GA 鐨勮繍琛屾椂鑱岃矗锛?瀹冭礋璐ｆ妧鑳?/ 琛屼负瀹炰緥鎬庝箞鎵ц銆佹墽琛屽埌鍝噷銆佺瓑寰呬粈涔堛€佸浣曟仮澶嶃€?
GE-like effect / commit 涓嶅睘浜?BehaviorRuntime锛?鎵ｈ銆乥uff銆佷綅绉汇€佸叧绯诲彉鏇淬€侀攢姣佺瓑鏉冨▉浜嬪疄蹇呴』鐢卞悗缁?Effect / Commit / Domain 绯荤粺鍐欏叆銆?```

搴曞眰涓昏涓嶆槸鈥滆涓烘爲鈥濓紝鑰屾槸锛?
```text
BehaviorDefinition = 绗竴鐗?ECS entity + buffer 琛ㄨ揪锛屽悗缁帴 Luban / 閰嶇疆鐢熸垚鐨勬妧鑳芥垨琛屼负瀹氫箟
BehaviorRuntime = 鏌愪釜瀹氫箟鐨勪竴娆℃墽琛屽疄渚?BehaviorStackFrame = 杩欐鎵ц鐨勬仮澶嶇幇鍦?BehaviorRequest / BehaviorResult = yield / resume 鍥為摼
```

Behavior Propagation Resolver 鏄?request 涔嬪悗鐨勭嫭绔?Service 灞傦細

```text
BehaviorRequest
-> 鎼哄甫 RequestId / Runtime / Owner / Anchor / Actor / Target / RequestTypeId / CreatedTick
-> 鐢?ECS marker 鎴栭厤缃敓鎴愮殑澹版槑鏄惧紡閫夋嫨 resolver strategy銆乻cope / group / cache 鍜?EdgeFilter
-> 璇诲彇 Relation Tree / Graph / Body / Grid 绛?public facts 鎴栭瀹氫箟娲剧敓瑙嗗浘
-> 鍦ㄥ師 request entity 涓婅緭鍑?resolver result 鍜?candidate
```

Resolver 鍙妸 Actor / Target 瑙ｆ瀽鎴愬€欓€夊璞°€傛垚鍔熻В鏋愪笉浠ｈ〃琛屼负瀹屾垚锛屼篃涓嶅敜閱?VM锛涘け璐ヨВ鏋愬彧鎶?request 鏍囪涓?terminal / failed resolve锛屾渶缁?`BehaviorResult` 鐢?request-result lifecycle 缁熶竴鍙戝嚭銆?
`Scope` 鍦ㄨ涓虹洰鏍囪涔変腑涓嶆槸鐙珛棰嗗煙灞傦紝涔熶笉鍙瓑浜?Body scope銆傚畠琛ㄧず琛屼负瑙ｆ瀽鏃堕€夋嫨鐨勪綔鐢ㄥ煙銆乬roup 鎴栨淳鐢?cache銆傝涓轰晶鍙互澶嶇敤 Domain / Service 宸茬粡 materialize 鐨?group / Body / incident index / spatial index锛屼篃鍙互鐢辩壒瀹?resolver strategy 鑷瑙ｆ瀽鍊欓€夈€傞瀹氫箟 group / cache 鏄淳鐢熻鍥撅紝涓嶆槸鏉冨▉浜嬪疄锛涙潈濞佷簨瀹炰粛鏉ヨ嚜 Tree銆丟raph銆丟rid銆丅ody source銆丆ommit 鎴栧叿浣撹鍒欑郴缁熴€?
琛屼负鏍戙€丄I selector銆乨ecorator銆乮f 鏉′欢璇箟灞炰簬鍚庣画涓婂眰琛ㄨ揪鎴栨硾鍨嬫爲绯荤粺銆傚畠浠互鍚庡彲浠ョ紪璇?/ 缈昏瘧鍒板悓涓€濂?BehaviorDefinition / Runtime / Stack / Request / Result 鎺ュ彛锛屼絾涓嶆槸绗竴鐗堝簳灞傞粯璁ゆā鍨嬨€?
杩愯鏍堝繀椤诲瓨鍦?runtime entity 涓婏細

```text
Entity(runtime)
  BehaviorRuntime { Owner, Anchor, State }
  BehaviorRuntimeId
  BehaviorDefinitionRef
  BehaviorRequestSequence
  DynamicBuffer<BehaviorStackFrame>
```

涓嶆妸鏍堝瓨鍦?Owner銆乀ile 鎴栧叾浠栦笘鐣屽疄浣撲笂銆侽wner / Anchor 鍙敤浜庡綊灞炪€佺敓鍛藉懆鏈熷拰绌洪棿閿氱偣锛涗竴涓?Owner 鍙互鍚屾椂鎷ユ湁澶氫釜 runtime銆?
鎺ㄨ繘绛栫暐鏉ヨ嚜閰嶇疆锛?
```text
SameTick
NextTick
WaitTicks
WaitRequest
Finish
Fail
```

鍚?tick 鏄惁缁х画涓嶆槸鍏ㄥ眬鍥哄畾瑙勫垯锛岃€岀敱鏍堥《 step 绛栫暐鍜岀‘瀹氭€ч绠楀喅瀹氥€傚繀椤绘湁 runtime 绾у拰 world 绾ф渶澶ф帹杩涙鏁帮紝閬垮厤閰嶇疆閿欒瀵艰嚧鏃犻檺寰幆銆?
RequestId 闇€瑕佷负纭畾鎬ч鐣欙細

```text
BehaviorRuntimeId = BehaviorStartRequest 鎼哄甫
BehaviorRequestId = BehaviorRuntimeId + LocalSequence
```

`SimulationTick` 鍙互浣滀负鎺掑簭 / 璋冭瘯瀛楁锛屼絾涓嶄綔涓哄敮涓€鎬ф牳蹇冦€備笉瑕佺敤闅忔満鏁般€丟UID 鎴?Unity Entity.Index 鍋氶暱鏈熺ǔ瀹?id銆?
## 鏍稿績缁撹

琛屼负杩愯鏃舵寜涓嬮潰鐨勪富绾垮伐浣滐細

```text
Runtime / Request
-> Resolver
-> Claim Arbitration
-> Consequence Resolve
-> Plan Arbitration
-> Commit
-> Result Lifecycle
-> Runtime 鎸夐厤缃户缁垨璺宠浆
```

`RequestDeclaration`銆丷esolver declaration / count reset銆乣ClaimMapping` 鍜?`TagPolicy` 閮芥槸杩欐潯涓荤嚎閲岀殑鍐呴儴 stage 鎴?adapter銆傚畠浠彲浠ョ敤 system group 琛ㄨ揪 DOTS 椤哄簭锛屼絾涓嶈兘鍙樻垚鏂扮殑琛屼负鍏ュ彛銆佷簨瀹炴潵婧愭垨骞惰涓诲眰銆?
浠ｇ爜鐩綍涓婏紝绋冲畾涓婚摼璺綊灞?`Service/Behavior/Pipeline`锛屽叿浣撹涓烘棌褰掑睘 `Service/Behavior/Modules`銆侻odules 鍙兘閫氳繃鍏变韩 request銆乺esolver銆乧laim銆乧onsequence銆乸lan銆乧ommit 鍜?result lifecycle 濂戠害鎺ュ叆 Pipeline锛屼笉鑳芥嫢鏈夌鏈?TickPipeline銆丆ommit銆丷esultLifecycle銆丒ventBus 鎴?Motion queue銆?
琛屼负 VM 鍙互鍐欒嚜宸辩殑杩愯鏃剁姸鎬侊細

```text
褰撳墠鎵ц姝ラ
璋冪敤鏍?灞€閮ㄥ彉閲?绛夊緟鐨勮姹?绛夊緟瓒呮椂
琛屼负鐘舵€?```

琛屼负 VM 涓嶇洿鎺ュ啓鏉冨▉涓栫晫浜嬪疄锛?
```text
GridPosition
Health
TreeChild
HardConnection
RopeConnection
BodyMember
Body lifecycle
PendingDestroy
GameplayTag
GameplayEffect
```

鏉冨▉浜嬪疄鍙兘鐢卞搴旂殑鎻愪氦绯荤粺鍐欏叆銆?
## GA Program 鎺у埗娴佽竟鐣?
琛屼负鎺у埗璇彞灞炰簬 `Behavior Program Runtime`锛屼笉鏄澶栧眰锛屼篃涓嶆槸 AI / 琛屼负鏍戦粯璁ゆā鍨嬨€?
瀹冭瑙ｅ喅鐨勬槸 GA-like 鎶€鑳?/ 琛屼负绋嬪簭鏀跺埌 `BehaviorResult` 鍚庝笅涓€姝ヨ蛋鍝噷锛?
```text
BehaviorResult
-> BehaviorResultResolveSystem 鍖归厤绛夊緟涓殑 runtime
-> runtime 璁板綍 LastResult
-> BehaviorProgramRuntimeAdvanceSystem 鎸?ResultTransition 鏇存柊 StepIndex
-> runtime 缁х画銆佺瓑寰呫€佺粨鏉熸垨澶辫触
```

鎺у埗娴佷笉鏀惧湪涓嬮潰杩欎簺闃舵锛?
```text
Resolver锛氬彧瑙ｆ瀽 target / scope / group / cache 鍊欓€?Claim Arbitration锛氬彧瑁佸喅璧勬簮閿?winner / loser
Behavior Consequence Resolve锛氬彧姹傝В request 鍦ㄤ笘鐣屼腑鐨勫悗鏋?Commit锛氬彧鍐欐潈濞佷簨瀹炲苟鎶?request 鏍囪涓?terminal锛屾渶缁?result 鐢?request-result lifecycle 缁熶竴浜у嚭锛汿race 鍙﹁璁捐
Presentation锛氬彧璇讳簨瀹炲拰 cue
```

绗竴鐗堟帶鍒惰鍙ヤ笉鍋氶€氱敤 AI锛屼笉鍋?selector / decorator / blackboard锛屼笉鍋氬瓧绗︿覆鑴氭湰瑙ｉ噴鍣ㄣ€傛帹鑽愬彧鍋?Burst-friendly 鐨勭函鏁版嵁 step / transition锛?
```text
BehaviorStep
  Op = WaitTicks / EmitRequestAndWait / BranchOnLastResult / Jump / Finish / Fail
  DefaultNextStepIndex
  RequestTypeId
  Priority
  Params

BehaviorLastResult
  RequestId
  ResultClassId
  ReasonId
  Tick

BehaviorResultTransition
  FromStepIndex
  ResultClassId
  ReasonMatchMode = Exact / Any
  ReasonId
  NextStepIndex
```

`BehaviorLastResult` 鏄?`BehaviorRuntimeEntity` 涓婄殑 runtime-local latest request answer register銆傚畠鍙睘浜庡彂璧?request 鐨?runtime锛屼笉鏄?owner / world entity 涓婄殑浜嬪疄锛屼笉鎻愪緵缁欏叾浠?runtime 鍏变韩璇诲彇锛屼篃涓嶆槸澶氬巻鍙?result slot銆備笅涓€娆?matching request result 浼氳鐩栨棫鍊硷紱`BranchOnLastResult` 璇诲彇瀹冧絾涓嶆竻闄ゅ畠銆?
`ReasonId` 鏄繍琛屾椂鍒嗘敮涓婚敭锛宍FixedString Reason` 鍙綔涓鸿皟璇?/ Trace 鏂囨湰銆俛ny reason 蹇呴』鐢辨樉寮?`ReasonMatchMode = Any` 琛ㄨ揪锛屼笉鑳界户缁 `ReasonId = 0` 鍚屾椂鎵挎媴 `None` 鍜?wildcard銆傝繖鏍锋柊澧?GA 琛屼负鏃讹紝娴佺▼缁勫悎浼樺厛鏉ヨ嚜閰嶇疆鎴栧悗缁紪杈戝櫒鐢熸垚鐨勬暟鎹紱鍙湁鏂板涓栫晫鍚庢灉銆乺esolver銆乧laim 鎴?commit 瑙勫垯鏃舵墠闇€瑕佹柊澧?C# 绯荤粺銆?
## 涓轰粈涔堜笉鏄瘡 tick 浠庡ご璺?
姣?tick 浠庡ご璺戦€傚悎绠€鍗?AI锛?
```text
姣忎釜 tick 閲嶆柊鐪嬩笘鐣?閲嶆柊鍒ゆ柇瑕佷笉瑕佺Щ鍔?閲嶆柊鍒ゆ柇瑕佷笉瑕佹敾鍑?閲嶆柊鍙戣姹?```

浣嗗畠涓嶉€傚悎涓嬮潰杩欎簺琛屼负锛?
```text
钃勫姏 3 tick
鎸佺画鏂芥硶
绛夊緟绉诲姩缁撴灉
绛夊緟鍛戒腑缁撴灉
绛夊緟鍏嶇柅缁撴灉
绛夊緟鍔ㄧ敾绐楀彛
琚墦鏂悗杩涘叆澶辫触鍒嗘敮
澶氫釜瀛愯涓哄苟琛?```

杩欎簺琛屼负闇€瑕佽浣忔墽琛岃繘搴︺€?
鍥犳绗竴闃舵鐩爣涓嶆槸瀹屾暣 VM 鎸囦护闆嗭紝鑰屾槸鍏堝缓绔嬶細

```text
琛屼负杩愯鏃?entity
琛屼负鐘舵€?绛夊緟璇锋眰鍜岀粨鏋滃洖閾?璺?tick 鎸佺画鐘舵€?鎵撴柇杈圭晫
```

## 鍒嗛樁娈垫惌寤洪『搴?
琛屼负灞備笉瑕佷綔涓轰竴涓ぇ change 涓€娆″疄鐜般€傛帹鑽愭寜涓嬮潰鐨勫瓙灞傞€愭钀藉湴锛屾瘡灞傚彧璇佹槑涓€涓绾︼細

```text
1. Runtime Kernel v0
   鍙瘉鏄?runtime 鍙互绛夊緟 RequestId锛屽苟鍦?BehaviorVm tick 涓鍖归厤 Result 鍞ら啋銆?
2. Behavior Program Runtime Foundation
   瀹氫箟 GA-like 鎶€鑳?/ 琛屼负绋嬪簭杩愯鏃躲€佽繍琛屾爤銆侀厤缃帹杩涚瓥鐣ャ€佺‘瀹氭€?RequestId 鍜?request/result yield-resume銆?
3. Behavior Request / Result Lifecycle
   瀹氫箟璇锋眰缁撴灉鐨?consumed / stale / cleanup 鐢熷懡鍛ㄦ湡锛岄伩鍏?Result 闀挎湡鍫嗙Н銆?
3.5. Behavior Service Stage Boundary
   琛屼负鏈嶅姟涓婚摼鍙繚鐣?Runtime / Request銆丷esolver銆丆laim銆丆onsequence Resolve銆丳lan Arbitration銆丆ommit銆丷esult Lifecycle 涓冧釜涓婚樁娈点€俁equest declaration 灞炰簬 Runtime / Request 鍐呴儴 stage锛汻esolver declaration / count reset 灞炰簬 Resolver 鍐呴儴鏍￠獙锛汣laim mapping 灞炰簬 Claim 鍐呴儴 candidate build锛汿ag policy 灞炰簬 Runtime / Request 鐨?request gate / execution policy銆?
4. Behavior Propagation Resolver v0
   鐩存帴娑堣垂 `BehaviorRequest`锛屾妸 Actor / Target 鎸夋樉寮?strategy marker / Body scope marker / EdgeFilter marker 瑙ｆ瀽鍒?resolver candidate銆傜涓€鐗堟敮鎸?TargetScopedBody 鍜?IncidentEdgeScopedBody锛屼笉瑙ｆ瀽 Grid 鐩爣锛屼笉鍋?claim / arbitration / motion銆?
5. Claim Candidate
   鏍规嵁 request 璇箟銆侀厤缃拰瑙ｆ瀽缁撴灉鍒楀嚭 ActionSlot / CastSlot / WeaponSlot / RotationSlot / InteractionSlot 绛夋樉寮忕嫭鍗犳墽琛岃祫婧愰攣鍊欓€夈€傜洰鏍囨牸銆佸啓浜嬪疄銆丮oveTarget銆乵ovement 鍚堟垚銆乤ttribute modifier 鍜?tag 鏈€缁堝啓鍏ヤ笉鍦?Claim 閲岃〃杈撅紝蹇呴』杩涘叆 Consequence / Movement Contribution Reducer 或 GameplayEffect / Aggregator / Plan / Commit銆?
6. Claim Arbitration v0
   瀵瑰€欓€?claim 鍋氱‘瀹氭€ц鍐筹紝杈撳嚭 AcceptedIntent 鎴?RejectedResult銆?
7. Behavior Tag Gate / Interrupt Policy
   瀹氫箟 granted / blocked-by / interrupt-by / removed tag 绛栫暐杈圭晫銆傜涓€鐗堝彧璇荤瓥鐣ュ拰 observed tag 瑙嗗浘锛屼笉鍐欐潈濞?GameplayTag锛屼笉瀹炵幇瀹屾暣 effect銆?
8. Rigid Move Consequence Resolve v0
   鍙仛 RigidBodyScopeTag 鐨勭鏁ｆ牸浣嶇Щ鍚庢灉姹傝В锛屼笉鍋?rebound / rope锛屼笉鏂板鐙珛 Motion 灞傘€侻ovement 鏄?Behavior Consequence 鍐呴儴鐨勪笟鍔℃棌锛屼笉鏄柊鐨勪富灞傘€倂0 鍚庢灉璁″垝 envelope 鐢?`BehaviorConsequencePlan` / `BehaviorGridDisplacementEffect` / `BehaviorPlanConflictKey` 琛ㄨ揪锛孭lan Arbitration 鍙寜鏄惧紡 conflict key 浠茶锛屼笉浠?effect銆佽涓虹被鍨嬫垨 ECS query 椤哄簭鐚滃啿绐併€?
9. Commit v0
   鍙湁 Commit 鍐?GridPosition锛屽苟閫氳繃 BehaviorRequestTerminal 鎺ュ叆 request-result lifecycle 浜у嚭鏈€缁?BehaviorResult锛汿race / tick delta 鍚庣画鍗曠嫭鍒囩墖銆?
10. Result 鍥為摼
   BehaviorResult(RequestId) 鍥炲埌 runtime锛岄粯璁や笅涓€娆?BehaviorVm tick 缁х画銆?
11. GA Result Branch / Program Control Flow
   鍦?Behavior Program Runtime 鍐呭鍔?LastResult銆丅ranchOnLastResult / Jump 鍜?ResultTransition锛屼娇琛屼负鍙互鐢ㄩ厤缃〃杈?success / blocked / rejected / failed 鍒嗘敮銆傝鑳藉姏涓嶆槸鐙珛鍚庢灉姹傝В灞傦紝涓嶈 resolver / claim / commit 鎵胯浇琛屼负鍒嗘敮銆?
12. Ready Tick Push Request Chain v1
   鍦?rigid move 闂幆绋冲畾鍚庯紝浼樺厛鎵╁睍鍒?tick request 杩為攣寮?push銆侻ove / Push 鍛戒腑鍙帹鍔?blocker 鏃跺垱寤哄悗缁?ready tick 鐨?PushRequest锛涘悗缁?request 閲嶆柊缁忚繃 Resolver / Claim / Consequence Resolve / Plan Arbitration / Commit銆傜涓€鐗堜笉鍋氬悓 tick 鍘熷瓙鎺ㄦ暣鏉￠摼銆?   褰撳墠瀹炵幇璺緞瑙?`docs/Path/Service/Behavior/move-push-business-path.md`锛岃璺緞涓嶆柊澧炶涓哄叆鍙ｃ€佷笉鏂板 Motion 灞傦紝涔熶笉璁?source request 绛夊緟 downstream request 鎴愯触銆?
13. Strategy / Tree / AI Adapter
   鍏堢敤閰嶇疆椹卞姩鎶€鑳界▼搴忥紝鏈€鍚庡啀鎺ヨ涓烘爲銆丄I selector銆佺紪璇戝櫒鎴栬皟鐢ㄦ爤鎵╁睍銆?```

Move / Push 鐨勭涓€鐗堜笟鍔¤涔変互 `docs/Goal/Service/Behavior/move-push-business-goal.md` 涓哄噯锛氬厛鍋氬垎 tick request 杩為攣锛屼笉鎶婃暣鏉?push 閾惧杩涗竴涓?plan锛屼篃涓嶈 source request 榛樿绛夊緟 downstream request 鎴愯触銆?
鏍稿績杈圭晫锛?
```text
Runtime 绠℃墽琛岃繘搴︺€佽繍琛屾爤銆佺瓑寰呭拰鎭㈠
Request 琛ㄨ揪鎶€鑳?/ 琛屼负绋嬪簭瀵瑰鐨?yield
Resolver 鎵惧璞°€佹潯浠跺拰浣滅敤鍩?candidate
Ability Activation / Tag Policy 鍐冲畾鑳戒笉鑳藉惎鍔ㄥ拰鍚?tick 骞跺瓨
Claim 鍙鍐虫樉寮忕嫭鍗犳墽琛岃祫婧?Consequence / Movement Contribution Reducer / GameplayEffect Aggregator 鍐冲畾鍚庢灉涓庡悓绫昏緭鍏ヨ瀺鍚?Plan Arbitration 鍐冲畾鏈€缁堣鍒掍箣闂寸殑鍐欎簨瀹炲啿绐?Commit 鍐欐潈濞佷簨瀹?Result 鍥?runtime锛孭rogram Runtime 鏍规嵁閰嶇疆鍐冲畾缁х画銆佽烦杞€佸け璐ユ垨缁撴潫
```

### Runtime Kernel v0 鏈€灏忓垏鐗?
绗竴鍒€鍙仛鏈€灏忕瓑寰呭洖閾撅細

```text
BehaviorRuntime WaitingForRequest(RequestId)
-> BehaviorResult(RequestId)
-> TickPipelineEvent.Flags 鍖呭惈 BehaviorVm
-> runtime 鎭㈠ Running 鎴栬繘鍏?Failed
```

v0 鏄庣‘涓嶅仛锛?
```text
tick wait
same-tick continuation
strategy 娉ㄥ唽
resolver / branch
rigid 浣嶇Щ / push
浠茶 / 琛屼负鍚庢灉姹傝В / Commit
瀹屾暣 VM
```

### Behavior Request / Result Lifecycle 鏈€灏忓垏鐗?
褰撳墠 lifecycle 灞傚彧鏀舵暃 request-result 鐨勭粨鏉熴€佹秷璐瑰拰娓呯悊璇箟锛?
```text
涓婃父 resolver / claim / arbitration / commit 鍙爣璁?BehaviorRequestTerminal
BehaviorRequestResultLifecycleSystem 缁熶竴鎶?terminal request 杞垚 BehaviorResult
BehaviorResultResolveSystem 鍙秷璐?matching銆佹湭娑堣垂涓?ReadyTick 宸插埌鐨?result
BehaviorRequestResultCleanupSystem 鍙竻鐞嗗凡娑堣垂鐨?request / result
```

鍚屼竴涓?tick 鏂颁骇鐢熺殑 request 鍗充娇绔嬪埢浜у嚭 result锛屼篃涓嶈兘鍦ㄥ悓涓€ tick 閫掑綊鍞ら啋鍚屼竴涓?runtime 鍐嶈窇涓嬩竴杞?VM 鎺ㄨ繘銆俢leanup 鍙鐞嗙敓鍛藉懆鏈熺姸鎬侊紝涓嶅啓 Domain 鏉冨▉浜嬪疄锛屼笉鍒涘缓 transient event銆?
## 琛屼负杩愯鏃?
琛屼负杩愯鏃跺缓璁槸鍗曠嫭 entity锛屼笉鐩存帴濉炶繘涓氬姟 entity銆?
Runtime Kernel v0 鍙渶瑕佹渶灏忓瓧娈碉細

```text
Owner
State
WaitRequest
```

鍚庣画 Program Runtime 鍐嶉€愭鎵╁睍锛?
```text
Owner
Anchor
RuntimeId
BehaviorDefinitionRef
BehaviorStackFrame buffer
BehaviorRequestSequence
State
WaitRequest
WaitTick
InterruptMask
```

Program Runtime Foundation 绗竴鐗堝凡钀藉湴鐨勮竟鐣屾槸锛?
```text
BehaviorStartRequest 鎼哄甫 RuntimeId 鍜?Definition
BehaviorDefinition 浣跨敤 ECS entity + BehaviorStep buffer
BehaviorRuntime entity 淇濆瓨 stack銆乺equest sequence 鍜岀瓑寰呯姸鎬?BehaviorStep 鏀寔 SameTick / NextTick / WaitTicks / WaitRequest / Finish / Fail
BehaviorRequestId 浣跨敤 RuntimeId + LocalSequence
Result resume 鎸夐厤缃喅瀹氬悓 tick 缁х画鎴栦笅涓€ tick
Interrupt 鍙奖鍝?runtime 鐘舵€侊紝涓嶅彇娑堝閮ㄨ姹?```

`Owner` 琛ㄧず杩欎釜杩愯鏃跺睘浜庤皝銆?
`Anchor` 琛ㄧず杩欎釜杩愯鏃惰窡闅忓摢涓笘鐣屽疄浣撴垨 tile 鐨勭敓鍛藉懆鏈?/ 绌洪棿閿氱偣銆?
涓€涓笟鍔?entity 鏈潵鍙互鍚屾椂鎷ユ湁澶氫釜琛屼负杩愯鏃讹紝渚嬪锛?
```text
绉诲姩琛屼负
钃勫姏琛屼负
鎸佺画鍏夌幆
瑁呭～琛屼负
```

## 琛屼负鐘舵€?
Runtime Kernel v0 鎺ㄨ崘鐘舵€侊細

```text
Running
WaitingForRequest
Finished
Interrupted
Failed
```

鍚箟锛?
```text
Running锛氬綋鍓嶅彲浠ョ户缁帹杩涖€?WaitingForRequest锛氬凡缁忓叧鑱?RequestId锛屾鍦ㄧ瓑寰呬笘鐣岀粨鏋溿€?Finished锛氳涓烘甯哥粨鏉熴€?Interrupted锛氳涓鸿澶栭儴鎵撴柇銆?Failed锛氳涓哄唴閮ㄥけ璐ユ垨瓒呮椂銆?```

`WaitingForTick`銆乣Paused`銆乣Suspended`銆佸苟琛屽瓙琛屼负绛夊緟绛夌姸鎬佷笉杩涘叆 v0銆?
`WaitingForTick` 宸茶繘鍏?Program Runtime Foundation锛岀敤浜庨厤缃楠ょ殑 NextTick / WaitTicks 浠ュ強 Result 鎭㈠鍚庣殑 next tick continuation銆?
## 琛屼负璇锋眰

璇锋眰鏄涓哄涓栫晫璇达細

```text
鎴戞兂鍋氫粈涔堛€?```

璇锋眰瀵瑰淇濇寔缁熶竴鎺ュ彛锛屼笉鎸変富鍔ㄨ姹傚拰鍚庢灉璇锋眰鎷嗙被鍨嬨€?
`BehaviorRequest` 鏄涓哄眰鍞竴绋冲畾鍏ュ彛銆俁untime銆丄I銆佺帺瀹惰緭鍏ャ€佹祴璇?bootstrap 鍜屾湭鏉ョ綉缁滆緭鍏ラ兘搴斿厛钀芥垚鍚屼竴濂?request envelope锛屽啀鐢?`RequestTypeId` 瀵瑰簲閰嶇疆鍐冲畾 target 閫夋嫨銆乺esolver strategy銆乻cope / group / cache銆乧laim 璧勬簮銆佹墽琛岀瓥鐣ュ拰鍚庣画瑙勫垯姹傝В銆?
当前实现已经把 priority 拆为显式字段：`BehaviorRequest.Priority` / `BehaviorStep.Priority` 是 claim mapping 和 arbitration 使用的优先级来源。旧的无类型整数参数字段已从 `BehaviorRequest` / `BehaviorStep` 移除；方向、push 输入和后续行为参数必须走 typed request input 或未来单独批准的参数系统。
褰撳墠 Behavior Service 闃舵鐢?`BehaviorRequestDeclarationSystemGroup` 琛ㄨ揪 Runtime / Request 鍐呴儴 declaration stage锛岀敤 `BehaviorClaimCandidateBuildSystemGroup` 琛ㄨ揪 Claim 鍐呴儴 candidate build stage銆俁untime 鍙垱寤?request envelope锛屼笉鐩存帴渚濊禆 resolver strategy銆乻cope 鎴?claim mapper 鐨勫叿浣撶被鍨嬨€?
Behavior Service 鏄垬鏂?/ 琛屼负鎵ц绠＄嚎锛屼笉绛夊悓浜?GA Runtime 鎴?GE銆侴A-like Program Runtime 鍙礋璐ｆ墽琛岃繘搴︺€佺瓑寰呭拰 result branch锛汫E / Effect銆乵odifier銆乤ttribute銆乨uration銆乼ag / attribute 鏉冨▉浜嬪疄鍐欏叆蹇呴』閫氳繃鍚庣画鐙珛 OpenSpec 鎺ュ叆 Rule / Plan / Commit 鎴栧搴?Domain fact锛屼笉寰楀€?BehaviorRequest銆丷esolver銆丆laim 鎴?Plan Arbitration 鏃佽矾钀藉湴銆?
鍚屼竴涓兘鍔涘彧淇濈暀涓€绉嶈姹傚舰鎬侊細

```text
MoveRequest
DamageRequest
CastRequest
InteractRequest
AttachRequest
DetachRequest
```

璇锋眰鏈綋鍖呭惈琛屼负璇箟锛?
```text
Caster
Target
TargetBody
Priority
Params
```

杩愯鏃惰拷韪俊鎭彲浠ュ崟鐙斁鍦ㄨ姹傚厓鏁版嵁閲岋細

```text
RequestId
Tick
Substep
CausedByRequest
Depth
```

`Caster / Target / TargetBody` 涓嶈兘鏇夸唬 `CausedByRequest`銆?
渚嬪鍙嶅脊璇锋眰鐨勯噴鏀捐€呭彲鑳戒粛鐒舵槸鍘熷瑙掕壊锛屼絾瀹冪殑鍘熷洜鏄笂涓€涓Щ鍔ㄨ姹傝闃绘尅銆?
## 琛屼负缁撴灉

缁撴灉鏄笘鐣屽琛屼负璇达細

```text
浣犲垰鎵嶈姹傜殑浜嬪彂鐢熶簡浠€涔堛€?```

缁撴灉蹇呴』鑳藉洖鍒板師濮嬭姹傘€?
鎺ㄨ崘瀛楁锛?
```text
RequestId
Caster
Target
TargetBody
ResultClassId
Reason
Tick
Substep
```

绗竴闃舵缁撴灉绫诲瀷鍙互寰堝皯锛?
```text
Succeeded
Rejected
Blocked
Immune
Interrupted
Timeout
Failed
```

澶辫触缁撴灉涔熷繀椤诲敜閱掕涓鸿繍琛屾椂锛屽惁鍒欒涓轰細涓€鐩寸瓑寰呫€?
`BehaviorResult` 鍙〃绀烘煇涓?`BehaviorRequest` 鐨勬渶缁堝洖閾剧粨鏋溿€俁esolver 鎴愬姛銆乧laim candidate 鐢熸垚鎴?claim arbitration accepted 閮戒笉鏄渶缁堟垚鍔熺粨鏋滐紱鍙湁 terminal failure銆丆ommit 鎴愬姛鎴栧叿浣撹鍒欑郴缁熺‘璁ゅけ璐ュ悗锛屾墠鑳戒骇鐢熸渶缁?result銆?
`BehaviorResult` 涓嶅喅瀹氳涓虹▼搴忎笅涓€姝ャ€傚畠鍙檲杩颁笘鐣屽 request 鐨勬渶缁堝洖绛旓紱涓嬩竴姝ュ浣曞鐞嗚繖涓洖绛斿睘浜?Program Runtime 鎺у埗娴併€備緥濡?`Blocked` 鍙互璁╂煇涓?GA 杩涘叆 `PushRequest` 鍒嗘敮锛屼篃鍙互璁╁彟涓€涓?GA 鐩存帴澶辫触銆傝宸紓蹇呴』鐢?`BehaviorDefinition` / `BehaviorResultTransition` 鎴栫瓑浠烽厤缃〃杈撅紝涓嶈兘鍐欏叆 Move resolve銆乺esolver銆乧laim 鎴?commit銆?
## 绛夊緟妯″瀷

Runtime Kernel v0 鍙敮鎸佸崟 RequestId 绛夊緟锛?
```text
涓€涓涓鸿繍琛屾椂鍚屼竴鏃堕棿鍙瓑寰呬竴涓?RequestId銆?```

鍚庣画鍐嶆墿灞曪細

```text
WaitTick
WaitAll
WaitAny
骞惰瀛愯涓?```

鍗曠瓑寰呭凡缁忓彲浠ヨ鐩栵細

```text
绉诲姩鍚庢牴鎹垚鍔熸垨闃绘尅鍒嗘敮
浼ゅ鍚庢牴鎹厤鐤垨鍛戒腑鍒嗘敮
璇锋眰瓒呮椂鍚庡け璐?```

杩欓噷鐨勨€滃垎鏀€濇寚鍗曚釜 runtime 绛夊緟涓€涓?request result 鍚庯紝鎸?`BehaviorLastResult` / `BehaviorResultTransition` 璺宠浆鍒颁笅涓€涓?step銆傚畠涓嶆槸 WaitAny / WaitAll锛屼篃涓嶆槸骞惰瀛愯涓恒€?
`BehaviorLastResult` 鏄?runtime 鏈湴鏈€杩戜竴娆?request 鍥炵瓟瀵勫瓨鍣紝涓嶆槸涓€娆℃€?event銆傚畠浼氫繚鐣欏埌涓嬩竴娆?matching result 瑕嗙洊锛屽洜姝ゅ悓涓€鏉¤涓洪摼鍙互鍦ㄥ涓悗缁?step 涓户缁鍙栬缁撴灉锛涢厤缃綔鑰呭繀椤绘妸瀹冨綋浣溾€滄渶杩?request 鍥炵瓟鈥濓紝涓嶈兘褰撲綔鍛藉悕鍘嗗彶缁撴灉鎴栦笘鐣屼簨瀹炪€?
钃勫姏绛夊緟 N tick銆佸姩鐢荤獥鍙ｇ瓑寰呫€佸悓 tick 杩炵画鎺ㄨ繘涓嶅睘浜?v0銆?
## Tick 瑙勫垯

琛屼负杩愯鏃跺彧鍦ㄥ厑璁歌涓烘帹杩涚殑 tick 闃舵涓诲姩浜х敓鏂拌姹傘€?
Runtime Kernel v0 鏇寸獎锛氬畠杩樹笉涓诲姩浜х敓璇锋眰锛屽彧鍦?`BehaviorVm` 鎺堟潈闃舵澶勭悊宸叉湁 `BehaviorResult` 瀵圭瓑寰?runtime 鐨勬仮澶嶃€?
棰濆妯℃嫙姝ョ敤浜庡鐞嗗凡缁忓瓨鍦ㄧ殑璇锋眰銆佷笘鐣岃鍒欏悗鏋滃拰鎻愪氦缁撴灉锛屼笉璁?AI 鎴栬涓鸿繍琛屾椂澶氭€濊€冧竴娆°€?
鎺ㄨ崘杈圭晫锛?
```text
涓昏涓?tick锛氬厑璁?Input / AI / 琛屼负杩愯鏃朵富鍔ㄦ帹杩涖€?棰濆妯℃嫙姝ワ細涓嶅厑璁镐富鍔ㄦ帹杩涜涓猴紝鍙鐞嗗凡鏈夎姹傚拰瑙勫垯鍚庢灉銆?```

璇锋眰鎺ュ彛浠嶇劧缁熶竴銆?
鍖哄埆鍙湪浜庯細

```text
褰撳墠闃舵鏄惁鍏佽琛屼负杩愯鏃朵富鍔ㄥ彂璧锋柊璇锋眰銆?```

## 鍙嶅脊銆佸厤鐤拰鍚庣画琛屼负

鍙嶅脊銆佸厤鐤€佹墦鏂笉缁曞紑琛屼负涓荤嚎銆?
瀹冧滑閮介€氳繃璇锋眰鍜岀粨鏋滆〃杈俱€?
### 鍙嶅脊

濡傛灉鍙嶅脊鏄墿鐞嗗繀鐒跺悗鏋滐細

```text
MoveRequest
-> 绉诲姩姹傝В鍙戠幇琚樆鎸?-> 浜х敓 Blocked 缁撴灉
-> 瑙勫垯绯荤粺浜х敓鏂扮殑 MoveRequest
```

濡傛灉鍙嶅脊鏄涓洪€夋嫨锛?
```text
MoveRequest
-> Blocked 缁撴灉
-> 琛屼负杩愯鏃舵敹鍒扮粨鏋?-> 琛屼负鑴氭湰鍐冲畾鏄惁鍙戣捣鍙嶅悜 MoveRequest
```

### 鍏嶇柅

鍏嶇柅鍦ㄤ笘鐣岃鍒欐眰瑙ｉ樁娈垫敹鏉熴€?
娴佺▼锛?
```text
DamageRequest
-> 妫€鏌ョ洰鏍囧厤鐤?-> 浜х敓 Immune 缁撴灉
-> 涓嶄骇鐢熸墸琛€璁″垝
-> 涓嶅啓 Health
```

濡傛灉鍏嶇柅瑙﹀彂鍙嶅嚮銆佸槻璁芥垨鐮寸浘锛屽彧閫氳繃鍚庣画璇锋眰琛ㄨ揪銆?
### 鎵撴柇

鎵撴柇涓昏鐢ㄤ簬璺?tick 琛屼负銆?
渚嬪锛?
```text
钃勫姏涓?鎸佺画鏂芥硶涓?绛夊緟鍛戒腑绐楀彛涓?```

琚墦鏂悗锛?
```text
琛屼负杩愯鏃惰繘鍏?Interrupted
涓嶅啀缁х画鍚庣画姝ラ
宸茬粡鍙戝嚭鐨勬棫璇锋眰缁撴灉鍥炴潵鏃讹紝搴旇蹇界暐鎴栬褰曚负杩囨湡缁撴灉
```

鍚?tick 鍐呬袱涓涓烘姠鍚屼竴鎵ц浣嶏紝涓嶅彨鎵撴柇锛屽睘浜庤涓虹珵浜夋垨鎵ц浣嶆鏌ャ€?
## 琛屼负璇诲彇涓栫晫

琛屼负杩愯鏃朵笉搴旇闅忎究鏌ヨ鏁翠釜 ECS 涓栫晫銆?
鎺ㄨ崘閫氳繃鍙楁帶涓婁笅鏂囪鍙栵細

```text
GetPosition(entity)
HasTag(entity, tag)
GetAttribute(entity, attribute)
GetLastResult()
GetVisibleTargets(caster)
GetTreeRoot(entity)
```

杩欐牱鏈潵鍙互鏇挎崲鎴愶細

```text
蹇収鏁版嵁
棰勬祴鏁版嵁
鍥炴斁鏁版嵁
灞€閮?AOI 鏁版嵁
娴嬭瘯鍋囨暟鎹?```

涓€鍙ヨ瘽锛?
```text
琛屼负璇讳笘鐣岃璧扮獥鍙ｏ紝涓嶈嚜宸辩炕浠撳簱銆?```

## 鍜岃矗浠婚摼绠￠亾鐨勫叧绯?
涓€娆℃€ц涓哄彲浠ョ敤璐ｄ换閾剧閬撹〃杈撅細

```text
璇锋眰
-> 妫€鏌ュ喎鍗?-> 妫€鏌ヨ祫婧?-> 妫€鏌ヨ窛绂?-> 妫€鏌ュ厤鐤?-> 寰楀嚭缁撴灉
```

浣嗚矗浠婚摼涓嶆搮闀胯〃杈撅細

```text
璺?tick 杩涘害
绛夊緟涓栫晫缁撴灉
灞€閮ㄥ彉閲?璋冪敤瀛愯涓?骞惰瀛愭祦绋?鍙皟璇曡皟鐢ㄦ爤
鍥炴粴鍚庢仮澶嶆墽琛屼綅缃?```

鍥犳琛屼负 VM 涓嶅惁瀹氱閬撱€?
鎺ㄨ崘鍏崇郴锛?
```text
琛屼负 VM 璐熻矗闀挎湡鎵ц娴佺▼銆?璐ｄ换閾剧閬撹礋璐ｅ崟娆¤姹傜殑妫€鏌ュ拰姹傝В銆?```

## 绗竴闃舵 DoD

```text
鏄庣‘琛屼负 VM 鏄暟鎹寲鍗忕▼鐘舵€佹満
鏄庣‘琛屼负杩愯鏃跺崟鐙?entity
鏄庣‘ VM 涓嶇洿鎺ュ啓鏉冨▉浜嬪疄
鏄庣‘ Request / Result 鍥為摼
鏄庣‘绛夊緟妯″瀷鍏堝彧鏀寔鍗曠瓑寰?鏄庣‘澶辫触缁撴灉涔熶細鍞ら啋琛屼负
鏄庣‘璺?tick 琛屼负鍜屾墦鏂竟鐣?鏄庣‘琛屼负璇诲彇涓栫晫蹇呴』閫氳繃鍙楁帶涓婁笅鏂?鏄庣‘ Tick 闃舵瀵逛富鍔ㄨ涓烘帹杩涚殑闄愬埗
```

Runtime Kernel v0 鐨?DoD 鏇村皬锛?
```text
BehaviorRuntime 鍙互琛ㄨ揪 Running / WaitingForRequest / Finished / Failed / Interrupted
BehaviorWaitRequest 璁板綍 RequestId
BehaviorResult 璁板綍 RequestId / ResultClassId / Reason
鍖归厤 Result 鑳藉湪 BehaviorVm tick 涓仮澶?runtime
涓嶅尮閰?Result 涓嶅奖鍝?runtime
Finished / Failed / Interrupted 涓嶈鏃?Result 鎭㈠
鏃?BehaviorVm flag 鏃朵笉鎭㈠ runtime
鏈埌 ReadyTick 鐨?Result 涓嶆仮澶?runtime
琚秷璐圭殑 Result 闇€瑕佹墦涓?BehaviorResultConsumed
kernel 涓嶅啓 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy
```

GA Result Branch / Program Control Flow 鐨?DoD锛?
```text
鎺у埗娴佸睘浜?Behavior Program Runtime锛屼笉鏂板鐙珛琛屼负鍏ュ彛鎴栧悗鏋滄眰瑙ｅ眰
BehaviorResultResolveSystem 鍖归厤 result 鍚庤兘璁板綍 BehaviorLastResult 鎴栫瓑浠锋暟鎹?BehaviorLastResult 鏄?runtime-local latest request answer register锛屽彧鑳界敱 matching request result 鍐欏叆锛屽彧琚悓涓€ runtime 鐨?Program Runtime 璇诲彇
Program Runtime 鑳芥寜 ResultClassId / ReasonMatchMode / ReasonId 閫夋嫨 NextStepIndex
鏈尮閰?transition 鑳借蛋 default next 鎴栨槑纭け璐ョ瓥鐣?闈?Succeeded result 涓嶅啀鍙兘鍥哄畾璁?runtime Failed锛岃€屾槸鐢遍厤缃喅瀹氬け璐ャ€佽烦杞垨缁撴潫
BranchOnLastResult / Jump 鍙?runtime 绾у拰 world 绾?step budget 绾︽潫
transition 涓嶈兘璺冲嚭褰撳墠 BehaviorDefinition 鐨?step 鑼冨洿
鏃?result 涓嶈兘姹℃煋鏂扮殑 request wait 鍜?LastResult
杩愯鏃跺垎鏀富閿娇鐢ㄦ暟瀛?id 鍜屾樉寮?Exact / Any 鍖归厤妯″紡锛屼笉渚濊禆 FixedString 鏂囨湰鍖归厤锛屼篃涓嶆妸 ReasonId=0 闅愬紡褰?wildcard
鎺у埗娴佷笉鍐?GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy / GameplayTag
```

Behavior Request / Result Lifecycle 鐨?DoD锛?
```text
terminal request 缁熶竴杞崲涓烘渶缁?BehaviorResult
resolver / claim / arbitration / commit 鍙爣璁?terminal锛屼笉鍚勮嚜鐩存帴鎭㈠ runtime
宸叉湁鎴愬姛缁撴灉鏃?lifecycle 涓嶉噸澶嶅垱寤?result
鍚?tick 鏂?request 浜х敓鐨?result 涓嶉€掑綊鍞ら啋鍚屼竴涓?runtime
cleanup 鍙竻鐞嗗凡娑堣垂鐨?request / result
cleanup 涓嶆仮澶?runtime锛屼笉鍐?Domain 鏉冨▉浜嬪疄锛屼笉璋冪敤 TransientEventWriter
```

Behavior Propagation Resolver v0 鐨?DoD锛?
```text
BehaviorRequest 鏄?resolver 鍞竴杈撳叆锛屼笉鍐嶉渶瑕?BehaviorPropagationResolveRequest
BehaviorRequest 璁板綍 RequestId / Runtime / Owner / Anchor / Actor / Target / RequestTypeId / CreatedTick
resolver strategy 浣跨敤 BehaviorResolveWithTargetScopedBody / BehaviorResolveWithIncidentEdgeScopedBody marker
Body scope 浣跨敤 BehaviorResolveScope<TScope>锛屼笉浣跨敤 behavior scope enum
TargetScopedBody 鑳芥妸 Target 瑙ｆ瀽鍒伴€変腑 Body<TScope> 鍜屾垚鍛?IncidentEdgeScopedBody 鑳芥部閫変腑 EdgeFilter marker 鐨?GraphIncidentEdge 鍋氫竴璺冲€欓€夎В鏋?缂哄け strategy 鎴栧涓簰鏂?strategy 纭畾鎬уけ璐ワ紝涓嶅洖閫€榛樿浼犳挱
Scope 涓?EdgeFilter 鍒嗙
鎴愬姛瑙ｆ瀽鍙湪鍘?BehaviorRequest 涓婅緭鍑?resolver candidate锛屼笉鍒涘缓棰濆 output entity锛屼篃涓嶅垱寤?BehaviorResult
澶辫触瑙ｆ瀽鍙湪鍘?BehaviorRequest 涓婅緭鍑?terminal resolve result锛屼笉鍒涘缓 BehaviorResult
鏃?BehaviorVm flag 鏃朵笉澶勭悊 BehaviorRequest
resolver 涓嶅啓 GridPosition / TreeChild / GraphEdge / BodyMember / BodyDirtyTag<TScope> / PendingDestroy / DestroyRequest
resolver 涓嶈皟鐢?TransientEventWriter 鎴?EntityLifecycle.TryRequestDestroy
```

Rigid Move Consequence Resolve v0 鐨?DoD锛?
```text
鍙秷璐瑰凡缁忚幏寰?BehaviorAcceptedClaimIntent 鐨?BehaviorRequest
鍙鍙?BehaviorResolvedBody / BehaviorResolvedMember銆丟ridPosition 鍜?GridSpatialIndex blocker 蹇収
鐩爣 cell 琚閮?blocker 鍗犵敤鏃跺彧鍐?BehaviorRequestTerminal(Blocked, ConsequenceBlocked)
鑷韩鏃ф牸涓嶇畻 blocker
鐩爣 cell 鍙敤鏃剁敓鎴愪竴涓?BehaviorConsequencePlan(Proposed)
姣忎釜 member 鐢熸垚涓€涓?BehaviorGridDisplacementEffect
姣忎釜 effect 鐢熸垚 WriteGridPosition / OccupyGridCell / MoveTarget 涓夌被 BehaviorPlanConflictKey
Plan Arbitration 鍙鍙?BehaviorPlanConflictKey銆乸riority銆乻table sort銆乺equest id 鍜?plan id
Plan Arbitration 鍙爣璁?plan accepted / rejected锛屼笉鍐?GridPosition锛屼笉鍒涘缓 BehaviorResult
鍚?request 澶?plan銆佸悓 WriteGridPosition銆佸悓 OccupyGridCell 鎴栧悓 MoveTarget 鍐茬獊閮借兘纭畾鎬ч€夋嫨 winner
Consequence Resolve / Plan Arbitration 涓嶅啓 TreeChild / GraphEdge / BodyMember / PendingDestroy / GameplayTag锛屼篃涓嶅垱寤?transient event
```

## 鑷姩娴嬭瘯鑼冨洿

浣跨敤 Unity TestFramework锛屼紭鍏?EditMode銆?
寤鸿娴嬭瘯锛?
```text
BehaviorRuntime_StartsInRunningState
BehaviorRuntime_MatchingResultResumesWaitingRuntime
BehaviorRuntime_DifferentResultIsIgnored
BehaviorRuntime_FailedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_RejectedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_BlockedResultRecordsLastResultAndResumesWaitingRuntime
BehaviorRuntime_TerminalStateIgnoresStaleResult
BehaviorRuntime_ResultWaitsWithoutBehaviorVmFlag
BehaviorRuntime_NotReadyResultWaitsForNextAuthorizedTick
BehaviorRuntime_DoesNotWriteWorldFactsDirectly
BehaviorProgramRuntime_StackLivesOnRuntimeEntity
BehaviorProgramRuntime_OwnerCanHaveMultipleRuntimeStacks
BehaviorProgramRuntime_SameTickStepContinuesWithinBudget
BehaviorProgramRuntime_NextTickStepStopsCurrentTick
BehaviorProgramRuntime_BudgetStopsInfiniteContinuation
BehaviorProgramRuntime_WaitTicksUsesSimulationTick
BehaviorProgramRuntime_RuntimeIdUsesStartRequestValue
BehaviorProgramRuntime_RequestIdUsesRuntimeLocalSequence
BehaviorProgramRuntime_RequestStepCreatesRequestAndWaits
BehaviorProgramRuntime_ResultResumeCanSameTickContinueWhenConfigured
BehaviorProgramRuntime_ResultResumeWaitsWhenStrategyRequiresNextTick
BehaviorProgramRuntime_SameTickLifecycleResultDoesNotRecursiveResume
BehaviorProgramRuntime_ResultResolveRecordsMatchingLastResult
BehaviorProgramRuntime_NonSucceededResultCanReturnToProgramBranch
BehaviorProgramRuntime_SucceededResultBranchesToConfiguredStep
BehaviorProgramRuntime_BlockedResultBranchesToFallbackStep
BehaviorProgramRuntime_RejectedResultBranchesToRecoveryStep
BehaviorProgramRuntime_BranchMatchesExactReasonBeforeAnyReason
BehaviorProgramRuntime_UnmatchedBranchUsesConfiguredDefaultTarget
BehaviorProgramRuntime_MissingLastResultFailsBranchByDefault
BehaviorProgramRuntime_OutOfRangeBranchTargetFailsSafely
BehaviorProgramRuntime_JumpUpdatesOnlyCurrentStackFrameStepIndex
BehaviorProgramRuntime_BranchLoopIsRuntimeBudgetBounded
BehaviorProgramRuntime_JumpLoopIsWorldBudgetBounded
BehaviorProgramRuntime_NonmatchingResultDoesNotPolluteNewRequestWait
BehaviorProgramRuntime_BranchAndJumpDoNotWriteWorldFactsDirectly
BehaviorProgramRuntime_InterruptSetsInterrupted
BehaviorProgramRuntime_DoesNotWriteWorldFactsDirectly
BehaviorRequestLifecycle_TerminalFailureEmitsFinalResult
BehaviorRequestLifecycle_CommitFailureEmitsFailedResult
BehaviorRequestLifecycle_ExistingSuccessfulResultSuppressesDuplicate
BehaviorRequestLifecycle_CleansOnlyAfterResultIsConsumed
BehaviorRequestLifecycle_ConsumedResultDoesNotRepeat
BehaviorRequestLifecycle_WaitsWithoutBehaviorVmFlag
BehaviorRequestLifecycle_DoesNotWriteWorldFactsDirectly
BehaviorPropagationResolver_TargetScopedBody_ResolvesRigidBody
BehaviorPropagationResolver_TargetScopedBody_RejectsMissingTarget
BehaviorPropagationResolver_TargetScopedBody_RejectsWrongScope
BehaviorPropagationResolver_IncidentEdgeScopedBody_UsesSelectedHardEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_IgnoresUnselectedEdgeFilter
BehaviorPropagationResolver_IncidentEdgeScopedBody_OnlyResolvesOneHop
BehaviorPropagationResolver_ConsumesBehaviorRequestDirectly
BehaviorPropagationResolver_SeparateResolveRequestIsNotConsumed
BehaviorPropagationResolver_MissingStrategyFailsDeterministically
BehaviorPropagationResolver_AmbiguousStrategyFailsDeterministically
BehaviorPropagationResolver_MissingScopeFailsDeterministically
BehaviorPropagationResolver_WaitsWithoutBehaviorVmFlag
BehaviorPropagationResolver_DoesNotWriteWorldFactsDirectly
BehaviorTagPolicy_VocabularyBuffersStaySeparate
BehaviorTagPolicy_DefinitionPolicyCopiesToRuntimeAndRequest
BehaviorTagPolicy_BlockedTagMarksRequestTerminalBeforeResolver
BehaviorTagPolicy_BlockedRequestUsesRequestResultLifecycle
BehaviorTagPolicy_InterruptTagDrivesControlRequest
BehaviorTagPolicy_RemovedTagIsRecordedOnly
BehaviorTagPolicy_GrantedTagDoesNotWriteAuthoritativeFacts
BehaviorTagPolicy_DoesNotWriteWorldFactsDirectly
```

## 鎵嬪姩绔埌绔獙璇?
Runtime Kernel v0 鐨勬墜鍔ㄩ獙璇侊細

```text
1. 鍒涘缓涓€涓?WaitingForRequest runtime锛岀瓑寰?RequestId = 1銆?2. 鍒涘缓 BehaviorResult(RequestId = 1, Succeeded)銆?3. 鎺ㄨ繘 BehaviorVm tick銆?4. 纭 runtime 绂诲紑 WaitingForRequest 骞舵仮澶?Running銆?5. 鍒涘缓 BehaviorResult(RequestId = 2)锛岀‘璁や笉褰卞搷绛夊緟 RequestId = 1 鐨?runtime銆?6. 鍦ㄦ棤 BehaviorVm flag 鐨?tick 涓垱寤哄尮閰?Result锛岀‘璁?runtime 涓嶆仮澶嶃€?7. 灏?runtime 缃负 Interrupted 鎴?Finished锛屽啀鎶曢€掓棫 Result锛岀‘璁や笉浼氭仮澶嶃€?8. 纭娌℃湁 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy 琚?kernel 鍐欏叆銆?```

Behavior Request / Result Lifecycle 鐨勬墜鍔ㄩ獙璇侊細

```text
1. 鍒涘缓涓€涓?WaitingForRequest runtime锛岀瓑寰?RequestId = 1銆?2. 鍒涘缓鍚?RequestId 鐨?BehaviorRequest锛屽苟娣诲姞 BehaviorRequestTerminal(ResolverFailed / Rejected)銆?3. 鎺ㄨ繘 BehaviorVm tick锛岀‘璁ょ敓鎴?BehaviorResult锛屼絾鍚?tick 鏂?request 鐨?ReadyTick 涓嶅厑璁搁€掑綊鎭㈠ runtime銆?4. 涓嬩竴娆?BehaviorVm tick 纭 matching result 鍙仮澶嶆垨澶辫触涓€娆★紝骞舵爣璁?BehaviorResultConsumed銆?5. 鎺ㄨ繘 Cleanup tick锛岀‘璁ゅ凡娑堣垂 result 鍜屽搴?terminal request 琚竻鐞嗭紱鏈秷璐?result 涓嶈鎻愬墠娓呯悊銆?6. 纭 lifecycle / cleanup 涓嶅啓 GridPosition / TreeChild / GraphEdge / BodyMember / PendingDestroy锛屼篃涓嶅垱寤?transient event銆?```

Behavior Propagation Resolver v0 鐨勬墜鍔ㄩ獙璇侊細

```text
1. 杩愯 Unity EditMode 娴嬭瘯 BehaviorPropagationResolverTests銆?2. 鍒涘缓 Target 鎵€灞炵殑 Body<RigidBodyScopeTag>锛屽垱寤哄甫 `BehaviorRequest`銆乣BehaviorResolveWithTargetScopedBody`銆乣BehaviorResolveScope<RigidBodyScopeTag>` 鐨?request entity锛屾帹杩?BehaviorVm tick锛岀‘璁ゅ悓涓€涓?request 涓婅緭鍑哄€欓€?Body 鍜屾垚鍛樸€?3. 鍒涘缓 origin / candidate銆丟raphEdge + HardEdgeTag銆丟raphIncidentEdge锛屽垱寤哄甫 `BehaviorResolveWithIncidentEdgeScopedBody` 鍜?`BehaviorResolveEdgeFilter<HardEdgeTag>` 鐨?request entity锛屾帹杩?BehaviorVm tick锛岀‘璁ゅ悓涓€涓?request 涓婅緭鍑轰竴璺冲€欓€夊拰鍛戒腑 edge銆?4. 灏?tick flag 鏀逛负 Cleanup锛岀‘璁?BehaviorRequest 淇濈暀涓斾笉浜х敓 BehaviorResolveResult / BehaviorResult銆?5. 鎻愪氦缂哄け strategy銆佸涓簰鏂?strategy銆佺己澶?scope 鎴栫己澶?Target 鐨?request锛岀‘璁ゅけ璐ュ彧鍐?terminal BehaviorResolveResult锛屼笉鍒涘缓 BehaviorResult銆?6. 纭 resolver 涓嶅啓 Domain 鏉冨▉浜嬪疄锛屼篃涓嶅垱寤?transient event銆?```

Behavior Tag Gate / Interrupt Policy 鐨勬墜鍔ㄩ獙璇侊細

```text
1. 杩愯 Unity EditMode 娴嬭瘯 BehaviorTagPolicyTests銆?2. 鍒涘缓甯?`BehaviorGrantedTag`銆乣BehaviorBlockedByTag`銆乣BehaviorInterruptByTag`銆乣BehaviorRemovedTag` 鐨?BehaviorDefinition銆?3. 閫氳繃 BehaviorStartRequest 鍒涘缓 runtime锛岀‘璁?definition policy 琚鍒跺埌 runtime銆?4. 璁?runtime 鎵ц WaitRequest step锛岀‘璁?policy 琚鍒跺埌 BehaviorRequest銆?5. 鍦?owner / actor / target 涓婃坊鍔?matching `BehaviorTagPolicyObservedTag`锛屾帹杩?BehaviorVm tick銆?6. 纭 blocked request 鍙啓 `BehaviorRequestTerminal(TagBlocked)`锛岀敱 request-result lifecycle 缁熶竴鍒涘缓 BehaviorResult銆?7. 鍦?runtime / owner / anchor 涓婃坊鍔?matching interrupt observed tag锛屾帹杩?BehaviorVm tick銆?8. 纭 interrupt policy 鍙垱寤?`BehaviorControlRequest(Interrupt)`锛屾渶缁堢敱 `BehaviorControlRequestSystem` 鎶?runtime 缃负 Interrupted銆?9. 纭 granted / removed tag 鍙綔涓虹瓥鐣ヨ褰曞瓨鍦紝涓嶇洿鎺ュ啓 GameplayTag銆丟ridPosition銆乀reeChild銆丟raphEdge銆丅odyMember銆丳endingDestroy 鎴?transient event銆?```

鍚庣画瀹屾暣琛屼负閾鹃獙璇侊細

```text
1. 鍒涘缓涓€涓祴璇曡涓猴細鍏堢Щ鍔紝澶辫触鍚庡弽鍚戠Щ鍔ㄣ€?2. 杩愯琛屼负鍚庣‘璁ゅ畠鍙彂 MoveRequest锛屼笉鐩存帴鏀?GridPosition銆?3. 璁╃Щ鍔ㄦ眰瑙ｈ繑鍥?Blocked 缁撴灉銆?4. 纭琛屼负杩愯鏃朵粠 Waiting 鎭㈠鍒?Running銆?5. 纭琛屼负鏍规嵁 Blocked 缁撴灉鍙戝嚭鍙嶅悜 MoveRequest銆?6. 鎵撴柇璇ヨ涓恒€?7. 纭鍚庣画鏃х粨鏋滃洖鏉ユ椂涓嶄細缁х画鎺ㄨ繘璇ヨ涓恒€?8. 纭鎵€鏈変笘鐣屼簨瀹炰粛鍙敱鎻愪氦绯荤粺鍐欏叆銆?```

## 鏆備笉澶勭悊

```text
瀹屾暣瀛楄妭鐮佹牸寮?瀹屾暣琛屼负缂栬緫鍣?瀹屾暣骞惰瀛愯涓?琛屼负鏍?/ selector / decorator / if 鏉′欢姹傝В
claim / arbitration branch
rigid 浣嶇Щ / push
浠茶 / 琛屼负鍚庢灉姹傝В / Commit
WaitAll / WaitAny
瀹屾暣 GameplayTag / GameplayEffect
瀹屾暣 BehaviorExecutionPolicy
缃戠粶棰勬祴鍜屽洖婊氬疄鐜?鐑洿鍔犺浇鏍煎紡
鍙鍖栬皟璇曞櫒
```

娉ㄦ剰锛氫笂闈㈢殑鈥滆涓烘爲 / selector / decorator / if 鏉′欢姹傝В鈥濅笉鍖呭惈 GA Program v1 鐨?`BranchOnLastResult` / `Jump`銆傚悗鑰呮槸鎶€鑳芥祦绋嬫墍闇€鐨勬渶灏忕粨鏋滆烦杞兘鍔涳紝浠嶅睘浜?Behavior Program Runtime锛涘墠鑰呮槸鏇撮珮灞?AI / 娉涘瀷鏍戣〃杈俱€?
## 璇箟寰呮牎鍑?
```text
旧无类型整数参数字段已从 BehaviorRequest / BehaviorStep 移除锛屼笉鑳介暱鏈熷悓鏃舵壙鎷呮柟鍚戙€佺洰鏍囨垨鎶€鑳藉弬鏁帮紱priority 宸叉媶鍒版槑纭瓧娈碉紝grid displacement 鏂瑰悜宸叉敼涓烘樉寮?`BehaviorGridDisplacementInput`锛宺equest declaration 涓嶅啀鎻愪緵 Param0 杞彂鍙ｃ€?ResultContinuationDelayTicks 褰撳墠宸蹭粠 step advance enum 鎷嗗嚭锛? 琛ㄧず result 琚秷璐瑰悗鍚?tick 鎭㈠锛孨 琛ㄧず currentTick + N 鍐嶆仮澶嶃€傚畠涓嶆槸 action cost锛屼笉鏄?result ReadyTick锛屼篃涓嶅奖鍝?Commit 鍐欎簨瀹炴椂闂淬€?BehaviorVm tick flag 褰撳墠瑕嗙洊鏁翠釜 Behavior Service 闃舵锛屽悗缁彲鑰冭檻鏀瑰悕鎴栨媶鏇寸簿纭樁娈点€?BehaviorPropagationResolver 褰撳墠涓嶆槸閫氱敤澶氳烦浼犳挱閬嶅巻锛涘鏋滃悗缁笉鍋?propagation traversal锛屽簲鍗曠嫭 change 鏀规垚鏇村噯纭殑 target resolver 鍛藉悕銆?BehaviorResolveScope<TScope> 褰撳墠瀹炵幇缁戝畾 Body scope锛涢暱鏈熻涔夊簲瑕嗙洊棰勫畾涔?group / cache 鍜岃嚜瀹氫箟 resolver 瑙ｆ瀽銆?BehaviorTagPolicy 褰撳墠鍙畾涔?granted / blocked-by / interrupt-by / removed tag 绛栫暐鍜屾渶灏?observed tag 瑙嗗浘锛涘悗缁粛搴斾互 BehaviorExecutionPolicy 鎵╁睍鑳藉惁鍚姩銆佽兘鍚︾户缁€佽兘鍚﹀彂 request銆佹墦鏂獥鍙ｃ€佹墦鏂紭鍏堢骇鍜屾棫 request 鍙栨秷绛栫暐銆?Motion 涓嶄綔涓虹嫭绔嬩富灞傚瓨鍦ㄣ€傚悗缁枃妗ｄ笌浠ｇ爜搴旂粺涓€绉颁负 Movement 涓氬姟鏃忋€丅ehavior Consequence Resolve銆丷ule Resolve 鎴栧叿浣?Move / Push / Conveyor / Wind rule锛涘悓 tick 澶氭潵婧愯繍鍔ㄨ瀺鍚堝簲浣跨敤 typed Movement Contribution Reducer锛屼笉浣跨敤娉涘寲 Channel锛屼篃涓嶉€氳繃榛樿 MotionSlot claim 浜掓枼鎺夎繍鍔ㄦ潵婧愩€?Reason 褰撳墠淇濈暀 FixedString 璋冭瘯鏂囨湰锛汫A 鍒嗘敮鐑矾寰勪娇鐢ㄦ暟瀛楀寲 ReasonId 鍜屾樉寮?ReasonMatchMode锛岄伩鍏嶈繍琛屾椂渚濊禆瀛楃涓插尮閰嶏紝涔熼伩鍏?ReasonId=0 鍚屾椂琛ㄧず None 涓?wildcard銆?```
