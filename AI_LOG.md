# AI_LOG — 2D Arena Survival Prototype (VNGGames Launchpad Apprentice)

- **Engine:** Unity 6.6 (`6000.6.12f1`) — 2D (Built-in Render Pipeline), Legacy 2D Physics (`Rigidbody2D`, `Collider2D`, `Physics2D`)
- **Target Build:** WebGL (itch.io)
- **Định dạng ghi chú:** `[Mục tiêu] -> [Code/Tính năng đã tạo] -> [Lưu ý cấu hình trong Unity Inspector]`

---

## Nhật ký phát triển theo Giai đoạn

### 2026-12-09 — Khởi tạo dự án & Giai đoạn 1 (Core Movement & Combat)

1. **Khởi tạo cấu trúc thư mục dự án**
   - `[Mục tiêu]` Chuẩn hóa cấu trúc `Assets/_Project/` tách biệt Core, Player, Enemy, UI, Prefabs, ScriptableObjects và Scenes để source code dễ bảo trì và review trên GitHub.
   - `[Code/Tính năng đã tạo]` Tạo đầy đủ cây thư mục `Assets/_Project/{Prefabs,ScriptableObjects,Scenes,Scripts/{Core,Player,Enemy,UI}}` và khởi tạo file `AI_LOG.md` ở thư mục gốc.
   - `[Lưu ý cấu hình trong Unity Inspector]` Đảm bảo lưu scene chính tại `Assets/_Project/Scenes/MainGame.unity` và kéo các Prefab (`Player`, `Enemy`, `Bullet`, `ExpGem`) vào `Assets/_Project/Prefabs/`.

2. **`Assets/_Project/Scripts/Core/ObjectPooler.cs`**
   - `[Mục tiêu]` Xây dựng hệ thống Object Pooling trung tâm dùng `Dictionary<string, Queue<GameObject>>` nhằm loại bỏ `Instantiate`/`Destroy` liên tục gây GC spike và giật khung hình trên WebGL.
   - `[Code/Tính năng đã tạo]`
     - Singleton `ObjectPooler` kèm `OnDestroy` cleanup an toàn khi reload scene (Restart).
     - Interface `IPoolable` (`OnSpawnFromPool`, `OnReturnToPool`) để reset trạng thái vật thể khi tái sử dụng.
     - Bảo vệ chống trả trùng (`HashSet<GameObject> _inPoolObjects`) tránh lỗi một viên đạn bị `Enqueue` 2 lần khi chạm 2 quái cùng frame.
     - Hỗ trợ tự mở rộng pool (`expandable`, `maxSize`) và gom object vào container con `Pool_<Tag>` giúp Hierarchy gọn gàng.
   - `[Lưu ý cấu hình trong Unity Inspector]` Tạo GameObject `ObjectPooler`, gắn script `ObjectPooler.cs`, thêm phần tử vào danh sách `Pools` với `Tag = "Bullet"`, kéo `Bullet` Prefab vào `Prefab`, đặt `Initial Size = 30`, bật `Expandable = true`.

3. **`Assets/_Project/Scripts/Player/PlayerController.cs`**
   - `[Mục tiêu]` Di chuyển nhân vật 2D top-down mượt bằng Unity 6 API (`Rigidbody2D.linearVelocity`), hỗ trợ cả Input System mới (mặc định của Unity 6) lẫn Legacy Input Manager, đồng thời chuẩn bị sẵn hệ thống máu và hook nâng cấp cho Giai đoạn 2–4.
   - `[Code/Tính năng đã tạo]`
     - Đọc phím WASD / Arrow keys (và Gamepad stick) trong `Update()`, chuẩn hóa vector bằng `Vector2.ClampMagnitude(..., 1f)` để đi chéo không nhanh hơn đi thẳng, áp dụng vận tốc trong `FixedUpdate()` qua `_rb.linearVelocity`.
     - Dùng `#if ENABLE_INPUT_SYSTEM` / `#elif ENABLE_LEGACY_INPUT_MANAGER` để tránh lỗi `InvalidOperationException` trên template Unity 6.
     - Tự động khóa `gravityScale = 0f` và `FreezeRotation` trong `Awake()`; triển khai `IDamageable`, invincibility frames (`invincibilityDuration`), event `OnHealthChanged`, `OnPlayerDied`, và các hàm nâng cấp (`AddMoveSpeed`, `MultiplyMoveSpeed`, `IncreaseMaxHealth`, `Heal`).
   - `[Lưu ý cấu hình trong Unity Inspector]` Gắn `PlayerController` lên GameObject `Player` (có sẵn `Rigidbody2D` — `Body Type: Dynamic`, `Gravity Scale: 0`, tick `Freeze Rotation Z`, và `CircleCollider2D`). Chỉnh `Move Speed = 5`, `Max Health = 100`. Nếu sprite nằm ở object con thì kéo vào `Sprite Renderer` (hoặc để trống để tự tìm).

4. **`Assets/_Project/Scripts/Player/AutoWeapon.cs`**
   - `[Mục tiêu]` Tự động quét quái gần nhất trong bán kính `attackRange` bằng `Physics2D.OverlapCircleAll` lọc theo `LayerMask` và bắn đạn lấy từ `ObjectPooler`.
   - `[Code/Tính năng đã tạo]`
     - Quét mục tiêu gần nhất theo `sqrMagnitude` (tránh tốn `Sqrt`), chỉ gọi `OverlapCircleAll` khi sẵn sàng bắn hoặc theo `idleScanInterval` (`0.08s`) khi không có quái để giảm áp lực GC trên WebGL.
     - Tính góc xoay `Atan2`, gọi `ObjectPooler.Instance.SpawnFromPool(bulletPoolTag, ...)`, truyền thông số bắn sang `Bullet.Initialize(...)`.
     - Vẽ Gizmo vòng tầm bắn trong Scene View (`OnDrawGizmosSelected`) và cung cấp sẵn hook nâng cấp (`AddFireRate`, `MultiplyFireRate`, `AddDamage`, `MultiplyDamage`, `AddAttackRange`).
   - `[Lưu ý cấu hình trong Unity Inspector]` Tạo Layer mới tên `Enemy` trong Unity (`Layers > Edit Layers...`). Trên `Player`, gắn `AutoWeapon`, chọn `Enemy Layer = Enemy`, giữ `Bullet Pool Tag = "Bullet"`, tùy chọn tạo child object `FirePoint` kéo vào `Fire Point` (hoặc để trống để bắn từ tâm Player). *(Ghi chú tối ưu WebGL cho các giai đoạn sau: khi wave đông có thể cân nhắc chuyển `OverlapCircleAll` sang `Physics2D.OverlapCircle(origin, range, ContactFilter2D, buffer)` để đạt 0 byte GC allocation).*

5. **`Assets/_Project/Scripts/Player/Bullet.cs`**
   - `[Mục tiêu]` Xử lý đường bay đạn bằng `Rigidbody2D.linearVelocity`, va chạm trigger với quái qua `LayerMask`, gây sát thương qua interface `IDamageable` (tách rời phụ thuộc với `EnemyController`), và tự trả về `ObjectPooler` khi trúng mục tiêu hoặc hết `lifetime`.
   - `[Code/Tính năng đã tạo]`
     - Định nghĩa interface `IDamageable` (`TakeDamage(float amount)`) giúp `Bullet` hoạt động ngay cả ở Giai đoạn 1 (test với dummy target) và tự khớp với `EnemyController` ở Giai đoạn 2.
     - Triển khai `IPoolable` để reset `_rb.linearVelocity`, `_hasHit`, `_lifeTimer` và `TrailRenderer.Clear()` mỗi lần tái sử dụng.
     - Tự thiết lập `Body Type = Dynamic`, `Gravity Scale = 0`, `Linear Damping = 0`, `FreezeRotation`, `Collider2D.isTrigger = true` để `OnTriggerEnter2D` kích hoạt ổn định cả khi bắn vào dummy collider chưa có `Rigidbody2D`.
     - Kế thừa `enemyLayer` từ `AutoWeapon` nếu quên gán trên Prefab `Bullet`.
   - `[Lưu ý cấu hình trong Unity Inspector]` Trên Prefab `Bullet`, gắn `SpriteRenderer`, `Rigidbody2D` (`Gravity Scale = 0`, `Linear Damping = 0`, `Freeze Rotation Z`), `CircleCollider2D` (tick `Is Trigger`), và `Bullet.cs`. Chọn `Enemy Layer = Enemy`, `Default Pool Tag = "Bullet"`.

