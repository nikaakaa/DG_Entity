# Runtime World Editor 鐩爣

## 鐩殑

Runtime World Editor 鏄繍琛屾椂涓栫晫缂栬緫鍣紝鑰屼笉鏄彧鏈嶅姟鏌愪釜 Move / Push 鍒囩墖鐨勪复鏃舵寜閽潰鏉裤€?
瀹冪殑闀挎湡鐩爣鏄湪 Play Mode 涓彁渚涗竴濂楀彲鎿嶄綔銆佸彲瑙傚療銆佸彲淇濆瓨銆佸彲杩佺Щ鍒扮帺瀹朵晶鐨勪笘鐣岀紪杈戜綋楠岋細

```text
榧犳爣鐐归€夊疄浣?妗嗛€夊拰鎵归噺閫夋嫨
鎷栨嫿 / 鏀剧疆 / 澶嶅埗缁撴瀯
蹇嵎閿┍鍔ㄥ父鐢ㄦ搷浣?ghost preview 鍜岄€夊尯鍙嶉
鏌ョ湅瀹炰綋銆丅ody銆丟raph銆乀ree銆丅ehavior銆丳lan銆丆ommit 鐘舵€?鎶婄紪杈戝姩浣滄彁浜ゅ埌缁熶竴 ECS 閾捐矾
```

绗竴闃舵鍏佽浣跨敤 IMGUI 蹇€熼獙璇佷氦浜掑拰閾捐矾銆傚悗缁綋璇箟绋冲畾鍚庯紝鍙互杩佺Щ鍒?UGUI / UI Toolkit锛屽苟浣滀负鐜╁鍙敤缂栬緫鍣ㄧ殑鍘熷瀷鍩虹銆?
## 鏍稿績鍘熷垯

```text
鎵€鏈変笢瑗胯蛋缁熶竴閾捐矾
debug 鍙槸鐗规畩鏍囪銆佺壒娈婃潵婧愭垨鐗规畩 fixture 韬唤
Runtime Editor 涓嶆嫢鏈夌浜屽浜嬪疄绯荤粺
Runtime Editor 涓嶆嫢鏈夌浜屽绉诲姩銆侀攢姣併€佸叧绯汇€佽〃鐜版垨琛屼负鎻愪氦璺緞
```

璋冭瘯瀹炰綋銆佽皟璇曢€夋嫨銆佽皟璇曟壒閲忔搷浣滃彲浠ュ甫锛?
```text
DebugSourceId
DebugFixtureTag
DebugToolSessionId
DebugSelectionState
```

浣嗚繖浜涙爣璁板彧鑳界敤浜庣瓫閫夈€佹樉绀恒€佹竻鐞嗐€佽拷韪潵婧愬拰闄愬埗鏉冮檺锛屼笉鑳芥浛浠ｆ寮忕殑 Domain / Service / Presentation 閾捐矾銆?
## 闀挎湡浣撻獙鐩爣

缂栬緫鍣ㄥ簲璇ュ儚鏃ч」鐩?`D:\Unity_Project_1\DG` 鐨勮繍琛屾椂宸ュ叿涓€鏍凤紝鏈夊畬鏁寸殑杩愯鏃剁紪杈戜綋楠岋細

```text
宸﹂敭閫夋嫨
Shift / 妗嗛€夎拷鍔犻€夋嫨
鎷栨嫿妗嗛€夌煩褰㈠尯鍩?鍙抽敭鎵撳紑涓婁笅鏂囨搷浣?蹇嵎閿垏鎹㈠伐鍏?hover cell 鏄剧ず ghost
鏀剧疆鍓嶆樉绀虹粨鏋勯瑙?閫変腑缁撴瀯鍙鍒躲€佺Щ鍔ㄣ€佸垹闄?甯冨眬鍙繚瀛樸€佸姞杞姐€侀噸鍛藉悕銆佽鐩栥€佸垹闄?闈㈡澘鎸佺画鏄剧ず褰撳墠宸ュ叿銆佸潗鏍囥€侀€夋嫨鏁伴噺銆佹渶杩戞搷浣滅粨鏋?```

浣嗘棫椤圭洰鐨勫簳灞傛帴鍏ヤ笉鑳界洿鎺ヨ縼绉汇€傚綋鍓嶉」鐩繀椤绘妸鏃у伐鍏风殑浜や簰缁忛獙閲嶆柊鎺ュ埌 ECS 缁熶竴閾捐矾涓娿€?
## 鍒嗗眰杈圭晫

