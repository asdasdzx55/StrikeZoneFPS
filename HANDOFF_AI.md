# StrikeZoneFPS — AI & Developer Handoff Guide (ملف متابعة المشروع)

> **آخر تحديث:** 2026-12-13 (`v21` — Online Multiplayer Rooms via Host & Join Code + Relay WSS, PvP 2–6 Players & Co-op Zombie Survival + Full Offline v20 Story Preserved)  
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

## 6. حالة البناء والتحقق الحالية (Verified Build Status — v35)

- **تحديث `v35` — تطوير ضخم لطور القصة (15 حلقة مع تقسيم الخريطة الواحدة لمرحلتين منفصلتين + نقاط تفتيش وحواجز عزل) + إضافة خريطة المصنع الجديدة `FactoryYard` (من حزمة متجر يونتي `Map_v1`) + توزيع وعودة عشوائية ديناميكية للزومبي:**
  - **خريطة جديدة من متجر يونتي (`Assets/Scenes/FactoryYard.unity` — Map Index `7`, `FactoryYardImporter.cs`, `Map_7.png`):**
    - استيراد خريطة **`Map_v1.unity`** المملوكة محلياً داخل حزمة `RPG/FPS Game Assets (Industrial Set v3.0)` وتغليفها في ساحة `88m × 88m` مع إضافة `16` `MeshCollider` مفقود، وخامات URP معتمة وسياج شبكي شفاف سليم، و`NavMeshSurface` أرضي فقط (`CollectObjects.Volume`)، وصورة معاينة نهارية طبيعية (`Assets/Resources/LobbyUI/Map_7.png`).
    - إضافتها في `GameLoop.MapSceneNames` (أصبح المجموع **8 خرائط**)، `BatchApkBuilder.cs`، `EnvironmentRealismEnhancer.cs`، وقائمة الخرائط والأونلاين في `TacticalHUD.cs`.
  - **توزيع وعودة عشوائية ديناميكية للزومبي (`GameLoop.cs`, `SoldierBot.cs`):**
    - استبدال التوزيع الثابت بـ **5 أنماط هجوم عشوائية** (`Surround Ring` بزاوية متغيرة، `NE Ambush`، `SW Flank`، `Split Pincer`، `Random Waypoint Surge`) مع سجل `_recentZombieSpawns` لتفادي تكرار نفس الموقع.
    - تفعيل `GetDynamicZombieRespawn` داخل `SoldierBot.Respawn()` في طور الزومبي بحيث يعود كل زومبي يموت من زاوية ومكان **مختلف وجديد** مع ضمان ثباته على الأرض و`PathComplete`.
  - **تحديث طور القصة إلى `15` حلقة مترابطة وتقسيم الخريطة الواحدة لمسارين/مرحلتين (`StoryMissionManager.cs`, `TacticalHUD.cs`):**
    - دمج خرائط **`TacticalStronghold`** (`EP 04`) و**`TacticalHouse`** (`EP 07`) و**`FactoryYard`** و**`IndustrialDistrict`** و**`MegaOutpost`** داخل القصة.
    - تقسيم الخرائط الكبيرة إلى **مرحلتين منفصلتين بحواجز حجر صحي (`StorySectorBarrier`) وإضاءة مختلفة (`sunTint` / `fogTint`) ومسارات مخصصة:**
      - `FactoryYard`: **`EP 08` (القطاع الجنوبي A)** ثم **`EP 09` (القطاع الشمالي B + زومبي وزعيم — على بُعد 48m)**!
      - `IndustrialDistrict`: **`EP 10` (الجادة الغربية -> الجسر)** ثم **`EP 11` (خزانات الوقود الشمالية + زومبي وزعيم)**!
      - `MegaOutpost`: **`EP 12` (البوابة الجنوبية -> المهبط)** ثم **`EP 13` (الهناجر الشمالية -> مصعد المعمل)**!
      - إضافة **نقطة تفتيش وسط المسار (`StoryCheckpointPad`)** تعطي `+200 PTS` و`+25 HP` (`HealBonus`) وذخيرة وتحدّث نقطة العودة.
- **نتائج الفحص التلقائي والبصري (`VerifyV35`, Win64 Standalone):** `PASS=9 FAIL=0 EXCEPTIONS=0` (`APP_EXIT=0`, `MAP_COUNT_IS_8_WITH_FACTORY_YARD len=8`, `STORY_EPISODES_COUNT_15 count=15`, `FACTORY_YARD_NAVMESH_VALID`, `DYNAMIC_ZOMBIE_RESPAWN_VARIES_LOCATIONS pattern=3 zombies=6 moved=6`, `EP08_FACTORY_SECTOR_A_ROUTE`, `EP09_FACTORY_SECTOR_B_OPPOSITE_WING distFromA=48.0`, `EP10_INDUSTRIAL_SECTOR_A_ROUTE`, `EP07_VILLA_ROUTE_CHECKPOINT`, `EP04_STRONGHOLD_ROUTE_CHECKPOINT`).
- **Win64 Build (`Build/StrikeZoneFPS.exe`):** ناجح بدون أخطاء (`WIN64_EXIT=0`, `Result=Succeeded Errors=0 Warnings=4 Size=683287504`).
- **Android APK (`Build/StrikeZoneFPS.apk`):** ناجح بدون أخطاء (`APK_EXIT=0`, `Result=Succeeded Errors=0 Warnings=18 Size=1923815819`, حجم ملف الـ APK: `317,321,144` bytes).
- **GitHub Releases (`asdasdzx55/StrikeZoneFPS`):** مرفوع على فرع `main` وإصدار `v35`.

---

## 7. برومبت جاهز للنسخ في أي AI جديد (Copy-Paste Prompt)

إذا فتحت محادثة جديدة مع أي مساعد ذكي، انسخ له الرسالة التالية:

```text
أكمل معي العمل على مشروع لعبة StrikeZoneFPS في المسار:
C:\Users\ghfra\Downloads\لعبة حرب\StrikeZoneFPS

اقرأ أولاً ملف HANDOFF_AI.md وملف NETWORKING.md الموجودين داخل مجلد المشروع بالكامل لفهم آخر ما وصلنا إليه (v35 — خريطة المصنع الجديدة FactoryYard من Map_v1 داخل حزمة متجر يونتي ليصبح المجموع 8 خرائط، و15 حلقة قصة مترابطة مع تقسيم الخرائط الكبيرة لمرحلتين منفصلتين بحواجز عزل ونقاط تفتيش وإضاءة مختلفة، وتوزيع وعودة ديناميكية عشوائية للزومبي بـ 5 أنماط هجوم، إضافة لأنظمة v25–v34) وفهم قاعدة الـ Junction الخاصة بمسار اللعبة العربي عند تشغيل Unity Batchmode.
بعد قراءة الملفين، لخّص لي في سطرين أنك فهمت الحالة الحالية واسألني عن التعديل أو الإضافة الجديدة المطلوبة.
```
