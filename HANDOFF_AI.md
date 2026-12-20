# StrikeZoneFPS — AI & Developer Handoff Guide (ملف متابعة المشروع)

> **آخر تحديث:** 2026-12-21 (`v37` — Step-by-Step Beginner EP01, Safe Zombie Spawn + 3s Grace, Dedicated Grenades & Gear Store, 2-Row Story Episode Grid, Easy Walkable Extraction + Floor Guiding Arrows & Online Room Code/QR Choice)  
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

## 6. حالة البناء والتحقق الحالية (Verified Build Status — v37)

- **تحديث `v37` — تدرّج تعليمي للمرحلة الأولى `EP 01` + مسافة نزول آمنة للزومبي ومهلة 3 ثوانٍ + قسم مستقل لشراء القنابل والحزام + شبكة الحلقات الـ15 في صفين + أسهم إرشادية للأرض والـHUD + اختيار الاتصال برقم الغرفة أو رمز `QR`:**
  - **المرحلة الأولى التعليمية (`EP 01` — `StoryMissionManager.cs`, `SoldierBot.cs`):** القطاع الأول (`SEC 1`) يظهر فيه **حارس تدريبي واحد فقط** (`IsTutorialGuard=true`, `70 HP`, `4 dmg`, مهلة `2.65s`, انتشار `0.28f`) بدون شريط الزعيم الأحمر (`GetActiveBoss()` يتجاهل `!HoldInStandby`)، ثم `2` حراس (`SEC 2`)، ثم `2` زومبي بطيئين (`SEC 3` مع مهلة 3 ثوانٍ)، ثم زعيم مصغر مخفف (`300 HP`, `SEC 4`).
  - **مسافة نزول آمنة للزومبي + مهلة 3 ثوانٍ (`GameLoop.cs`, `SoldierBot.cs`, `StoryMissionManager.cs`):** في طوري القصة والزومبي لا ينزل الزومبي أمام اللاعب مباشرة (`minDist >= 20m` أساسي / `16m` بديل)، وتبدأ مهلة `3.0s` عند بداية الجيم/الموجة/القطاع لا يركض أو يهاجم فيها الزومبي (`IsZombieGraceActive`).
  - **قسم متجر القنابل والعتاد المستقل داخل `WEAPONS` (`TacticalHUD.cs`, `WeaponArsenal.cs`, `GameLoop.cs`):** تبديل بين **`WEAPONS (13)`** و**`GRENADES & GEAR (4)`** بأيقونات PNG شفافة جديدة (`Wep_GrenadeFrag/Heavy/Fire/Belt.png`) لعرض وشراء `FRAG ($0)`، `HEAVY C4-FRAG ($1,100)`، `NAPALM FIRE BOMB ($1,350)`، و**حزام القنابل الإضافي `+1 CARRY` (`$600`, حتى `+2` = `5` قنابل بداية)**.
  - **إصلاح شريط اختيار حلقات القصة (`TacticalHUD.RebuildMapStrip`):** استبدال الصف الواحد المقصوص خارج الشاشة بشبكة **صفين نظيفين** داخل `1360px` (`EP 01..08` ثم `EP 09..15`، أقصى طرف `667px`).
  - **منطقة نهاية سهلة الوصول + أسهم توجيه (`StoryMissionManager.cs`, `TacticalHUD.cs`):** دالة `ResolveEasyWalkableTarget` تثبّت كل `Checkpoint` و`Extraction` على أرض مستوية متصلة بالـ`NavMesh` (`|y - startY| <= 1.6m`) دون عوائق أو قفز، مع **6 أسهم أرضية متوهجة (`URP/Lit` + `_EMISSION`)** تتدفق نحو الهدف (`StoryGuideArrow_0..5`) + مؤشر علوي **`▲ / ◄ / ► XXm`** داخل شريط الهدف.
  - **اختيار الاتصال بين اللاعبين: رقم الغرفة أو `QR` (`RoomQrService.cs`, `Assets/Plugins/ZXing/zxing.dll`, `TacticalHUD.cs`):** المضيف يملك `COPY CODE` و**`SHOW QR`** (نافذة `QR` عالية التباين عبر مكتبة `ZXing.Net 0.16.9` MIT)، والمنضم يملك إدخال الرقم/`PASTE`/`JOIN ROOM` أو **`SCAN QR`** عبر كاميرا `WebCamTexture` مع طلب صلاحية الكاميرا على أندرويد ورسالة احتياطية آمنة عند عدم توفر الكاميرا.