### 2026-12-09 — Giai đoạn 2 (Enemy, WaveSpawner, ExpGem, CameraShake & Dựng Scene tự động)

6. **`Assets/_Project/Scripts/Enemy/EnemyController.cs`**
   - `[Mục tiêu]` Tạo quái dùng chung `ObjectPooler`, di chuyển đuổi theo Player bằng `Rigidbody2D.linearVelocity`, gây sát thương khi va chạm, chớp trắng nhẹ khi trúng đạn (không dùng Coroutine để tránh GC), chết trả Pool và rơi `ExpGem`.
   - `[Code/Tính năng đã tạo]`
     - Triển khai `IDamageable` và `IPoolable`, nhận hệ số scale máu/tốc độ từ `WaveSpawner` qua `Initialize(...)`.
     - Phát sự kiện tĩnh `OnAnyEnemyKilled` để `WaveSpawner` đếm số quái đang sống và sẵn sàng nối với HUD Kill Counter ở Giai đoạn 4.
     - Gây sát thương tiếp xúc qua `OnCollisionEnter2D` / `OnCollisionStay2D` kết hợp i-frames bên `PlayerController`.
   - `[Lưu ý cấu hình trong Unity Inspector]` Đặt Prefab `Enemy` ở Layer `Enemy`, `CircleCollider2D` (`Is Trigger = false`) để đàn quái tự tách nhau tự nhiên, `Enemy Pool Tag = "Enemy"`, `Exp Gem Pool Tag = "ExpGem"`.

7. **`Assets/_Project/Scripts/Core/ExpGem.cs`**
   - `[Mục tiêu]` Ngọc EXP tái sử dụng từ `ObjectPooler`, tự hút mượt về phía Player khi vào bán kính nam châm (`magnetRadius`) và phát sự kiện `OnExpCollected` cho `ExperienceManager` ở Giai đoạn 3.
   - `[Code/Tính năng đã tạo]` Triển khai `IPoolable`, kiểm tra khoảng cách bằng `sqrMagnitude` kết hợp backup `OnTriggerEnter2D` và cờ `_isCollected` chống cộng EXP trùng.
   - `[Lưu ý cấu hình trong Unity Inspector]` Prefab `ExpGem` đặt ở Layer `ExpGem`, `CircleCollider2D` (`Is Trigger = true`), đăng ký pool tag `"ExpGem"` trong `ObjectPooler`.

8. **`Assets/_Project/Scripts/Core/WaveSpawner.cs`**
   - `[Mục tiêu]` Sinh quái ngoài rìa khung nhìn Orthographic Camera và tăng dần độ khó theo thời gian sinh tồn (giảm thời gian delay spawn, tăng số lượng mỗi đợt, tăng HP và tốc độ quái, giới hạn `maxActiveEnemies` cho WebGL).
   - `[Code/Tính năng đã tạo]` Tính biên Camera theo `orthographicSize * aspect + spawnMargin`, tự đếm `_activeEnemies` qua event `EnemyController.OnAnyEnemyKilled`, cung cấp `ElapsedTime` và `CurrentWave` cho HUD.
   - `[Lưu ý cấu hình trong Unity Inspector]` Gắn `WaveSpawner` lên GameObject `WaveSpawner`, kéo `Player` vào `Player Transform` và `Main Camera` vào `Target Camera` (hoặc để trống để tự tìm), kiểm tra `Enemy Pool Tag = "Enemy"`.

9. **`Assets/_Project/Scripts/Core/CameraShake.cs`**
   - `[Mục tiêu]` Theo dõi Player mượt trong đấu trường 2D top-down và rung camera nhẹ bằng `WaitForSecondsRealtime` để không bị kẹt coroutine khi tạm dừng game (`Time.timeScale = 0`).
   - `[Code/Tính năng đã tạo]` Singleton `CameraShake` tích hợp follow + cộng offset rung (`_basePosition + _shakeOffset`) tránh xung đột vị trí, tự lắng nghe `PlayerController.OnHealthChanged` để rung khi Player mất máu.
   - `[Lưu ý cấu hình trong Unity Inspector]` Gắn lên `Main Camera`, kéo `Player` vào `Target`, giữ `Follow Offset = (0, 0, -10)`.

10. **`Assets/_Project/Scripts/Editor/ArenaSceneBuilder.cs`** *(Editor-only, tự động loại khỏi bản build WebGL)*
    - `[Mục tiêu]` Tự động tạo sprite placeholder sắc nét (Player, Enemy, Bullet, ExpGem, sàn lưới Arena), thiết lập Layers (`Enemy`, `Player`, `Bullet`, `ExpGem`), tạo đủ 4 Prefab và lắp ráp sẵn `Assets/_Project/Scenes/MainGame.unity`.
    - `[Code/Tính năng đã tạo]` Menu `Tools/ArenaSurvival/Build Phase 1-2 Scene & Prefabs` dùng API chuẩn (`PrefabUtility`, `EditorSceneManager`, `SerializedObject`) và đăng ký `MainGame.unity` vào `EditorBuildSettings`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Có thể chạy lại bất cứ lúc nào từ thanh menu Unity `Tools → ArenaSurvival → Build Phase 1-2 Scene & Prefabs` để tái tạo Scene/Prefab sạch.

### 2026-12-09 — Giai đoạn 3 & 4 (UpgradeData ScriptableObject, ExperienceManager, UpgradeCardUI & HUDManager)

11. **`Assets/_Project/Scripts/Core/UpgradeData.cs`**
    - `[Mục tiêu]` Thiết kế hệ thống dữ liệu thẻ nâng cấp theo hướng Data-Driven bằng `ScriptableObject` hỗ trợ đủ 4 chỉ số cốt lõi (Tăng tốc bắn, Tăng sát thương, Tăng tốc chạy, Tăng máu tối đa) kèm mở rộng tầm bắn (`AttackRange`).
    - `[Code/Tính năng đã tạo]` Enum `UpgradeStatType` và class `UpgradeData` có `[CreateAssetMenu]`, hỗ trợ tăng theo phần trăm (`isPercentage = true`) hoặc cộng thẳng (`false`), đóng gói hàm `Apply(PlayerController, AutoWeapon)` để thêm thẻ mới không cần sửa code.
    - `[Lưu ý cấu hình trong Unity Inspector]` Các asset `.asset` được tạo tự động trong `Assets/_Project/ScriptableObjects/` (`Upgrade_FireRate`, `Upgrade_Damage`, `Upgrade_MoveSpeed`, `Upgrade_MaxHealth`, `Upgrade_AttackRange`); có thể chỉnh trực tiếp `Value`, `Stat Badge`, `Accent Color`, `Icon` trong Inspector.

12. **`Assets/_Project/Scripts/Core/ExperienceManager.cs`**
    - `[Mục tiêu]` Quản lý EXP, công thức đường cong lên cấp (`baseExpRequired * expGrowthFactor^(level-1)`), tạm dừng game (`Time.timeScale = 0`) khi lên cấp, bốc ngẫu nhiên 3 thẻ `UpgradeData` không trùng nhau, áp dụng nâng cấp và khôi phục `Time.timeScale = 1`.
    - `[Code/Tính năng đã tạo]`
      - Lắng nghe `ExpGem.OnExpCollected`, hỗ trợ cộng dồn nhiều cấp cùng lúc (`_pendingLevelUps`) và khôi phục `Time.timeScale = 1f` an toàn trong `OnDestroy`.
      - Thuật toán xáo bài Fisher-Yates trên `_shuffleBuffer` tái sử dụng (không tạo rác GC trên WebGL) đảm bảo 3 thẻ rút ra luôn khác nhau.
      - Phát event `OnExpChanged`, `OnLevelUpChoicesReady`, `OnUpgradeApplied` tách rời hoàn toàn logic với UI.
    - `[Lưu ý cấu hình trong Unity Inspector]` GameObject `ExperienceManager` trong `MainGame.unity` gán `Player Controller`, `Auto Weapon` và danh sách `Available Upgrades` (tối thiểu 3 `UpgradeData` assets), `Choices Per Level Up = 3`.