Runtime World Editor 浣嶄簬 Presentation / Debug銆?
瀹冨彲浠ワ細

```text
璇诲彇 ECS 褰撳墠鐘舵€?鏄剧ず褰撳墠涓栫晫銆乼ick銆乪ntity銆乧omponent銆乥uffer銆乺equest 鍜?result
缁存姢绾?UI 灞傞€夋嫨闆嗗拰 hover 鐘舵€?鍒涘缓宸叉壒鍑嗙殑 debug request
鍒涘缓甯?debug 鏍囪鐨?fixture 璇锋眰
閫氳繃缁熶竴 TickPipeline 鎺ㄨ繘涓栫晫
閫氳繃缁熶竴 EntityLifecycle 璇锋眰閿€姣?閫氳繃缁熶竴 BehaviorRequest 鍙戣捣琛屼负
閫氳繃缁熶竴 Relation Protocol 淇敼鍏崇郴
閫氳繃缁熶竴 Commit 鎴栧叿浣撹鍒欑郴缁熷啓鏉冨▉浜嬪疄
```

瀹冧笉鑳斤細

```text
鐩存帴鍐?GridPosition 浣滀负绉诲姩缁撴灉
鐩存帴鍐?TreeChild / GraphEdge / BodyMember 浣滀负姝ｅ紡缂栬緫缁撴灉
鐩存帴 DestroyEntity 鎴栫洿鎺ュ啓 PendingDestroy
鐩存帴鍒涘缓 Presentation entity 鎴?GameObject proxy 浣滀负绗簩琛ㄧ幇閾捐矾
缁曡繃 TickPipeline 娑堣垂琛屼负璇锋眰
缁曡繃 Resolver / Claim / Plan / Commit 浜х敓琛屼负缁撴灉
缁存姢闀挎湡鏉冨▉ snapshot cache
鎶婃枃浠跺竷灞€褰撲綔褰撳墠涓栫晫浜嬪疄
```

濡傛灉鏌愪釜缂栬緫鍔ㄤ綔闇€瑕佸啓鏉冨▉浜嬪疄锛岃€屽綋鍓嶆病鏈夌粺涓€鍗忚鎴栫粺涓€绯荤粺鎵挎帴锛屽氨鍏堝仠涓嬫潵璁捐瀵瑰簲鑳藉姏锛屼笉鑳藉湪 Runtime Editor 閲屽紑鏃佽矾銆?
## Debug 鏍囪璇箟

Debug 鏍囪鐨勭洰鏍囨槸璇存槑鏉ユ簮鍜岀敓鍛藉懆鏈燂紝涓嶆敼鍙樹簨瀹炲綊灞炪€?
```text
DebugSourceId 琛ㄧず鐢卞摢涓皟璇曞伐鍏锋垨浼氳瘽鍙戣捣
DebugFixtureTag 琛ㄧず杩欐槸璋冭瘯 fixture 浜х敓鐨勫疄浣撴垨璇锋眰
DebugToolSessionId 琛ㄧず鍚屼竴娆＄紪杈戜細璇?DebugSelectionState 鍙睘浜?UI 灞傦紝涓嶆槸 Domain 浜嬪疄
```

Debug 鏍囪鍙互鐢ㄤ簬锛?
```text
鎵归噺娓呯悊鏈宸ュ叿鍒涘缓鐨?fixture
鍦?UI 涓珮浜皟璇曞疄浣?杩囨护 latest debug request
鎶婃搷浣?trace 褰掑洜鍒拌皟璇曚細璇?闄愬埗 Development-only 鑳藉姏
```

Debug 鏍囪涓嶈兘鐢ㄤ簬锛?
```text
璺宠繃 Resolver
璺宠繃 Claim Arbitration
璺宠繃 Plan Arbitration
璺宠繃 Commit
璺宠繃 EntityLifecycle
缁曡繃姝ｅ紡鍏崇郴鍗忚
鍒涘缓 debug-only 娓叉煋涓栫晫
```

## 绗竴闃舵鐩爣

