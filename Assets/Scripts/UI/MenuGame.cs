using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu chính, tạm dừng (Esc), cài đặt, phím điều khiển và ghi công (GDD 9.6).
/// Vẽ bằng IMGUI giống HUD hiện có của nhóm; ModalWindow chặn click xuống các nút bên dưới.
/// </summary>
public class MenuGame : MonoBehaviour
{
    private enum ManHinh { Dong, MenuChinh, TamDung, CaiDat, PhimDieuKhien, XacNhan, DatTen, Credits, HuongDan }

    public static bool DangMo => instance != null && instance.manHinh != ManHinh.Dong;
    /// <summary>Đặt true trước khi nạp lại scene để vào thẳng ngày mới (nút "Chơi lại từ đầu").</summary>
    public static bool BoQuaMenuLanToi;

    private static MenuGame instance;
    private ManHinh manHinh = ManHinh.Dong;
    private ManHinh manHinhTruocCaiDat;
    private string cauHoiXacNhan;
    private System.Action khiDongY;
    private float timeScaleTruoc = 1f;
    private bool coUiKhacFrameTruoc;
    private FirstPersonController nguoiChoi;
    private GUIStyle kieuChu, kieuTieuDe, kieuNut, kieuONhap;
    private string tenNhap = "";
    private bool canFocusONhap;

    private bool CoUiKhacDangMo =>
        MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi ||
        (QuanLyNgayMot.Instance != null && QuanLyNgayMot.Instance.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.TongKet) ||
        (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.GameOver);

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        if (Camera.main != null) nguoiChoi = Camera.main.GetComponentInParent<FirstPersonController>();
        if (nguoiChoi != null) nguoiChoi.DoNhayChuot = PlayerPrefs.GetFloat("doNhayChuot", nguoiChoi.DoNhayChuot);

