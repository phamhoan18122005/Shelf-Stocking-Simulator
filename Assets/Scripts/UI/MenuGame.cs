using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu chính, tạm dừng (Esc), cài đặt, phím điều khiển và ghi công (GDD 9.6).
/// Vẽ bằng IMGUI giống HUD hiện có của nhóm; ModalWindow chặn click xuống các nút bên dưới.
/// </summary>
public class MenuGame : MonoBehaviour
{
    private enum ManHinh { Dong, MenuChinh, TamDung, CaiDat, PhimDieuKhien, GhiCong, XacNhan }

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
    private GUIStyle kieuChu, kieuTieuDe, kieuNut;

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
        GUI.depth = -100;
        GUI.color = new Color(.02f, .05f, .08f, manHinh == ManHinh.MenuChinh ? .9f : .65f);
        GUI.DrawTexture(new Rect(0, 0, KieuGiaoDien.Rong, KieuGiaoDien.Cao), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float rong = 560f;
        float cao = manHinh == ManHinh.PhimDieuKhien || manHinh == ManHinh.GhiCong ? 580f : 500f;
        Rect khung = new Rect((KieuGiaoDien.Rong - rong) * .5f, (KieuGiaoDien.Cao - cao) * .5f, rong, cao);
        GUI.ModalWindow(7071, khung, VeCuaSo, GUIContent.none, KieuGiaoDien.Panel);
    }

    private void VeCuaSo(int id)
    {
        float x = 30f, w = 500f, y = 20f;
        switch (manHinh)
        {
            case ManHinh.MenuChinh:
                GUI.Label(new Rect(x, y, w, 50), "SHELF STOCKING SIMULATOR", kieuTieuDe);
                GUIStyle phu = new GUIStyle(KieuGiaoDien.ChuNho) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
                GUI.Label(new Rect(x, y + 46, w, 30), "Mở tiệm tạp hóa từ con số 0", phu);
                y += 100;
                SaveData du = SaveSystem.Doc();
                if (Nut(ref y, "CHƠI MỚI", KieuGiaoDien.NutChinh))
                {
                    if (du == null) BatDauMoi();
                    else HoiXacNhan("Chơi mới sẽ xóa bản lưu Ngày " + du.dayNumber + ". Tiếp tục?", BatDauMoi);
                }
                GUI.enabled = du != null;
                if (Nut(ref y, du != null ? "TIẾP TỤC (Ngày " + du.dayNumber + ")" : "TIẾP TỤC (chưa có bản lưu)"))
                {
                    Dong();
                    QuanLyNgayMot.Instance?.TaiGame();
                }
                GUI.enabled = true;
                if (Nut(ref y, "CÀI ĐẶT")) { manHinhTruocCaiDat = manHinh; manHinh = ManHinh.CaiDat; }
                if (Nut(ref y, "PHÍM ĐIỀU KHIỂN")) manHinh = ManHinh.PhimDieuKhien;
                if (Nut(ref y, "GHI CÔNG")) manHinh = ManHinh.GhiCong;
                if (Nut(ref y, "THOÁT", KieuGiaoDien.NutNguy)) Thoat();
                break;

            case ManHinh.TamDung:
                GUI.Label(new Rect(x, y, w, 50), "TẠM DỪNG", kieuTieuDe);
                y += 80;
                if (Nut(ref y, "TIẾP TỤC", KieuGiaoDien.NutChinh)) Dong();
                if (Nut(ref y, "CÀI ĐẶT")) { manHinhTruocCaiDat = manHinh; manHinh = ManHinh.CaiDat; }
                if (Nut(ref y, "PHÍM ĐIỀU KHIỂN")) manHinh = ManHinh.PhimDieuKhien;
                if (Nut(ref y, "VỀ MENU CHÍNH"))
                    HoiXacNhan(CanhBaoMatTienTrinh(), () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
                if (Nut(ref y, "THOÁT GAME", KieuGiaoDien.NutNguy)) HoiXacNhan(CanhBaoMatTienTrinh(), Thoat);
                break;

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

            case ManHinh.GhiCong:
                GUI.Label(new Rect(x, y, w, 50), "GHI CÔNG", kieuTieuDe);
                GUI.Label(new Rect(x, y + 60, w, 400),
                    "Nhóm 4 - Lập trình game cơ bản, PTIT\n" +
                    "Phạm Việt Hoàn: gameplay, điều khiển, xếp kệ\n" +
                    "Nguyễn Đức Hoàng: hệ thống, kinh tế, lưu/tải\n" +
                    "Đinh Ngọc Hải: AI khách hàng, thu ngân\n" +
                    "Nguyễn Mạnh Tân: level, UI, âm thanh\n\n" +
                    "Model cửa hàng: \"Super market for free\" - dasy444 (Sketchfab)\n" +
                    "Model khách hàng: Mixamo\n" +
                    "Âm thanh: tổng hợp bằng code\n" +
                    "Engine: Unity 6 (URP)", kieuChu);
                y = 500;
                if (Nut(ref y, "QUAY LẠI")) manHinh = ManHinh.MenuChinh;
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

    private bool daVaoGame;
    private ManHinh ManHinhGoc => daVaoGame ? ManHinh.TamDung : ManHinh.MenuChinh;

    private void BatDauMoi()
    {
        SaveSystem.Xoa();
        Dong();
    }

    private static string CanhBaoMatTienTrinh()
    {
        int ngay = QuanLyNgayMot.Instance != null ? QuanLyNgayMot.Instance.NgayHienTai : 1;
        return "Game chỉ tự lưu khi bắt đầu ngày mới. Tiến trình của Ngày " + ngay + " sẽ bị mất. Tiếp tục?";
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
        bool bam = GUI.Button(new Rect(30f, y, 500f, 48f), chu, kieu ?? kieuNut);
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
        kieuTieuDe.normal.textColor = KieuGiaoDien.MauVang;
        kieuNut = KieuGiaoDien.Nut;
    }
}
