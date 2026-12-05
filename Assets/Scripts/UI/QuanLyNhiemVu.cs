using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class QuanLyNhiemVu : MonoBehaviour
{
    private enum LoaiMucTieu { DatHang, XepHang, DinhGia, PhucVuKhach, DoanhThu }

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
        public bool hoanThanh => loai == LoaiMucTieu.DoanhThu
            ? tienDoTien >= chiTieuTien
            : tienDo >= chiTieu;
    }

    public static QuanLyNhiemVu Instance { get; private set; }

    [Header("Thưởng mục tiêu (có thể chỉnh sau playtest)")]
    [SerializeField, Min(0)] private long thuongMoiMucTieuNgayMot = 5000;
    [SerializeField, Min(0)] private long thuongMoiMucTieuNgayHaiCapMot = 10000;

    private readonly List<MucTieu> mucTieu = new();
    private int ngay = 1;
    private int capCuaHang = 1;
    private bool dangMoBang = true;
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
        BatDauNgay(1, 1);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (panelTexture != null) Destroy(panelTexture);
        if (cardTexture != null) Destroy(cardTexture);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            dangMoBang = !dangMoBang;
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

        int soMonCanXep = 3 + capCuaHang;
        int soKhachCanPhucVu = Mathf.Min(2 + capCuaHang, Mathf.Max(1, TinhSoMonTrenKe()));
        long giaTriHangTrenKe = TinhGiaTriBanLeTrenKe();
        long mucDoanhThu = System.Math.Max(30000L, giaTriHangTrenKe / 5L);
        long thuong = thuongMoiMucTieuNgayHaiCapMot * capCuaHang;

        ThemMucTieu(LoaiMucTieu.XepHang, "Quản lý hàng hóa",
            $"Bổ sung {soMonCanXep} sản phẩm lên kệ trong ngày.", soMonCanXep, thuong);
        ThemMucTieu(LoaiMucTieu.PhucVuKhach, "Phục vụ khách hàng",
            $"Hoàn tất thanh toán cho {soKhachCanPhucVu} khách.", soKhachCanPhucVu, thuong);
        ThemMucTieu(LoaiMucTieu.DoanhThu, "Hiệu quả kinh doanh",
            $"Đạt doanh thu bán hàng {Tien(mucDoanhThu)} trong ngày.", 0, thuong,
            mucDoanhThu);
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

    public long ChotVaTraThuongCuoiNgay()
    {
        if (daTraThuong) return 0;
        daTraThuong = true;
        foreach (MucTieu item in mucTieu)
            if (item.hoanThanh)
                tongThuongNgay += item.tienThuong;
        return tongThuongNgay;
    }

    public long TongThuongNgay => tongThuongNgay;

    private static long TinhGiaTriBanLeTrenKe()
    {
        long tong = 0;
        foreach (ODatHang slot in FindObjectsByType<ODatHang>())
        {
            if (slot == null || slot.SoLuongHienTai <= 0) continue;
            tong += (long)slot.GiaBanLe * slot.SoLuongHienTai;
        }
        return tong;
    }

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
        GUI.skin.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        TaoStyleNeuCan();
        float width = Mathf.Clamp(Screen.width * 0.27f, 320f, 390f);
        const float x = 20f;
        const float top = 86f;
        string nutBang = dangMoBang ? "[J] Thu gọn" : "[J] Mở mục tiêu";
        if (GUI.Button(new Rect(x, top, width, 42f),
                $"MỤC TIÊU NGÀY {ngay}     {nutBang}", toggleStyle))
            dangMoBang = !dangMoBang;

        if (Time.unscaledTime < thoiDiemHetThongBao && !string.IsNullOrEmpty(thongBaoHoanThanh))
        {
            GUI.Label(new Rect(Screen.width * 0.32f, 28f, Screen.width * 0.36f, 38f),
                thongBaoHoanThanh, headingStyle);
        }

        if (!dangMoBang) return;

        float panelHeight = ngay == 1 ? 478f : 450f;
        GUI.Box(new Rect(x, top + 50f, width, panelHeight), GUIContent.none, panelStyle);
        GUILayout.BeginArea(new Rect(x + 18f, top + 62f, width - 36f, panelHeight - 20f));
        GUILayout.Label(ngay == 1 ? "HƯỚNG DẪN NGÀY ĐẦU" : "MỤC TIÊU KINH DOANH", headingStyle);
        GUILayout.Label(ngay == 1
            ? "Làm quen với các thao tác chính của cửa hàng."
            : "Hoàn thành mục tiêu trước khi ngày kinh doanh kết thúc.", instructionStyle);
        GUILayout.Space(8f);

        int completed = 0;
        foreach (MucTieu item in mucTieu)
        {
            VeMucTieu(item);
            if (item.hoanThanh) completed++;
        }

        GUILayout.Space(4f);
        GUILayout.Label($"TIẾN ĐỘ  {completed}/{mucTieu.Count}", headingStyle);
        if (ngay > 1)
            GUILayout.Label("Thưởng được cộng vào tiền mặt khi chốt ngày.", instructionStyle);
        GUILayout.EndArea();
    }

    private void VeMucTieu(MucTieu item)
    {
        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label((item.hoanThanh ? "✓  " : "○  ") + item.ten, objectiveStyle);
        GUILayout.Label(item.huongDan, instructionStyle);
        string progress = item.loai == LoaiMucTieu.DoanhThu
            ? Tien(item.tienDoTien) + " / " + Tien(item.chiTieuTien)
            : Mathf.Min(item.tienDo, item.chiTieu) + " / " + item.chiTieu;
        GUILayout.Label("Tiến độ: " + progress + "    |    Thưởng: " + Tien(item.tienThuong), rewardStyle);
        GUILayout.EndVertical();
        GUILayout.Space(5f);
    }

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
        if (panelStyle != null) return;

        panelTexture = new Texture2D(1, 1);
        panelTexture.SetPixel(0, 0, new Color(0.055f, 0.09f, 0.12f, 0.94f));
        panelTexture.Apply();
        cardTexture = new Texture2D(1, 1);
        cardTexture.SetPixel(0, 0, new Color(0.09f, 0.145f, 0.17f, 0.98f));
        cardTexture.Apply();

        panelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = panelTexture, textColor = Color.white },
            border = new RectOffset(12, 12, 12, 12),
            padding = new RectOffset(12, 12, 10, 10)
        };
        cardStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = cardTexture, textColor = Color.white },
            border = new RectOffset(8, 8, 8, 8),
            padding = new RectOffset(10, 10, 7, 7)
        };
        headingStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.55f, 0.9f, 0.8f) }
        };
        objectiveStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
        instructionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            wordWrap = true,
            normal = { textColor = new Color(0.8f, 0.85f, 0.88f) }
        };
        rewardStyle = new GUIStyle(instructionStyle)
        {
            fontSize = 13,
            normal = { textColor = new Color(0.62f, 0.93f, 0.78f) }
        };
        toggleStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(14, 10, 5, 5),
            normal = { textColor = Color.white },
            hover = { textColor = new Color(0.65f, 1f, 0.9f) }
        };
    }

    private static string Tien(long amount) => amount.ToString("N0") + " đ";
}