13. **`Assets/_Project/Scripts/UI/UpgradeCardUI.cs`**
    - `[Mục tiêu]` Hiển thị từng thẻ nâng cấp trên màn hình Level-Up (Icon riêng, tiêu đề, badge chỉ số, mô tả, hiệu ứng hover/click) và trả thẻ được chọn về `HUDManager` / `ExperienceManager`.
    - `[Code/Tính năng đã tạo]` Dùng tên kiểu đầy đủ `UnityEngine.UI.Button`, `UnityEngine.UI.Image` cùng `TMPro.TMP_Text` (tránh xung đột namespace với `UIElements`), gắn listener `onClick` bằng code kèm hook `uiAudioSource`/`clickSfx`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Mỗi thẻ `UpgradeCard_1..3` nằm trong `CardsContainer` (`HorizontalLayoutGroup`), tắt `Raycast Target` trên các thành phần chữ/icon trang trí và chỉ bật trên nền nút bấm của thẻ.

14. **`Assets/_Project/Scripts/UI/HUDManager.cs`**
    - `[Mục tiêu]` Quản lý toàn bộ giao diện sinh tồn trong trận: thanh EXP trên cùng kèm cấp độ, thanh máu HP, đồng hồ sinh tồn (`MM:SS`) + số Wave, bộ đếm số quái tiêu diệt, màn hình chọn 3 thẻ nâng cấp và màn hình Game Over có nút Restart.
    - `[Code/Tính năng đã tạo]`
      - Chỉ format lại chuỗi đồng hồ khi số giây nguyên thay đổi (`_lastDisplayedSecond`) để tránh cấp phát chuỗi mỗi frame trên WebGL.
      - Khi `PlayerController.OnPlayerDied` kích hoạt: đặt `Time.timeScale = 0f`, ẩn panel nâng cấp nếu đang mở, hiển thị tổng kết `SURVIVED / ENEMIES DEFEATED / LEVEL REACHED` và nút `Restart` khôi phục `Time.timeScale = 1f` trước khi `SceneManager.LoadScene`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Gắn trên `HUDCanvas` (`Scale With Screen Size 1920x1080`, `Match = 0.5`), đi kèm đúng 1 `EventSystem` dùng `StandaloneInputModule` (khớp `activeInputHandler = 0`).

15. **`Assets/_Project/Scripts/Editor/ArenaUIBuilder.cs`** *(Editor-only)*
    - `[Mục tiêu]` Tự động nhập `TMP Essential Resources` (không hiện hộp thoại chặn), tạo sprite UI bo góc 9-slice, 5 icon nâng cấp riêng biệt, 5 file `UpgradeData.asset` và lắp hoàn chỉnh `ExperienceManager` + `HUDCanvas` + `EventSystem` vào `MainGame.unity`.
    - `[Code/Tính năng đã tạo]` Menu `Tools → ArenaSurvival → Build Phase 3-4 Upgrades & HUD`, sử dụng `TextWrappingModes.Normal` tương thích Unity 6.6 (`TMP_Text.enableWordWrapping` đã lỗi biên dịch `Obsolete(..., error: true)`).
    - `[Lưu ý cấu hình trong Unity Inspector]` Khi Unity Editor đang mở, chỉ cần bấm `Tools → ArenaSurvival → Build Phase 3-4 Upgrades & HUD` là toàn bộ ScriptableObject và UI tự động dựng xong và lưu vào `MainGame.unity`.

### 2026-12-09 — Giai đoạn 5 (Tối ưu WebGL cho itch.io & Hoàn thiện Repository GitHub)

16. **`Assets/Editor/WebOptimizer.cs`** *(Editor-only)*
    - `[Mục tiêu]` Tự động áp dụng cấu hình phát hành WebGL tối ưu dung lượng và tốc độ tải cho itch.io, lưu bền vững xuống `ProjectSettings/ProjectSettings.asset`, và đóng gói sẵn file `.zip` đăng itch.io chỉ với 1 lần bấm.
    - `[Code/Tính năng đã tạo]`
      - Menu `Tools → ArenaSurvival → 1. Apply WebGL Release Settings`: bật `stripEngineCode`, `ManagedStrippingLevel.High`, `Il2CppCodeGeneration.OptimizeSize`, `stripUnusedMeshComponents`, `WebGLCompressionFormat.Gzip` + `decompressionFallback = true`, `dataCaching = true`, `exceptionSupport = None`, `debugSymbolMode = Off`, `wasm2023 = true`, `WasmCodeOptimization.DiskSizeLTO`, `vSyncCount = 0`, `1280x720`, gọi `AssetDatabase.SaveAssets()` và log lại toàn bộ giá trị sau khi lưu.
      - Menu `Tools → ArenaSurvival → 2. Build WebGL & Package itch.io ZIP`: tự chuyển Build Target sang WebGL, build vào `Builds/WebGL`, nén thành `Builds/ArenaSurvival2D_WebGL_itch.zip` và mở sẵn thư mục chứa file `.zip`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Lưu ý `UserBuildSettings.codeOptimization` lưu trong `Library/EditorUserBuildSettings.asset` (được `.gitignore`) nên chỉ mang tính cục bộ trên máy build. Nếu không cần nén fallback trên server đã cấu hình sẵn `Content-Encoding: br`, có thể chuyển `compressionFormat = Brotli` và `decompressionFallback = false` để giảm thêm ~150 KB.

17. **`.gitignore` & `README.md`**
    - `[Mục tiêu]` Chuẩn hóa repository GitHub sạch cho portfolio (loại trừ `Library/`, `Temp/`, `Builds/`, `Assets/TextMesh Pro/Examples & Extras/`) và trình bày tổng quan kiến trúc, điều khiển, link demo itch.io.
    - `[Code/Tính năng đã tạo]` Tạo `.gitignore` chuẩn Unity và `README.md` đầy đủ mục tiêu, Core Loop, cấu trúc thư mục và hướng dẫn build WebGL.
    - `[Lưu ý cấu hình trong Unity Inspector]` Sau khi đăng bản build lên itch.io, nhớ dán link game vào mục `Playable WebGL Demo (itch.io)` trong `README.md` trước khi nộp hồ sơ.

### 2026-12-09 — Nâng cấp Hình ảnh, Hiệu ứng & Game Feel (Visual & Juice Overhaul)

18. **`Assets/_Project/Scripts/Core/ArenaPalette.cs`, `VFXManager.cs`, `DamagePopup.cs`, `SoundManager.cs` & `Assets/_Project/Scripts/Player/PlayerVisualFX.cs`**
    - `[Mục tiêu]` Nâng chất lượng hình ảnh và cảm giác chơi từ prototype hình tròn phẳng lên phong cách **Tactical Neon-Cyber Arcade 2D** có bảng màu thống nhất, hình dáng nhân vật/quái rõ ràng, hạt VFX tái sử dụng không tạo rác GC, số sát thương nổi và âm thanh arcade tổng hợp nhẹ cho WebGL.
    - `[Code/Tính năng đã tạo]`
      - `ArenaPalette.cs`: nguồn bảng màu duy nhất cho sprite, hạt VFX, số sát thương và màn hình nháy.
      - `PlayerVisualFX.cs` + nâng cấp `EnemyController.cs` & `ExpGem.cs`: hiệu ứng thở/nhún bước chạy, nghiêng theo hướng di chuyển, súng Plasma tự xoay nhắm theo quái gần nhất kèm giật lùi (recoil), quái lắc thân & nảy bẹp khi trúng đạn, ngọc EXP lơ lửng phát sáng.
      - `VFXManager.cs`: 3 `ParticleSystem` dùng lại bằng `Emit()` (0 `Instantiate`/`Destroy`) cho tia lửa đầu nòng, tia bắn trúng, nổ chết quái + sóng xung kích, tia lấp lánh ăn ngọc EXP, pháo hoa vàng khi lên cấp và bụi năng lượng trôi nền; dùng `Mat_VFXParticle.mat` serialize sẵn tránh lỗi mất shader khi WebGL strip code.
      - `DamagePopup.cs`: chữ sát thương & `+XP` nổi ngoài world-space dùng chung `ObjectPooler` (`"DamagePopup"`).
      - `SoundManager.cs`: tổng hợp PCM bằng `AudioClip.Create` (bắn laser, trúng đạn, quái nổ, ăn EXP tăng cao độ theo combo, fanfare lên cấp, mất máu, click UI — dung lượng 0 KB asset ngoài).
      - `HUDManager.cs`: thanh HP/EXP chạy mượt (lerp theo unscaled time, không giật cục) + viền nháy đỏ khi mất máu / nháy vàng khi lên cấp.
    - `[Lưu ý cấu hình trong Unity Inspector]` Bấm 1 lần **`Tools → ArenaSurvival → Apply Visual & Juice Overhaul`** (từ `ArenaVisualUpgradeBuilder.cs`) để tự sinh sprite 128×128 có viền tối, bóng tiếp đất, `TrailRenderer` trên đạn, `DamagePopup.prefab`, 40 tấm sàn trang trí `ArenaProps`, và gắn `VFXManager`, `SoundManager`, `ScreenFlashOverlay` vào `MainGame.unity`.

