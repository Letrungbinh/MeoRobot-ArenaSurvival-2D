# Mèo Robot Đại Chiến Zombie — 2D Arena Survival Prototype

Prototype game Hybrid Casual thể loại **2D Top-down Arena Survival** (lấy cảm hứng từ *Survivor.io*) với **100% nhân vật nguyên bản (Original Cyber-Cat)**, xây dựng trên **Unity 6.6 (`6000.6.12f1`)** tối ưu chạy mượt trên trình duyệt **WebGL** cho hồ sơ ứng tuyển **VNGGames Launchpad Apprentice — Game Builder Intern**.

- **Playable WebGL Demo (itch.io):** https://letrungbinh.itch.io/meo-rb-dai-chien-zombie
- **AI Development Log:** Xem chi tiết toàn bộ quá trình xây dựng, lỗi phát sinh & cách tự xử lý tại [`AI_LOG.md`](./AI_LOG.md).

---

## Tính năng cốt lõi (Core Gameplay & Kiến trúc)

1. **Zero-GC Object Pooling (`ObjectPooler.cs`):**
   - Tái sử dụng toàn bộ `Bullet`, `Enemy`, `ExpGem`, `ArenaPickup`, `DamagePopup` và `EnemyProjectile` qua `Dictionary<string, Queue<GameObject>>` kết hợp `HashSet<GameObject>` chặn trả trùng và interface `IPoolable` reset sạch trạng thái — giữ khung hình ổn định trên WebGL.
2. **Nhân vật Nguyên Bản Hoạt Hình 4 Khung Hình & Chiến Đấu 4 Vũ Khí Đồng Thời (`PlayerController.cs`, `PlayerVisualFX.cs`, `AutoWeapon.cs`, `OrbitEnergyRing.cs`, `Bullet.cs`):**
   - **Mèo Robot (Original Cyber-Cat)** hoạt hình 4 khung hình (đứng thủ, chạy sải chân, bật nhảy & bắn Đại Bác Khí lóe vòng năng lượng xanh) kết hợp đàn Zombie hoạt hình 4 khung hình lệch pha tự nhiên.
   - Di chuyển 2D mượt trên **Unity 6 Legacy 2D Physics** (`Rigidbody2D.linearVelocity`, `linearDamping`).
   - Tự quét quái gần nhất bằng `Physics2D.OverlapCircleAll` (dùng chung 1 truy vấn/frame cho mọi vũ khí tầm xa) và vận hành **4 vũ khí cùng lúc**: **Đại Bác Khí**, **Súng Chùm**, **Tia Laser (xuyên thấu)** và **Cầu Xoay** (non-alloc `Physics2D.OverlapCircle`).
3. **Chiến dịch 3 Màn chơi & Boss cuối Màn 3 (`StageConfig.cs`, `WaveSpawner.cs`, `BossController.cs`, `EnemyProjectile.cs`):**
   - **Màn 1 — Phố Hoàng Hôn (`01:00`):** Bản đồ ngã tư đường phố chi tiết, nhịp độ khởi động mở khóa vũ khí & thẻ nâng cấp.
   - **Màn 2 — Đêm Neon (`01:15`):** Không khí phố đêm ánh xanh tím, đàn Zombie đông, nhanh và máu cao hơn.
   - **Màn 3 — Trăng Máu (`00:45` + Boss Vua Zombie Titan):** Sau 45 giây chiến đấu, **Boss Vua Zombie Titan (`20,000 HP`)** xuất hiện với thanh máu riêng, đòn gồng cảnh báo lao húc **Charge Dash** và bắn vòng 8 cầu độc (bị chặn an toàn bởi Khiên bảo vệ).
4. **Hệ thống Nâng cấp Data-Driven & Vật phẩm đường phố (`UpgradeData.cs`, `ExperienceManager.cs`, `ArenaPickup.cs`, `PickupSpawner.cs`):**
   - 5 thẻ nâng cấp định nghĩa bằng `ScriptableObject` (*Bắn Siêu Tốc*, *Đạn Công Phá*, *Giày Siêu Tốc*, *Tim Bền Bỉ*, *Mắt Đại Bàng*), lên cấp tự tạm dừng (`Time.timeScale = 0`), bốc 3 thẻ không trùng bằng Fisher-Yates 0 GC.
   - Vật phẩm rơi trên đường: **Hộp Vũ Khí**, **Nam Châm** (hút toàn bộ ngọc EXP), **Khiên Bảo Vệ** (6 giây miễn sát thương & đẩy lùi Zombie), **Hộp Cứu Thương** (+35 Máu).
