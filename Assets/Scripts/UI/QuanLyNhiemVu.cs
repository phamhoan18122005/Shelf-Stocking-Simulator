using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class QuanLyNhiemVu : MonoBehaviour
{
    private enum LoaiMucTieu { DatHang, XepHang, DinhGia, PhucVuKhach, DoanhThu, GioiHanBoVe }

    [System.Serializable]
    private sealed class MucTieu
    {
        public LoaiMucTieu loai;
        public string ten;
        public string huongDan;
        public int chiTieu;
        public int tienDo;
        public long chiTieuTien;
        public long tienDoTien;
        public long tienThuong;
        public bool daChot;
        // GioiHanBoVe: tienDo = số khách bỏ về, chỉ đạt khi chốt ngày mà không vượt chỉ tiêu (GDD 5.4)
        public bool hoanThanh => loai == LoaiMucTieu.DoanhThu ? tienDoTien >= chiTieuTien
            : loai == LoaiMucTieu.GioiHanBoVe ? daChot && tienDo <= chiTieu
            : tienDo >= chiTieu;
    }

    public static QuanLyNhiemVu Instance { get; private set; }

    [Header("Thưởng mục tiêu (có thể chỉnh sau playtest)")]
    [SerializeField, Min(0)] private long thuongMoiMucTieuNgayMot = 25000;
    [SerializeField, Range(0f, 1f)] private float tiLeThuongTheoTienThue = 0.2f; // mỗi mục tiêu = 20% tiền thuê; làm đủ 3 bù được 60% tiền thuê

    private readonly List<MucTieu> mucTieu = new();
    private int ngay = 1;
    private int capCuaHang = 1;
    private bool dangMoBang; // mặc định gọn: chỉ hiện mục tiêu đang làm, J để mở cả danh sách
    private Vector2 cuonBang;
    private float caoNoiDung = 600f; // đo ở lần vẽ trước để bảng vừa khít nội dung
    private bool daTraThuong;
    private long tongThuongNgay;
    private string thongBaoHoanThanh;
    private float thoiDiemHetThongBao;
    private GUIStyle panelStyle;
    private GUIStyle headingStyle;
    private GUIStyle objectiveStyle;
    private GUIStyle instructionStyle;
    private GUIStyle toggleStyle;
    private GUIStyle rewardStyle;
    private Texture2D panelTexture;
    private Texture2D cardTexture;
    private GUIStyle cardStyle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        CustomerAI.OnKhachBoVe += GhiKhachBoVe;
        BatDauNgay(1, 1);
    }

    private void OnDestroy()
    {
        CustomerAI.OnKhachBoVe -= GhiKhachBoVe;
        KieuGiaoDien.XCotPhim = 16f;
        if (Instance == this) Instance = null;
        if (panelTexture != null) Destroy(panelTexture);
        if (cardTexture != null) Destroy(cardTexture);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame && !MenuGame.DangMo) // gõ tên cửa hàng có chữ J
            dangMoBang = !dangMoBang;
        KieuGiaoDien.XCotPhim = dangMoBang ? 412f : 16f; // bảng rộng 380 ở x = 20
    }

    public void BatDauNgay(int soNgay, int cap)
    {
        ngay = Mathf.Max(1, soNgay);
        capCuaHang = Mathf.Clamp(cap, 1, 3);
        mucTieu.Clear();
        daTraThuong = false;
        tongThuongNgay = 0;

        if (ngay == 1)
        {
            ThemMucTieu(LoaiMucTieu.DatHang, "Đặt đơn hàng",
                "Nhìn vào máy tính, nhấn F, chọn ít nhất một thùng rồi xác nhận đơn.", 1, thuongMoiMucTieuNgayMot);
            ThemMucTieu(LoaiMucTieu.XepHang, "Xếp hàng lên kệ",
                "Nhấn E nhặt thùng; dùng F mở nắp và đặt ít nhất một món lên kệ.", 1, thuongMoiMucTieuNgayMot);
            ThemMucTieu(LoaiMucTieu.DinhGia, "Định giá sản phẩm",
                "Nhìn vào hàng trên kệ, nhấn P, chỉnh giá bằng ↑/↓ rồi nhấn Enter.", 1, thuongMoiMucTieuNgayMot);
            ThemMucTieu(LoaiMucTieu.PhucVuKhach, "Thanh toán khách đầu tiên",
                "Khi khách chờ trước quầy, nhấn Q, chọn đủ tiền thối rồi nhấn Enter.", 1, thuongMoiMucTieuNgayMot);
            return;
        }

        // GDD 5.4: từ ngày 2, mỗi nhóm (hàng hóa / khách hàng / kinh doanh) rút ngẫu nhiên một mục tiêu theo cấp và tình trạng cửa hàng
        long tienThue = EconomyManager.TienThue(capCuaHang, ngay);
        long thuong = (long)(tienThue * tiLeThuongTheoTienThue) / 1000L * 1000L;
        int soMonTrenKe = TinhSoMonTrenKe();

        switch (Random.Range(0, 3))
        {
            case 0:
                int soMonCanXep = 4 + 4 * capCuaHang;
                ThemMucTieu(LoaiMucTieu.XepHang, "Quản lý hàng hóa",
                    $"Bổ sung {soMonCanXep} sản phẩm lên kệ trong ngày.", soMonCanXep, thuong);
                break;
            case 1:
                ThemMucTieu(LoaiMucTieu.DatHang, "Quản lý hàng hóa",
                    "Đặt hàng 2 lần trong ngày (dùng doanh thu buổi sáng để nhập tiếp).", 2, thuong);
                break;
            default:
                int soLanChinhGia = 1 + capCuaHang;
                ThemMucTieu(LoaiMucTieu.DinhGia, "Quản lý hàng hóa",
                    $"Điều chỉnh giá bán {soLanChinhGia} lần cho hợp với khách.", soLanChinhGia, thuong);
                break;
        }

        if (Random.value < .5f)
        {
            int soKhachCanPhucVu = Mathf.Clamp(3 + 2 * capCuaHang, 1, Mathf.Max(1, soMonTrenKe));
            ThemMucTieu(LoaiMucTieu.PhucVuKhach, "Phục vụ khách hàng",
                $"Hoàn tất thanh toán cho {soKhachCanPhucVu} khách.", soKhachCanPhucVu, thuong);
        }
        else
        {
            int choPhep = capCuaHang + 1;
            ThemMucTieu(LoaiMucTieu.GioiHanBoVe, "Phục vụ khách hàng",
                $"Không để quá {choPhep} khách bỏ về (giá đắt / chờ lâu). Chấm khi chốt ngày.", choPhep, thuong);
        }

        // Theo sức bán: hôm qua bán được bao nhiêu thì hôm nay +10%, nhưng ít nhất đủ tiền thuê và không quá 3 lần tiền thuê
        long doanhThuHomQua = EconomyManager.Instance != null ? EconomyManager.Instance.TongTheoNgay(ngay - 1, LoaiGiaoDich.BanHang) : 0;
        long mucDoanhThu = System.Math.Clamp(doanhThuHomQua * 11L / 10L / 10000L * 10000L, tienThue, tienThue * 3L);
        ThemMucTieu(LoaiMucTieu.DoanhThu, "Hiệu quả kinh doanh",
            $"Đạt doanh thu bán hàng {Tien(mucDoanhThu)} trong ngày.", 0, thuong, mucDoanhThu);
    }

    private void GhiKhachBoVe()
    {
        if (GameManager.Instance != null && GameManager.Instance.TrangThai != TrangThaiGame.DayRunning) return;
        foreach (MucTieu item in mucTieu)
            if (item.loai == LoaiMucTieu.GioiHanBoVe) item.tienDo++;
    }

    private void ThemMucTieu(LoaiMucTieu loai, string ten, string huongDan,
        int chiTieu, long thuong, long chiTieuTien = 0)
    {
        mucTieu.Add(new MucTieu
        {
            loai = loai,
            ten = ten,
            huongDan = huongDan,
            chiTieu = chiTieu,
            chiTieuTien = chiTieuTien,
            tienThuong = thuong
        });
    }

    public void GhiDatHang() => TangTienDo(LoaiMucTieu.DatHang, 1);
    public void GhiXepHang() => TangTienDo(LoaiMucTieu.XepHang, 1);
    public void GhiDinhGia() => TangTienDo(LoaiMucTieu.DinhGia, 1);

    public void GhiThanhToan(long doanhThuGiaoDich = 0)
    {
        TangTienDo(LoaiMucTieu.PhucVuKhach, 1);
        if (doanhThuGiaoDich > 0)
        {
            foreach (MucTieu item in mucTieu)
                if (item.loai == LoaiMucTieu.DoanhThu && !item.hoanThanh)
                {
                    item.tienDoTien = System.Math.Min(item.chiTieuTien,
                        item.tienDoTien + doanhThuGiaoDich);
                    if (item.hoanThanh) BaoHoanThanh(item);
                }
        }
    }

    // Compatibility with the existing stocking interaction.
    public void TangTienDo() => GhiXepHang();
    public void GiamTienDo() { }

    [System.Serializable]
    private sealed class DanhSachLuu { public List<MucTieu> ds = new(); }

    /// <summary>Tiến độ mục tiêu hôm nay dưới dạng JSON để lưu giữa ngày.</summary>
    public string LuuTienDo() => JsonUtility.ToJson(new DanhSachLuu { ds = mucTieu });

    /// <summary>Nạp lại tiến độ đã lưu; false nếu không có dữ liệu (khi đó gọi BatDauNgay).</summary>
    public bool NapTienDo(string json, int soNgay, int cap)
    {
        if (string.IsNullOrEmpty(json)) return false;
        DanhSachLuu du = JsonUtility.FromJson<DanhSachLuu>(json);
        if (du == null || du.ds == null || du.ds.Count == 0) return false;
        ngay = Mathf.Max(1, soNgay);
        capCuaHang = Mathf.Clamp(cap, 1, 3);
        mucTieu.Clear();
        mucTieu.AddRange(du.ds);
        daTraThuong = false;
        tongThuongNgay = 0;
        return true;
    }

    public long ChotVaTraThuongCuoiNgay()
    {
        if (daTraThuong) return 0;
        daTraThuong = true;
        foreach (MucTieu item in mucTieu)
            item.daChot = true;
        foreach (MucTieu item in mucTieu)
            if (item.hoanThanh)
                tongThuongNgay += item.tienThuong;
        return tongThuongNgay;
    }

    public long TongThuongNgay => tongThuongNgay;

    private static int TinhSoMonTrenKe()
    {
        int tong = 0;
        foreach (ODatHang slot in FindObjectsByType<ODatHang>())
            if (slot != null)
                tong += slot.SoLuongHienTai;
        return tong;
    }

    private void OnGUI()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh) return; // không đè lên màn hình máy tính đặt hàng
        if (MenuGame.DangMo || QuanLyNgayMot.DangDinhChi ||
            QuanLyNgayMot.Instance != null && QuanLyNgayMot.Instance.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.TongKet) return;
        KieuGiaoDien.BatDauVe();
        GUI.skin.font = KieuGiaoDien.Font;
        TaoStyleNeuCan();
        const float width = 380f;
        const float x = 20f;
        const float top = 16f;

        if (Time.unscaledTime < thoiDiemHetThongBao && !string.IsNullOrEmpty(thongBaoHoanThanh))
        {
            GUI.Box(new Rect(KieuGiaoDien.Rong * 0.3f - 10f, 74f, KieuGiaoDien.Rong * 0.4f + 20f, 50f), GUIContent.none, KieuGiaoDien.Panel);
            GUI.Label(new Rect(KieuGiaoDien.Rong * 0.3f, 80f, KieuGiaoDien.Rong * 0.4f, 38f),
                thongBaoHoanThanh, new GUIStyle(headingStyle) { alignment = TextAnchor.MiddleCenter });
        }

        int xong = 0;
        MucTieu dangLam = null;
        foreach (MucTieu item in mucTieu)
        {
            if (item.hoanThanh) xong++;
            else if (dangLam == null) dangLam = item;
        }

        if (!dangMoBang)
        {
            // thẻ gọn kiểu Supermarket Simulator: tiêu đề, mục tiêu đang làm, tiến độ
            string ten = dangLam != null ? dangLam.ten : "Đã hoàn thành tất cả!";
            string tienDo = dangLam != null ? TienDoChu(dangLam) : xong + "/" + mucTieu.Count;
            float caoTen = objectiveStyle.CalcHeight(new GUIContent(ten), width - 32f);
            Rect the = new Rect(x, top, width, 74f + caoTen);
            if (GUI.Button(the, GUIContent.none, panelStyle)) dangMoBang = true;
            GUI.Label(new Rect(x, top + 8f, width, 30f), "MỤC TIÊU " + xong + "/" + mucTieu.Count, new GUIStyle(headingStyle) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(x + 16f, top + 38f, width - 32f, caoTen), ten, new GUIStyle(objectiveStyle) { alignment = TextAnchor.UpperCenter });
            GUI.Label(new Rect(x, top + 40f + caoTen, width, 26f), tienDo + "     [J] Chi tiết", new GUIStyle(rewardStyle) { alignment = TextAnchor.MiddleCenter });
            return;
        }

        // cao theo nội dung, tối đa tới đáy màn hình; dài hơn nữa thì cuộn
        float panelHeight = Mathf.Min(caoNoiDung + 32f, KieuGiaoDien.Cao - top - 48f - 16f);
        if (GUI.Button(new Rect(x, top, width, 40f), "MỤC TIÊU NGÀY " + ngay + "      [J] Thu gọn", toggleStyle))
            dangMoBang = false;
        GUI.Box(new Rect(x, top + 48f, width, panelHeight), GUIContent.none, panelStyle);
        GUILayout.BeginArea(new Rect(x + 18f, top + 60f, width - 36f, panelHeight - 20f));
        cuonBang = GUILayout.BeginScrollView(cuonBang, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        GUILayout.Label(ngay == 1 ? "HƯỚNG DẪN NGÀY ĐẦU" : "MỤC TIÊU KINH DOANH", headingStyle);
        GUILayout.Label(ngay == 1
            ? "Làm quen với các thao tác chính của cửa hàng."
            : "Hoàn thành mục tiêu trước khi ngày kinh doanh kết thúc.", instructionStyle);
        GUILayout.Space(8f);

        foreach (MucTieu item in mucTieu) VeMucTieu(item);

        GUILayout.Space(4f);
        GUILayout.Label($"TIẾN ĐỘ  {xong}/{mucTieu.Count}", headingStyle);
        if (ngay > 1)
            GUILayout.Label("Thưởng được cộng vào tiền mặt khi chốt ngày.", instructionStyle);
        if (Event.current.type == EventType.Repaint) caoNoiDung = GUILayoutUtility.GetLastRect().yMax;
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void VeMucTieu(MucTieu item)
    {
        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label((item.hoanThanh ? "✓  " : "○  ") + item.ten, objectiveStyle);
        GUILayout.Label(item.huongDan, instructionStyle);
        GUILayout.Label("Tiến độ: " + TienDoChu(item) + "    |    Thưởng: " + Tien(item.tienThuong), rewardStyle);
        GUILayout.EndVertical();
        GUILayout.Space(5f);
    }

    private static string TienDoChu(MucTieu item) => item.loai == LoaiMucTieu.DoanhThu
        ? Tien(item.tienDoTien) + " / " + Tien(item.chiTieuTien)
        : item.loai == LoaiMucTieu.GioiHanBoVe
            ? "bỏ về " + item.tienDo + " / tối đa " + item.chiTieu
            : Mathf.Min(item.tienDo, item.chiTieu) + " / " + item.chiTieu;

    private void TangTienDo(LoaiMucTieu loai, int soLuong)
    {
        if (soLuong <= 0) return;
        foreach (MucTieu item in mucTieu)
            if (item.loai == loai && !item.hoanThanh)
            {
                item.tienDo = Mathf.Min(item.chiTieu, item.tienDo + soLuong);
                if (item.hoanThanh) BaoHoanThanh(item);
            }
    }

    private void BaoHoanThanh(MucTieu item)
    {
        thongBaoHoanThanh = "Hoàn thành mục tiêu: " + item.ten + "  |  Thưởng " + Tien(item.tienThuong);
        thoiDiemHetThongBao = Time.unscaledTime + 4f;
    }

    private void TaoStyleNeuCan()
    {
        if (panelStyle != null && panelStyle.normal.background != null) return;

        // nền bo góc theo bộ style chung
        panelStyle = new GUIStyle(KieuGiaoDien.Panel) { padding = new RectOffset(12, 12, 10, 10) };
        cardStyle = new GUIStyle(KieuGiaoDien.The) { padding = new RectOffset(12, 12, 8, 8) };
        // font Baloo đã đậm sẵn nên không bật Bold
        headingStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            normal = { textColor = KieuGiaoDien.MauNhan }
        };
        objectiveStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
        instructionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            wordWrap = true,
            normal = { textColor = new Color(0.8f, 0.85f, 0.88f) }
        };
        rewardStyle = new GUIStyle(instructionStyle)
        {
            fontSize = 15,
            normal = { textColor = new Color(0.62f, 0.93f, 0.78f) }
        };
        toggleStyle = new GUIStyle(KieuGiaoDien.Nut)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(16, 10, 5, 5)
        };
    }

    private static string Tien(long amount) => amount.ToString("N0") + " đ";
}