19. **Thay nhân vật chính thành Doraemon (Đại bác không khí) & địch thành Zombie đồng bộ phong cách 3D Clay**
    - `[Mục tiêu]` Thay thế sprite nhân vật chính bằng đúng hình Doraemon cầm Đại bác không khí do người dùng cung cấp và thay kẻ địch thành Zombie đồng bộ phong cách 3D clay/toy render, tách nền trong suốt sạch viền cho WebGL.
    - `[Code/Tính năng đã tạo]`
      - Tạo sprite full-body nền chroma-key `#FF00FF` cho Doraemon & Zombie, chạy thuật toán tách nền flood-fill + khử viền hồng (magenta despill) ra 2 file PNG RGBA32 256×256 gọn nhẹ (`Assets/_Project/Art/PlayerSprite.png` ~74 KB, `Assets/_Project/Art/EnemySprite.png` ~70 KB).
      - Cập nhật `ArenaVisualUpgradeBuilder.cs` giữ nguyên 2 sprite nhân vật (thiết lập `PPU = 160` cho Doraemon, `PPU = 185` cho Zombie, `alphaIsTransparency = true`), bỏ `GunSprite` phụ (vì Doraemon đã có Đại bác không khí trên tay), đặt `FirePoint` quay mượt quanh người cùng giật lùi thân (`_bodyRecoilOffset`) trên `PlayerVisualFX.cs`.
      - Cập nhật `ArenaPalette.cs` đổi hiệu ứng nổ chết Zombie sang xanh slime (`#84CC16`) + tia mắt cam (`#F59E0B`), tia đạn Đại bác không khí sang xanh dương-trắng-vàng (`#38BDF8`/`#F0F9FF`/`#FACC15`), tách riêng `DangerRed` (`#EF4444`) cho hiệu ứng Doraemon mất máu.
    - `[Lưu ý cấu hình trong Unity Inspector]` Trong Unity Editor, bấm lại 1 lần **`Tools → ArenaSurvival → Apply Visual & Juice Overhaul`** để áp dụng sprite Doraemon + Zombie mới, căn lại `PPU`, bóng tiếp đất và màu hiệu ứng nổ Zombie.

20. **Hệ thống Vật phẩm trên đấu trường — Nam châm, Khiên bảo vệ & Hồi máu (`ArenaPickup.cs`, `PickupSpawner.cs`, `ArenaPickupBuilder.cs`)**
    - `[Mục tiêu]` Thêm các vật phẩm nhặt trên bản đồ (Nam châm hút toàn bộ ngọc EXP, Khiên năng lượng bảo vệ & đẩy lùi Zombie, Hồi máu Medkit) dùng chung `ObjectPooler` nhằm tăng chiều sâu di chuyển (kiting/exploration) và sự phấn khích cho Core Loop.
    - `[Code/Tính năng đã tạo]`
      - `ArenaPickup.cs`: vật phẩm tái sử dụng từ Pool với chuyển động lơ lửng, lực hút tầm gần, nhấp nháy cảnh báo 4 giây cuối trước khi thu hồi, hỗ trợ 3 loại `Magnet`, `Shield`, `Heal`.
      - `PickupSpawner.cs`: sinh vật phẩm định kỳ trong vòng bán kính quanh Player (`firstSpawnDelay = 5s`, `spawnInterval = 12s`, `maxActivePickups = 6`) kèm 4.5% cơ hội rơi bất ngờ khi hạ Zombie và tự tăng tỷ lệ Medkit khi Player thấp máu.
      - `ExpGem.cs`: bổ sung sự kiện tĩnh `TriggerMagnetAll()` hút đồng loạt toàn bộ ngọc EXP trên toàn màn hình với tốc độ `1.85x`.
      - `PlayerController.cs`, `EnemyController.cs`, `PlayerVisualFX.cs`, `HUDManager.cs`: vòng khiên bảo vệ `ShieldBubble` xoay quanh Doraemon (nhấp nháy 1.5s cuối), miễn sát thương, đẩy lùi + gây sát thương điện 15 HP lên Zombie chạm khiên, kèm thanh đếm ngược `SHIELD` trên HUD, hiệu ứng VFX & âm thanh `PlayPowerup`/`PlayShieldBlock`.
      - `ArenaPickupBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Add Arena Pickups (Magnet, Shield, Medkit)`** tự vẽ sprite 3 vật phẩm + vòng khiên, tạo 3 Prefab, đăng ký Pool, thêm `PickupSpawner` và thanh `ShieldStatusPill` vào `MainGame.unity`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Bấm **`Tools → ArenaSurvival → Add Arena Pickups (Magnet, Shield, Medkit)`** trong Unity Editor để gắn hoàn chỉnh 3 Prefab vật phẩm, vòng khiên và thanh trạng thái HUD vào `MainGame.unity`.

21. **Bản đồ Đường phố Đô thị Hoàng hôn 2D (`Assets/_Project/Scripts/Editor/ArenaStreetMapBuilder.cs`)**
    - `[Mục tiêu]` Đổi nền đấu trường khoa học viễn tưởng sang bản đồ đường phố thành phố 2D top-down sống động (nhựa đường có vệt lốp, vạch kẻ vàng đứt quãng, ngã tư có vạch qua đường zebra, vỉa hè lát gạch bo góc, nắp cống, cọc tiêu, bồn cây và cột đèn đường tỏa quầng sáng vàng ấm tương phản nền tối).
    - `[Code/Tính năng đã tạo]`
      - Sinh texture liền mạch độ phân giải cao `1024×1024` (`CityStreetTile.png`, `PPU = 32` → mỗi ô phố đại lộ rộng `32×32` đơn vị, lòng đường rộng `16` đơn vị rất thoáng và sắc nét) và 6 sprite đạo cụ đô thị (`Prop_Manhole`, `Prop_TrafficCone`, `Prop_PlanterBush`, `Prop_StreetLamp`, `Prop_LampGlow`, `Prop_RoadCrack`).
      - Căn kích thước `ArenaFloor` theo bội số lẻ `608×608` (`19 × 32`) để tọa độ `(0, 0)` nằm chính giữa ngã tư đại lộ và toàn bộ đèn đường (quầng sáng `15` đơn vị, trụ `2.6×`), bồn cây (`4.6×`), nắp cống (`2.4×`), cọc tiêu (`2.3×`) và vết nứt nhựa (`3.8×`) trong `CityStreetProps` khớp chuẩn từng góc vỉa hè và làn đường.
    - `[Lưu ý cấu hình trong Unity Inspector]` Trong Unity Editor, bấm **`Tools → ArenaSurvival → Apply City Street Map`** để thay toàn bộ mặt sàn & đạo cụ đường phố vào `MainGame.unity`.

