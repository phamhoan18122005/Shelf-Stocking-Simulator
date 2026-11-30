using System;
using UnityEngine;

public struct BaoCaoNgay
{
    public int ngay, doanhThu, tienNhap, tienThue, muaKe, khachPhucVu, khachBoVe, giaTriTonKho;
    public int DongTienRong => doanhThu - tienNhap - tienThue - muaKe;
}

public class TongKetNgay : MonoBehaviour
{
    public static TongKetNgay Instance { get; private set; }

    [SerializeField] private int[] tienThueTheoCap = { 140000, 430000, 630000 };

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

    public int TienThue(int ngay)
    {
        if (ngay <= 1) return 0; // ưu đãi ngày đầu
        int cap = HeThongDatHang.Instance != null ? HeThongDatHang.Instance.CapCuaHang : 1;
        return tienThueTheoCap[Mathf.Clamp(cap - 1, 0, tienThueTheoCap.Length - 1)];
    }

    private void LapBaoCao(int ngay)
    {
        var eco = EconomyManager.Instance;
        int thue = TienThue(ngay);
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
        khachPhucVu = 0;
        khachBoVe = 0;
        OnCoBaoCao?.Invoke(BaoCaoCuoi);
    }

    // Chỉ gọi lúc chốt ngày, không gọi trong Update
    private static int GiaTriTonKho()
    {
        int tong = 0;
        foreach (var o in FindObjectsByType<ODatHang>()) tong += o.SoLuongHienTai * o.GiaVonMoiMon;
        foreach (var t in FindObjectsByType<ThungHang>()) tong += t.SoLuongConLai * t.GiaVonMoiMon;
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