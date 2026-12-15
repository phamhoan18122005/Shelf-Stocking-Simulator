using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum LoaiGiaoDich { BanHang, NhapHang, TienThue, MuaKe, ThuongNhiemVu }

[Serializable]
public struct GiaoDich
{
    public int ngay;
    public LoaiGiaoDich loai;
    public long soTien; // dương = tiền vào, âm = tiền ra
}

[DefaultExecutionOrder(-90)]
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [SerializeField] private long tienKhoiDau = 1000000;

    // shortcut: chế độ test để lên cấp nhanh (mốc thấp, vốn nhiều); đặt false trước khi nộp bài / quay video
    public static readonly bool CheDoTest = true;
    public static long MocCap2 => CheDoTest ? 50000 : 800000;
    public static long MocCap3 => CheDoTest ? 150000 : 3500000;
    public static long TienThang => CheDoTest ? 4000000 : 7000000;
    public static long TienDau(long goc) => CheDoTest ? 3000000 : goc;
    public static float TocDoNgay => CheDoTest ? 4f : 1f; // 1 ngày = 480 s / tốc độ (test: 2 phút)

    private readonly List<GiaoDich> lichSu = new List<GiaoDich>();
    private long totalLifetimeRevenue;
    private int storeLevel = 1;
    private bool hasDebtWarning;
    private bool daBaoHetVon;
    private float thoiDiemKiemTraHetVon;
    public bool EndlessMode { get; private set; }

    public long SoDu { get; private set; }
    public int Ngay { get; set; } = 1; // T22 sẽ cập nhật
    public long TotalLifetimeRevenue => totalLifetimeRevenue;
    public int StoreLevel => storeLevel;
    public bool HasDebtWarning => hasDebtWarning;
    public IReadOnlyList<GiaoDich> LichSu => lichSu;

    public event Action<long> OnSoDuDoi;
    public event Action<GiaoDich> OnGiaoDich;

    public void DatSoDuKhoiTao(long value)
    {
        if (lichSu.Count > 0) return;
        SoDu = value;
        OnSoDuDoi?.Invoke(SoDu);
    }

    public void BatCheDoVoTan() => EndlessMode = true;

    /// <summary>Nạp lại từ file lưu (SaveSystem).</summary>
    public void NapDuLieu(long soDu, long tongDoanhThu, int cap, bool coCanhBaoNo, bool endless)
    {
        SoDu = soDu;
        totalLifetimeRevenue = tongDoanhThu;
        storeLevel = Mathf.Clamp(cap, 1, 3);
        hasDebtWarning = coCanhBaoNo;
        EndlessMode = endless;
        if (HeThongDatHang.Instance != null) HeThongDatHang.Instance.CapCuaHang = storeLevel;
        OnSoDuDoi?.Invoke(SoDu);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        SoDu = TienDau(tienKhoiDau);
    }

    private void Start() => OnSoDuDoi?.Invoke(SoDu);

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.TrangThai != TrangThaiGame.DayRunning)
        {
            daBaoHetVon = false;
            return;
        }

        if (Time.time < thoiDiemKiemTraHetVon) return;
        thoiDiemKiemTraHetVon = Time.time + 0.5f;

        long giaThungReNhat = storeLevel == 1 ? 64000L : 60000L;
        if (SoDu >= 0 && SoDu < giaThungReNhat && TongKetNgay.TongSoMonTonKho() == 0)
        {
            if (!daBaoHetVon)
            {
                daBaoHetVon = true;
                Debug.LogError("Cua hang het von va khong con hang ton kho.", this);
            }
            GameManager.Instance.DatTrangThai(TrangThaiGame.GameOver);
        }
        else
        {
            daBaoHetVon = false;
        }
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void Thu(long soTien, LoaiGiaoDich loai)
    {
        if (soTien <= 0) return;
        Ghi(soTien, loai);
        if (loai == LoaiGiaoDich.BanHang)
            totalLifetimeRevenue += soTien;
    }

    /// <summary>Chi tiền mua hàng, mua kệ. Không đủ tiền thì trả về false.</summary>
    public bool Chi(long soTien, LoaiGiaoDich loai)
    {
        if (soTien <= 0 || soTien > SoDu) return false;
        Ghi(-soTien, loai);
        return true;
    }

    /// <summary>Tiền thuê được phép làm số dư âm.</summary>
    public void TruTienThue(long soTien)
    {
        if (soTien > 0) Ghi(-soTien, LoaiGiaoDich.TienThue);
    }

    public long TongTheoNgay(int ngay, LoaiGiaoDich loai)
    {
        long tong = 0;
        foreach (var g in lichSu)
            if (g.ngay == ngay && g.loai == loai) tong += g.soTien;
        return tong;
    }

    public void XetKetQuaNgay()
    {
        storeLevel = totalLifetimeRevenue >= MocCap3 ? 3 :
                     totalLifetimeRevenue >= MocCap2 ? 2 : 1;

        if (HeThongDatHang.Instance != null)
            HeThongDatHang.Instance.CapCuaHang = storeLevel;

        if (SoDu < 0)
        {
            if (hasDebtWarning)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.DatTrangThai(TrangThaiGame.GameOver);
            }
            else
            {
                hasDebtWarning = true;
                Debug.LogWarning("So du am: cua hang dang trong ngay an han no.", this);
            }
        }
        else
        {
            hasDebtWarning = false;
            if (!EndlessMode && storeLevel >= 3 && SoDu >= TienThang && GameManager.Instance != null)
                GameManager.Instance.DatTrangThai(TrangThaiGame.Victory);
        }
    }

    private void Ghi(long soTien, LoaiGiaoDich loai)
    {
        SoDu += soTien;
        var g = new GiaoDich { ngay = Ngay, loai = loai, soTien = soTien };
        lichSu.Add(g);
        OnGiaoDich?.Invoke(g);
        OnSoDuDoi?.Invoke(SoDu);
    }

    public static string Tien(long v) => v.ToString("#,0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";

    [ContextMenu("Tự kiểm tra")]
    private void TuKiemTra()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Bấm Play trước."); return; }
        long dau = SoDu;
        Thu(50000, LoaiGiaoDich.BanHang);
        Debug.Assert(SoDu == dau + 50000, "Thu sai");
        bool quaTien = Chi(SoDu + 1, LoaiGiaoDich.NhapHang);
        Debug.Assert(!quaTien, "Chi quá số dư phải bị từ chối");
        bool du = Chi(64000, LoaiGiaoDich.NhapHang);
        Debug.Assert(du && SoDu == dau - 14000, "Chi sai");
        TruTienThue(SoDu + 1000);
        Debug.Assert(SoDu == -1000, "Tiền thuê phải làm âm được");
        Debug.Log("Tự kiểm tra xong, số dư " + Tien(SoDu) + ", số giao dịch " + lichSu.Count);
    }
}
