# Move / Push 涓氬姟鐩爣

## 鐩爣

寤虹珛绗竴鏉″彲鎵嬪姩绔埌绔獙璇佺殑琛屼负涓氬姟閾捐矾锛?
```text
鐜╁鎴栨祴璇曡緭鍏ュ彂璧?move
-> move 鍛戒腑鍙帹鍔?blocker
-> 褰撳墠 request 缁撴潫涓?push-created success / blocked / succeeded
-> 褰撳墠 tick 鍒涘缓甯?ReadyTick 鐨勬爣鍑?push request
-> push request 閲嶆柊缁忚繃 Resolver / Claim / Consequence Plan / Commit
-> 涓栫晫鎸夊綋鍓嶆潈濞佷簨瀹為€愭鎺ㄨ繘
```

绗竴鐗堥€夋嫨 **鍒?tick request 杩為攣**锛屼笉閫夋嫨鍚?tick 鍘熷瓙鎺ㄦ暣鏉￠摼銆?
褰撳墠瀹炵幇璺緞璁板綍鍦?`docs/Path/Service/Behavior/move-push-business-path.md`銆倂1 宸茶惤鍦颁负鏍囧噯 `BehaviorRequest(Move/Push)`銆乣BehaviorRequestReadyTick` gate銆佹樉寮忔柟鍚戣緭鍏ャ€乻ource / causality / dedupe 鏁版嵁銆丮ovement Reducer v0銆丆anMove plan build銆丅lockedByPushable handler 鍒涘缓鍚庣画 PushRequest锛屼互鍙?Commit 鍐?`GridPosition`銆備唬鐮佺洰褰曚笂锛孧ovePush 灞炰簬 `Service/Behavior/Modules/Movement/MovePush`锛岄€氳繃鍏变韩 Pipeline 濂戠害鎺ュ叆琛屼负涓婚摼璺紝涓嶆嫢鏈夌鏈?request / commit / result 璺緞銆備粛鏈惤鍦?`AtomicPushChain`銆乣PushBackfill`銆丮ovementPermission銆丆onveyor / Wind / GE 派生 movement 参数 鍜岀粨鏋勫寲 Trace銆?
杩欎釜鐩爣涓嶆槸涓轰簡鏈€蹇妸绠卞瓙浠?A 鎺ㄥ埌 B锛岃€屾槸涓轰簡楠岃瘉锛?
```text
琛屼负 request 鍙互浜х敓鍚庣画 request
鍚庣画 request 蹇呴』閲嶆柊璧板畬鏁磋涓轰富閾捐矾
姣忎竴姝ラ兘璇诲彇褰撳墠宸叉彁浜や簨瀹?source request 涓嶇洿鎺ラ€掑綊鎻愪氦涓嬫父缁撴灉
Consequence 鍙眰瑙ｅ綋鍓?request 鐨勫綋鍓嶄竴姝ュ悗鏋?Plan 鍙繚瀛樺綋鍓?request 宸叉眰瑙ｇ殑寰呮彁浜よ鍒掑拰 conflict key
Commit 浠嶆槸 GridPosition 鐨勫敮涓€鏉冨▉鍐欏叆鍙?璺?tick 琛屼负鐢?ECS 鏁版嵁缁勪欢琛ㄨ揪锛屼笉鐢卞璞¤皟鐢ㄩ摼琛ㄨ揪
```

## 鏈

```text
MoveRequest锛氳姹傛煇涓?actor / body 娌挎柟鍚戠Щ鍔ㄤ竴姝ャ€?PushRequest锛氳姹傛煇涓?push entry / body 娌挎柟鍚戣鎺ㄥ姩涓€姝ャ€?ReadyTickRequestChain锛歮ove 鎴?push 鍛戒腑鍙帹鍔?blocker 鍚庯紝鍒涘缓鍚庣画 ready tick 鐨?push request銆?PushEntry锛氳鎺ヨЕ涓斿厑璁镐綔涓?push 鍏ュ彛鐨?entity 鎴?body member銆?PushSubject锛氱湡姝ｈ鎺ㄥ姩鐨勪綔鐢ㄥ崟浣嶃€傚崟浣撴垨 resolved Body銆?PushSource锛氫骇鐢熻繖娆?push 鐨勪笂娓?request銆佹満鍏虫垨 runtime銆?ReadyTick锛氬悗缁?request 鏈€鏃╁彲浠ヨ琛屼负閾捐矾澶勭悊鐨?tick銆?Causality锛氬悗缁?request 鍜屼笂娓?request / source 鐨勯潪鏉冨▉鍥犳灉鍏宠仈锛岀敤浜庤皟璇曘€佸幓閲嶅拰琛ㄧ幇銆?```

