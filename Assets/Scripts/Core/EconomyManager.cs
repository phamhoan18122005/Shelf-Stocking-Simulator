using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum LoaiGiaoDich { BanHang, NhapHang, TienThue, MuaKe }

[Serializable]
public struct GiaoDich
{
    public int ngay;
    public LoaiGiaoDich loai;
    public int soTien; // dương = tiền vào, âm = tiền ra
}

[DefaultExecutionOrder(-90)]
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [SerializeField] private int tienKhoiDau = 1000000;

    private readonly List<GiaoDich> lichSu = new List<GiaoDich>();

    public int SoDu { get; private set; }
    public int Ngay { get; set; } = 1; // T22 sẽ cập nhật
    public IReadOnlyList<GiaoDich> LichSu => lichSu;

    public event Action<int> OnSoDuDoi;
    public event Action<GiaoDich> OnGiaoDich;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        SoDu = tienKhoiDau;
    }

    private void Start() => OnSoDuDoi?.Invoke(SoDu);
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void Thu(int soTien, LoaiGiaoDich loai)
    {
        if (soTien > 0) Ghi(soTien, loai);
    }

    /// <summary>Chi tiền mua hàng, mua kệ. Không đủ tiền thì trả về false.</summary>
    public bool Chi(int soTien, LoaiGiaoDich loai)
    {
        if (soTien <= 0 || soTien > SoDu) return false;
        Ghi(-soTien, loai);
        return true;
    }

    /// <summary>Tiền thuê được phép làm số dư âm.</summary>
    public void TruTienThue(int soTien)
    {
        if (soTien > 0) Ghi(-soTien, LoaiGiaoDich.TienThue);
    }

    public int TongTheoNgay(int ngay, LoaiGiaoDich loai)
    {
        int tong = 0;
        foreach (var g in lichSu)
            if (g.ngay == ngay && g.loai == loai) tong += g.soTien;
        return tong;
    }

    private void Ghi(int soTien, LoaiGiaoDich loai)
    {
        SoDu += soTien;
        var g = new GiaoDich { ngay = Ngay, loai = loai, soTien = soTien };
        lichSu.Add(g);
        OnGiaoDich?.Invoke(g);
        OnSoDuDoi?.Invoke(SoDu);
    }

    public static string Tien(int v) => v.ToString("#,0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";

    [ContextMenu("Tự kiểm tra")]
    private void TuKiemTra()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Bấm Play trước."); return; }
        int dau = SoDu;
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