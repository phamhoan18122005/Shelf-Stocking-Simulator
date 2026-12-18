# Shelf Stocking Simulator

*A project for BGP*

Game mô phỏng quản lý cửa hàng tạp hóa góc nhìn thứ nhất, làm bằng Unity. Người chơi đặt hàng qua máy tính, bê thùng và xếp hàng lên kệ, đặt giá bán, mở cửa đón khách rồi thanh toán ở quầy. Mỗi ngày kết thúc bằng bảng tổng kết: thu, chi, tiền thuê, điện nước, trả góp.

## Mục tiêu và điều kiện thua

**Thắng:** đưa cửa hàng lên Cấp 3, trả hết nợ vay và có từ **5.000.000 đ** tiền mặt khi chốt ngày.

**Thua** khi xảy ra một trong các điều sau:
- Số dư âm hai tối liền (được ân hạn một ngày).
- Hết hàng, hết tiền và không vay được nữa.
- Điểm hành vi về 0: bị thu hồi giấy phép kinh doanh.

## Luật chơi chính

| Hệ thống | Tóm tắt |
|---|---|
| Vốn | Bắt đầu với 500.000 đ. Chi phí mỗi tối tính từ ngày 2, tăng theo cấp cửa hàng. |
| Cấp cửa hàng | Doanh thu tích lũy đủ mốc thì lên Cấp 2, rồi Cấp 3: mở thêm hàng mới, khách đông hơn. |
| Giá bán | Đến 120% giá đề xuất khách vui vẻ mua. Từ 120% đến 150% thì một nửa số khách bỏ món đó. Trên 150% khách bỏ về. |
| Điểm hành vi | Có 5 điểm. Trừ 1 điểm khi khách chờ quá lâu, 0,5 điểm khi khách chê đắt nhưng vẫn mua, 1 điểm khi kệ trống. Mỗi ngày trừ tối đa 1,5 điểm, qua đêm hồi lại 1 điểm. Mua thêm điểm ở tab Ngân hàng. |
| Vay ngân hàng | Vay ở tab Ngân hàng trên máy tính: lãi 10%, tự trả góp trong 5 tối liền. |

Có thể xem đầy đủ luật trong game: **Menu > Hướng dẫn & luật chơi**.

## Điều khiển

| Phím | Chức năng |
|---|---|
| W A S D / Shift | Di chuyển / chạy |
| Chuột | Nhìn quanh |
| F (nhìn vào máy tính) | Mở máy đặt hàng (đặt hàng, mua kệ, ngân hàng) |
| E | Nhặt / thả thùng hàng |
| F | Mở nắp thùng, xếp từng món lên kệ (giữ chuột trái để xếp nhanh) |
| P | Chỉnh giá bán |
| O | Mở cửa hàng |
| Q | Thanh toán cho khách ở quầy |
| J | Bảng mục tiêu |
| Esc | Tạm dừng |

## Cài đặt và chạy

1. Cài **Unity 6000.5.1f1**. Project dùng URP.
2. Clone repo rồi mở thư mục gốc bằng Unity Hub. Các package (glTFast, AI Navigation, Input System) tự cài theo `Packages/manifest.json`.
3. Mở scene `Assets/Scenes/SampleScene.unity` và bấm Play.

> Các model nhân vật trong `Assets/Art/Characters/Models` mỗi file khoảng 50 MB. Lần clone và import đầu tiên sẽ mất vài phút.

## Cấu trúc thư mục

```
Assets/
├── Art/
│   ├── Characters/       Model, animation, material, texture của NPC (khách, người đi đường)
│   └── Models/
│       ├── Products/     Model 3D các mặt hàng (.glb)
│       └── Environment/  Kệ, tủ lạnh, quầy, máy tính, tòa nhà
├── Data/
│   ├── Products/         ProductData của 16 mặt hàng đang bán (PRD_*.asset)
│   └── LegacyProducts/   Dữ liệu mặt hàng kiểu cũ, một số kệ trong scene vẫn tham chiếu
├── Prefabs/UI/           Màn hình máy tính quản lý, màn hình thu ngân
├── Resources/            Asset tải bằng code qua Resources.Load (KHÔNG đổi tên/di chuyển)
│   ├── ShelfStocking/    Prefab kệ, NPC khách, ProductDatabase
│   ├── HangHoa/          Model hàng đặt lên kệ
│   ├── Sound/            Âm thanh: mở thùng, thu tiền, quét mã, nhạc nền
│   ├── Fonts/, Icons/, UI/
├── Scenes/
│   ├── SampleScene.unity Scene chính của game
│   └── Test/             Scene thử nghiệm của từng thành viên
├── Scripts/              Code C# (xem bên dưới)
├── Settings/             URP, Volume profile
└── TextMesh Pro/         Tài nguyên mặc định của TextMesh Pro
```

### Scripts

| Thư mục | Nội dung |
|---|---|
| `Core/` | Vòng lặp ngày (`QuanLyNgayMot`), kinh tế, vay, điểm hành vi (`EconomyManager`), lưu/tải (`SaveSystem`), âm thanh, sinh khách theo ngày (`DayOneNpcBootstrap`), biển hiệu |
| `Item/` | Kệ hàng, ô đặt hàng, thùng hàng, mua/đặt kệ, nhãn giá |
| `Inventory/` | Tồn kho trên kệ dùng cho khách AI |
| `NPCMovement/` | AI khách hàng, ngoại hình ngẫu nhiên, người đi đường, animation |
| `SpawningSystem/`, `ShoppingSystem/` | Điểm sinh khách, danh sách mua sắm |
| `CheckOut/` | Hàng đợi và quầy thu ngân |
| `Player/` | Điều khiển góc nhìn thứ nhất, nhặt đồ, cửa tự động |
| `ProductSystem/`, `Data/` | `ProductData` và `ProductDatabase` |
| `UI/` | Menu, HUD, máy tính đặt hàng, thu ngân, bảng mục tiêu; `UI/Editor/` là công cụ dựng UI trong Editor |

## Thành viên

| Họ tên | MSV | Phụ trách |
|---|---|---|
| Đinh Ngọc Hải | B23DCPT106 | |
| Phạm Việt Hoàn | B23DCPT137 | |
| Nguyễn Đức Hoàng | B23DCPT138 | Hệ thống và dữ liệu: sản phẩm, tiền, đặt hàng, chu kỳ ngày, lưu/tải |
| Nguyễn Mạnh Tân | B23DCPT281 | |