        if (BoQuaMenuLanToi) { BoQuaMenuLanToi = false; daVaoGame = true; }
        else Mo(ManHinh.MenuChinh);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        if (DangMo) Time.timeScale = timeScaleTruoc; // nạp lại scene khi đang tạm dừng
        instance = null;
        foreach (Texture2D t in texMenu) Destroy(t);
    }

    private void Update()
    {
        bool coUiKhac = CoUiKhacDangMo;
        bool nhanEsc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        // Esc vừa đóng máy tính/hóa đơn ở frame này thì không mở luôn menu tạm dừng
        if (nhanEsc && !coUiKhac && !coUiKhacFrameTruoc)
        {
            if (manHinh == ManHinh.Dong) Mo(ManHinh.TamDung);
            else if (manHinh == ManHinh.TamDung) Dong();
            else if (manHinh != ManHinh.MenuChinh) manHinh = manHinh == ManHinh.CaiDat ? manHinhTruocCaiDat : ManHinhGoc;
        }
        coUiKhacFrameTruoc = coUiKhac;
    }

    private void Mo(ManHinh moi)
    {
        if (manHinh == ManHinh.Dong)
        {
            timeScaleTruoc = Time.timeScale;
            Time.timeScale = 0f;
            if (nguoiChoi != null) nguoiChoi.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        manHinh = moi;
    }

    private void Dong()
    {
        daVaoGame = true;
        manHinh = ManHinh.Dong;
        Time.timeScale = timeScaleTruoc;
        if (nguoiChoi != null) nguoiChoi.SetInputEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void HoiXacNhan(string cauHoi, System.Action dongY)
    {
        cauHoiXacNhan = cauHoi;
        khiDongY = dongY;
        manHinh = ManHinh.XacNhan;
    }

    private void OnGUI()
    {
        if (manHinh == ManHinh.Dong) return;
        KieuGiaoDien.BatDauVe();
        TaoKieu();
        TaoKieuMenu();
        GUI.depth = -100;
        if (manHinh != manHinhDangVe) { manHinhDangVe = manHinh; moLuc = Time.unscaledTime; } // chạy lại hiệu ứng xuất hiện
        VeNenMenu();

        if (manHinh == ManHinh.MenuChinh || manHinh == ManHinh.TamDung)
        {
            GUI.ModalWindow(7071, new Rect(0f, 0f, KieuGiaoDien.Rong, KieuGiaoDien.Cao), VeMenuNut, GUIContent.none, GUIStyle.none);
            return;
        }

        float rong = 560f;
        float cao = manHinh == ManHinh.HuongDan ? 640f : manHinh == ManHinh.PhimDieuKhien ? 580f : manHinh == ManHinh.DatTen ? 420f : 500f;
        Rect khung = new Rect(XKhung(rong), YKhung, rong, cao);
        GUI.ModalWindow(7071, khung, VeCuaSo, GUIContent.none, kieuKhungMenu);
    }

    // ---------------- Màn hình khởi động ----------------

    // Cùng bảng màu với HUD (KieuGiaoDien): nền xám than, nhấn cam hổ phách
    private static readonly Color MauNenToi = new Color32(18, 20, 24, 255);
    private static readonly Color MauVienXanh = KieuGiaoDien.MauNhan;
    private static readonly Color MauVangMenu = KieuGiaoDien.MauNhan;

    private Texture2D anhNen;
    private bool daTimAnhNen;
    private Texture2D texTamGiac;
    private readonly System.Collections.Generic.List<Texture2D> texMenu = new System.Collections.Generic.List<Texture2D>();
    private GUIStyle kieuTenGame, kieuTenGameBong, kieuKhungMenu, kieuThanh, kieuNenTrang, kieuVienTrang, kieuQuang;
    private Texture2D texVienToi, texMoTrai;
    private GUIStyle kieuTenTrai, kieuTenTraiBong, kieuTenTraiCam;
    private ManHinh manHinhDangVe = ManHinh.Dong;
    private float moLuc;

    // 0 -> 1 trong "thoiGian" giây sau khi màn hình mở (trễ "tre" giây), dạng chậm dần (ease-out)
    private float Hien(float tre, float thoiGian = .45f)
    {
        float t = Mathf.Clamp01((Time.unscaledTime - moLuc - tre) / thoiGian);
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }
    private GUIStyle kieuNutVang, kieuNutXanh, kieuNutDo, kieuNutTat, kieuNutVangNho, kieuNutXanhNho, kieuNutDoNho;

    // Màn khởi động: tên game + menu dồn sang trái để lộ cửa hàng bên phải ảnh nền; tạm dừng vẫn căn giữa
    private bool BenTrai => !daVaoGame;
    private const float XTrai = 110f;
    private float YKhung => BenTrai ? 372f : 300f; // khung menu nằm dưới tiêu đề lớn
    private float XKhung(float rong) => BenTrai ? XTrai : (KieuGiaoDien.Rong - rong) * .5f;

    // Khởi động: ảnh nền + tên game; tạm dừng: phủ tối lên cảnh đang chơi + chữ TẠM DỪNG
    private void VeNenMenu()
    {
        float W = KieuGiaoDien.Rong, H = KieuGiaoDien.Cao;
        Rect man = new Rect(0f, 0f, W, H);
        if (!daVaoGame)
        {
            if (!daTimAnhNen) { daTimAnhNen = true; anhNen = Resources.Load<Texture2D>("UI/MenuNen"); }
            if (anhNen != null)
            {
                // ảnh nền phóng to và trôi rất chậm cho màn hình có chuyển động (dùng unscaledTime vì menu dừng timeScale)
                float t = Time.unscaledTime;
                float tiLe = 1.08f + .03f * Mathf.Sin(t * .07f);
                Vector2 lech = new Vector2(Mathf.Sin(t * .05f) * 24f, Mathf.Cos(t * .04f) * 12f);
                GUI.DrawTexture(new Rect((W - W * tiLe) * .5f + lech.x, (H - H * tiLe) * .5f + lech.y, W * tiLe, H * tiLe), anhNen, ScaleMode.ScaleAndCrop);
            }
        }
        GUI.color = new Color(MauNenToi.r, MauNenToi.g, MauNenToi.b, daVaoGame ? .7f : anhNen != null ? .3f : .82f);
        GUI.DrawTexture(man, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(man, texVienToi); // tối dần ra mép để mắt dồn vào giữa
        if (BenTrai) GUI.DrawTexture(man, texMoTrai); // tối phía trái cho chữ và nút dễ đọc, cửa hàng bên phải vẫn sáng

        float hien = Hien(0f, .6f);
        GUI.color = new Color(1f, 1f, 1f, hien);
        Rect ten;
        if (BenTrai) // hai dòng vẽ riêng để khoảng cách dòng sát hơn mặc định của font
        {
            float xChu = XTrai - (1f - hien) * 60f;
            VeChuVien(new Rect(xChu, 66f, W - XTrai, 120f), "SHELF STOCKING", "SHELF STOCKING", kieuTenTrai, kieuTenTraiBong);
            ten = new Rect(xChu, 172f, W - XTrai, 120f);
            VeChuVien(ten, "SIMULATOR", "SIMULATOR", kieuTenTraiCam, kieuTenTraiBong); // màu trong style, không dùng thẻ <color> vì thẻ bỏ qua độ mờ GUI.color
        }
        else
        {
            ten = new Rect(0f, 88f - (1f - hien) * 40f, W, 130f);
            string chu = daVaoGame ? "TẠM DỪNG" : "SHELF STOCKING SIMULATOR";
            VeChuVien(ten, chu, daVaoGame ? chu : "SHELF STOCKING <color=#FFB22E>SIMULATOR</color>", kieuTenGame, kieuTenGameBong);
        }
        float dai = 380f * Hien(.25f, .5f);
        GUI.color = new Color(MauVangMenu.r, MauVangMenu.g, MauVangMenu.b, hien);
        GUI.Box(new Rect(BenTrai ? XTrai + 4f : (W - dai) * .5f, ten.yMax + 8f, dai, 8f), GUIContent.none, kieuThanh);
        GUI.color = Color.white;
        if (BenTrai)
        {
            GUIStyle phuDe = new GUIStyle(kieuChu) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            phuDe.normal.textColor = new Color(1f, 1f, 1f, .85f * hien);
            GUI.Label(new Rect(XTrai + 4f, ten.yMax + 20f, 600f, 32f), "A project for BGP", phuDe);
        }
    }

    // Chữ có bóng đổ + viền 4 px (vẽ chữ tối lệch 8 hướng), rồi chữ màu lên trên
    private static void VeChuVien(Rect r, string chuTron, string chuMau, GUIStyle kieu, GUIStyle kieuBong)
    {
        GUI.Label(new Rect(r.x, r.y + 9f, r.width, r.height), chuTron, kieuBong);
        for (int i = 0; i < 8; i++)
        {
            float goc = i * Mathf.PI * .25f;
            GUI.Label(new Rect(r.x + Mathf.Cos(goc) * 4f, r.y + Mathf.Sin(goc) * 4f, r.width, r.height), chuTron, kieuBong);
        }
        GUI.Label(r, chuMau, kieu);
    }

    private void VeMenuNut(int id)
    {
        const float rongKhung = 600f, rongNut = 520f, caoNut = 66f, khoang = 14f, dem = 36f;
        int soNut = manHinh == ManHinh.TamDung ? 6 : 7;
        float hienKhung = Hien(.1f);
        Rect khung = new Rect(XKhung(rongKhung), YKhung + (1f - hienKhung) * 30f, rongKhung, dem * 2f + soNut * caoNut + (soNut - 1) * khoang);
        GUI.color = new Color(MauVienXanh.r, MauVienXanh.g, MauVienXanh.b, .45f * hienKhung);
        GUI.Box(new Rect(khung.x - 22f, khung.y - 22f, khung.width + 44f, khung.height + 44f), GUIContent.none, kieuQuang); // quầng sáng quanh khung
        GUI.color = new Color(1f, 1f, 1f, hienKhung);
        GUI.Box(khung, GUIContent.none, kieuKhungMenu);
        GUI.color = Color.white;
        float x = khung.x + (rongKhung - rongNut) * .5f, y = khung.y + dem;
        int thuTu = 0;
        Rect Dong_()
        {
            float h = Hien(.2f + thuTu++ * .07f); // các nút trượt lên lần lượt
            Rect r = new Rect(x, y + (1f - h) * 40f, rongNut, caoNut);
            y += caoNut + khoang;
            GUI.color = new Color(1f, 1f, 1f, h);
            return r;
        }

        if (manHinh == ManHinh.TamDung)
        {
            if (NutMenu(Dong_(), "TIẾP TỤC", kieuNutVang, true)) Dong();
            if (NutMenu(Dong_(), "CÀI ĐẶT", kieuNutXanh, false)) { manHinhTruocCaiDat = manHinh; manHinh = ManHinh.CaiDat; }
            if (NutMenu(Dong_(), "HƯỚNG DẪN & LUẬT CHƠI", kieuNutXanh, false)) MoHuongDan();
            if (NutMenu(Dong_(), "PHÍM ĐIỀU KHIỂN", kieuNutXanh, false)) manHinh = ManHinh.PhimDieuKhien;
            if (NutMenu(Dong_(), "VỀ MENU CHÍNH", kieuNutXanh, false))
                HoiXacNhan(CanhBaoLuu(), () => { QuanLyNgayMot.Instance?.LuuKhiThoat(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
            if (NutMenu(Dong_(), "THOÁT GAME", kieuNutDo, false))
                HoiXacNhan(CanhBaoLuu(), () => { QuanLyNgayMot.Instance?.LuuKhiThoat(); Thoat(); });
            GUI.color = Color.white;
            return;
        }

        SaveData du = SaveSystem.Doc();
        if (NutMenu(Dong_(), "CHƠI MỚI", kieuNutVang, true))
        {
            if (du == null) MoDatTen();
            else HoiXacNhan("Chơi mới sẽ xóa bản lưu Ngày " + du.dayNumber + ". Tiếp tục?", MoDatTen);
        }
        Rect oTiepTuc = Dong_();
        if (du != null)
        {
            if (NutMenu(oTiepTuc, "TIẾP TỤC  •  NGÀY " + du.dayNumber, kieuNutXanh, true))
            {
                Dong();
                QuanLyNgayMot.Instance?.TaiGame();
            }
        }
        else
        {
            VeDayNut(oTiepTuc, kieuNutTat);
            GUI.Box(oTiepTuc, "TIẾP TỤC", kieuNutTat); // chưa có bản lưu
            VeTamGiac(oTiepTuc, "TIẾP TỤC", kieuNutTat);
        }
        if (NutMenu(Dong_(), "CÀI ĐẶT", kieuNutXanh, false)) { manHinhTruocCaiDat = manHinh; manHinh = ManHinh.CaiDat; }
        if (NutMenu(Dong_(), "HƯỚNG DẪN & LUẬT CHƠI", kieuNutXanh, false)) MoHuongDan();
        if (NutMenu(Dong_(), "PHÍM ĐIỀU KHIỂN", kieuNutXanh, false)) manHinh = ManHinh.PhimDieuKhien;
        if (NutMenu(Dong_(), "CREDITS", kieuNutXanh, false)) manHinh = ManHinh.Credits;
        if (NutMenu(Dong_(), "THOÁT", kieuNutDo, false)) Thoat();
        GUI.color = Color.white;
    }

    private bool NutMenu(Rect r, string chu, GUIStyle kieu, bool coIcon)
    {
        bool tro = r.Contains(Event.current.mousePosition);
        if (tro) r = new Rect(r.x - 8f, r.y - 3f, r.width + 16f, r.height + 6f); // rê chuột: nút nở ra
        VeDayNut(r, kieu);
        if (tro)
        {
            Color cu = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, cu.a);
            GUI.Box(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), GUIContent.none, kieuVienTrang);
            GUI.color = cu;
        }
        bool bam = GUI.Button(r, chu, kieu);
        if (coIcon) VeTamGiac(r, chu, kieu);
        if (bam) AmThanhGame.Phat(LoaiAmThanh.ClickTien);
        return bam;
    }

    // Gờ tối 6 px dưới nút tạo cảm giác nút nổi mà không cần gradient
    private void VeDayNut(Rect r, GUIStyle kieu)
    {
        Color cu = GUI.color;
        Color nen = kieu.normal.background.GetPixel(32, 32);
        GUI.color = new Color(nen.r * .62f, nen.g * .62f, nen.b * .62f, cu.a);
        GUI.Box(new Rect(r.x, r.y + 6f, r.width, r.height), GUIContent.none, kieuNenTrang);
        GUI.color = cu;
    }

    // Biểu tượng ▶ vẽ bằng texture (font Baloo không có ký tự này), đặt ngay trước chữ
    private void VeTamGiac(Rect nut, string chu, GUIStyle kieu)
    {
        float rongChu = kieu.CalcSize(new GUIContent(chu)).x;
        Rect icon = new Rect(nut.center.x - rongChu * .5f - 44f, nut.center.y - 13f, 26f, 26f);
        Color cu = GUI.color;
        GUI.color = new Color(kieu.normal.textColor.r, kieu.normal.textColor.g, kieu.normal.textColor.b, cu.a);
        GUI.DrawTexture(icon, texTamGiac);
        GUI.color = cu;
    }

    private void TaoKieuMenu()
    {
        if (kieuNutVang != null && kieuTenTraiCam != null) return;
        Font f = KieuGiaoDien.Font;
        kieuTenGame = new GUIStyle { font = f, fontSize = 100, alignment = TextAnchor.MiddleCenter, wordWrap = false, richText = true, normal = { textColor = Color.white } };
        kieuTenGameBong = new GUIStyle(kieuTenGame) { richText = false, normal = { textColor = new Color32(10, 11, 14, 255) } };
        kieuNenTrang = new GUIStyle { normal = { background = TexBoGoc(Color.white, Color.white, 16f, 0f) }, border = new RectOffset(18, 18, 18, 18) };
        kieuVienTrang = new GUIStyle { normal = { background = TexBoGoc(Color.clear, Color.white, 18f, 3f) }, border = new RectOffset(20, 20, 20, 20) };
        kieuQuang = new GUIStyle { normal = { background = TexQuang() }, border = new RectOffset(30, 30, 30, 30) };
        texVienToi = TexVienToi();
        texMoTrai = TexMoTrai();
        kieuTenTrai = new GUIStyle(kieuTenGame) { alignment = TextAnchor.MiddleLeft, fontSize = 104 };
        kieuTenTraiBong = new GUIStyle(kieuTenGameBong) { alignment = TextAnchor.MiddleLeft, fontSize = 104 };
        kieuTenTraiCam = new GUIStyle(kieuTenTrai) { normal = { textColor = KieuGiaoDien.MauNhan } };
        kieuKhungMenu = new GUIStyle
        {
            normal = { background = TexBoGoc(new Color32(24, 27, 32, 240), MauVienXanh, 22f, 3f), textColor = Color.white },
            border = new RectOffset(26, 26, 26, 26), padding = new RectOffset(20, 20, 16, 16)
        };
        kieuThanh = new GUIStyle { normal = { background = TexBoGoc(Color.white, Color.white, 4f, 0f, 16) }, border = new RectOffset(4, 4, 4, 4) };
        kieuNutVang = TaoNutMenu(f, MauVangMenu, new Color32(28, 22, 12, 255));
        kieuNutXanh = TaoNutMenu(f, new Color32(38, 92, 120, 255), KieuGiaoDien.MauChu);
        kieuNutDo = TaoNutMenu(f, new Color32(176, 64, 64, 255), KieuGiaoDien.MauChu);
        kieuNutTat = TaoNutMenu(f, new Color32(44, 48, 56, 255), new Color32(120, 128, 140, 255));
        kieuNutTat.hover = kieuNutTat.active = kieuNutTat.normal;
        kieuNutVangNho = new GUIStyle(kieuNutVang) { fontSize = 22 };
        kieuNutXanhNho = new GUIStyle(kieuNutXanh) { fontSize = 22 };
        kieuNutDoNho = new GUIStyle(kieuNutDo) { fontSize = 22 };
        texTamGiac = TaoTamGiac();
        texMenu.Add(texTamGiac);
    }

    private GUIStyle TaoNutMenu(Font f, Color nen, Color chu)
    {
        return new GUIStyle
        {
            font = f, fontSize = 30, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(18, 18, 18, 18), padding = new RectOffset(12, 12, 4, 4),
            normal = { background = TexBoGoc(nen, nen, 16f, 0f), textColor = chu },
            hover = { background = TexBoGoc(Color.Lerp(nen, Color.white, .15f), Color.Lerp(nen, Color.white, .15f), 16f, 0f), textColor = chu },
            active = { background = TexBoGoc(Color.Lerp(nen, Color.black, .18f), Color.Lerp(nen, Color.black, .18f), 16f, 0f), textColor = chu }
        };
    }

    // Texture bo góc có viền (9-slice qua border): bán kính và độ dày viền tính bằng pixel
    private Texture2D TexBoGoc(Color nen, Color vien, float banKinh, float dayVien, int n = 64)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(banKinh - x - .5f, x + .5f - (n - banKinh)));
                float dy = Mathf.Max(0f, Mathf.Max(banKinh - y - .5f, y + .5f - (n - banKinh)));
                float kc = Mathf.Sqrt(dx * dx + dy * dy);
                float ngoai = Mathf.Clamp01(banKinh - kc + .5f);
                float canh = Mathf.Min(Mathf.Min(x + .5f, n - x - .5f), Mathf.Min(y + .5f, n - y - .5f));
                float trong = Mathf.Min(Mathf.Clamp01(banKinh - dayVien - kc + .5f), Mathf.Clamp01(canh - dayVien));
                Color c = Color.Lerp(vien, nen, trong);
                c.a *= ngoai;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        texMenu.Add(tex);
        return tex;
    }

    // Quầng sáng mềm: đặc ở giữa, mờ dần trong dải 24 px ở mép (9-slice)
    private Texture2D TexQuang()
    {
        const int n = 64; const float dai = 24f;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(dai - x - .5f, x + .5f - (n - dai)));
                float dy = Mathf.Max(0f, Mathf.Max(dai - y - .5f, y + .5f - (n - dai)));
                float a = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / dai);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        texMenu.Add(tex);
        return tex;
    }

    // Dải tối nằm ngang: đậm ở mép trái, trong suốt từ ~60% chiều rộng
    private Texture2D TexMoTrai()
    {
        const int n = 256;
        var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < n; x++)
        {
            float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .6f, (x + .5f) / n));
            tex.SetPixel(x, 0, new Color(MauNenToi.r, MauNenToi.g, MauNenToi.b, a * .78f));
        }
        tex.Apply();
        texMenu.Add(tex);
        return tex;
    }

    // Viền tối hình elip phủ toàn màn hình
    private Texture2D TexVienToi()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1.45f, Mathf.Sqrt(dx * dx + dy * dy)));
                tex.SetPixel(x, y, new Color(MauNenToi.r * .5f, MauNenToi.g * .5f, MauNenToi.b * .5f, a * .85f));
            }
        tex.Apply();
        texMenu.Add(tex);
        return tex;
    }

    private static Texture2D TaoTamGiac()
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        Vector2 a = new Vector2(7f, 3f), b = new Vector2(7f, 29f), c = new Vector2(29f, 16f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2(x + .5f, y + .5f);
                float d = Mathf.Min(KhoangCachCanh(p, a, b, c), Mathf.Min(KhoangCachCanh(p, b, c, a), KhoangCachCanh(p, c, a, b)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(d + .5f)));
            }
        tex.Apply();
        return tex;
    }

    // Khoảng cách có dấu từ p tới cạnh uv, dương nếu p cùng phía với đỉnh w
    private static float KhoangCachCanh(Vector2 p, Vector2 u, Vector2 v, Vector2 w)
    {
        Vector2 phapTuyen = new Vector2(v.y - u.y, u.x - v.x).normalized;
        float d = Vector2.Dot(p - u, phapTuyen);
        return Vector2.Dot(w - u, phapTuyen) < 0f ? -d : d;
    }

    private void VeCuaSo(int id)
    {
        float x = 30f, w = 500f, y = 20f;
        switch (manHinh)
        {
            case ManHinh.CaiDat:
                GUI.Label(new Rect(x, y, w, 50), "CÀI ĐẶT", kieuTieuDe);
                y += 80;
                AmThanhGame.AmLuongNhac = ThanhTruot(ref y, "Nhạc nền", AmThanhGame.AmLuongNhac, 0f, 1f);
                AmThanhGame.AmLuongSfx = ThanhTruot(ref y, "Hiệu ứng âm thanh", AmThanhGame.AmLuongSfx, 0f, 1f);
                if (nguoiChoi != null)
                {
                    float moi = ThanhTruot(ref y, "Độ nhạy chuột", nguoiChoi.DoNhayChuot, .02f, .4f);
                    if (!Mathf.Approximately(moi, nguoiChoi.DoNhayChuot))
                    {
                        nguoiChoi.DoNhayChuot = moi;
                        PlayerPrefs.SetFloat("doNhayChuot", moi);
                    }
                }
                if (Nut(ref y, "Toàn màn hình: " + (Screen.fullScreen ? "BẬT" : "TẮT"))) Screen.fullScreen = !Screen.fullScreen;
                y += 10;
                if (Nut(ref y, "QUAY LẠI")) { PlayerPrefs.Save(); manHinh = manHinhTruocCaiDat; }
                break;

            case ManHinh.PhimDieuKhien:
                GUI.Label(new Rect(x, y, w, 50), "PHÍM ĐIỀU KHIỂN", kieuTieuDe);
                GUI.Label(new Rect(x, y + 60, w, 400),
                    "W A S D   Di chuyển      Shift   Chạy\n" +
                    "Chuột      Nhìn quanh\n" +
                    "F   (nhìn máy tính)   Mở máy đặt hàng\n" +
                    "E   Nhặt / thả thùng hàng\n" +
                    "F   Mở nắp thùng, xếp từng món lên kệ\n" +
                    "Giữ chuột trái   Xếp nhanh liên tục\n" +
                    "P   Chỉnh giá (↑/↓ mỗi 1.000 đ, Enter lưu)\n" +
                    "O   Mở cửa hàng\n" +
                    "Q   Thanh toán cho khách ở quầy\n" +
                    "Enter / Esc   Xác nhận / đóng hóa đơn\n" +
                    "Esc   Tạm dừng", kieuChu);
                y = 500;
                if (Nut(ref y, "QUAY LẠI")) manHinh = ManHinhGoc;
                break;

            case ManHinh.DatTen:
                GUI.Label(new Rect(x, y, w, 50), "ĐẶT TÊN CỬA HÀNG", kieuTieuDe);
                GUI.Label(new Rect(x, y + 56, w, 60), "Tên sẽ hiện trên biển hiệu trước cửa hàng.", kieuChu);
                bool nhanEnter = Event.current.type == EventType.KeyDown &&
                    (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
                GUI.SetNextControlName("oTenCuaHang");
                tenNhap = GUI.TextField(new Rect(x, y + 120, w, 66), tenNhap, QuanLyNgayMot.DoDaiTenToiDa, kieuONhap);
                if (canFocusONhap) { canFocusONhap = false; GUI.FocusWindow(7071); GUI.FocusControl("oTenCuaHang"); }
                GUI.Label(new Rect(x, y + 192, w, 30), "Để trống: \"" + QuanLyNgayMot.TenMacDinh + "\"", kieuChu);
                GUI.Label(new Rect(x, y + 192, w, 30), tenNhap.Length + "/" + QuanLyNgayMot.DoDaiTenToiDa,
                    new GUIStyle(kieuChu) { alignment = TextAnchor.UpperRight });
                y += 250;
                if (Nut(ref y, "BẮT ĐẦU", KieuGiaoDien.NutChinh) || nhanEnter) BatDauMoi();
                if (Nut(ref y, "QUAY LẠI")) manHinh = ManHinhGoc;
                break;

            case ManHinh.Credits:
                GUI.Label(new Rect(x, y, w, 50), "CREDITS", kieuTieuDe);
                y += 80;
                foreach (string[] tv in ThanhVien)
                {
                    GUI.Label(new Rect(x, y, w, 34), tv[0], kieuChu);
                    GUI.Label(new Rect(x, y, w, 34), tv[1], new GUIStyle(kieuChu) { alignment = TextAnchor.UpperRight, normal = { textColor = KieuGiaoDien.MauChuPhu } });
                    y += 44;
                }
                y = 410;
                if (Nut(ref y, "QUAY LẠI")) manHinh = ManHinhGoc;
                break;

            case ManHinh.HuongDan:
                GUI.Label(new Rect(x, y, w, 50), "HƯỚNG DẪN & LUẬT CHƠI", kieuTieuDe);
                GUIStyle kieuHD = new GUIStyle(kieuChu) { richText = true, wordWrap = true, fontSize = 17 };
                float caoNoiDung = kieuHD.CalcHeight(new GUIContent(NoiDungHuongDan()), w - 20f);
                cuonHuongDan = GUI.BeginScrollView(new Rect(x, y + 60, w, 470), cuonHuongDan, new Rect(0, 0, w - 20f, caoNoiDung));
                GUI.Label(new Rect(0, 0, w - 20f, caoNoiDung), NoiDungHuongDan(), kieuHD);
                GUI.EndScrollView();
                y = 560;
                if (Nut(ref y, "QUAY LẠI")) manHinh = ManHinhGoc;
                break;

            case ManHinh.XacNhan:
                GUI.Label(new Rect(x, y, w, 50), "XÁC NHẬN", kieuTieuDe);
                GUI.Label(new Rect(x, y + 60, w, 120), cauHoiXacNhan, kieuChu);
                y += 200;
                if (Nut(ref y, "ĐỒNG Ý", KieuGiaoDien.NutChinh)) khiDongY?.Invoke();
                if (Nut(ref y, "HỦY")) manHinh = ManHinhGoc;
                break;
        }
    }

    // Tên thành viên và mã sinh viên hiện trên màn hình Credits
    private static readonly string[][] ThanhVien =
    {
        new[] { "Đinh Ngọc Hải", "B23DCPT106" },
        new[] { "Phạm Việt Hoàn", "B23DCPT137" },
        new[] { "Nguyễn Đức Hoàng", "B23DCPT138" },
        new[] { "Nguyễn Mạnh Tân", "B23DCPT281" },
    };

    private Vector2 cuonHuongDan;
    private void MoHuongDan() { cuonHuongDan = Vector2.zero; manHinh = ManHinh.HuongDan; }

    // Số liệu lấy thẳng từ EconomyManager để hướng dẫn luôn khớp luật đang chạy
    private static string NoiDungHuongDan()
    {
        string T(long v) => EconomyManager.Tien(v);
        string H(string s) => "<b><color=#FFB22E>" + s + "</color></b>";
        string D(float v) => v.ToString("0.#").Replace('.', ','); // 1,5 điểm (kiểu Việt)
        return
            H("MỤC TIÊU") + "\n" +
            "Đưa cửa hàng lên Cấp 3, trả hết nợ vay và có từ " + T(EconomyManager.TienThang) + " tiền mặt lúc chốt ngày để thắng.\n\n" +
            H("MỘT NGÀY LÀM VIỆC") + "\n" +
            "1. Đặt hàng ở máy tính (nhìn máy, nhấn F). Thùng hàng được giao trước cửa.\n" +
            "2. Bê thùng (E), mở nắp và xếp từng món lên kệ (F, giữ chuột trái để xếp nhanh).\n" +
            "3. Chỉnh giá bán bằng P, rồi nhấn O để mở cửa.\n" +
            "4. Khách lấy hàng rồi xếp hàng ở quầy: đứng gần quầy nhấn Q để thanh toán.\n" +
            "5. 20:00 đóng cửa, bảng tổng kết trừ tiền thuê và điện, nước, lương.\n\n" +
            H("CẤP CỬA HÀNG") + "\n" +
            "Doanh thu tích lũy " + T(EconomyManager.MocCap2) + " lên Cấp 2, " + T(EconomyManager.MocCap3) + " lên Cấp 3: mở khóa hàng mới, khách đông hơn.\n" +
            "Chi phí mỗi tối (từ ngày 2): Cấp 1 " + T(EconomyManager.TienThue(1, 2) + EconomyManager.ChiPhiVanHanh(1, 2)) +
            ", Cấp 2 " + T(EconomyManager.TienThue(2, 2) + EconomyManager.ChiPhiVanHanh(2, 2)) +
            ", Cấp 3 " + T(EconomyManager.TienThue(3, 2) + EconomyManager.ChiPhiVanHanh(3, 2)) + ".\n\n" +
            H("GIÁ BÁN VÀ KHÁCH HÀNG") + "\n" +
            "• Giá đến 120% giá đề xuất: khách vui vẻ mua.\n" +
            "• 120–150%: khách phân vân, một nửa bỏ lại món đó.\n" +
            "• Trên 150%: khách tức giận bỏ về.\n" +
            "Mỗi khách chỉ chờ ở quầy 45 giây.\n\n" +
            H("ĐIỂM HÀNH VI") + "\n" +
            "Bắt đầu với " + D(EconomyManager.DiemHanhViToiDa) + " điểm. Bị trừ khi:\n" +
            "• Khách chờ thanh toán quá lâu và bỏ về: -" + D(EconomyManager.TruChoQuaLau) + " điểm.\n" +
            "• Khách chê đắt (120–150%) nhưng vẫn mua: -" + D(EconomyManager.TruBanDat) + " điểm.\n" +
            "• Khách vào mà kệ hết hàng, không mua được gì: -" + D(EconomyManager.TruKeTrong) + " điểm.\n" +
            "Mỗi ngày bị trừ tối đa " + D(EconomyManager.TranTruDiemMoiNgay) + " điểm, qua đêm hồi +" + D(EconomyManager.HoiDiemMoiDem) + " điểm. " +
            "Mua thêm ở máy tính, tab Ngân hàng: " + T(EconomyManager.GiaMotDiemHanhVi(1)) + " / " + T(EconomyManager.GiaMotDiemHanhVi(2)) + " / " + T(EconomyManager.GiaMotDiemHanhVi(3)) + " mỗi điểm theo cấp.\n\n" +
            H("VAY NGÂN HÀNG") + "\n" +
            "Máy tính, tab Ngân hàng: vay theo hạn mức của cấp, lãi " + (int)(EconomyManager.LaiSuat * 100) + "%, tự trả góp " + EconomyManager.SoKyTraGop + " tối liền. Trả hết mới vay tiếp được.\n\n" +
            H("KHI NÀO THUA") + "\n" +
            "• Số dư âm hai tối liền (được một ngày ân hạn).\n" +
            "• Hết hàng, hết tiền và không vay được nữa.\n" +
            "• Điểm hành vi về 0: bị thu hồi giấy phép kinh doanh.";
    }

    private bool daVaoGame;
    private ManHinh ManHinhGoc => daVaoGame ? ManHinh.TamDung : ManHinh.MenuChinh;

    private void MoDatTen()
    {
        tenNhap = "";
        canFocusONhap = true;
        manHinh = ManHinh.DatTen;
    }

    private void BatDauMoi()
    {
        SaveSystem.Xoa();
        QuanLyNgayMot.DatTenCuaHang(tenNhap);
        Dong();
    }

    // Nói rõ phần nào được lưu, khớp với QuanLyNgayMot.LuuKhiThoat
    private static string CanhBaoLuu()
    {
        QuanLyNgayMot ql = QuanLyNgayMot.Instance;
        if (ql == null) return "Tiếp tục?";
        if (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.GameOver)
            return "Bạn đã thua, bản lưu sẽ bị xóa. Tiếp tục?";
        int ngay = ql.NgayHienTai;
        switch (ql.TrangThaiHienTai)
        {
            case QuanLyNgayMot.TrangThaiNgay.ChuanBi:
                return "Game sẽ lưu Ngày " + ngay + " (tiền, kệ, hàng trên kệ, thùng hàng). Tiếp tục?";
            case QuanLyNgayMot.TrangThaiNgay.TongKet:
                return "Ngày " + ngay + " đã chốt sổ. Game sẽ lưu và lần sau chơi tiếp từ Ngày " + (ngay + 1) + ". Tiếp tục?";
            default:
                return "Cửa hàng đang mở. Lần sau sẽ chơi lại Ngày " + ngay + " từ lúc mở cửa, phần bán hàng từ lúc đó sẽ mất. Tiếp tục?";
        }
    }

    private static void Thoat()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool Nut(ref float y, string chu, GUIStyle kieu = null)
    {
        // nút trong các khung con cùng kiểu với menu chính, chữ nhỏ hơn
        kieu = kieu == KieuGiaoDien.NutChinh ? kieuNutVangNho : kieu == KieuGiaoDien.NutNguy ? kieuNutDoNho : kieuNutXanhNho;
        bool bam = GUI.Button(new Rect(30f, y, 500f, 48f), chu, kieu);
        y += 54f;
        if (bam) AmThanhGame.Phat(LoaiAmThanh.ClickTien);
        return bam;
    }

    private float ThanhTruot(ref float y, string nhan, float giaTri, float min, float max)
    {
        GUI.Label(new Rect(30f, y, 220f, 30f), nhan, kieuChu);
        float moi = GUI.HorizontalSlider(new Rect(250f, y + 10f, 220f, 20f), giaTri, min, max);
        GUI.Label(new Rect(478f, y, 60f, 30f), Mathf.RoundToInt((moi - min) / (max - min) * 100f) + "%", kieuChu);
        y += 50f;
        return moi;
    }

    private void TaoKieu()
    {
        if (kieuChu != null && kieuNut == KieuGiaoDien.Nut) return; // style chung tạo lại sau khi đổi scene
        kieuChu = new GUIStyle(KieuGiaoDien.Chu) { alignment = TextAnchor.UpperLeft };
        kieuTieuDe = new GUIStyle(KieuGiaoDien.TieuDe) { fontSize = 30, wordWrap = false };
        kieuONhap = new GUIStyle(GUI.skin.textField)
        {
            font = KieuGiaoDien.Font, fontSize = 30, alignment = TextAnchor.MiddleLeft,
            border = new RectOffset(14, 14, 14, 14), padding = new RectOffset(20, 20, 6, 6)
        };
        Texture2D nenO = TexBoGoc(new Color32(12, 13, 16, 255), new Color32(90, 96, 108, 255), 12f, 2f);
        Texture2D nenOChon = TexBoGoc(new Color32(12, 13, 16, 255), KieuGiaoDien.MauNhan, 12f, 2f);
        kieuONhap.normal.background = kieuONhap.hover.background = nenO;
        kieuONhap.focused.background = kieuONhap.onFocused.background = nenOChon;
        kieuONhap.normal.textColor = kieuONhap.hover.textColor = kieuONhap.focused.textColor = KieuGiaoDien.MauChu;
        kieuTieuDe.normal.textColor = KieuGiaoDien.MauVang;
        kieuNut = KieuGiaoDien.Nut;
    }
}