## 鏍稿績鍐崇瓥

```text
Move / Push v1 浣跨敤 ReadyTickRequestChain銆?鍚?tick AtomicPushChain 涓嶈繘鍏ョ涓€鐗堛€?涓€涓?request 瑕佷箞浜х敓鑷繁鐨?plan锛岃涔堜骇鐢熷悗缁?request / terminal锛屼笉鍦ㄥ悓涓€涓?request 鍐呭悓鏃堕€掑綊灞曞紑鏁存潯 push 閾俱€?鍚庣画 push request 涓嶈兘缁曡繃 Runtime / Request銆丷esolver銆丆laim Arbitration銆丆onsequence Resolve銆丳lan Arbitration銆丆ommit銆丷esult Lifecycle銆?鍚庣画 push request 浠庡垱寤烘椂灏辨槸鏍囧噯 BehaviorRequest锛孯eadyTick gate 鍙帶鍒跺畠浣曟椂杩涘叆鍚庣画 stage銆?Move / Push v1 鎸夋暟鎹┍鍔?ECS 鍐欐硶瀹炵幇锛氱粍浠朵繚瀛樿緭鍏ャ€乺eady tick銆乻ource銆乧ausality銆乨edupe key锛泂ystem 鎸夐樁娈垫壒閲忓鐞?request銆?```

杩欐剰鍛崇潃锛?
```text
绗?N tick:
  A move right
  A 鍓嶆柟鏄彲鎺ㄥ姩 B
  A 涓嶅湪褰撳墠 request 鍐呯洿鎺ユ帹瀹屾暣鏉￠摼
  绯荤粺鍒涘缓 B 鐨勬爣鍑?push request锛孯eadyTick = N + cost

绗?N + cost tick:
  B push right
  B 鐨?push request 閫氳繃 ready tick gate
  B 鎸夊綋鍓嶄笘鐣屼簨瀹為噸鏂拌В鏋愩€佷徊瑁併€佹眰瑙ｅ拰鎻愪氦
```

濡傛灉鍦?N 鍒?N + cost 涔嬮棿锛孊 鎴?B 鍓嶆柟鏍煎瓙琚叾浠栬涓烘敼鍙橈紝鍚庣画 push 蹇呴』鎸夋柊浜嬪疄閲嶆柊鍒ゅ畾銆?
## 涓轰粈涔堝厛鍋氬垎 tick

鍒?tick push 鏇存帴杩?DG 鐨勬牳蹇冧綋楠岋細

```text
涓栫晫閫氳繃鍥哄畾閫昏緫 tick 閫愭鎺ㄨ繘
鎺ㄥ姏浼犳挱鍙互琚叾浠栫帺瀹舵垨鏈哄叧浠嬪叆
闀块摼涓嶄細鍦ㄤ竴涓?request 閲屼竴娆℃€у喕缁撲笘鐣屽苟绠楀畬
浼犻€佸甫銆侀鍦恒€佽嚜鍔ㄧ悆鍙互澶嶇敤鍚屼竴绉嶅悗缁?request 璇箟
琛ㄧ幇灞傚彲浠ョ湅瑙佷紶鎾繃绋?```

鍚?tick 鍘熷瓙閾句粛鐒舵槸鍚堟硶鑳藉姏锛屼絾瀹冨睘浜庡彟涓€涓ā寮忥細

```text
AtomicPushChain
-> 涓€涓?request 鐢熸垚鏁存潯閾剧殑澶氫釜 GridDisplacement plan item
-> 鍚屼竴涓?plan 鍘熷瓙鎴愬姛鎴栧け璐?```

绗竴鐗堜笉瀹炵幇瀹冿紝閬垮厤鍚屾椂寮曞叆涓ゅ push 璇箟銆?
## 涓婚摼璺?
鍒?tick Move / Push 浠嶄娇鐢ㄥ綋鍓嶄竷涓?Behavior Service 涓婚樁娈碉細