- **نتائج الفحص التلقائي والبصري (`VerifyV37Runtime`, Win64 Standalone):**
  - الجولة 1: `PASS=9 FAIL=1` وكشفت خطأ شيدر `Unlit` منزوع عند البناء في `EnsurePathArrowPool()` — تم الإصلاح فوراً إلى `Universal Render Pipeline/Lit` مع `_EMISSION` + تصغير placeholder خانة `ROOM CODE`.
  - الجولة 2: **`PASS=9 FAIL=1 EXCEPTIONS=0`** (الوحيد الذي فشل كان لأن التشغيل الأول حفظ `ZombieSurvival` في `PlayerPrefs` فظهرت 8 خرائط في `01`؛ وقد تأكدنا من لقطة الجولة 1 أن `15` حلقة قصة في صفين `maxEdgeX=667.0`، وفي الجولة 2 أن `arrows=6` واضحة بالصورة المكبّرة وتتجه للأمام نحو الحارس الوحيد `active=1 tut=True`، و`Boss bar hidden`، و`graceActive=True`، و`zCount=6 minDist=18.9m`، و`ZXing QR` تشفير+فك تشفير متطابق `AB12CD`، وشراء حزام القنابل `bonus=1`).
- **Win64 Build (`Build/StrikeZoneFPS.exe`):** ناجح بدون أخطاء (`SHIP_WIN64_EXIT=0`, `Result=Succeeded Errors=0 Warnings=4 Size=684883599`).
- **Android APK (`Build/StrikeZoneFPS.apk`):** ناجح بدون أخطاء (`SHIP_APK_EXIT=0`, `Result=Succeeded Errors=0 Warnings=18 Size=1941871410`, حجم ملف الـ APK: `318,573,005` bytes).
- **GitHub Releases (`asdasdzx55/StrikeZoneFPS`):** مرفوع على فرع `main` وإصدار `v37`.

---

## 7. برومبت جاهز للنسخ في أي AI جديد (Copy-Paste Prompt)

إذا فتحت محادثة جديدة مع أي مساعد ذكي، انسخ له الرسالة التالية:

```text
أكمل معي العمل على مشروع لعبة StrikeZoneFPS في المسار:
C:\Users\ghfra\Downloads\لعبة حرب\StrikeZoneFPS

اقرأ أولاً ملف HANDOFF_AI.md وملف NETWORKING.md الموجودين داخل مجلد المشروع بالكامل لفهم آخر ما وصلنا إليه (v37 — مرحلة أولى تعليمية EP 01 بحارس واحد خفيف، مسافة آمنة للزومبي ومهلة 3 ثوانٍ، قسم مستقل للقنابل والحزام +1 داخل المتجر بأيقونات جديدة، شبكة 15 حلقة قصة في صفين بدون قص خارج الشاشة، نقطة نهاية سهلة مع 6 أسهم أرضية متوهجة ومؤشر علوي، واختيار الاتصال أونلاين برقم الغرفة أو رمز QR عبر ZXing.Net، إضافة لأنظمة v25–v36) وفهم قاعدة الـ Junction الخاصة بمسار اللعبة العربي عند تشغيل Unity Batchmode.
بعد قراءة الملفين، لخّص لي في سطرين أنك فهمت الحالة الحالية واسألني عن التعديل أو الإضافة الجديدة المطلوبة.
```
