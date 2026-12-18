using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum LoaiGiaoDich { BanHang, NhapHang, TienThue, MuaKe, ThuongNhiemVu, VayNganHang, TraNo, VanHanh, MuaDiemHanhVi }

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

    [SerializeField] private long tienKhoiDau = 800000;

    // Chế độ test để lên cấp nhanh (mốc thấp, vốn nhiều, ngày x4); bật true chỉ khi cần thử nhanh
    public static readonly bool CheDoTest = false;
    public static long MocCap2 => CheDoTest ? 50000 : 800000;
    public static long MocCap3 => CheDoTest ? 150000 : 3500000;
    public static long TienThang => CheDoTest ? 4000000 : 5000000; // GDD ghi 7 triệu; giảm còn 5 triệu theo mô phỏng (người chơi khá thắng ~8 ngày)
    public static long TienDau(long goc) => CheDoTest ? 3000000 : goc;
    public static float TocDoNgay => CheDoTest ? 4f : 4f / 3f; // 1 ngày = 480 s / tốc độ: thường 6 phút, test 2 phút

    // Vay ngân hàng (kiểu Supermarket Simulator): mỗi lần một khoản, lãi 10%, trả góp 5 tối liền cùng tiền thuê.
    public const int SoKyTraGop = 5;
    public const float LaiSuat = 0.10f;
    public static long HanMucVay(int cap) => cap >= 3 ? 1000000 : cap == 2 ? 500000 : 200000;
    // Cân bằng (mô phỏng 10.000 lượt): vốn 800k + chi phí vận hành để người chơi kém có thể phá sản, người chơi khá vẫn thắng
    public static long ChiPhiVanHanh(int cap, int ngay) => ngay <= 1 ? 0 : cap >= 3 ? 500000 : cap == 2 ? 200000 : 50000;
    public static long TienThue(int cap, int ngay) => ngay <= 1 ? 0 : cap >= 3 ? 630000 : cap == 2 ? 430000 : 140000;

    // Điểm hành vi (uy tín kinh doanh): 5 điểm, trừ khi phục vụ kém, về 0 là bị thu hồi giấy phép (thua).
    // Trừ theo từng lần vi phạm (không có trần mỗi ngày); qua đêm hồi 1 điểm.
    public const float DiemHanhViToiDa = 5f;
    public const float HoiDiemMoiDem = 1f;
    public const float TruChoQuaLau = 1f, TruBanDat = 0.5f, TruKeTrong = 1f;
    public static long GiaMotDiemHanhVi(int cap) => cap >= 3 ? 300000 : cap == 2 ? 200000 : 100000;
    public float DiemHanhVi { get; private set; } = DiemHanhViToiDa;
    public float DiemBiTruHomNay { get; private set; }
    public bool MatGiayPhep => DiemHanhVi <= 0f;
    /// <summary>(số điểm thực bị trừ, lý do)</summary>
    public event Action<float, string> OnTruDiemHanhVi;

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
    public long NoConLai { get; private set; }
    public int SoKyConLai { get; private set; }
    public bool DangNo => NoConLai > 0;
    public long KyTraTiepTheo => SoKyConLai > 0 ? (NoConLai + SoKyConLai - 1) / SoKyConLai : 0;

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

    public void NapDiemHanhVi(float diem) => DiemHanhVi = Mathf.Clamp(diem, 0.5f, DiemHanhViToiDa);
    public void NapDiemBiTruHomNay(float diem) => DiemBiTruHomNay = Mathf.Max(0f, diem);

    /// <summary>Trừ điểm hành vi cho mỗi lần vi phạm; ngày 1 (làm quen) không xuống dưới 1.</summary>
    public void TruDiemHanhVi(float diem, string lyDo)
    {
        if (diem <= 0f || MatGiayPhep) return;
        float duocTru = Mathf.Min(diem, DiemHanhVi - (Ngay <= 1 ? 1f : 0f));
        if (duocTru <= 0f) return;
        DiemBiTruHomNay += duocTru;
        DiemHanhVi = Mathf.Max(Ngay <= 1 ? 1f : 0f, DiemHanhVi - duocTru);
        OnTruDiemHanhVi?.Invoke(duocTru, lyDo);
        if (MatGiayPhep && GameManager.Instance != null) GameManager.Instance.DatTrangThai(TrangThaiGame.GameOver);
    }

    /// <summary>Gọi lúc chốt ngày: hồi điểm qua đêm, mở lại trần trừ cho ngày mới. Trả về số điểm hồi được.</summary>
    public float HoiDiemCuoiNgay()
    {
        DiemBiTruHomNay = 0f;
        if (MatGiayPhep) return 0f;
        float truoc = DiemHanhVi;
        DiemHanhVi = Mathf.Min(DiemHanhViToiDa, DiemHanhVi + HoiDiemMoiDem);
        return DiemHanhVi - truoc;
    }

    /// <summary>Mua 1 điểm hành vi (giá theo cấp). Đầy điểm hoặc không đủ tiền thì từ chối.</summary>
    public bool MuaDiemHanhVi(out long gia)
    {
        gia = GiaMotDiemHanhVi(storeLevel);
        if (MatGiayPhep || DiemHanhVi > DiemHanhViToiDa - 1f) return false;
        if (!Chi(gia, LoaiGiaoDich.MuaDiemHanhVi)) return false;
        DiemHanhVi = Mathf.Min(DiemHanhViToiDa, DiemHanhVi + 1f);
        return true;
    }

    public void NapKhoanVay(long no, int soKy)
    {
        NoConLai = Math.Max(0, no);
        SoKyConLai = NoConLai > 0 ? Mathf.Clamp(soKy, 1, SoKyTraGop) : 0;
    }

    /// <summary>Vay một khoản theo cấp cửa hàng. Đang còn nợ thì không vay thêm.</summary>
    public bool Vay(out long soTien)
    {
        soTien = 0;
        if (DangNo) return false;
        soTien = HanMucVay(storeLevel);
        NoConLai = (long)Math.Round(soTien * (1f + LaiSuat));
        SoKyConLai = SoKyTraGop;
        Ghi(soTien, LoaiGiaoDich.VayNganHang);
        return true;
    }

    /// <summary>Trừ một kỳ trả góp lúc chốt ngày; được phép làm số dư âm như tiền thuê.</summary>
    public long TraGopCuoiNgay()
    {
        long ky = KyTraTiepTheo;
        if (ky <= 0) return 0;
        NoConLai -= ky;
        SoKyConLai--;
        if (SoKyConLai == 0) NoConLai = 0;
        Ghi(-ky, LoaiGiaoDich.TraNo);
        return ky;
    }

    /// <summary>Thùng rẻ nhất đang mở khóa; dùng để biết cửa hàng còn gượng dậy được không.</summary>
    public long GiaThungReNhat()
    {
        long re = long.MaxValue;
        ProductDatabase db = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        if (db != null)
            foreach (ProductData p in db.TatCa)
                if (p != null && p.CapMoKhoa <= storeLevel && p.GiaMoiThung > 0) re = Math.Min(re, p.GiaMoiThung);
        return re == long.MaxValue ? 0 : re;
    }

    /// <summary>Hết hàng, không đủ tiền mua thùng rẻ nhất và không vay được nữa = phá sản.</summary>
    public bool HetDuongCuu() =>
        TongKetNgay.TongSoMonTonKho() == 0 && SoDu < GiaThungReNhat() && (DangNo || SoDu + HanMucVay(storeLevel) < GiaThungReNhat());

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        SoDu = TienDau(tienKhoiDau);
    }

    private void Start() => OnSoDuDoi?.Invoke(SoDu);

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.TrangThai != TrangThaiGame.DayRunning && GameManager.Instance.TrangThai != TrangThaiGame.DayPrep)
        {
            daBaoHetVon = false;
            return;
        }

        if (Time.time < thoiDiemKiemTraHetVon) return;
        thoiDiemKiemTraHetVon = Time.time + 0.5f;

        if (HetDuongCuu())
        {
            if (!daBaoHetVon)
            {
                daBaoHetVon = true;
                Debug.LogWarning("Cua hang het von, het hang va khong vay them duoc.", this);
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

    /// <summary>Điện, nước, lương: trừ lúc chốt ngày, được phép làm số dư âm như tiền thuê.</summary>
    public void TruVanHanh(long soTien)
    {
        if (soTien > 0) Ghi(-soTien, LoaiGiaoDich.VanHanh);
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
        int capDauNgay = storeLevel; // GDD: phải là cấp 3 từ trước ngày này mới xét thắng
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
            if (!EndlessMode && capDauNgay >= 3 && !DangNo && SoDu >= TienThang && GameManager.Instance != null)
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
        long noCu = NoConLai; int kyCu = SoKyConLai;
        NoConLai = 0; SoKyConLai = 0;
        long truocVay = SoDu;
        Debug.Assert(Vay(out long vay) && SoDu == truocVay + vay && !Vay(out _), "Vay sai hoặc vay chồng được");
        long tongTra = 0;
        for (int i = 0; i < SoKyTraGop; i++) tongTra += TraGopCuoiNgay();
        Debug.Assert(!DangNo && tongTra == (long)Math.Round(vay * (1f + LaiSuat)), "Trả góp không khớp gốc + lãi: " + tongTra);
        NoConLai = noCu; SoKyConLai = kyCu;
        float diemCu = DiemHanhVi, truCu = DiemBiTruHomNay; int ngayCu = Ngay;
        Ngay = 5; DiemHanhVi = 5f; DiemBiTruHomNay = 0f;
        TruDiemHanhVi(1f, "test"); TruDiemHanhVi(1f, "test");
        Debug.Assert(Mathf.Approximately(DiemHanhVi, 3f) && Mathf.Approximately(DiemBiTruHomNay, 2f), "Mỗi lần vi phạm phải trừ đủ: " + DiemHanhVi);
        Debug.Assert(Mathf.Approximately(HoiDiemCuoiNgay(), 1f) && Mathf.Approximately(DiemHanhVi, 4f), "Hồi điểm sai");
        Ngay = 1; DiemHanhVi = 1.5f; TruDiemHanhVi(1f, "test");
        Debug.Assert(Mathf.Approximately(DiemHanhVi, 1f), "Ngày 1 không được xuống dưới 1");
        DiemHanhVi = diemCu; DiemBiTruHomNay = truCu; Ngay = ngayCu;
        Debug.Log("Tự kiểm tra xong, số dư " + Tien(SoDu) + ", số giao dịch " + lichSu.Count);
    }
}