```text
Runtime / Request
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

`ReadyTickRequestChain` 琛ㄧ幇涓哄涓爣鍑?`BehaviorRequest`銆俽eady tick gate 浣嶄簬 Runtime / Request 鍐呴儴 stage锛屽彧鍐冲畾 request 鏄惁鍙繘鍏?declaration / resolver / claim / consequence / plan / commit銆傚畠涓嶆槸鏂颁富灞傦紝涓嶆槸 EventBus锛屼笉鏄嫭绔?Motion 闃熷垪锛屼篃涓嶆槸鐙珛璇锋眰杞戒綋銆?
## 鏁版嵁椹卞姩瀹炵幇鍘熷垯

Move / Push 涓嶅啓瀵硅薄寮忔帶鍒跺櫒璋冪敤閾撅細

```text
涓嶅啓 MoveController.Push()
涓嶈 move consequence 鐩存帴閫掑綊璋冪敤 push resolve
涓嶄繚瀛橀殣钘?pending queue
涓嶆妸浼犳挱閾捐棌鍦ㄥ璞℃湰鍦扮姸鎬?```

绗竴鐗堝彧鎺ュ彈鏁版嵁椹卞姩璺緞锛?
```text
BehaviorRequest 琛ㄨ揪涓€娆¤涓鸿姹?BehaviorRequestReadyTick 鎴栫瓑浠风粍浠惰〃杈句綍鏃跺彲澶勭悊
BehaviorPushRequestInput 琛ㄨ揪鏂瑰悜鍜?push 杈撳叆
source / causality 缁勪欢琛ㄨ揪闈炴潈濞佹潵婧愬叧绯?dedupe key 琛ㄨ揪绛変环鍘婚噸
system group 鎸夐樁娈垫壂鎻忔樉寮忕粍浠?```

杩欐牱鍚庣画绉诲姩銆佹棆杞€佽繛鎺ャ€佸弽寮圭瓑涓氬姟鍙互缁х画澶嶇敤鍚屼竴鏉?request / resolver / claim / plan / commit 涓婚摼璺紝鑰屼笉鏄悇鑷暱鍑轰竴濂楄皟鐢ㄥ叆鍙ｃ€?
## Move v1 璇箟

MoveRequest 鐨勭洰鏍囪涔夛細

```text
actor / resolved body 灏濊瘯娌挎柟鍚戠Щ鍔ㄤ竴姝?```

Move / Push 閫氳繃 declaration銆乺esolver銆丮ovement contribution producer銆丮ovement Reducer 鍜?Movement Solve 璇诲彇锛?
```text
BehaviorRequest
鍙€夋樉寮?BehaviorAcceptedClaimIntent
BehaviorResolvedBody / BehaviorResolvedMember
GridPosition
GridSpatialIndex blocker 蹇収
PushEntry / Pushable / MovementPermission 绫?public facts 鎴栧悗缁瓑浠风粍浠?```

Movement Solve / handler 缁撴灉鍒嗘敮锛?
```text
鐩爣鏍间负绌猴細
  鐢熸垚褰撳墠 request 鐨?BehaviorConsequencePlan
  plan 鍐呭寘鍚?actor / body 鐨?GridDisplacement plan item
  Commit 鎴愬姛鍚?request Succeeded

鐩爣鏍兼湁涓嶅彲鎺ㄥ姩 blocker锛?  褰撳墠 request Blocked
  涓嶅垱寤哄悗缁?push request

鐩爣鏍兼湁鍙帹鍔?PushEntry锛?  褰撳墠 request 涓嶉€掑綊鎺ㄥ畬鏁存潯閾?  Core 鍙骇鍑?BlockedByPushable outcome
  MovePush 鍏蜂綋 handler 鍒涘缓甯?ready tick 鐨勬爣鍑?PushRequest
  褰撳墠 request 杩涘叆 PushRequestCreated 鎴栫瓑浠?succeeded reason
```

绗竴鐗堟帹鑽愶細

```text
Move 鍛戒腑鍙帹鍔?blocker 鏃讹紝褰撳墠 MoveRequest 杩涘叆 PushRequestCreated 鎴栫瓑浠?succeeded reason銆?瀹冭〃绀衡€滄湰娆?move 鎴愬姛浜х敓浜嗗悗缁?push鈥濓紝涓嶈〃绀?blocker 宸茬粡绉诲姩銆?source runtime 涓嶇瓑寰呬笅娓?push 鎴愯触銆?```

濡傛灉涓氬姟甯屾湜鈥滅帺瀹惰绛夌瀛愮湡鐨勬帹鍔ㄦ垚鍔熸墠绠?move 鎴愬姛鈥濓紝閭ｄ笉鏄湰鐩爣鐨勯粯璁よ涔夛紝闇€瑕佸崟鐙紑鍚?wait-child-result 妯″紡銆?
## Push v1 璇箟

PushRequest 鐨勭洰鏍囪涔夛細

```text
push subject 娌挎柟鍚戣鎺ㄥ姩涓€姝?```

PushRequest 鍜?MoveRequest 涓€鏍峰繀椤婚噸鏂扮粡杩囷細

```text
Resolver
Claim Arbitration
Consequence Resolve
Plan Arbitration
Commit
Result Lifecycle
```

Push Consequence Resolve 缁撴灉鍒嗘敮锛?
```text
鐩爣鏍间负绌猴細
  鐢熸垚褰撳墠 PushRequest 鐨?GridDisplacement plan item
  Commit 鎴愬姛鍚?PushRequest Succeeded

