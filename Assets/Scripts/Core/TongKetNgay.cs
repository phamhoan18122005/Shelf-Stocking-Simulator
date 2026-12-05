using System;
using UnityEngine;

public struct BaoCaoNgay
{
    public int ngay, khachPhucVu, khachBoVe;
    public long doanhThu, tienNhap, tienThue, muaKe, giaTriTonKho;
    public long DongTienRong => doanhThu - tienNhap - tienThue - muaKe;
}

public class TongKetNgay : MonoBehaviour
{
    public static TongKetNgay Instance { get; private set; }

    [SerializeField] private long[] tienThueTheoCap = { 140000, 430000, 630000 };

    private ChuKyNgay chuKy;
    private int khachPhucVu, khachBoVe;

    public BaoCaoNgay BaoCaoCuoi { get; private set; }
    public event Action<BaoCaoNgay> OnCoBaoCao; // TV4 vẽ bảng tổng kết

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        chuKy = ChuKyNgay.Instance;
        if (chuKy != null) chuKy.OnHetNgay += LapBaoCao;
    }

    private void OnDestroy()
    {
        if (chuKy != null) chuKy.OnHetNgay -= LapBaoCao;
        if (Instance == this) Instance = null;
    }

    public void GhiKhachPhucVu() => khachPhucVu++;
    public void GhiKhachBoVe() => khachBoVe++;

    public long TienThue(int ngay)
    {
        if (ngay <= 1) return 0; // ưu đãi ngày đầu
        int cap = HeThongDatHang.Instance != null ? HeThongDatHang.Instance.CapCuaHang : 1;
        return tienThueTheoCap[Mathf.Clamp(cap - 1, 0, tienThueTheoCap.Length - 1)];
    }

    private void LapBaoCao(int ngay)
    {
        var eco = EconomyManager.Instance;
        long thue = TienThue(ngay);
        eco.TruTienThue(thue);

        BaoCaoCuoi = new BaoCaoNgay
        {
            ngay = ngay,
            doanhThu = eco.TongTheoNgay(ngay, LoaiGiaoDich.BanHang),
            tienNhap = -eco.TongTheoNgay(ngay, LoaiGiaoDich.NhapHang),
            tienThue = thue,
            muaKe = -eco.TongTheoNgay(ngay, LoaiGiaoDich.MuaKe),
            khachPhucVu = khachPhucVu,
            khachBoVe = khachBoVe,
            giaTriTonKho = GiaTriTonKho()
        };
        eco.XetKetQuaNgay();
        khachPhucVu = 0;
        khachBoVe = 0;
        OnCoBaoCao?.Invoke(BaoCaoCuoi);
    }

    // Chỉ gọi lúc chốt ngày, không gọi trong Update
    public static long GiaTriTonKho()
    {
        long tong = 0;
        ShelfInventory[] shelves = FindObjectsByType<ShelfInventory>();
        if (shelves.Length > 0)
        {
            foreach (ShelfInventory shelf in shelves)
            foreach (ShelfStockItem item in shelf.products)
                if (item != null && item.product != null && item.quantity > 0)
                    tong += (long)item.quantity * item.product.GiaVon;
        }
        else
        {
            foreach (var o in FindObjectsByType<ODatHang>())
                tong += (long)o.SoLuongHienTai * o.GiaVonMoiMon;
        }

        foreach (var t in FindObjectsByType<ThungHang>()) tong += (long)t.SoLuongConLai * t.GiaVonMoiMon;
        foreach (SanPhamHangHoa item in FindObjectsByType<SanPhamHangHoa>())
            if (item.GetComponentInParent<ThungHang>() == null && item.GetComponentInParent<ODatHang>() == null)
                tong += item.GiaVon;
        foreach (NPCCart cart in FindObjectsByType<NPCCart>())
            foreach (NPCCartItem item in cart.CartItems)
                if (item.product != null && item.quantity > 0)
                    tong += (long)item.quantity * item.product.GiaVon;
        return tong;
    }

    public static long TongSoMonTonKho()
    {
        long tong = 0;
        ShelfInventory[] shelves = FindObjectsByType<ShelfInventory>();
        if (shelves.Length > 0)
        {
            foreach (ShelfInventory shelf in shelves)
            foreach (ShelfStockItem item in shelf.products)
                if (item != null && item.product != null)
                    tong += Mathf.Max(0, item.quantity);
        }
        else
        {
            foreach (ODatHang slot in FindObjectsByType<ODatHang>())
                tong += slot.SoLuongHienTai;
        }

        foreach (ThungHang box in FindObjectsByType<ThungHang>())
            tong += box.SoLuongConLai;
        foreach (SanPhamHangHoa item in FindObjectsByType<SanPhamHangHoa>())
            if (item.GetComponentInParent<ThungHang>() == null && item.GetComponentInParent<ODatHang>() == null)
                tong++;
        foreach (NPCCart cart in FindObjectsByType<NPCCart>())
            foreach (NPCCartItem item in cart.CartItems)
                if (item.product != null)
                    tong += Mathf.Max(0, item.quantity);
        return tong;
    }

    [ContextMenu("Tự kiểm tra")]
    private void TuKiemTra()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Bấm Play trước."); return; }
        var datHang = HeThongDatHang.Instance;

        datHang.XoaGio();
        datHang.Them(GameManager.Instance.DanhMuc.Lay("PRD_MILK"));
        datHang.XacNhan(out _);
        EconomyManager.Instance.Thu(26000, LoaiGiaoDich.BanHang);
        GhiKhachPhucVu();
        GhiKhachBoVe();
        LapBaoCao(1);

        var b = BaoCaoCuoi;
        Debug.Assert(b.doanhThu == 26000 && b.tienNhap == 64000 && b.tienThue == 0, "Số liệu sai");
        Debug.Assert(b.DongTienRong == -38000 && b.giaTriTonKho == 64000, "Dòng tiền hoặc tồn kho sai");
        Debug.Assert(b.khachPhucVu == 1 && b.khachBoVe == 1 && TienThue(2) == 140000, "Khách hoặc tiền thuê sai");
        Debug.Log($"T23 kiểm tra xong: dòng tiền {b.DongTienRong}, tồn kho {b.giaTriTonKho}, khách {b.khachPhucVu}/{b.khachPhucVu + b.khachBoVe}");
    }
}
