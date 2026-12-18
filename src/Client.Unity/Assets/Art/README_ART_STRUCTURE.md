# Cấu Trúc Thư Mục Art & Asset — Project AF

Để việc đưa **Nhân vật mới**, **Giáp/Trang phục (7 phần)**, **Vũ khí/Công cụ** và **Animation** vào Unity trực quan và không bị rối, toàn bộ asset mỹ thuật được gom về `Assets/Art/` và gói ngoài được tách sang `Assets/ThirdParty/`.

---

## Bản Đồ Thư Mục

- `Assets/Art/` — Toàn bộ model FBX, texture và animation bạn tự đưa vào:
  - `01_Characters/` — Model nhân vật & Boss
    - `Main_Male/` — Nhân vật Nam chính dạng 7 khúc (`Male_Modular_Base.fbx`, kèm `Textures/`, bản cũ nằm trong `_Archive/`)
    - `Main_Female/` — Nhân vật Nữ chính (`female_1.fbx`, kèm `Textures/`)
    - `Skins/Knight/` — Skin nhân vật phụ (`Knight_Base_Dodge.fbx` dùng chung với `Textures/`)
    - `Bosses/` — Thả model & animation riêng của Boss vào đây
  - `02_Armor/` — Trang phục / Giáp rời theo đúng **7 slot modular** của `ModularCharacterRig`:
    - `01_Head/` — Mũ, nón, mũ giáp (`head_*`)
    - `02_Torso/` — Áo, giáp ngực, áo choàng thân (`torso_*`)
    - `03_Arms/` — Giáp vai, tay áo (`arms_*`)
    - `04_Hands/` — Găng tay, bao tay (`hands_*`)
    - `05_Legs/` — Quần, giáp đùi (`legs_*`)
    - `06_Feet/` — Giày, ủng giáp (`feet_*`)
    - `07_Hair_Accessories/` — Tóc rời, sừng, tai, kính, phụ kiện gắn xương (`hair_*`, `acc_*`)
  - `03_Weapons_Tools/` — Vũ khí & Công cụ nghề đời sống:
    - `LightSword/` — Kiếm nhẹ, dao găm (`wpn_light_*`)
    - `GreatWeapon/` — Đại kiếm, rìu chiến, búa lớn (`wpn_heavy_*`)
    - `RangedStaff/` — Trượng phép, cung (`wpn_ranged_*`)
    - `Shields/` — Khiên (`wpn_shield_*`)
    - `LifeTools/` — Cần câu, cuốc mỏ, bình tưới, rìu chặt, muôi nấu (`tool_*`)
  - `04_Animations/` — Animation Humanoid dùng chung cho toàn bộ nhân vật:
    - `Locomotion/` — `Anim_Walk.fbx` (giữ Alt), `Anim_SlowRun.fbx` (WASD), `Anim_FastRun.fbx` (giữ Shift), `Anim_Idle_Variant.fbx` (đứng im 5s chạy 1 lần, nghỉ 10s), `Anim_DodgeBackward.fbx` (Backstep)
    - `Combat/` — `Anim_Block_Parry.fbx`, `Anim_HeavySwing.fbx`, `Anim_Greatsword_Charged.fbx`, `Anim_Bow_Shoot.fbx`, `Anim_CastSpell_Combo.fbx` (tách 3 sub-clip `CastSpell_1/2/3`), `Anim_DrinkFlask.fbx`, `Anim_Death.fbx`
    - `Life/` — `Anim_FishingCast.fbx`, `Anim_FishingIdle.fbx`, `Anim_PickHarvest.fbx`, `Anim_MineChop.fbx`
- `Assets/ThirdParty/` — Gói Asset Store bên thứ ba (vd: `Haons SD series Pack`).
- `Assets/_Project/` — Code C#, Prefab, Scene, Shaders, InputActions, UI Fonts, Tests (hạn chế sửa tay khi chỉ thêm art). Đường dẫn art chuẩn được khai báo tập trung tại `Assets/_Project/Editor/AFAssetPaths.cs`.

---

## Quy Ước Đặt Tên & Import Nhanh

### 1. Nhân vật Modular 7 Khúc (`01_Characters/`)
- Đặt **1 Skeleton / Armature chuẩn Humanoid** + **7 SkinnedMeshRenderer con** với đúng tiền tố:
  - `base_head`, `base_torso`, `base_arms`, `base_hands`, `base_legs`, `base_feet`, `base_hair`
- Trong Unity Import Settings -> tab **Rig**:
  - **Animation Type:** `Humanoid`
  - **Avatar Definition:** `Create From This Model` (cho nhân vật gốc)

### 2. Giáp & Trang Phục Rời (`02_Armor/01..07_*`)
- Export giáp bám theo đúng xương Humanoid gốc (ví dụ xương của `Male_Modular_Base.fbx`).
- Đặt tên mesh theo slot tương ứng: `armor_<set>_<slot>` (vd: `armor_iron_torso`, `armor_iron_head`).
- Nếu là phụ kiện cứng gắn xương đầu (tóc, nón, kính) đặt vào `07_Hair_Accessories/` và gắn qua `ModularCharacterRig.AttachBoneAccessory(...)`.

### 3. Vũ Khí & Công Cụ (`03_Weapons_Tools/`)
- Đặt pivot ngay tại **tay nắm (grip)** hướng mũi về `+Z` hoặc `+Y` thống nhất để gắn thẳng vào socket bàn tay phải/trái.

### 4. Animation Mixamo (`04_Animations/`)
- Tải từ Mixamo với thông số chuẩn:
  - **Format:** `FBX Binary (.fbx)`
  - **Skin:** `Without Skin`
  - **Frames per Second:** `30`
  - **Keyframe Reduction:** `none`
- Trong Unity Import Settings -> tab **Rig**:
  - **Animation Type:** `Humanoid`
  - **Avatar Definition:** `Copy From Other Avatar` -> chọn Avatar Humanoid gốc (vd: `Male_Modular_BaseAvatar` hoặc Avatar Knight chuẩn).
- Với clip lặp (Idle, Run, Block/Parry, Fishing Idle): bật `Loop Time` trong tab **Animation**.