绗竴闃舵鍏堢敤 IMGUI 寤虹珛鍙敤鐨勮繍琛屾椂缂栬緫鍣ㄩ鏋躲€?
绗竴闃舵蹇呴』鍏峰锛?
```text
榧犳爣 hover cell
榧犳爣閫夋嫨 entity
鐭╁舰妗嗛€?閫夋嫨闆嗘樉绀?蹇嵎閿垏鎹?Select / palette / Drag / Delete
ghost preview
鏃?DG 椋庢牸 palette
selection copy
RuntimeWorldEditor debug fixture move
layout 淇濆瓨 / 鍔犺浇 / 鏀剧疆
delete request 璧?EntityLifecycle
鏄剧ず selected entity 褰撳墠甯冨眬浜嬪疄
```

绗竴闃舵浼樺厛楠岃瘉涓€涓渶灏忓竷灞€缂栬緫鍒囩墖锛?
```text
澶嶅埢鏃?DG 鐨勬浜ゆ鐩樿鎰?榛樿鍧愭爣瀵归綈褰撳墠 XZ Presentation 骞抽潰
鍒涘缓 Blocker / Ball / Conveyor / PortConnector / RotatePivot debug fixture
妗嗛€夊悗澶嶅埗 selection
妗嗛€夊悗绉诲姩 RuntimeWorldEditor 鍒涘缓鐨?debug fixture
淇濆瓨 selection layout
鍔犺浇 layout 鍚庣敤 ghost preview 鏀剧疆
鍒犻櫎 selection 鏃跺彧鎻愪氦 EntityLifecycle destroy request
```

杩欎釜鍒囩墖涓嶆槸宸ュ叿鐨勬渶缁堣寖鍥达紝鍙槸璇佹槑缂栬緫鍣ㄨ兘澶嶅埢鏃у竷灞€浣撻獙锛屽苟涓斾笉浼氭妸璋冭瘯 fixture 閲嶆帓璇墿灞曟垚姝ｅ紡鐜╂硶绉诲姩绯荤粺銆?
## 鍚庣画鑳藉姏鏂瑰悜

鍚庣画鑳藉姏鎸夌粺涓€閾捐矾閫愭澧炲姞锛?
```text
閫氱敤 entity palette
缁撴瀯澶嶅埗 / 绮樿创 / 绉诲姩
甯冨眬淇濆瓨 / 鍔犺浇
Tree 缂栬緫
Graph edge 缂栬緫
Body / Relation 鍙鍖?BehaviorRequest palette
Trace / tick diff / replay
鐜╁鍙敤 UGUI 闈㈡澘
鏉冮檺鎺у埗鍜屽彲鍙戝竷閰嶇疆
```

姣忎釜浼氬啓鏉冨▉浜嬪疄鐨勬柊缂栬緫鑳藉姏锛岄兘瑕佸厛鏈夊搴?Domain / Service 缁熶竴鍏ュ彛銆?
渚嬪锛?
```text
Tree 缂栬緫蹇呴』璧?Tree request / system
Graph 缂栬緫蹇呴』璧?Relation Protocol
Body 鍙樺寲蹇呴』鏉ヨ嚜 Body source / Graph / lifecycle
绉诲姩蹇呴』璧?BehaviorRequest / Plan / Commit
閿€姣佸繀椤昏蛋 EntityLifecycle
琛ㄧ幇蹇呴』璧?Presentation materialization
```

## UI 鎶€鏈矾绾?
绗竴闃舵锛?
```text
IMGUI
蹇€熻凯浠?鑱氱劍浜や簰璇箟鍜?ECS 閾捐矾楠岃瘉
```

绗簩闃舵锛?
```text
UGUI 鎴?UI Toolkit
鎷嗗嚭宸ュ叿鐘舵€佹ā鍨?鎶?IMGUI 缁樺埗鏇挎崲涓哄彲浜や簰闈㈡澘
淇濈暀鍚屼竴濂?ECS request / inspection service
```

鐜╁鍖栭樁娈碉細

```text
绉婚櫎 Development-only 鎿嶄綔
淇濈暀琚帺娉曟壒鍑嗙殑缂栬緫鍔ㄤ綔
鍔犲叆鏉冮檺銆佽祫婧愭秷鑰椼€佹挙閿€杈圭晫銆佷繚瀛樻牸寮忓拰缃戠粶鍚屾
```

## 楠屾敹鏂瑰悜