鐩爣鏍兼湁涓嶅彲鎺ㄥ姩 blocker锛?  PushRequest Blocked
  subject 涓嶅姩

鐩爣鏍兼湁鍙帹鍔?PushEntry锛?  褰撳墠 PushRequest 鍒涘缓甯?ready tick 鐨勪笅涓€璺?PushRequest
  褰撳墠 PushRequest 涓嶇瓑寰呬笅涓€璺崇粨鏋?```

杩欎細褰㈡垚鍒?tick 閾撅細

```text
A move -> B push request
B push -> C push request
C push -> 鎴愬姛绉诲姩鎴?blocked
```

鏄惁瑕佸湪 push 鎴愬姛鍚庡洖浼犲苟绉诲姩涓婃父 subject锛屼笉鍦ㄧ涓€鐗堥粯璁よ寖鍥村唴銆傜涓€鐗堝彧淇濊瘉鈥滄瘡涓€姝ユ槸鐙珛 request锛屽苟鎸夊綋鍓嶄簨瀹炲垽瀹氣€濄€傚鏋滈渶瑕佺粡鍏告帹绠卞瓙閲屽熬绔厛鍔ㄣ€佸啀閫愭鍥炰紶璁╁墠闈㈠疄浣撶Щ鍔紝闇€瑕佸崟鐙畾涔?`PushPropagationState` 鎴?`PushBackfillRequest`銆?
## 绗竴鐗堣寖鍥?
绗竴鐗堝簲璇ュ彧鍖呭惈锛?
```text
Move 鍛戒腑绌烘牸骞剁Щ鍔?Move 鍛戒腑涓嶅彲鎺ㄥ姩 blocker 骞?blocked
Move 鍛戒腑鍙帹鍔?PushEntry 鍚庡垱寤哄悗缁?PushRequest
PushRequest 鍒?ready tick 鍚庨噸鏂拌繘鍏ヨ涓轰富閾?Push 鍛戒腑绌烘牸骞剁Щ鍔?Push 鍛戒腑涓嶅彲鎺ㄥ姩 blocker 骞?blocked
Push 鍛戒腑鍙帹鍔?PushEntry 鍚庡垱寤轰笅涓€璺?PushRequest
source request 涓嶇瓑寰?downstream request 鎴愯触
鍚庣画 request 鏈?ready tick銆乨irection銆乻ource / causality銆乼arget / entry
鍚?tick 鍚?target / direction 鐨勫悗缁?push request 鍋氱瓑浠峰幓閲嶏紝涓嶅仛鍚戦噺鍚堟垚
```

绗竴鐗堜笉鍖呭惈锛?
```text
鍚?tick AtomicPushChain
灏剧鎴愬姛鍚庣殑鍥炰紶鎻愪氦
鐖?request pending 绛夊緟 child result
浼犻€佸甫 / 椋庡満 / 鑷姩鐞?PushVector 鍚堟垚 / 鎶垫秷
澶氭帴瑙?push
鏃嬭浆鏋㈣酱 push 鍝嶅簲
push 鍏嶇柅 tag / effect
瀹屾暣 MovementPermission / GameplayEffect / Attribute 绯荤粺
缃戠粶棰勬祴 / rollback
缁撴瀯鍖?Trace
```

## 鍘婚噸涓庡悎骞?
绗竴鐗堝繀椤婚伩鍏嶅悓涓€涓?source 鍦ㄥ悓 tick 瀵瑰悓涓€涓?target 閲嶅鐢熸垚澶氫釜绛変环 PushRequest銆倂1 鍙仛绛変环鍘婚噸锛屼笉鍋?push vector 鍚堟垚銆佹姷娑堟垨澧炵泭銆?
鎺ㄨ崘鏈€灏?key锛?
```text
ReadyTick
RequestTypeId
PushSubject 鎴?PushEntry
Direction
SourceKind
```

绛変环璇锋眰鍙繚鐣欎竴涓唬琛?request銆備唬琛ㄩ€夋嫨浣跨敤 deterministic 椤哄簭锛歝reated tick銆乻ource request id銆乻ource stable id銆乴ocal sequence銆傝鍘婚噸鐨勬潵婧愬彧璁板綍涓洪潪鏉冨▉ causality 鏍锋湰銆傚幓閲嶄笉鑳藉鍔犵Щ鍔ㄨ窛绂伙紝涓嶈兘鏀瑰彉 direction锛屼笉鑳界粫杩?Claim / Plan Arbitration銆?
濡傛灉鍚?tick 澶氫釜 movement source 浣滅敤鍒板悓涓€涓?subject锛屽綋鍓嶅厛杩涘叆 Movement Contribution Reducer v0 鍋氬悓鍚戝悎鎴愩€佸弽鍚戞姷娑堟垨鍨傜洿杞?unresolved銆備笉瑕佺敤榛樿 `MotionSlot` claim 鎶婂鏉ユ簮杩愬姩鎻愬墠鍓旈櫎銆?
## 涓?Plan / Movement Contribution Reducer 鐨勫叧绯?
Plan 鏄綋鍓?request 宸叉眰瑙ｅ悗鏋滅殑闈炴潈濞佽鍒掕浇浣擄紝涓嶆槸涓囪兘 channel銆?
鍒?tick push 涓嶆妸鏁存潯浼犳挱閾惧杩涗竴涓?plan銆傚畠鍙湪褰撳墠 request 鍐呰〃杈惧綋鍓嶈繖涓€姝ョ殑鍚庢灉锛?
```text
褰撳墠 request 鑳界Щ鍔細
  鐢熸垚 GridDisplacement plan item + conflict key