5. **Sảnh chờ, Giao diện Tiếng Việt Chuẩn WebGL & Game Feel (`HUDManager.cs`, `CameraShake.cs`, `VFXManager.cs`, `SoundManager.cs`):**
   - Sảnh chờ tách rõ 4 mục: **`CHƠI NGAY`**, **`KỶ LỤC`** (lưu `PlayerPrefs`), **`ÂM THANH`** (thanh trượt tách riêng **Nhạc nền BGM** & **Hiệu ứng SFX** đồng bộ 2 chiều với Menu Tạm dừng, nút bật/tắt riêng & thử âm thanh) và **`HƯỚNG DẪN`**.
   - **Điều khiển 1 tay chuẩn Hybrid Casual (`VirtualJoystick.cs`):** Hỗ trợ song song `WASD / Phím mũi tên` **và** giữ kéo chuột trái / chạm cảm ứng trên màn hình (Floating Virtual Joystick tự ẩn khi không chạm, tự bám theo tay khi kéo xa).
   - **Nhạc nền & Hiệu ứng tổng hợp 100% bằng mã nguồn (`SoundManager.cs`):** Vòng lặp nhạc nền điện tử Synthwave 8 nhịp (`120 BPM`, `0 KB` file ngoài) kết hợp hiệu ứng SFX chiến đấu, tự mở khóa âm thanh WebGL trên lượt bấm đầu tiên và tự giảm âm lượng nhẹ khi vào Sảnh chờ/Tạm dừng.
   - Việt hóa 100% với Font SDF tạo từ **Inter-SemiBold** (SIL OFL 1.1, hỗ trợ đủ 134 ký tự tiếng Việt có dấu).

---

## Điều khiển (Controls)

| Phím | Chức năng |
|---|---|
| `Space` / `Enter` hoặc **`CHƠI NGAY`** | Bắt đầu trận đấu từ Sảnh chờ |
| `W A S D` / `Phím mũi tên` **hoặc** `Giữ kéo Chuột trái / Chạm màn hình` | Di chuyển Mèo Robot bằng bàn phím hoặc **Virtual Joystick nổi** (1 tay chuẩn Hybrid Casual) |
| Tự động | Toàn bộ vũ khí đã mở khóa (Đại Bác Khí, Súng Chùm, Tia Laser, Cầu Xoay) tự động tấn công đồng thời |
| `ESC` / `P` hoặc nút `\|\|` | Tạm dừng trận đấu (Pause) / Đóng cửa sổ phụ ở Sảnh chờ |
| `Chuột trái` | Chọn màn chơi, mở Kỷ lục / Âm thanh / Hướng dẫn, chọn thẻ nâng cấp |

---

## Cấu trúc dự án

```text
Assets/_Project/
├── Art/
│   ├── Anim/            # 8 frame hoạt hình Mèo Robot (PlayerFrame_0..3) & Zombie (EnemyFrame_0..3)
│   ├── Fonts/           # Inter-SemiBold.ttf (SIL OFL 1.1) & InterSemiBold_VN_SDF.asset
│   └── UI/              # Sprite 9-slice, icon thẻ nâng cấp, vật phẩm & bản đồ đường phố
├── Prefabs/             # Player, Enemy, Boss, Bullet, EnemyProjectile, ExpGem, Pickups, DamagePopup
├── Scenes/              # MainGame.unity
├── ScriptableObjects/   # 5 asset UpgradeData (*.asset)
└── Scripts/
    ├── Core/            # ObjectPooler, StageConfig, WaveSpawner, ExperienceManager, ExpGem, ArenaPickup, PickupSpawner, CameraShake, VFXManager, SoundManager, DamagePopup
    ├── Enemy/           # EnemyController, BossController, EnemyProjectile
    ├── Player/          # PlayerController, PlayerVisualFX, AutoWeapon, OrbitEnergyRing, Bullet
    ├── UI/              # HUDManager, UpgradeCardUI
    └── Editor/          # Bộ công cụ 1-click dựng Scene, UI, Font tiếng Việt & hoạt hình (tự loại khỏi bản build WebGL)
Assets/Editor/
└── WebOptimizer.cs      # Thiết lập tối ưu WebGL & đóng gói .zip cho itch.io
AI_LOG.md                # Nhật ký kỹ thuật dùng AI, lỗi gặp phải và cách tự sửa
```

---

## Cách mở & Build WebGL

1. Mở project bằng **Unity 6.6 (`6000.6.12f1`)** có cài module **Web Build Support**.
2. Mở scene `Assets/_Project/Scenes/MainGame.unity` và nhấn **Play** để test trong Editor.
3. Để tối ưu và xuất gói WebGL cho **itch.io**:
   - Trên menu Unity chọn **`Tools → ArenaSurvival → 2. Build WebGL & Package itch.io ZIP`**.
   - File `Builds/ArenaSurvival2D_WebGL_itch.zip` được tạo sẵn (Gzip + Decompression Fallback, Strip Engine Code, Managed Stripping High, IL2CPP Optimize Size, Wasm 2023 + DiskSizeLTO) để tải thẳng lên itch.io.