Runtime World Editor 鐨勯獙鏀朵笉鍙槸鈥滄寜閽兘鐐光€濓紝鑰屾槸锛?
```text
鐢ㄦ埛鑳藉湪 Play Mode 涓€夋嫨銆佹閫夊拰鎵归噺鎿嶄綔瀹炰綋
鐢ㄦ埛鑳戒繚瀛樸€佸姞杞藉拰鏀剧疆璋冭瘯甯冨眬
鍒犻櫎鍔ㄤ綔鑳借拷婧埌缁熶竴 EntityLifecycle 閾捐矾
debug 鏍囪鍙奖鍝嶇瓫閫夈€佹樉绀恒€佹竻鐞嗗拰鏉ユ簮杩借釜
宸ュ叿涓嶄細浜х敓绗簩濂楁潈濞佷簨瀹?宸ュ叿涓嶄細浜х敓绗簩濂楄〃鐜拌矾寰?绗竴闃舵鑳芥墜鍔ㄩ獙璇佹棫 DG 椋庢牸 palette / selection / copy / move / layout 娴佺▼
绗竴闃舵鏈?EditMode 娴嬭瘯瑕嗙洊宸ュ叿 helper 鍜岄摼璺竟鐣?```

## 鏄庣‘涓嶅仛

```text
涓嶆妸 IMGUI 涓存椂 UI 褰撲綔鏈€缁堢帺瀹剁晫闈?涓嶇洿鎺ユ惉鏃ч」鐩?ClientMapWorld / networkSubmitter / RuntimeEffectStore
涓嶅湪宸ュ叿閲屽疄鐜扮嫭绔嬭繍鍔ㄦ眰瑙?涓嶅湪宸ュ叿閲屽疄鐜扮嫭绔嬪叧绯荤淮鎶?涓嶄负浜嗚皟璇曟柟渚跨洿鎺ュ啓鏉冨▉缁撴灉
涓嶆妸淇濆瓨甯冨眬浣滀负褰撳墠涓栫晫鐘舵€佺紦瀛?```

## 绗竴闃舵钀藉湴鐘舵€?
褰撳墠绗竴闃舵宸茬粡钀藉湴 IMGUI Runtime World Editor 楠ㄦ灦锛?
```text
RuntimeWorldEditorState 缁存姢宸ュ叿銆乭over銆乻election set銆乥ox selection 鍜?last result
RuntimeWorldEditorUtility 鎻愪緵灞忓箷鍒?grid cell銆佸潗鏍囧钩闈㈢瓥鐣ャ€佸崟閫夈€佹閫夈€乸alette 鍒涘缓銆乧opy銆乨ebug fixture move銆乴ayout save/load/place 鍜?DeleteRequest
RuntimeWorldEditor MonoBehaviour 缁樺埗 IMGUI 闈㈡澘鍜?Game View ghost overlay锛屽苟鍦?Development-only 杈圭晫鍐呭鐞嗗揩鎹烽敭銆侀紶鏍囬€夋嫨銆乧ontext menu銆乬host preview 鍜屾搷浣滄彁浜?MovePushDebugPlaytestSetup 浼氬湪璋冭瘯鍦烘櫙涓寕杞?RuntimeWorldEditor锛屽苟鎶婄浉鏈哄浐瀹氫负姝ｄ氦椤惰 XZ 骞抽潰
```

绗竴闃舵浠嶅潥鎸佺粺涓€閾捐矾锛?
```text
Delete Request 澶嶇敤 RuntimeDebugDestroyEntityRequest锛屽啀杩涘叆 EntityLifecycle / DeferredDestroy
Palette entity 蹇呴』甯?RuntimeDebugFixtureTag 鍜?RuntimeWorldEditorEntityMetadata
Move Here 鍙Щ鍔?RuntimeWorldEditor debug fixture锛屼笉浠ｈ〃姝ｅ紡 gameplay move
hover銆乻election銆乥ox selection銆乴oaded layout 鍜?last result 涓嶅啓 ECS 鏉冨▉浜嬪疄
layout 鏂囦欢鍙弿杩?fixture 杈撳叆锛屼笉鎻忚堪褰撳墠 world authority snapshot
鍧愭爣榛樿鍖归厤 DG_Entity 鐨?XZ Presentation 骞抽潰锛涙棫 DG 鐨?XY + cellSize 鎷惧彇鍙綔涓哄吋瀹圭瓥鐣ユ樉寮忓瓨鍦?```