褰撳墠 request 闇€瑕佹淳鐢熷悗缁?push锛?  鐢熸垚甯?ready tick 鐨勬爣鍑?BehaviorRequest
  褰撳墠 request 涓嶉€掑綊鍐欎笅娓?GridDisplacement plan item
```

杩欎繚璇侊細

```text
Plan Arbitration 鍙徊瑁佸綋鍓?tick 宸叉眰瑙ｇ殑 plan
Commit 鍙彁浜ゅ綋鍓?tick accepted plan
鍚庣画 push 閲嶆柊璇诲彇鍚庣画 tick 鐨勬潈濞佷簨瀹?```

Move銆丳ush銆佸悗缁?Conveyor銆乄ind 鎴?已批准的 movement 参数来源 鐨勫悓 tick 铻嶅悎鐢?Consequence / Plan 涔嬮棿鐨?Movement Contribution Reducer 鎵挎媴锛?
```text
Move / Push / Conveyor / Wind
-> Movement contribution
-> Movement Contribution Reducer
-> final GridDisplacement plan
-> Plan Arbitration
-> Commit
```

Movement Contribution Reducer 鍙鐞?movement 涓氬姟鏃忕殑鍚岀被杈撳叆铻嶅悎锛涘畠涓嶆槸鐙珛 Motion 灞傦紝涔熶笉鏄墍鏈?GA / GE 鐨勬硾鍖?Channel銆?
## 涓?Claim 鐨勫叧绯?
Claim 浠嶅彧澶勭悊鈥滆兘鍚﹀崰鐢ㄦ樉寮忕嫭鍗犳墽琛岃祫婧愨€濈殑璧勬簮閿併€?
Move / Push v1 榛樿涓嶅啀闇€瑕?`MotionSlot` 鎴?`CurrentGridCell` claim 鎵嶈兘杩涘叆瑙勫垯姹傝В銆傚彧鏈夊綋鏌愪釜 request 绫诲瀷鏄庣‘闇€瑕佺嫭鍗?ActionSlot銆丆astSlot銆乄eaponSlot銆両nteractionSlot 鎴栧叾浠栨墽琛岃祫婧愭椂锛屾墠鐢遍厤缃?/ mapper 鏄惧紡鐢熸垚 claim candidate銆?
鐩爣鏍兼渶缁堝崰鐢ㄣ€佸啓 `GridPosition`銆丮oveTarget 鍐茬獊浠嶇敱 Consequence Plan 鐨?conflict key 琛ㄨ揪锛屼笉鎻愬墠濉炶繘 Claim candidate銆?
## 涓?Result 鐨勫叧绯?
姣忎釜 request 鍙骇鐢熻嚜宸辩殑鏈€缁?`BehaviorResult`銆?
```text
MoveRequest 浜х敓 PushRequest
MoveRequest 鐨?Result 涓嶇瓑浜?PushRequest 鐨?Result
PushRequest 鍚庣画澶辫触锛屼笉鑷姩鍥炴粴 MoveRequest
```

濡傛灉鏌愪釜琛屼负绋嬪簭鎯崇瓑寰呬笅娓?push 缁撴灉锛岄渶瑕佹樉寮忕殑 wait-child-request / causality join 璇箟锛涜繖涓嶆槸绗竴鐗堥粯璁ゃ€?
## 鎵嬪姩绔埌绔獙璇佺洰鏍?
绗竴鐗堝畬鎴愬悗锛岀敤鎴峰簲璇ヨ兘鍦?Unity 涓墜鍔ㄩ獙璇侊細

```text
1. 鐜╁鎴栨祴璇?actor 闈㈠墠涓虹┖锛岃緭鍏?move锛宎ctor 鍦?Commit tick 鍚庣Щ鍔ㄤ竴鏍笺€?2. actor 闈㈠墠鏄笉鍙帹鍔?blocker锛岃緭鍏?move锛宎ctor 涓嶅姩锛宺equest 杩斿洖 blocked銆?3. actor 闈㈠墠鏄?pushable box锛岃緭鍏?move锛屾湰 tick 鍒涘缓鍚庣画 push request锛宎ctor 涓嶇洿鎺ラ€掑綊鎺ㄥ姩鏁存潯閾俱€?4. 鍒?ready tick 鍚庯紝box 鐨?push request 閲嶆柊杩涘叆琛屼负閾撅紝box 鍓嶆柟涓虹┖鍒?box 绉诲姩銆?5. 鍒?ready tick 鍓嶏紝鎵嬪姩鎴栧彟涓€涓涓虹Щ鍔?box / blocker锛屽悗缁?push 鎸夋柊浜嬪疄閲嶆柊鍒ゅ畾銆?6. 涓や釜杩炵画 box 鐨勫満鏅腑锛宲ush 姣?tick 鍙帹杩涗竴璺虫垨涓€涓槑纭楠わ紝涓嶅湪涓€涓?request 涓竴娆℃€ф彁浜ゆ暣鏉￠摼銆?7. 浠讳綍涓€姝?blocked 鏃讹紝鍙奖鍝嶅綋鍓?request锛涘凡瀹屾垚鐨勪笂娓?request 涓嶅洖婊氥€?8. 鏁翠釜杩囩▼涓病鏈夌粫杩?TickPipeline銆丳lan Arbitration銆丆ommit 鎴?EntityLifecycle銆?```

鑷姩楠岃瘉鑷冲皯杩愯 Unity EditMode 娴嬭瘯锛?
```text
BehaviorMovePushTests
BehaviorConsequencePlanTests
BehaviorCommitTests
BehaviorRequestLifecycleTests
BehaviorProgramRuntimeFoundationTests
BehaviorClaimCandidateTests
BehaviorClaimArbitrationTests
BehaviorPropagationResolverTests
```

## 鍚庣画鑳藉姏

```text
AtomicPushChain锛氫竴涓?request 鍐呭師瀛愭眰瑙ｆ暣鏉￠摼銆?PushBackfill锛氬熬绔垚鍔熷悗鎸変紶鎾姸鎬佸洖浼犵Щ鍔ㄤ笂娓?subject銆?MovementContributionReducer 鎵╁睍锛氬綋鍓?v0 宸叉敮鎸?Move / Push 鍚?Body 鍚?tick 鍚堟垚銆佹姷娑堝拰 unresolved锛涘悗缁墿灞?Conveyor / Wind銆佽鐩栥€乧lamp 鎴栬矾寰勬媶鍒嗐€?PushOnEnter锛氫紶閫佸甫 / 椋庡満 / 鍦版牸杩涘叆鎴栧仠鐣欒緭鍑?push request銆?MovementPermission锛欳anMove / CanBePushed / CanBeMechanismPushed 绛夎兘鍔涗簨瀹炪€?PushImmunity锛氭満鍏?push 鍏嶇柅銆乼ag / effect / attribute gate銆?RotatePivotPush锛氭棆杞灑杞翠笌 push 鎺ヨЕ鍝嶅簲銆?StructuredTrace锛氬睍绀?request 娲剧敓銆侀樆鎸°€佸悎骞躲€亀inner / loser 鍜?commit 鍘熷洜銆?```