22. **Kho vũ khí đa dạng nhặt trên đường & Điều kiện Chiến thắng (`AutoWeapon.cs`, `Bullet.cs`, `WaveSpawner.cs`, `HUDManager.cs`, `ArenaWeaponsAndWinBuilder.cs`)**
    - `[Mục tiêu]` Bổ sung 3 loại vũ khí mới nhặt trực tiếp trên đường phố (Shotgun bắn quạt, Laser xuyên thấu nhiều Zombie, Vòng đạn Nova 360°), cơ chế cộng dồn Tier (Tier 1→5), thanh chuyển vũ khí `1–4` trên HUD và điều kiện chiến thắng sau 02:00 sinh tồn để đóng trọn vòng lặp chơi (Win/Lose/Restart).
    - `[Code/Tính năng đã tạo]`
      - `Bullet.cs`: hỗ trợ đạn xuyên thấu (`pierceCount` kèm `HashSet<int>` chống trừ máu trùng cùng 1 Zombie), đổi màu tia đạn + `TrailRenderer` và tỷ lệ kích thước riêng cho từng loại vũ khí mà vẫn dùng chung 1 Pool `"Bullet"`.
      - `AutoWeapon.cs`: 4 vũ khí (`AirCannon`, `SpreadShotgun`, `PiercingLaser`, `NovaRing`), nhặt trùng vũ khí sẽ tăng `Tier` (thêm tia đạn/số mục tiêu xuyên + `+16%` sát thương mỗi Tier), hỗ trợ đổi vũ khí bằng phím `1–4` hoặc click trực tiếp thanh HUD.
      - `PickupSpawner.cs` & `ArenaPickup.cs`: bảo đảm rơi hộp vũ khí đầu tiên ngay giây thứ `4`, cân bằng 55% hộp vũ khí / 45% vật phẩm hỗ trợ (Nam châm, Khiên, Medkit), ưu tiên thả các vũ khí chưa mở khóa trước.
      - `WaveSpawner.cs`, `SoundManager.cs` & `HUDManager.cs`: thêm mục tiêu chiến thắng `winSurvivalSeconds = 120s` (`02:00`), tăng nhiệt wave cuối 25 giây cuối trận, âm thanh riêng cho Shotgun/Laser/Nova/Victory, thanh `WeaponHotbar` 4 ô dưới màn hình và màn hình **`VICTORY!`** có pháo hoa vàng + nút `PLAY AGAIN`.
      - `ArenaWeaponsAndWinBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Add Weapons & Victory Mode`** tạo 3 sprite/Prefab hộp vũ khí (`Pickup_Shotgun`, `Pickup_Laser`, `Pickup_Nova`), mở rộng Pool `Bullet` lên `80`, dựng `WeaponHotbar` và gắn tham chiếu Victory vào `MainGame.unity`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Bấm **`Tools → ArenaSurvival → Add Weapons & Victory Mode`** trong Unity Editor; có thể chỉnh thời gian thắng `Win Survival Seconds` trực tiếp trên `WaveSpawner` (mặc định `120` giây = `02:00`).

23. **Đổi Vũ khí #4 thành Năng lượng xoay vòng tròn (`Assets/_Project/Scripts/Player/OrbitEnergyRing.cs`)**
    - `[Mục tiêu]` Thay cơ chế bắn vòng đạn Nova bằng các quả cầu năng lượng plasma phát sáng xoay tròn liên tục quanh Doraemon gây sát thương diện rộng khi chạm Zombie (phong cách Guardian / King Bible).
    - `[Code/Tính năng đã tạo]`
      - `OrbitEnergyRing.cs`: tạo sẵn tối đa 8 quả cầu năng lượng có `TrailRenderer` vòng cung phát sáng (0 `Instantiate`/`Destroy`), quét va chạm không cấp phát rác GC bằng `Physics2D.OverlapCircle(pos, radius, ContactFilter2D, buffer)` chuẩn Unity 6.6 kèm hồi chiêu đánh từng Zombie (`0.30s`) dùng `Dictionary<GameObject, float>`.
      - Số quả cầu tăng theo Tier vũ khí (Tier 1→5: `3 / 4 / 5 / 6 / 8` quả cầu); tốc độ xoay tự tăng theo thẻ `Rapid Fire`, sát thương tăng theo `Heavy Rounds`, bán kính quỹ đạo mở rộng theo `Eagle Eye`.
      - Cập nhật `AutoWeapon.cs` (tên hiển thị `ORBIT ORBS`) và `ArenaWeaponsAndWinBuilder.cs` (sinh `OrbitOrbSprite.png`, cập nhật icon hộp vũ khí `Pickup_Nova.png`, gắn sẵn `OrbitEnergyRing` lên `Player.prefab`).
    - `[Lưu ý cấu hình trong Unity Inspector]` Bấm lại **`Tools → ArenaSurvival → Add Weapons & Victory Mode`** trong Unity Editor để cập nhật `OrbitEnergyRing` lên `Player.prefab`, đổi icon hộp vũ khí #4 và nhãn HUD `[4] ORBIT ORBS`.

24. **Kích hoạt đồng thời toàn bộ vũ khí đã nhặt (`AutoWeapon.cs`, `HUDManager.cs`)**
    - `[Mục tiêu]` Cho phép toàn bộ vũ khí đã mở khóa (Air Cannon, Shotgun, Laser, Orbit Orbs) tự động bắn và xoay đồng thời theo hồi chiêu độc lập mà không cần bấm phím đổi súng, đúng cảm giác "bùng nổ hỏa lực" của Survivor.io.
    - `[Code/Tính năng đã tạo]`
      - `AutoWeapon.cs`: mảng `_weaponCooldowns[4]` độc lập cho từng vũ khí tầm xa, dùng chung duy nhất 1 lệnh `Physics2D.OverlapCircleAll` mỗi frame ngay cả khi nhiều súng cùng nhả đạn (tối ưu WebGL), `OrbitEnergyRing` chạy liên tục ngay khi mở khóa.
      - `HUDManager.cs`: chuyển thanh `WeaponHotbar` sang hiển thị trạng thái sáng viền màu cho mọi vũ khí đang hoạt động đồng thời (`ACTIVE  T1..T5`).
    - `[Lưu ý cấu hình trong Unity Inspector]` Không cần dựng lại Scene — chỉ cần chờ Unity compile và bấm Play.

25. **Giao diện Sảnh chờ (Lobby / Title Screen), Menu Pause & Lưu Kỷ lục (`HUDManager.cs`, `SoundManager.cs`, `VFXManager.cs`, `ArenaLobbyBuilder.cs`)**
    - `[Mục tiêu]` Hoàn thiện bộ khung Game Shell 4 trạng thái (`Lobby`, `Playing`, `Paused`, `Ended`) dùng nền ngã tư đường phố trực tiếp, có thanh chỉnh âm lượng SFX, kỷ lục cá nhân (`PlayerPrefs`) và mở khóa âm thanh trình duyệt WebGL ngay lần bấm `PLAY NOW`.
    - `[Code/Tính năng đã tạo]`
      - `HUDManager.cs`: máy trạng thái `GameState` thống nhất, hiệu ứng chuyển cảnh mượt (`TransitionFadeOverlay`, unscaled time), chân dung Doraemon vs Zombie nhấp nhô + nút `PLAY NOW` nhịp đập, hỗ trợ `Space`/`Enter` bắt đầu, `ESC`/`P` tạm dừng, lưu `BestTime`/`BestKills` bằng `PlayerPrefs`, nút `RESTART` vào thẳng trận (`_skipLobbyOnNextLoad = true`) và nút `LOBBY` quay về sảnh.
      - `SoundManager.cs`: lưu/đọc mức âm lượng SFX qua `PlayerPrefs` (`SetMasterVolume`) và tự giảm âm lượng khi tạm dừng (`SetPausedDucking`).
      - `VFXManager.cs`: chuyển hạt bụi ánh sáng `VFX_AmbientMotes` sang `useUnscaledTime = true` để nền đường phố ở sảnh chờ vẫn sống động khi `Time.timeScale = 0`.
      - `ArenaLobbyBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Build Lobby & Pause Menu`** dựng `LobbyPanel`, `PausePanel`, nút `||` trên HUD, thanh trượt âm lượng SFX đồng bộ và nút `LOBBY` trên màn hình Game Over/Victory trong `MainGame.unity`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Bấm **`Tools → ArenaSurvival → Build Lobby & Pause Menu`** trong Unity Editor để gắn hoàn chỉnh sảnh chờ và menu Pause vào `MainGame.unity`.

