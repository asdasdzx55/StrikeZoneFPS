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

## 6. حالة البناء والتحقق الحالية (Verified Build Status — v34)

- **تحديث `v34` — أصوات حقيقية لإعادة التعبئة والموت وتأكيد القتل + وهج إطلاق نار واقعي (بدل الفشار) + إضافة 3 أسلحة جديدة (`NF-8`, `M249 SAW LMG`, `G18C Auto Pistol`):**
  - **أصوات واقعية جديدة (`Assets/Resources/Audio/`, `AudioManager.cs`, `WeaponArsenal.cs`, `GameLoop.cs`, `SoldierBot.cs`):**
    - استخراج وتحويل 10 ملفات WAV من حزمة `Easy FPS` المملوكة محلياً: **`reload_mag_out.wav`** و**`reload_mag_in.wav`** و**`reload_rack.wav`** (نظام إعادة تعبئة ميكانيكي من 3 مراحل متزامن مع مدة كل سلاح)، **`weapon_draw.wav`** عند التبديل، **`hitmarker_real.wav`**، **`enemy_death_0.wav` / `enemy_death_1.wav`** (صوت موت ثلاثي الأبعاد للجنود البشر)، **`player_hit_grunt.wav`**، إضافةً إلى **`kill_confirm.wav`** و**`headshot_kill_confirm.wav`** عند إسقاط أي عدو.
  - **إعادة بناء الوهج الواقعي لإطلاق النار (`VfxPool.cs`, `Assets/Resources/VFX/`):**
    - استبدال جسيمات الكرات الصفراء المتساقطة بنظام من 3 طبقات واقعية خاطفة (`0.030s–0.055s`): نجمة لهب أمامية شفافة (`muzzle_star_0/1.png`) + لهب مخروطي متقاطع موجه (`muzzle_side_plume.png`) + شرارات دقيقة وخيط دخان باهت مع ضبط شدة `_muzzleLight` وحجم الوهج لكل نوع سلاح.
  - **إضافة 3 أسلحة جديدة (المجموع 11 سلاحاً في اللوبي — `WeaponData.cs`, `WeaponArsenal.cs`, `GameLoop.cs`, `TacticalHUD.cs`, `NF8WeaponImporter.cs`):**
    - **`NF-8 TACTICAL RIFLE`** (`nf8_tactical`, `$2,800`, 32 طلقة): مجسم ثلاثي الأبعاد حقيقي مستخرج بخاماته الكاملة من `Easy FPS` (`Body` + `Magazine` مثبّت داخل المجرى الأمامي، `Assets/Resources/Weapons/NF8_FPS.prefab`) مع أيقونة `Wep_NF8.png`.
    - **`M249 SAW LMG`** (`m249_lmg`, `$3,600`, **100 طلقة**): رشاش ثقيل مخصص مع صندوق ذخيرة ودرع سبطانة وحامل ومشبك ثنائي القوائم مع أيقونة `Wep_M249.png`.
    - **`G18C AUTO PISTOL`** (`glock18_auto`, `$950`, **24 طلقة أوتوماتيك**): مسدس ثانوي سريع بمخزن ممتد مع أيقونة `Wep_G18C.png`.
    - تصحيح حدود `GameLoop.SetLobbyOptions` لتقبل الفهارس `0..7` (أساسي) و`0..2` (ثانوي)، وتنسيق شريط الأسلحة السفلي في اللوبي لعرض جميع الـ 11 سلاحاً بدون تداخل.
- **نتائج الفحص التلقائي والبصري (`VerifyV34`, Win64 Standalone):** `PASS=12 FAIL=0 EXCEPTIONS=0` (`APP_EXIT=0`, `REAL_RELOAD_CLIPS_LOADED`, `REAL_KILL_CONFIRM_LOADED`, `REAL_ENEMY_DEATH_CLIPS_LOADED count=2`, `REAL_HITMARKER_LOADED`, `REAL_ZOMBIE_CLIPS_LOADED count=9`, `REALISTIC_MUZZLE_FLASH_LOADED`, `NF8_PREFAB_LOADED_AND_ACTIVE`, `RELOAD_STARTED`, `KILL_CONFIRM_TRIGGERED`, `G18C_AUTO_PISTOL_EQUIPPED_MAG_24`, `M249_LMG_EQUIPPED_MAG_100`). بعد مراجعة الصور نُفّذت 3 لمسات دقة أخيرة (محاذاة فوهة `NF-8`، مشبك قوائم `M249`، وتهدئة زر اختيار نمط `G18C`) ثم أُعيد البناء النهائي بالكامل.
- **Win64 Build (`Build/StrikeZoneFPS.exe`):** ناجح بدون أخطاء (`WIN64_EXIT=0`, `Result=Succeeded Errors=0 Warnings=4 Size=658459836`).
- **Android APK (`Build/StrikeZoneFPS.apk`):** ناجح بدون أخطاء (`APK_EXIT=0`, `Result=Succeeded Errors=0 Warnings=18 Size=1885951780`, حجم ملف الـ APK: `303,994,663` bytes).
- **GitHub Releases (`asdasdzx55/StrikeZoneFPS`):** مرفوع على فرع `main` وإصدار `v34`.

---

## 7. برومبت جاهز للنسخ في أي AI جديد (Copy-Paste Prompt)

إذا فتحت محادثة جديدة مع أي مساعد ذكي، انسخ له الرسالة التالية:

```text
أكمل معي العمل على مشروع لعبة StrikeZoneFPS في المسار:
C:\Users\ghfra\Downloads\لعبة حرب\StrikeZoneFPS

اقرأ أولاً ملف HANDOFF_AI.md وملف NETWORKING.md الموجودين داخل مجلد المشروع بالكامل لفهم آخر ما وصلنا إليه (v34 — أصوات حقيقية لإعادة التعبئة من 3 مراحل وتبديل السلاح وتأكيد القتل وموت الجنود والهتماركر، ووهج إطلاق نار واقعي من نجمة ولهب موجه بدل الفشار، و3 أسلحة جديدة: NF-8 3D بمجسم حقيقي، M249 SAW LMG بـ100 طلقة، وG18C Auto Pistol بـ24 طلقة أوتوماتيك، ليصل العدد إلى 11 سلاحاً في اللوبي، إضافة لأنظمة v25–v33) وفهم قاعدة الـ Junction الخاصة بمسار اللعبة العربي عند تشغيل Unity Batchmode.
بعد قراءة الملفين، لخّص لي في سطرين أنك فهمت الحالة الحالية واسألني عن التعديل أو الإضافة الجديدة المطلوبة.
```
