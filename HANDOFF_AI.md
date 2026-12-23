# StrikeZoneFPS — AI & Developer Handoff Guide (ملف متابعة المشروع)

> **آخر تحديث:** 2026-12-23 (`v45` — Real Unity Asset Store Imports: Country House Estate Map #9, 4K PBR Insurgent Urban Hostiles, 4K PBR AK-47 FPS Viewmodel, Space Soldier & Mutant 1 Boss Zombie)  
> **للمستخدم:** تقدر تعطي هذا الملف (`HANDOFF_AI.md`) لأي AI جديد أو تفتحه في محادثة جديدة، وهيفهم فوراً إحنا وصلنا لفين، بنية المشروع، إزاي يبني APK/EXE بدون مشاكل، وإزاي يكمّل شغل على اللعبة مباشرة.

---

## 1. هوية المشروع والمسارات الأساسية (Project Info)

- **اسم المشروع:** `StrikeZoneFPS` (لعبة تصويب تكتيكية FPS 3D لنظام Windows و Android).
- **المسار الفعلي للمشروع:** `C:\Users\ghfra\Downloads\لعبة حرب\StrikeZoneFPS`
- **إصدار Unity:** `6000.0.36f1 (9fe3b5f71dbb)` — خط رسم **URP** (`Assets/Settings/PC_RPAsset.asset` و `Mobile_RPAsset.asset`).
- **معرّف حزمة الأندرويد:** `com.StrikeZone.FPS` (IL2CPP، معمارية `ARMv7 | ARM64`، وضع أفقي فقط Landscape).
- **اسم المبرمج الظاهر في اللعبة:** `برمجة: أحمد عبد الوهاب` (داخل شاشة البداية).
- **رابط تحميل آخر نسخة Android APK (Google Drive):**  
  - Link: `https://drive.google.com/file/d/1zYKzbieBcS_4txHkECzxqPuOG0tCMg9Q/view?usp=drivesdk`  
  - File ID: `1zYKzbieBcS_4txHkECzxqPuOG0tCMg9Q` (يتم تحديثه في مكانه بنفس الرابط باستخدام `gdrive mutate update`).

---

## 2. تحذير تقني حرج للـ AI القادم (CRITICAL Windows / Unity Batchmode Rule)

1. **مشكلة المسار العربي (`لعبة حرب`):**  
   المسار الرئيسي يحتوي على حروف عربية (`لعبة حرب`)، وUnity CLI (`Unity.exe -batchmode -projectPath ... -logFile ...`) قد يفشل أو يواجه مشاكل ترميز مع المسارات غير الإنجليزية.
2. **الحل الإجباري عند البناء أو فتح المحرر من سطر الأوامر:**
   أنشئ **Directory Junction** مؤقت في مسار إنجليزي بالكامل، وابنِ منه:
   ```powershell
   $real = "C:\Users\ghfra\Downloads\لعبة حرب\StrikeZoneFPS"
   $junc = "C:\Users\ghfra\StrikeZoneFPS_Build"
   New-Item -ItemType Junction -Path $junc -Target $real | Out-Null

   # بناء Win64
   Start-Process -FilePath "C:\Program Files\Unity\Hub\Editor\6000.0.36f1\Editor\Unity.exe" `
     -ArgumentList "-batchmode","-nographics","-quit","-projectPath",$junc,"-buildTarget","Win64","-executeMethod","StrikeZone.BatchApkBuilder.BuildWin64","-logFile","$junc\Build\win64_build.log" `
     -Wait -PassThru

   # بناء Android APK
   Start-Process -FilePath "C:\Program Files\Unity\Hub\Editor\6000.0.36f1\Editor\Unity.exe" `
     -ArgumentList "-batchmode","-nographics","-quit","-projectPath",$junc,"-buildTarget","Android","-executeMethod","StrikeZone.BatchApkBuilder.BuildApk","-logFile","$junc\Build\apk_build.log" `
     -Wait -PassThru
   ```
3. **تحذير عند حذف الـ Junction:**  
   **ممنوع تماماً** استخدام `Remove-Item -Recurse` على مجلد الـ Junction حتى لا يمسح ملفات المشروع الأصلية! استخدم فقط:
   ```powershell
   [System.IO.Directory]::Delete("C:\Users\ghfra\StrikeZoneFPS_Build")
   ```
4. **ملاحظة Android SDK/NDK وذاكرة Gradle في `BatchApkBuilder.cs`:**  
   البناء يضبط تلقائياً `%LOCALAPPDATA%\Android\Sdk` و`ndk\23.1.7779620` ويستخدم `JAVA_TOOL_OPTIONS="-Dfile.encoding=UTF-8 -Duser.language=en -Duser.country=US"`. قبل تشغيل `BuildApk` يفضّل مسح `Library\Bee\Android\Prj\IL2CPP\Gradle\launcher\build` لتفادي خطأ Gradle Dexing OOM.

---

## 3. وصلنا لفين؟ (Current State — v21)

آخر نسخة مجمّعة ومجربة (`v21`) تشمل **اللعب أونلاين مع الأصدقاء (مجاناً عبر إنشاء غرفة وكود انضمام)** بالإضافة إلى الحفاظ الكامل على كل مميزات `v20` الأوفلاين:

### أ-0) نظام اللعب أونلاين (`v21` — `Assets/Scripts/Networking/` + `NETWORKING.md`)
- **البنية الشبكية الموثقة في [`NETWORKING.md`](file:///C:/Users/ghfra/Downloads/%D9%84%D8%B9%D8%A8%D8%A9%20%D8%AD%D8%B1%D8%A8/StrikeZoneFPS/NETWORKING.md):**
  - يعتمد على **Netcode for GameObjects (`2.14.0`) + Unity Multiplayer Services (`2.5.1`)** بنظام **إنشاء غرفة وكود انضمام (6 أحرف) عبر خادم Relay مجاني (`WSS` عبر منفذ 443 لتجاوز قيود الشبكات وجدران الحماية)**.
  - **تبويب `ONLINE ROOMS` جديد في اللوبي (`TacticalHUD.cs`):**
    - المضيف (`Host`) يختار الطور (**`TEAM MATCH (PvP)`** أو **`CO-OP ZOMBIE SURVIVAL`**)، الخريطة (الأربع ساحات: `ArenaDepot`, `DesertOutpost`, `MegaOutpost`, `SecretLabCore`)، الحد الأقصى للاعبين (**`2 PLAYERS (1v1)`** أو `4` أو `6`)، **والتحكم الكامل في عدد البوتات من `0` إلى `10`** (بما في ذلك `0` لقتال 1v1 بشري صافي بدون أي بوتات أو `1..10` بوتات/زومبي بتوازن ومزامنة كاملة عبر `NetworkMatchSync.NetBotCount` و`EnsureDeterministicOnlineBotPool`)، والفريق — ثم ينشئ الغرفة ويحصل على **كود من 6 أحرف** + زر `COPY CODE`.
    - الأصدقاء يكتبون الكود في خانة `ENTER ROOM CODE` وينضمون للغرفة من أي جهاز (`Windows` أو `Android`)، ثم يضغط المضيف `START ONLINE MATCH FOR ALL PLAYERS` لتنتقل كل الأجهزة للمعركة في نفس اللحظة.
  - **تحسين دقة ووضوح شاشة اللابتوب (`SceneVisualEnhancer.cs` + `ProjectSettings` + `QualitySettings`):**
    - فرض دقة الشاشة الأصلية للكمبيوتر (`1920x1080+ FullScreenWindow` مع تجاوز أي إعداد قديم مخزّن)، واستبدال `FXAA` الضبابي بـ **`SMAA High`** مع ضبط عتبة الـ `Bloom` (`1.18f`) وتخفيف الضباب وإعدادات الظلال العالية لتظهر الصورة حادة تماماً بدون تغبيش.
  - **أهم الملفات الشبكية المضافة:**
    - `Assets/Scripts/Networking/NetworkSessionService.cs` — إدارة الغرف وكود الانضمام وبدء التحميل المتزامن للمراحل.
    - `Assets/Scripts/Networking/NetworkMatchSync.cs` — مزامنة الطور، الخريطة، الوقت، النقاط، سجل القتل (`Kill Feed`)، وحزم حالة البوتات/الزومبي (`15 Hz`).
    - `Assets/Scripts/Networking/NetworkPlayerAvatar.cs` — تجسيد اللاعبين المتصلين ثلاثي الأبعاد (`Host`/`Client`) بمواقع Hitbox حقيقية ومزامنة الصحة والدرع والفريق والسلاح والطلقات والقنابل.
    - `Assets/Editor/NetworkSetupBuilder.cs` — أداة توليد `NetworkMatchSync.prefab` و`NetworkPlayerAvatar.prefab` و`DefaultNetworkPrefabs.asset` و`StrikeZoneNetworkRoot.prefab`.
- **الحفاظ الكامل على الأوفلاين:** طور القصة العربية (10 حلقات)، اقتصاد المحفظة وشراء الأسلحة، ونظام الـ 3 محاولات تعمل بدون أي تأثير عندما لا تكون في غرفة أونلاين.

### أ) القصة العربية + شاشة البداية الحديثة بنظام الكاروسيل (`TacticalHUD.cs` + `ArabicShaper.cs` + `StoryMissionManager.cs`)
- **القصة كاملة بالعربي:** عناوين ووصف وحكاية كل حلقة (`EP 01` ← `EP 10`) وشاشة الإحاطة (`StoryBriefingPanel`) وتفاصيل الكاروسيل معروضة بالخط العربي السليم (`Fonts/Tahoma` + `ArabicShaper.ShapeParagraph` مع دعم `لا/لأ/لإ/لآ` والأقواس).
- **شاشة البداية بـ 3 تبويبات احترافية (كاروسيل):**
  1. **`CAMPAIGN / PLAY`:** اختيار الطور (يبدأ إجبارياً في القصة لأن `Team Match` و`Zombie Survival` مقفولان حتى الفوز بالحلقة الأولى `EP 01` أو تفعيل `VIP PASS`), الصعوبة، الوقت، ومعاينة القصة الحالية بالعربي ورصيد المحفظة (`WALLET`).
  2. **`WEAPONS ARMORY` (كاروسيل الأسلحة):** عرض كل سلاح بشكل منفرد مع أسهم `< >` وشريط مصغرات سفلي، 4 أشرطة إحصائيات (`DAMAGE`, `FIRE RATE`, `RANGE`, `MOBILITY`)، ووصف عربي وحالة القفل/الشراء والتجهيز.
  3. **`MAPS & STORY` (كاروسيل المراحل والحلقات):** استعراض الحلقات العشر (`EP 01`..`EP 10`) أو الساحات الأربع بالصور والحكاية العربية وأسهم `< >`.
- **إلغاء الشراء من داخل الجيم واقتصاد المحفظة (`GameLoop.cs` + `WeaponData.cs`):**
  - تم حذف زر المتجر `[B]` / `SHOP` من داخل اللعب نهائياً؛ اللاعب يبدأ بـ `$0` ومسدس `M1911` فقط حتى يجمع النقاط من اللعب أو يشاهد إعلاناً، وتُحوّل نقاط نهاية المباراة تلقائياً إلى فلوس في المحفظة (`MATCH POINTS -> CASH`, بمعدل `1$ لكل 2 نقطة`) لشراء الأسلحة من اللوبي:
    - `M1911`: مجاني (`$0`)، `Spectre SMG`: `$1,200`، `Golden Deagle`: `$1,400`، `M870 Shotgun`: `$1,800`، `HK416`: `$2,500`، `Vanguard AK-47`: `$3,200`، `Phantom AWP`: `$4,500`.
- **نظام الرفيايف المحدود (3 محاولات فقط):** في كل مباراة يملك اللاعب **`3 / 3 REVIVES`**؛ عند استهلاك المحاولات الثلاث والموت الرابع تنتهي المهمة بالهزيمة وتُعاد من الأول (`PlayerFPSController.cs` + `GameLoop.cs`).
- **المرحلة الخامسة الجديدة `SecretLabCore.unity` + اختلاف الأجواء (`MapAndLobbyBuilder.cs` + `SceneVisualEnhancer.cs`):**
  - بناء معمل أوميجا السري `SecretLabCore.unity` بأنابيب الاحتواء البيولوجي المضيئة والسيرفرات ومنصة الترياق المركزية (لحلقات `EP 08` و`EP 10` والأوضاع المفتوحة)، مع ضبط إضاءة وضباب مميز لكل حلقة (`EP 04` ضباب سام أخضر، `EP 06` إنذار أحمر، `EP 09/10` أجواء معمل داكنة).
- **وحش المطرقة الأصعب + شريط هيلث ضخم + ماب مصغرة (`SoldierBot.cs` + `TacticalHUD.cs`):**
  - `OMEGA HAMMER TITAN` بصحة أساسية **`2,600 HP`** (`+2,600` تتصاعد مع الصعوبة والموجة)، ضربة مطرقة `55`، وطور غضب (`ENRAGED`) تحت `50% HP` مع شريط هيلث عملاق أعلى الشاشة (`780px`).
  - **رادار ماب مصغرة (`MiniMapRadarRoot`):** دائرية أعلى يسار الشاشة تدور مع اتجاه نظر اللاعب وتُظهر الجنود الأعداء (أحمر)، الزومبي (أخضر فاتح)، الزعيم/العملاق (أحمر كبير)، الحلفاء (أزرق)، وهدف الاستخراج/الترياق (سماوي).

### ب) نظام الإعلانات واشتراك VIP (`AdManager.cs` + `StoreManager.cs`)
- **اشتراك VIP (`VIP PASS $1.99` في [`StoreManager.cs`](file:///C:/Users/ghfra/Downloads/لعبة%20حرب/StrikeZoneFPS/Assets/Scripts/Core/StoreManager.cs)):** يلغي جميع الإعلانات نهائياً (`HasVipPass`)، ويفتح جميع أسلحة القصة مجاناً (`$0`)، ويبدأ القصة بسلاحك الأساسي + `$1000` (مع ربط جاهز لـ `#if UNITY_PURCHASING` / Google Play Billing).

### ب) نظام الإعلانات (`AdManager.cs`)
- **إعلانات بمكافآت (`ShowRewarded`):** داخل المتجر الميداني (`+$350 CASH`)، وعند الموت (`INSTANT REVIVE`)، وعند نهاية المباراة (`+$300 BONUS`).
- **إعلان بيني بعد المباراة (`ShowInterstitial`):** يظهر بعد نهاية المباراة بمهلة تبريد `90s`.
- **حالة التشغيل الحالية:** مدمج بها مشغل **Test Ad Preview** جاهز وتفاعلي (`androidGameId` فارغ حالياً) مع ربط جاهز لـ `#if UNITY_ADS` — لتفعيل الربح الفعلي على Google Play، أضف حزمة `com.unity.ads` / AdMob وأدخل `androidGameId` الخاص بك في [`AdManager.cs`](file:///C:/Users/ghfra/Downloads/لعبة%20حرب/StrikeZoneFPS/Assets/Scripts/Core/AdManager.cs).

### ج) شاشة البداية والأسلحة والرصاص (`TacticalHUD.cs`, `VfxPool.cs`)
- شاشة بداية وتجهيز احترافية بعمودين (`1620 x 900`) تدعم اللمس والماوس (`BuildTitleScreen`, `CreateVisualChoiceCard`, `RefreshTitleLobbyVisuals`).
- **اختيار مستوى الصعوبة (`DifficultyLevel`):** `EASY` / `MEDIUM` / `HARD` — يضبط صحة الأعداء والزومبي، دقة تصويبهم، سرعة رد فعلهم، سرعة إطلاقهم، ضررهم، وسرعة حركتهم (`GameLoop.cs` + `SoldierBot.cs`).
- **اختيار المرحلة بالصور والأزرار (3 مراحل مجانية بالكامل):**
  1. `HANGAR DEPOT` -> `ArenaDepot.unity` (`Map_0.png`)
  2. `DESERT WIDE` -> `DesertOutpost.unity` (`Map_1.png`)
  3. `MILITARY BASE HUGE 220x220` -> `MegaOutpost.unity` (`Map_2.png`)
- **اختيار الأسلحة من مكتبة ما قبل المباراة بالصور (بدون شراء داخل اللعبة):**
  - **أسلحة أساسية (5 أسلحة):** `HK416 TACTICAL` (`Wep_HK416.png`)، `VANGUARD AK-47` (`Wep_AK47.png`)، `SPECTRE SMG` (`Wep_SMG.png`)، `PHANTOM AWP` (`Wep_AWP.png`)، و**الشوت جن `M870 TACTICAL SHOTGUN` (`Wep_Shotgun.png` — 8 رشّات + صوت ضخ خاص)**.
  - **أسلحة ثانوية:** `M1911 SIDEARM` (`Wep_M1911.png`)، `GOLDEN DESERT EAGLE` (`Wep_Deagle.png`).
- **الرصاص والمؤثرات الواقعية (`VfxPool.cs`):** رصاص ثلاثي الأبعاد دوّار برأس نحاسي مدبب (`SpitzerBulletMesh`) أو رشّات شوت جن، ذيل هوائي متلاشي، تطاير فوارغ نحاسية أو فوارغ خرطوش حمراء مع ارتداد أرضي، وشرار دائري متوهج ناعم.
- **إعدادات المباراة:** اختيار الطور (`TeamDeathmatch` أو `ZombieSurvival`)، اختيار الفريق (`Swat` أو `Hostile`)، ومؤقت المباراة، وزر `PLAY — START MATCH`.

### ب) الخرائط المتاحة (`Assets/Scenes/`)
1. `ArenaDepot.unity` — ساحة الهنجر الأصلية.
2. `DesertOutpost.unity` — خريطة الصحراء الواسعة.
3. `MegaOutpost.unity` — **الخريطة الثالثة الجديدة الضخمة والمجانية (`220m × 220m`)**:
   - مبنية بالكامل عبر `MapAndLobbyBuilder.BuildMegaOutpostScene()`.
   - تضم مدرجاً مركزياً، مهبط مروحيات، هنجرين مفتوحين، 4 أبراج مراقبة بمنحدرات صعود مزدوجة، مخابئ شمال/جنوب، حاويات وسواتر، 13 عنصر التقاط (`PickupItem`)، 12 نقطة دورية (`Waypoints`)، و`NavMeshSurface` مخبوز.
   - مسجلة في `GameLoop.MapSceneNames` و`BatchApkBuilder.cs` (`BuildWin64` و`BuildApk`) وإضاءتها مهيأة في `SceneVisualEnhancer.cs` (`isMega`).
- *(ملاحظة: `SampleScene.unity` موجود في المجلد لكنه غير داخل في `BuildPlayer`).*

### ج) القتال، الأسلحة، السكوب، الإيم، والزومبي
- **إزالة الشراء داخل اللعبة:** اللاعب يبدأ بأسلحته المختارة من اللوبي.
- **السكوب (ADS) لكل الأسلحة:** كل سلاح يدعم التصويب/السكوب، وسلاح القناص `AWP` يملك سكوب دائري قوي ومكبر (`TacticalHUD` + `PlayerFPSController`).
- **تسهيل الإيم (Aim Assist) والفيزياء:** دعم مساعدة تصويب ناعمة وتحسين فيزياء الحركة والارتداد والأنيميشن (`FpsHandsRig.cs`, `SoldierWeaponIK.cs`, `RagdollHelper.cs`, `FragGrenade.cs`).
- **الزومبي والأصوات:** نماذج زومبي PBR واقعية مع زعيم عملاق (`Assets/Resources/Zombies/ZombieWalker.prefab`, `ZombieBoss.prefab`) + أصوات زومبي مولّدة إجرائياً (`AudioSynth.cs`, `AudioManager.cs`).

### د) حماية النزول 3 ثوانٍ (`Spawn Protection`)
- مدمجة في `Assets/Scripts/Player/PlayerFPSController.cs`:
  - `SpawnProtectionRemaining`, `HasSpawnProtection`, `ActivateSpawnProtection(float duration = 3.0f)`.
  - تُفعّل تلقائياً في `ConfigureForMatch()` وعند كل `Respawn()`، وتمنع الضرر تماماً في `TakeDamage()` طالما الحماية فعالة.
  - يظهر عدّ تنازلي واضح في الـ HUD: `SPAWN SHIELD  X.Xs` (`_spawnShieldObj` / `_spawnShieldText` في `TacticalHUD.cs`).

### هـ) التحكم للموبايل (Mobile Touch Controls)
- واجهة لمس دائرية متكاملة مع عصا تحكم ديناميكية وأزرار إطلاق/سكوب/قفز/انحناء/إعادة تعبئة/قنبلة (`MobileTouchInput.cs`, `TouchControlPad.cs`, `InstantTouchButton.cs`, وأيقونات `Assets/Resources/TouchUI/*.png`).

---

## 4. خريطة الملفات البرمجية (Code Map)

### Editor Tools (`Assets/Editor/`)
- `BatchApkBuilder.cs` — بناء `Win64` (`Build/StrikeZoneFPS.exe`) و`Android` (`Build/StrikeZoneFPS.apk`) وتطبيق أيقونة اللعبة (`Assets/Textures/AppIcon.png`).
- `MapAndLobbyBuilder.cs` — بناء مشهد `MegaOutpost.unity` وتوليد صور معاينة الخرائط والأسلحة (`Assets/Resources/LobbyUI/*.png`).
- `ZombieAndMapBuilder.cs` — أدوات بناء الزومبي وخريطة `DesertOutpost`.

### Runtime Scripts (`Assets/Scripts/`)
- **Core:** `GameLoop.cs`, `StoryMissionManager.cs`, `AdManager.cs`, `StoreManager.cs`, `SceneVisualEnhancer.cs`, `Palette.cs`, `Ease.cs`, `LiveServiceBridge.cs`
- **Networking:** `NetworkSessionService.cs`, `NetworkMatchSync.cs`, `NetworkPlayerAvatar.cs` (`Assets/Scripts/Networking/`) + `Assets/Editor/NetworkSetupBuilder.cs`
- **Player:** `PlayerFPSController.cs`, `MobileTouchInput.cs`
- **Combat:** `WeaponData.cs`, `WeaponArsenal.cs`, `FpsHandsRig.cs`, `FragGrenade.cs`, `Hitbox.cs`, `PickupItem.cs`
- **AI:** `SoldierBot.cs`, `SoldierWeaponIK.cs`, `RagdollHelper.cs`
- **UI:** `TacticalHUD.cs`, `TouchControlPad.cs`, `InstantTouchButton.cs`, `BotHealthBar.cs`, `ArabicShaper.cs`
- **Audio / VFX:** `AudioManager.cs`, `AudioSynth.cs`, `VfxPool.cs`

---

## 5. سجل الإصدارات الأخيرة (Git History)

| Commit | الوصف |
|---|---|
| `d6ab4b3` | `v15: visual map/weapon lobby cards, MegaOutpost 220x220 free map, 3s spawn shield` |
| `fd93da7` | `v14: pre-match armory library, no in-game shop, all-weapon ADS & circular AWP scope, aim assist, zombie audio, graphics/physics/IK upgrades` |
| `483ce75` | `v13: dedicated circular TouchUI, dynamic joystick, Frag Grenades, SoldierWeaponIK, smooth gait & pistol pose` |
| `53d9ee8` | `Replace cartoon zombies with realistic PBR Zombies and Giant FatZombie Boss Mutant` |
| `9b20db9` | `Add instant multi-touch mobile controls, AppIcon, Arabic dev credit, CC0 Zombies + Giant Boss, and wide DesertOutpost map` |

---

## 6. حالة البناء والتحقق الحالية (Verified Build Status — v45)

- **تحديث `v45` — استيراد ودمج 5 حزم حقيقية من `Unity Asset Store` تم تنزيلها من حساب المستخدم (`Country House FREE`, `Insurgent (Urban)`, `Sci Fi Space Soldier PolygonR`, `FREE Sci-Fi Trooper Man v3`, `Morbid Creatures Mutant 1`) وتحويل 35 خامة بالكامل إلى `URP/Lit` (صفر مواد وردية):**
  - **الخريطة التاسعة الجديدة — البيت القديم (`Assets/Scenes/CountryHouse.unity`, Map Index `8`, `البيت القديم (خريطة وسط)`):** ساحة ريفية `88m × 88m` تضم بيتين قديمين أصليين (`House_Prefab.prefab`) بدقة 4K PBR ومداخل مفتوحة حول ساحة قنبلة مركزية مرصوفة، أسوار حجرية نظيفة بأعمدة، أرضية عشب ريفية خضراء وتلال خضراء خارجية، سيارتي `Jeep Renegade` حقيقيتين، براميل وسواتر وأشجار، نزول متقابل (`minCrossDist=53.5m`, `midStreet=0`, `bombDist=0.00m`) و`NavMesh` مخبوز بالكامل. تم استثناؤها من `EnvironmentRealismEnhancer` للحفاظ على خاماتها الريفية، وتوليد صورة المعاينة الحقيقية `Assets/Resources/LobbyUI/Map_8.png`.
  - **توحيد الأعداء على شخصية `Insurgent (Urban)` الحقيقية بدقة 4K PBR (`Assets/Resources/Characters/HostileVisual.prefab`):** ربط `Assets/Animations/SoldierAnimator.controller` وتحديث `SoldierBot.EnsureTeamHumanVisual` لاستبدال كل بوتات الأشرار تلقائياً بمجسم المسلح الملثم المتحرك بوضعية قتالية كاملة وسلاح IK (صفر A-Pose).
  - **سلاح `VANGUARD AK-47` حقيقي بدقة 4K PBR (`Assets/Resources/Weapons/AK47_FPS.prefab`):** استبدال مجسم `AK-47` الإجرائي بمجسم `Ak47.fbx` الأصلي عالي الدقة في منظور اللاعب الأول داخل `WeaponArsenal.cs` (مع إصلاح `IsVariantPartName` ليدعم `AK_Real4K_Mesh` و`AK47_`).
  - **زعيم الزومبي الجديد (`Assets/Resources/Zombies/Mutant1Zombie.prefab`):** ربط `Morbid Creatures Mutant 1` الحقيقي مع `ZombieAnimController.controller` لـ `GIANT BOSS MUTANT` مع إبقاء `FatZombie.FBX` المتوهج بالبرتقالي للزومبي المتفجر (`EXPLOSIVE BOOMER`).
  - **تجهيز شخصية `SpaceSoldierVisual.prefab`** (`Sci_Fi_Space_Soldier`, `SoldierAnimator.controller`, `scale=0.88`)، وتحديث **`TacticalHUD.cs`** لدعم **9 خرائط** ديناميكياً في اللوبي والأونلاين ورفع `CurrentAppVersionNum=45` (`UPDATES (v45)`).
  - **نتائج الفحص التلقائي والبصري (Win64 GPU — 3 جولات):** `CONTENT_R2_EXIT=0`, `WIN64_R3_EXIT=0`, `EXE_EXIT=0`, **`SHADERS totalRenderers=330 badShaders=0`**, **`MATCH bombDist=0.00 swatBots=4 hostiles=5 midStreet=0 minCrossDist=53.5`**, **`DONE errors=0`**.
  - **البناء النهائي والشحن:** `SHIP_WIN64_EXIT=0` (`1,044,852,531` B), `SHIP_APK_EXIT=0` (**`StrikeZoneFPS.apk`: `451,693,510` B**, `sha256: f59fdeed4320a8807eec880d9fdf99f74fa59cb4cc2971b945ca449cf4fa3b49`).

- **تحديث `v44` — إصلاح توقف البوتات في `TeamDeathmatch` + قنبلة `C4` بنظام `Counter-Strike` + تصميمان مستقلّان بالكامل لـ `PULSAR LASER-X` و`TITAN .50 CAL` + زومبي متفجر تخين (`EXPLOSIVE BOOMER`) + زر فحص التحديثات الحي في اللوبي (`UPDATES v44`):**
  - **حركة البوتات النشطة (`SoldierBot.MoveToNextWaypoint`):** رجوع تلقائي لـ `GameObject.Find("Waypoints")` عند غياب مراجع الدورية + ذكاء مطاردة ومناورة نشط (`72%`) يتجه نحو أقرب عدو حي من بداية الجيم. النتيجة: **`botsMoved=7/7`, `maxMove=11.7m` في 3 ثوانٍ**.
  - **نظام القنبلة بنظام Counter-Strike (`BombObjectiveController.cs`, `SoldierBot.cs`, `PlayerFPSController.cs`):** قنبلة `C4` واحدة فقط مع حامل واحد (`PlayerCarriesBomb` أو `CarrierBot`)؛ فقط حاملها يمكنه الزرع. عند مقتل الحامل تسقط القنبلة بعمود ضوء ساطع ومهلة `0.85s`، ويلتقطها أي زميل من الأشرار (لاعب أو بوت) بالمشي فوقها (`playerHasC4=True`, `bombDropOk=True`).
  - **تصميمان مستقلان 100% للسلاحين الجديدين (`WeaponArsenal.cs`, `HK416` مخفي بالكامل):**
    - **`PULSAR LASER-X`:** بندقية `Railgun` بيضاء/جرافيت بسكتين مغناطيسيتين مفتوحتين، نواة ليزر زرقاء مضيئة، 5 حلقات تسريع، منظار رقمي، وخلية طاقة متفككة عند إعادة التعبئة.
    - **`TITAN .50 CAL`:** قناصة `Barrett M82` ضخمة بجسم معدني مسطح طويل، مقبض حمل جانبي، مخزن عريض 10 طلقات، كابح فوهة مستطيل ضخم، منظار طويل ببرج ذهبي وعدسة كهرمانية، وثنائي أرجل ثقيل.
  - **الزومبي المتفجر التخين (`EXPLOSIVE BOOMER` — `SoldierBot.cs`, `GameLoop.cs`):** في `ZombieSurvival` (أوفلاين وأونلاين)، مجسم `FatZombie.FBX` (`1.22x`) متوهج بالبرتقالي الناري؛ ينفجر عند قتله أو اقترابه (`<= 6.5m` ضرر تنازلي حتى `54` للاعب مع اهتزاز كاميرا وتضرر الزومبي المحيطين `115`!). النتيجة: **`boomers=2`**.
  - **زر فحص التحديثات الحي (`TacticalHUD.cs`):** زر `UPDATES (v44)` في الهيدر العلوي للوبي يتصل تلقائياً بـ `api.github.com/repos/asdasdzx55/StrikeZoneFPS/releases/latest` ويضيء بالأخضر عند توفر إصدار جديد مع فتح رابط التحميل.
  - **سكنات متجر Unity المجانية الموصى بها (تم فحص الرابط من حساب المستخدم المسجل):** `Insurgent (Urban)` (`ArtStore3D`), `Insurgent - (LITE)` (`ArtStore3D`), `Sci Fi Space Soldier PolygonR`, `[FREE] Sci-Fi Trooper Man v3`.
- **نتائج الفحص التلقائي والبصري (`VerifyV44Runtime`, Win64):** `BUILD_EXIT=0`, `RUN_EXIT=0`, **`pass=True errors=0 botsMoved=7/7 maxMove=11.7m playerHasC4=True bombDropOk=True boomers=2`**.

- **تحديث `v43` — إصلاح عطل انهيار بناء اللوبي في `v42` (`IndexOutOfRangeException`) وجميع الأعطال المرتبطة به:**
  - **السبب الجذري (`TacticalHUD.cs:274`):** مصفوفة أزرار شريط الأسلحة `_wepStripBtns` كانت محددة بحجم ثابت **`13`** بينما أصبح عدد الأسلحة **`15`** بعد إضافة `PULSAR LASER-X` و`TITAN .50 CAL` في `v42`. أدى ذلك لحدوث `IndexOutOfRangeException` أثناء بناء الواجهة، فأوقف بناء صفحة **الخرائط (`MAPS/STORY`)** و**الأونلاين** و**التقدم** وزر **بدء الجيم (`DEPLOY — START MISSION`)**!
  - **الإصلاحات الشاملة:**
    - جعل أحجام جميع مصفوفات الأشرطة ديناميكية (`new Button[MenuWeapons.Length]`, `MenuGrenades.Length`, `WeaponSkinCatalog.Skins.Length`, `PlayerSkinCatalog.Skins.Length`) وتوزيع أزرار الـ 15 سلاحاً ديناميكياً داخل الشاشة بدون خروج عن الحواف.
    - رفع حد فهرس السلاح الأساسي `SelectedPrimaryIndex` في `GameLoop.cs` من `0..9` إلى **`0..11`** وإضافة `plasma_laser_x => 10` و`barrett_m82_50 => 11` في حفظ واختيار السلاح.
    - تحديث عنوان التبويب الفرعي من `WEAPONS (13)` إلى `$"WEAPONS ({MenuWeapons.Length})"` (`15`) وإزالة كلمة `PUBGVILLAGE` المتبقية من بطاقة معاينة صفحة `PLAY` (`VALLEYVILLAGE`).
- **نتائج الفحص الشامل (`VerifyV43AllPages`, Win64):** `WIN64_V43_BUILD_EXIT=0`, **`errors=0`**, `play=True`, `wep=True`, `wepBtns=15`, `map=True/True`, `online=True`, `prof=True` — فحص بصري لجميع الصفحات الخمس، كلها كاملة وواضحة وبصفر أخطاء.

- **تحديث `v42` — توحيد هوية فرق الشرطة والأشرار + إتاحة الصعود لسطوح كل بيوت قرية الوادي (`10/10`) + فصل نزول الفريقين ووضع القنبلة بالمركز + إضافة سلاحين جديدين (`PULSAR LASER-X` و`TITAN .50 CAL`):**
  - **توحيد الهوية (`Assets/Resources/Characters/SwatVisual.prefab` & `HostileVisual.prefab`, `SoldierBot.EnsureTeamHumanVisual`, `NetworkPlayerAvatar.EnsureTeamAvatarVisual`):** ضمان أن **كل فريق الشرطة** (`Swat`) يرتدي المدرع الأسود والذهبي، و**كل فريق الأشرار** (`Hostile`) — بمن فيهم اللاعب أونلاين عند اختيار الأشرار — يرتدي مجسم المسلحين الموحد.
  - **صعود كل بيوت قرية الوادي (`PubgVillageBuilder.cs`):** تصحيح زاوية السلم الداخلي في البيوت ذات الطابقين (`-27.5°` بدلاً من `+27.5°`) مع باب شرفة وسلّم خارجي مزدوج للسطح، وتحويل البيوت الـ 6 ذات الطابق الواحد إلى سطوح قناصة مسطحة بحواجز منخفضة وسلالم خارجية بزاوية مريحة (`33°`). النتيجة: **`houses=10/10`**.
  - **فصل النزول ومركز القنبلة (`PubgVillageBuilder.cs`, `GameLoop.GetDeterministicTeamSpawn`):** إبعاد فريقي الشرطة والأشرار لطرفَي الخريطة (`z ≈ -52` مقابل `z ≈ +52`، بدون أي نزول وسط الشارع: `midStreet=0`, `minCrossDist=103.0m`)، وإزالة النصب الصخري من منتصف القرية ليصبح موقع القنبلة في المركز **`(0.00, 0.00)`** تماماً.
  - **سلاحان جديدان (`WeaponData.cs`, `WeaponArsenal.cs`, `VfxPool.SpawnLaserBeam`, `AudioSynth.cs`, `TacticalHUD.cs`):**
    - **`PULSAR LASER-X` (`$3,800`):** سلاح ليزر يطلق أشعة طاقة زرقاء فورية (`LineRenderer` + صوت ليزر خاص، `34` ضرر، `40/160`).
    - **`TITAN .50 CAL` (`$4,200`):** قناصة ثقيلة مضادة للدروع (`150` ضرر، `2.5× HS`، `5/25`، كابح فوهة مستطيل وصوت انفجاري قوي).
- **نتائج الفحص التلقائي والبصري (`VerifyV42Runtime`, Win64):** `VILLAGE_REBUILD_EXIT=0`, `WIN64_V42_BUILD_EXIT=0`, `RUN_V42_EXIT=0`, **`pass=True swatOk=4 swatBad=0 hostileOk=3 hostileBad=0 midStreet=0 minCrossDist=103.0 bombDist=0.00 houses=10/10`**.

- **تحديث `v41` — إصلاح موضع زر التبديل بين القناص والرشاش (`OMNI-X HYBRID`) + رفع دقة ومجسمات الأسلحة (`OMNI-X`, `AWP`, `AK-47`, `SMG`, `M870`, `M249`, `Minigun`) + تجميع روابط سكنات وأسلحة مجانية من `Unity Asset Store`:**
  - **إصلاح موضع `OmniModeToggleBtn` (`TacticalHUD.cs`):** كان الزر سابقاً على `(-190, 252)` فوق زر إطلاق النار (`TouchFireBtn`) وإعادة التعبئة (`TouchReloadBtn`) مباشرةً على الموبايل. نُقل ديناميكياً عبر `PositionOmniModeButton(touchOn)` إلى **`(-216, 594)` (`278×44`) فوق `TouchScopeBtn` و`TouchCrouchBtn` بدون أي تداخل** على الموبايل، وإلى **`(-206, 266)` (`276×38`) فوق صف `[Q] CALL ALLIES`** على الكمبيوتر، مع مزامنة حالته مباشرة مع `_mobileTouchRoot.activeSelf` وتلوين واضح للوضع النشط (`AUTO-SNIPER` أخضر / `HEAVY BOLT` ذهبي).
  - **رفع جودة ومجسمات الأسلحة (`WeaponArsenal.cs`):**
    - **`OMNI-X HYBRID`:** أُعيد بناؤه فوق **مجسم `Rifle_HK416.fbx` الحقيقي عالي الدقة** (مع حركة المخزن الأصلي `_hkBaseMag` عند إعادة التعبئة!) بدلاً من المجسم المكعب السابق، مع ماسورة قناص طويلة محلزنة، كابح فوهة مزدوج الفتحات، منظار متغير التكبير ببرجي ضبط وعدسات زجاجية زرقاء/خضراء، ميكرو ريد دوت علوي (`holoArch`)، ثنائي أرجل (`bipod`)، وشرائط ليزر جانبية دقيقة `2mm`.
    - **`AWP`, `AK-47`, `SMG`, `M870`, `M249`, `Minigun`:** إضافة أسنان سكة `Picatinny`، حلقات تبريد وتخفيف للماسورة وكاتم الصوت، أضلاع غطاء `AK-47`، قفل المخزن، وسادة كتف مطاطية، أبراج ضبط المنظار وعدسة أمامية، وحلقة تثبيت أمامية ثالثة للـ `Minigun`.
  - **سكنات اللاعبين المجانية:** لم يتم برمجة/رسم أي سكنات إجرائية جديدة التزاماً بطلب المستخدم — تم تجهيز قائمة روابط سكنات وأسلحة مجانية من `Unity Asset Store` لإضافتها من حساب المستخدم أو بعد تفعيل `chrome://inspect/#remote-debugging`.
- **نتائج التحقق البصري (`VerifyV41Runtime`, Win64):** `WIN64_V41_BUILD_EXIT=0`, `RUN_V41_EXIT=0`, `omniFound=True`, **`overlaps=0`** مع أزرار اللمس.

- **تحديث `v40` — استبدال مجسم الشرطي الطفولي ذي الشورت (`Character_SWAT_A.fbx`) بعميل تكتيكي واقعي مدرّع بالأسود المطفي والذهب المعدني `24K` (مطابق لصورة `GOLD COMMANDER`):**
  - **جسم كامل واقعي + خامات PBR مخصّصة (`2048px`):** استُبدل `Character_SWAT_A.fbx` بنموذج `SK_Military_Survivalist.fbx` كامل الطول (بنطال قتالي طويل، سترة `MOLLE`، قفازات جلدية، وبوت تكتيكي بأربطة ذهبية) داخل `SwatSoldier.prefab`، `NetworkPlayerAvatar.prefab` (`tintTargets=9`)، `IndustrialDistrict.unity` (`1` بوت مفكوك)، و`FactoryYard.unity` (`4` بوتات مفكوكة).
  - **رسم UV مخصّص بدون تداخل (`Assets/Textures/SwatArmored/` + `Assets/Materials/SwatArmored/`):** 5 خرائط `Albedo` + 5 خرائط `Metallic/Smoothness` خطية مع خرائط `Normal` الأصلية؛ ألواح الصدر والجانبين والكتفين والركبتين وبند مفاصل القفازات مطلية بذهب `Satin 24K` مصقول يتحرك بانسيابية كاملة مع كل أنيميشن بدون أي `Clipping`.
  - **خوذة باليستية هندسية ملساء (`Assets/Meshes/SwatArmored/` + `TacticalSwatUpgradeBuilder.cs`):** إخفاء `SK_Military_Head1` تحت قناع `Balaclava` أسود (صفر ظهور للأنف أو الشفاه)، وبناء `Mesh` ملساء مخصّصة لكل من قبة الخوذة (مع تنعيم خط اللحام الخلفي 360°)، درع الوجه الذهبي العاكس المنحني (`GoldVisorMesh`)، واقي الفك والذقن المحكم (`MandibleMaskMesh`)، حامل المنظار الليلي (`NvgShroudMesh`) الملتصق بالجبهة، سكك التثبيت الجانبية، وسماعات الأذن التكتيكية.
  - **توافق سكنات اللاعبين أونلاين (`NetworkPlayerAvatar.cs`):** الحفاظ التلقائي على المظهر الأسود/الذهبي المميّز لـ `swat_default` و`gold_commander` وتلوين السكنات الأخرى ديناميكياً عبر `MaterialPropertyBlock`.
- **نتائج الفحص البصري المقرب (`VerifyV40SwatRuntime`, 5 زوايا على Win64 GPU — 3 جولات تحسين):** `RUN_V3_EXIT=0`, `swatFound=True`, `armorParts=9`, `hasOldLowPoly=False` — خوذة ملساء تماماً، صفر أشكال بدائية، صفر تداخل، وصفر أخطاء.
- **Win64 & Android APK:** تم البناء النهائي النظيف بعد حذف ملفات الفحص المؤقتة (`SHIP_WIN64_EXIT=0`, `SHIP_APK_EXIT=0`, `StrikeZoneFPS.apk` بحجم `324,076,198` بايت، `sha256: 16e8b03ef4e043f7516e96cb8e36c9f1fd336b6d74d4610f9e1f3b591d1f1d49`) وإصدار **`v40`** على GitHub (`asdasdzx55/StrikeZoneFPS`).

- **تحديث `v39` — سكنات اللاعبين (`PLAYER SKINS (6)`) + إزالة اسم `ببجي/PUBG` وتطوير واقعية قرية الوادي + إبقاء `OMNI-X HYBRID` رشاشًا أوتوماتيكًا حتى مع فتح السكوب:**
  - **سكنات اللاعبين (`PLAYER SKINS (6)` — `PlayerSkinData.cs`, `GameLoop.cs`, `WeaponArsenal.ApplyActivePlayerSkin`, `NetworkPlayerAvatar.NetPlayerSkinId`, `Assets/Resources/LobbyUI/Char_*.png`):** إضافة تبويب فرعي رابع في المتجر بجانب الأسلحة والقنابل/الدروع وسكنات الأسلحة لعرض وشراء 6 بدلات تكتيكية (`SWAT OPERATOR $0`, `DESERT RECON $800`, `JUNGLE RANGER $950`, `ARCTIC GHOST $1,100`, `SHADOW OPS $1,200`, `GOLD COMMANDER $2,800`) تُطبّق على **أذرع وقفازات اللاعب في المنظور الأول** مع الحفاظ على خامة الجلد، وتُزامَن أونلاين على **مجسم اللاعب ثلاثي الأبعاد** (`NetPlayerSkinId`).
  - **إزالة أي ذكر لكلمة `ببجي`/`PUBG` ورفع واقعية `قرية الوادي` (`PubgVillageBuilder.cs`, `StoryMissionManager.cs`, `TacticalHUD.cs`):** تغيير كل العناوين الظاهرة إلى **`قرية الوادي (10 بيوت قابلة للدخول)` / `VALLEY VILLAGE`**، وإعادة بناء القرية بتفاصيل واقعية (واجهات متآكلة، قواعد حجرية، أبواب خشبية مفتوحة ومظلات معدنية، نوافذ بزجاج وإطارات، مداخن ووحدات تكييف، شوارع متشققة، أعمدة إنارة دافئة، أشجار متعددة الطبقات، وسلسلة جبال متصلة مولّدة بـ `Perlin Noise Mesh` بدلاً من الكتل المكعبة، مع صورة معاينة GPU حقيقية `Map_5.png`).
  - **تعديل `OMNI-X HYBRID` ليفضل رشاشًا أوتوماتيكًا حتى مع فتح السكوب (`WeaponArsenal.cs`, `TacticalHUD.cs`):** الوضع الافتراضي **`[V] SCOPED AUTO-SNIPER`** يطلق رشاشًا سريعًا **`652 RPM`** بدقة قناص وضرر عالٍ **`52` (`130` هيدشوت)** حتى مع فتح السكوب `18°`! مع بقاء `[V]` خيارًا ثانويًا لقنص الطلقة الواحدة الثقيلة (`105` ضرر).
- **نتائج الفحص التلقائي والبصري (`VerifyV39Runtime`, Win64 Standalone):** **`PASS=6 FAIL=0 EXCEPTIONS=0`** (جولتان — استُبدلت الجبال المكعبة بسلسلة جبال `Perlin Noise Mesh` وتُحفَظ خامة القفازات الجلدية في الجولة 2 مع تأكيد خلو النصوص من `PUBG`/`ببجي` وعمل شراء السكن الذهبي وبقاء `OMNI-X` رشاشًا أوتوماتيكًا مع السكوب).
- **Win64 & Android APK:** تم تحديث البناء النهائي بالكامل وإصدار **`v39`** على GitHub (`asdasdzx55/StrikeZoneFPS`).

---

## 7. برومبت جاهز للنسخ في أي AI جديد (Copy-Paste Prompt)

إذا فتحت محادثة جديدة مع أي مساعد ذكي، انسخ له الرسالة التالية:

```text
أكمل معي العمل على مشروع لعبة StrikeZoneFPS في المسار:
C:\Users\ghfra\Downloads\لعبة حرب\StrikeZoneFPS

اقرأ أولاً ملف HANDOFF_AI.md وملف NETWORKING.md الموجودين داخل مجلد المشروع بالكامل لفهم آخر ما وصلنا إليه (v45 — استيراد 5 حزم حقيقية من Unity Asset Store: خريطة البيت القديم CountryHouse.unity التاسعة، أعداء Insurgent Urban 4K PBR متحركين، سلاح AK-47 حقيقي 4K PBR، زعيم Mutant 1، وتجهيز SpaceSoldier، إضافة لكل أنظمة v25–v44) وفهم قاعدة الـ Junction الخاصة بمسار اللعبة العربي عند تشغيل Unity Batchmode.
بعد قراءة الملفين، لخّص لي في سطرين أنك فهمت الحالة الحالية واسألني عن التعديل أو الإضافة الجديدة المطلوبة.
```