26. **Hệ thống 3 Màn chơi & Boss cuối Màn 3 — Zombie Titan (`StageConfig.cs`, `BossController.cs`, `EnemyProjectile.cs`, `WaveSpawner.cs`, `HUDManager.cs`, `ArenaStagesAndBossBuilder.cs`)**
    - `[Mục tiêu]` Mở rộng game thành chiến dịch 3 màn chơi với sắc thái ánh sáng & độ khó riêng biệt (`Stage 1: Downtown Dusk`, `Stage 2: Neon Midnight`, `Stage 3: Blood Moon Boss`), cho phép chọn màn trực tiếp ở Sảnh chờ và đấu Boss **Zombie Titan** ở Màn 3 để phá đảo.
    - `[Code/Tính năng đã tạo]`
      - `StageConfig.cs`: cấu hình data-driven `StageDefinition` (thời lượng, hệ số HP/tốc độ/spawn, màu ánh sáng sàn/camera) + `StageSession` lưu trạng thái chọn màn và chuyển tiếp màn `1 → 2 → 3`.
      - `BossSprite.png` (`320×320` RGBA32 ~123 KB, tách nền chroma-key `#FF00FF` + khử viền hồng đồng bộ phong cách 3D clay với Doraemon & Zombie).
      - `BossController.cs` & `EnemyProjectile.cs`: Boss **Zombie Titan** (`1400 HP`) có 3 đòn đánh rõ ràng — rượt đuổi áp sát, gồng cảnh báo đỏ `0.85s` rồi **Charge Dash** húc tốc độ cao, và phóng **vòng 8 cầu độc `EnemyProjectile`** tái sử dụng qua `ObjectPooler` (bị chặn an toàn bởi Khiên bảo vệ).
      - `WaveSpawner.cs` & `HUDManager.cs`: chọn màn ngay trong Sảnh chờ đổi màu không khí đường phố tức thì; thanh máu Boss `ZOMBIE TITAN` và băng cảnh báo đỏ `WARNING` khi Boss xuất hiện ở giây 45 Màn 3; màn hình `STAGE 1/2 CLEAR!` có nút **`NEXT STAGE >>`** đi tiếp màn kế và **`VICTORY! BOSS DEFEATED!`** khi hạ Boss Màn 3.
      - `ArenaStagesAndBossBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Build 3 Stages & Boss Fight`** tạo `Boss.prefab`, `EnemyProjectile.prefab`, đăng ký Pool, dựng 3 nút chọn màn ở Sảnh chờ, `BossHealthBar`, `BossWarningBanner` và nút `NextStageButton` trong `MainGame.unity`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Bấm **`Tools → ArenaSurvival → Build 3 Stages & Boss Fight`** trong Unity Editor để lắp hoàn chỉnh 3 màn chơi và trận Boss Màn 3 vào `MainGame.unity`.

27. **Cân bằng tăng sát thương đạn Cấp 1 (`AutoWeapon.cs`, `Bullet.cs`, `OrbitEnergyRing.cs`, `Player.prefab`, `Bullet.prefab`)**
    - `[Mục tiêu]` Tăng lực bắn khởi điểm cho toàn bộ đạn/vũ khí Cấp 1 (Tier 1) để đầu trận ở Màn 1–3 hạ Zombie dứt khoát và đã tay hơn (đặc biệt Màn 2 & Màn 3 khi Zombie có hệ số máu `×1.45`–`×1.75`).
    - `[Code/Tính năng đã tạo]`
      - Tăng `bulletDamage` gốc từ `25` lên **`50`** (+100%) đồng bộ cả trong code (`AutoWeapon.cs`, `Bullet.cs`, `OrbitEnergyRing.cs`, `ArenaSceneBuilder.cs`) lẫn dữ liệu serialized của `Player.prefab` & `Bullet.prefab`.
      - Sát thương Cấp 1 mới: **Air Cannon** `50` (1 viên hạ gọn Zombie đầu Màn 1), **Shotgun** `36/viên` (5 viên = `180`), **Piercing Laser** `95/tia` (xuyên 5 con), **Orbit Orbs** `57.5/quả cầu`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Không cần chạy lại tool build scene — chỉ cần chuyển sang Unity để tự reload Prefab và bấm Play (có thể chỉnh thêm tại `Player → AutoWeapon → Bullet Damage`).

28. **Tăng máu Boss Zombie Titan (`BossController.cs`, `Boss.prefab`, `ArenaStagesAndBossBuilder.cs`)**
    - `[Mục tiêu]` Cân bằng lại độ trâu của Boss cuối Màn 3 sau khi nhân đôi sát thương đạn Cấp 1 (`bulletDamage = 50`) và bắn đồng thời 4 vũ khí, để người chơi thực sự trải nghiệm đủ các đòn húc Charge Dash & vòng cầu độc Toxic Barrage.
    - `[Code/Tính năng đã tạo]` Tăng `maxHealth` của **Zombie Titan** từ `1400` lên **`20000 HP`** đồng bộ trên `BossController.cs`, `Boss.prefab` và `ArenaStagesAndBossBuilder.cs`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Không cần chạy lại tool build — chuyển sang Unity để tự reload `Boss.prefab` và bấm Play (có thể tinh chỉnh trực tiếp tại `Assets/_Project/Prefabs/Boss.prefab → BossController → Max Health`).

29. **Việt hóa toàn bộ giao diện & Tạo Font TextMeshPro Tiếng Việt (`Inter-SemiBold.ttf`, `ArenaVietnameseLocalizationBuilder.cs`, `HUDManager.cs`, `StageConfig.cs`, `AutoWeapon.cs`, `ArenaPickup.cs`, `BossController.cs`, `WaveSpawner.cs`)**
    - `[Mục tiêu]` Chuyển 100% văn bản trong game (Sảnh chờ, Chọn 3 Màn chơi, HUD, 5 Thẻ nâng cấp, Menu Tạm dừng, Màn hình Thắng/Thua, Boss và chữ nổi nhặt đồ) sang tiếng Việt có dấu sắc nét, không bị lỗi ô vuông `□□□` trên Unity Editor và WebGL.
    - `[Code/Tính năng đã tạo]`
      - Tích hợp font mã nguồn mở **Inter-SemiBold** (`Assets/_Project/Art/Fonts/Inter-SemiBold.ttf`, giấy phép SIL OFL 1.1, hỗ trợ đủ `134/134` ký tự tiếng Việt có dấu).
      - `ArenaVietnameseLocalizationBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Apply Vietnamese UI & Font`** tự tạo `InterSemiBold_VN_SDF.asset` (Dynamic SDFAA + nạp sẵn toàn bộ bảng chữ cái tiếng Việt & `includeFontData = true` tương thích WebGL), đăng ký vào `TMP_Settings` và fallback của `LiberationSans SDF`, gán đồng bộ cho mọi `TMP_Text` trong `MainGame.unity` & `DamagePopup.prefab`, dịch 5 thẻ `Upgrade_*.asset`, 3 màn chơi trong `WaveSpawner` và toàn bộ nhãn UI.
      - Việt hóa toàn bộ chuỗi động trong `HUDManager.cs`, `StageConfig.cs`, `AutoWeapon.cs`, `ArenaPickup.cs`, `BossController.cs`, `WaveSpawner.cs` và `Boss.prefab`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Tắt Play Mode → chuyển sang Unity chờ compile → bấm **`Tools → ArenaSurvival → Apply Vietnamese UI & Font`** (1 click) để tạo Font SDF tiếng Việt và áp dụng cho toàn bộ Scene & Prefab.

30. **Tách riêng 3 mục Kỷ lục, Âm thanh, Hướng dẫn cùng nút Chơi Ngay ở Sảnh chờ (`HUDManager.cs`, `ArenaLobbySubMenusBuilder.cs`)**
    - `[Mục tiêu]` Dọn thoáng bố cục Sảnh chờ bằng cách bỏ hộp chữ cồng kềnh giữa màn hình và tách riêng 3 nút chức năng (**`KỶ LỤC`**, **`ÂM THANH`**, **`HƯỚNG DẪN`**) xếp ngay ngắn cùng nút **`CHƠI NGAY`**, mỗi mục mở một cửa sổ popup chuyên biệt.
    - `[Code/Tính năng đã tạo]`
      - `HUDManager.cs`: bổ sung logic mở/đóng 3 modal Sảnh chờ (`RecordsModal`, `AudioModal`, `GuideModal`), phím `ESC` đóng modal (và chặn `Space`/`Enter` không vào trận nhầm khi đang mở popup), mở rộng lưu `PlayerPrefs` thêm `BestLevel` và `BestStageCleared` (tiến độ qua Màn 1/2/3), thêm nút **`XÓA KỶ LỤC`**, **`TẮT / BẬT ÂM THANH`** và **`THỬ ÂM THANH`** đồng bộ 2 chiều với Menu Pause.
      - `ArenaLobbySubMenusBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Build Separate Lobby Menus`** làm thoáng trung tâm Sảnh chờ, đặt 3 nút **`KỶ LỤC` / `ÂM THANH` / `HƯỚNG DẪN`** ngay dưới nút **`CHƠI NGAY`**, dựng sẵn 3 cửa sổ popup dùng font tiếng Việt `InterSemiBold_VN_SDF` và nối đủ tham chiếu trong `MainGame.unity`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Tắt Play Mode → chuyển sang Unity chờ compile (**0 lỗi, 0 cảnh báo**) → bấm **`Tools → ArenaSurvival → Build Separate Lobby Menus`** rồi bấm Play kiểm tra cả 3 cửa sổ Kỷ lục, Âm thanh và Hướng dẫn.

31. **Hoạt hình nhân vật theo khung hình (Frame-by-Frame Sprite Animation) cho Doraemon, Zombie, Boss & Sảnh chờ (`PlayerVisualFX.cs`, `EnemyController.cs`, `BossController.cs`, `HUDManager.cs`, `ArenaCharacterAnimBuilder.cs`)**
    - `[Mục tiêu]` Nâng cấp Doraemon, Zombie và cả chân dung Sảnh chờ từ ảnh tĩnh sang hoạt hình chuyển động theo khung hình (chạy bước chân, nảy người, bắn Đại Bác Khí lóe vòng năng lượng xanh, Zombie lết bước lệch pha nhau không đồng bộ robot), giữ 0 GC tối ưu cho WebGL.
    - `[Code/Tính năng đã tạo]`
      - Sinh 2 bảng Sprite Sheet 2×2 đồng bộ phong cách 3D đất sét, tách nền `#FF00FF` + khử viền hồng + căn trục tâm đầu & đế chân tự động (`slice_anim_sheets.ps1`): `Assets/_Project/Art/Anim/PlayerFrame_0..3.png` (chạy sải chân, bật nhảy mắt to, tư thế bắn Đại Bác Khí kèm vòng năng lượng xanh) và `EnemyFrame_0..3.png` (4 tư thế Zombie bước lết vươn tay).
      - `PlayerVisualFX.cs`: chạy vòng khung hình `runFrames` theo tốc độ di chuyển thực tế + nảy bước chân theo quỹ đạo cong + thu phóng bóng đổ mặt đất + chuyển tức thì sang khung `shootSprite` có tia sáng Đại Bác Khí mỗi khi nhả đạn.
      - `EnemyController.cs` & `BossController.cs`: Zombie chạy vòng 4 khung hình `walkFrames` với pha ngẫu nhiên (`_animPhase`) cho từng con; Boss Vua Zombie Titan bổ sung động tác dậm bước nặng và chồm nghiêng khi húc Charge Dash.
      - `HUDManager.cs` & `ArenaCharacterAnimBuilder.cs`: làm động luôn cả chân dung Doraemon & Zombie ngoài Sảnh chờ; tool 1-click **`Tools → ArenaSurvival → Apply Animated Character Sprites`** tự import đủ 8 frame và nối thẳng vào `Player.prefab`, `Enemy.prefab` & `MainGame.unity`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Tắt Play Mode → chuyển sang Unity chờ compile → bấm **`Tools → ArenaSurvival → Apply Animated Character Sprites`** (1 click) để kích hoạt hoạt hình cho Doraemon, Zombie và Sảnh chờ.

32. **Thay thế nhân vật chính bằng Mèo Robot Nguyên Bản 100% Sạch Bản Quyền (`PlayerFrame_0..3.png`, `PlayerSprite.png`, `MainGame.unity`, `ArenaCharacterAnimBuilder.cs`, `README.md`)**
    - `[Mục tiêu]` Loại bỏ hoàn toàn nhân vật có bản quyền để dự án đạt 100% tài sản nguyên bản (IP-clean), an toàn tuyệt đối khi đăng công khai lên itch.io, GitHub và nộp CV ứng tuyển VNGGames.
    - `[Code/Tính năng đã tạo]`
      - Sinh bảng hoạt hình 4 khung hình **Mèo Robot Nguyên Bản (Original Cyber-Cat)** giáp trắng-xanh ngọc tai mèo phát sáng, khăn choàng cam, lõi năng lượng ngực & Đại Bác Khí (`PlayerFrame_0`: tư thế thủ sẵn sàng, `PlayerFrame_1..2`: chạy sải chân bay khăn, `PlayerFrame_3`: tư thế bắn lóe vòng năng lượng xanh đã làm mượt mép tia).
      - Thay thế trực tiếp `Assets/_Project/Art/PlayerSprite.png` và `Assets/_Project/Art/Anim/PlayerFrame_0..3.png`; cập nhật toàn bộ tên game sang **`MÈO ROBOT ĐẠI CHIẾN ZOMBIE`** trong `MainGame.unity`, các Editor builder, comment code và `README.md`.
      - Cập nhật chu kỳ chạy trong `ArenaCharacterAnimBuilder.cs` thành `F1 → F0 → F2 → F0`, `idleSprite = F0`, `shootSprite = F3` và gán lại sprite mặc định của `Player.prefab` & chân dung Sảnh chờ.
    - `[Lưu ý cấu hình trong Unity Inspector]` Chuyển sang Unity (bấm **Reload** nếu báo Scene thay đổi) → bấm **`Tools → ArenaSurvival → Apply Animated Character Sprites`** để cập nhật Mèo Robot mới cho `Player.prefab` và chân dung Sảnh chờ.

33. **Build WebGL tối ưu & Phát hành công khai trên itch.io (`WebOptimizer.cs`, `README.md`)**
    - `[Mục tiêu]` Hoàn thiện sản phẩm đầu ra bắt buộc #1 (bản build WebGL chạy mượt trên trình duyệt) và chuẩn bị repository sạch để đẩy lên GitHub.
    - `[Code/Tính năng đã tạo]`
      - Tối ưu `WebOptimizer.cs` dùng `WasmCodeOptimization.DiskSize`, `Gzip`, `Strip Engine Code`, `Managed Stripping High`, `IL2CPP OptimizeSize` và `Wasm 2023`; xuất thành công gói `Builds/ArenaSurvival2D_WebGL_itch.zip` chỉ **`11.44 MB`** (`WebGL.wasm.gz` 7.48 MB, `WebGL.data.gz` 4.07 MB).
      - Phát hành thành công bản chơi trực tuyến tại https://letrungbinh.itch.io/meo-rb-dai-chien-zombie và cập nhật đường dẫn vào `README.md`, bổ sung `*.slnx` vào `.gitignore`.
    - `[Lưu ý cấu hình trong Unity Inspector]` Đóng gói sẵn bằng 1 click qua **`Tools → ArenaSurvival → 2. Build WebGL & Package itch.io ZIP`**.

34. **Virtual Joystick nổi (Chuột/Cảm ứng song song WASD) & Nhạc nền điện tử tự tạo (Procedural BGM) (`VirtualJoystick.cs`, `PlayerController.cs`, `SoundManager.cs`, `HUDManager.cs`, `ArenaJoystickAndBgmBuilder.cs`)**
    - `[Mục tiêu]` Hoàn thiện trải nghiệm Hybrid Casual 1 tay chuẩn *Survivor.io* (hỗ trợ kéo chuột trái / cảm ứng song song WASD) và bổ sung vòng lặp nhạc nền điện tử nhẹ 0 KB file ngoài kèm thanh chỉnh & nút bật/tắt tách riêng với SFX.
    - `[Code/Tính năng đã tạo]`
      - `VirtualJoystick.cs` & `PlayerController.cs`: Floating Dynamic Joystick ẩn khi không chạm, xuất hiện ngay vị trí nhấn chuột/chạm tay trên sân đấu (đặt dưới lớp các nút HUD/Modal để không xung đột UI), tự bám theo tay khi kéo vượt bán kính (`dynamicOriginFollow`), tự ngắt sạch khi Pause/Lên cấp, chạy song song hoàn hảo với bàn phím WASD/Mũi tên.
      - `SoundManager.cs`: tổng hợp vòng lặp nhạc nền Synthwave 8 ô nhịp (16 giây, 120 BPM, 4 lớp: Synth Bass + Bell Arpeggio + Arcade Lead + Drum Groove mềm) bằng `AudioClip.Create`, tách riêng `AudioSource` lặp vô tận, tự giảm âm lượng khi ở Sảnh/Pause, tự mở khóa WebGL autoplay ở thao tác đầu tiên và lưu độc lập `ArenaSurvival_BGMVol` + `ArenaSurvival_BGMEnabled` trong `PlayerPrefs`.
      - `HUDManager.cs` & `ArenaJoystickAndBgmBuilder.cs`: tool 1-click **`Tools → ArenaSurvival → Add Virtual Joystick & BGM Controls`** dựng sprite `UI_JoystickRing.png` / `UI_JoystickKnob.png`, lắp `VirtualJoystickZone` vào `HUDCanvas`, nâng cấp bảng `ÂM THANH` ở Sảnh chờ và Menu `TẠM DỪNG` với 2 thanh trượt riêng **`NHẠC NỀN`** + **`HIỆU ỨNG`** cùng nút **`TẮT/BẬT NHẠC NỀN`**, **`TẮT/BẬT HIỆU ỨNG`** & **`THỬ SFX`**.
    - `[Lưu ý cấu hình trong Unity Inspector]` Tắt Play Mode → chuyển sang Unity chờ compile → bấm **`Tools → ArenaSurvival → Add Virtual Joystick & BGM Controls`** → bấm Play kiểm tra kéo chuột trái điều khiển & nghe nhạc nền, sau đó có thể build lại WebGL cập nhật lên itch.io & push GitHub.

---

## Nhật ký Lỗi gặp phải & Cách tự sửa (Issues & Fixes)

| Ngày | Vấn đề / Rủi ro | Nguyên nhân | Cách xử lý |
|---|---|---|---|
| 2026-12-09 | Nguy cơ lỗi `InvalidOperationException` khi gọi `Input.GetAxisRaw` trên Unity 6.6 | Các template Unity 6 thường bật sẵn **Input System Package (New)** làm mặc định | Viết nhánh biên dịch có điều kiện `#if ENABLE_INPUT_SYSTEM` / `#elif ENABLE_LEGACY_INPUT_MANAGER` trong `PlayerController.cs` để chạy mượt ở cả 2 chế độ mà không cần cấu hình thêm. |
| 2026-12-09 | Nguy cơ đạn không kích hoạt `OnTriggerEnter2D` khi test với dummy Enemy chưa có `Rigidbody2D` | `Kinematic` `Rigidbody2D` không va chạm trigger với Static `Collider2D` theo mặc định | Cấu hình `Bullet` dùng `Dynamic` `Rigidbody2D` với `gravityScale = 0`, `linearDamping = 0`, `isTrigger = true` để nhận trigger ổn định với mọi Collider2D mà không tạo lực đẩy. |
| 2026-12-09 | Nguy cơ double-enqueue vào `Queue<GameObject>` trong `ObjectPooler` | Đạn trúng 2 quái cùng frame vật lý hoặc trùng thời điểm hết `lifetime` | Dùng `_hasHit` trong `Bullet` kết hợp `_inPoolObjects` (`HashSet<GameObject>`) trong `ObjectPooler.ReturnToPool` để chặn tuyệt đối trả trùng. |
| 2026-12-09 | Lỗi gắn component với `[RequireComponent(typeof(Collider2D))]` | `Collider2D` là lớp abstract nên Unity không thể tự tạo khi kéo `Bullet.cs` lên GameObject trống | Đổi sang `[RequireComponent(typeof(CircleCollider2D))]` và bổ sung chặn `Time.timeScale <= 0f` trong `PlayerController`/`AutoWeapon` để chuẩn bị cho màn hình pause chọn thẻ nâng cấp. |
| 2026-12-09 | Unity `6000.6.12f1` không biên dịch được script (`0x800711C7`) | `BuildPipeline\NiceIO.dll` không có chữ ký số (`NotSigned`) và bị chính sách **Windows Smart App Control / Application Control** chặn khi chạy `ScriptCompilationBuildProgram.exe` | Người dùng xử lý chính sách Smart App Control trên Windows; sau đó kiểm tra lại `Unity.exe -batchmode` biên dịch thành công (`EXIT_CODE=0`). |
| 2026-12-09 | Cảnh báo `CS0618` với `FindFirstObjectByType<T>()` trên Unity `6000.6.12f1` | Unity `6000.6` đánh dấu `FindFirstObjectByType` là obsolete vì phụ thuộc thứ tự Instance ID | Thay toàn bộ `FindFirstObjectByType<PlayerController>()` bằng `FindAnyObjectByType<PlayerController>()` trong `CameraShake.cs`, `ExpGem.cs`, `WaveSpawner.cs` để đạt 0 lỗi và 0 cảnh báo. |
| 2026-12-09 | Tránh lỗi biên dịch `TMP_Text.enableWordWrapping` và lỗi font thiếu dấu tiếng Việt trên TMP | Trong `com.unity.ugui@2.6.0` (Unity 6.6), `enableWordWrapping` bị đánh dấu `[Obsolete(..., true)]` gây lỗi compile; font mặc định `LiberationSans SDF` chỉ chứa ký tự Latin cơ bản | Dùng `textWrappingMode = TextWrappingModes.Normal`, dùng copy tiếng Anh chuẩn quốc tế cho UI/thẻ nâng cấp để chữ sắc nét trên WebGL/itch.io và không bị lỗi ô vuông ký tự, đồng thời tự nhập TMP Essential Resources qua `TMP_PackageResourceImporter.ImportResources(true, false, false)`. |
| 2026-12-09 | Lần bấm đầu `Build Phase 3-4 Upgrades & HUD` chưa dựng `HUDCanvas` | Nhập `TMP Essential Resources` lần đầu làm Unity Domain Reload khiến callback tĩnh bị hủy trước khi dựng scene | Bấm lại menu lần thứ 2 sau khi `Assets/TextMesh Pro` đã có sẵn; toàn bộ 5 `Upgrade_*.asset`, `ExperienceManager`, `HUDCanvas`, `EventSystem` được dựng và lưu đầy đủ vào `MainGame.unity`. |
| 2026-12-09 | Lỗi `CS0104` (`Random` trùng namespace) trong `WaveSpawner.cs` & `CS0619` (`Object.GetInstanceID()` obsolete error trên Unity `6000.6`) trong `Bullet.cs` | Thêm `using System;` gây trùng tên `Random`; Unity `6000.6` nâng `GetInstanceID()` lên lỗi biên dịch bắt buộc chuyển sang `GetEntityId()` | Chỉ rõ `UnityEngine.Random.Range(...)` trong `WaveSpawner.cs` và đổi bộ nhớ chống trùng mục tiêu xuyên thấu trong `Bullet.cs` sang `HashSet<GameObject>` (sạch, 0 GC, không phụ thuộc API theo phiên bản). |
| 2026-12-09 | Lỗi `CS1061` (`TMP_FontAsset.clearDynamicDataOnBuild`) và 7 cảnh báo `CS0618` (`FindObjectsSortMode`) / `CS0414` trên Unity `6000.6.12f1` | `clearDynamicDataOnBuild` là thuộc tính nội bộ (`internal`) của assembly `TMPro` (đã được `CreateFontAsset` tự gán sẵn bên trong); Unity `6000.6` loại bỏ dần tham số `FindObjectsSortMode` khỏi `FindObjectsByType` | Bỏ dòng gán trùng `clearDynamicDataOnBuild` trong `ArenaVietnameseLocalizationBuilder.cs`, đổi toàn bộ sang `FindObjectsByType<T>()` / `FindObjectsByType<T>(FindObjectsInactive.Include)` và xóa biến thừa `_lastDisplayedWave` trong `HUDManager.cs` → Console đạt **0 lỗi, 0 cảnh báo**. |
| 2026-12-09 | Build WebGL bị hủy ở bước `Link_WebGL_wasm` (`TaskCanceledException` / `Cancelled`) | `WasmCodeOptimization.DiskSizeLTO` chạy Link-Time Optimization toàn cục trên Emscripten nên bước `Link_WebGL_wasm` dừng lâu >4 phút trông như treo (không có lỗi biên dịch C#/IL2CPP) | Chuyển `WebOptimizer.cs` sang `WasmCodeOptimization.DiskSize` (vẫn giữ `-Os`, `Strip Engine Code`, `Managed Stripping High`, `Gzip` + `Decompression Fallback` và `Wasm 2023`) giúp tốc độ link nhanh hơn 5–10 lần trong khi vẫn giữ dung lượng WebGL nhỏ gọn cho itch.io. |
