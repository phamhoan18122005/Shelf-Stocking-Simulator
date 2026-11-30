using System;
using UnityEngine;

public class ChuKyNgay : MonoBehaviour
{
    public static ChuKyNgay Instance { get; private set; }

    private const int PhutMoCua = 8 * 60;
    private const int PhutDongCua = 20 * 60;

    [SerializeField] private float giayMoiNgay = 480f;

    private float phut = PhutMoCua;
    private int khachTrongTiem;

    public int Ngay { get; private set; } = 1;
    public int PhutHienTai => (int)phut;
    public string GioHienThi => $"{PhutHienTai / 60:00}:{PhutHienTai % 60:00}";
    public bool CuaDangMo { get; private set; } // TV3: chỉ sinh khách khi true

    public event Action<bool> OnCuaDoi;
    public event Action<int> OnGioDoi;  // phút trong ngày
    public event Action<int> OnHetNgay; // số ngày vừa kết thúc (T23 nghe)
    public event Action<int> OnNgayMoi;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Update() => TroiThoiGian(Time.deltaTime);

    [ContextMenu("Mở cửa")]
    public void MoCua()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.TrangThai != TrangThaiGame.DayPrep) return;
        CuaDangMo = true;
        gm.DatTrangThai(TrangThaiGame.DayRunning);
        OnCuaDoi?.Invoke(true);
    }

    public void KhachVao() => khachTrongTiem++;
    public void KhachRa() => khachTrongTiem = Mathf.Max(0, khachTrongTiem - 1);

    private void TroiThoiGian(float giay)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.TrangThai != TrangThaiGame.DayRunning) return;

        if (phut < PhutDongCua)
        {
            int cu = PhutHienTai;
            float phutMoiGiay = (PhutDongCua - PhutMoCua) / giayMoiNgay;
            phut = Mathf.Min(phut + giay * phutMoiGiay, PhutDongCua);
            if (PhutHienTai != cu) OnGioDoi?.Invoke(PhutHienTai);
        }

        if (phut < PhutDongCua) return;

        if (CuaDangMo) { CuaDangMo = false; OnCuaDoi?.Invoke(false); }

        if (khachTrongTiem == 0) // chờ khách cuối về hết
        {
            OnHetNgay?.Invoke(Ngay);
            gm.DatTrangThai(TrangThaiGame.DaySummary);
        }
    }

    public void BatDauNgayMoi()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.TrangThai != TrangThaiGame.DaySummary) return;
        Ngay++;
        phut = PhutMoCua;
        khachTrongTiem = 0;
        if (EconomyManager.Instance != null) EconomyManager.Instance.Ngay = Ngay;
        gm.DatTrangThai(TrangThaiGame.DayPrep);
        OnNgayMoi?.Invoke(Ngay);
        OnGioDoi?.Invoke(PhutHienTai);
    }

    [ContextMenu("Tự kiểm tra")]
    private void TuKiemTra()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Bấm Play trước."); return; }
        var gm = GameManager.Instance;

        MoCua();
        Debug.Assert(CuaDangMo && gm.TrangThai == TrangThaiGame.DayRunning, "Mở cửa sai");
        KhachVao();
        TroiThoiGian(giayMoiNgay / 2);
        Debug.Assert(GioHienThi == "14:00", "Đồng hồ sai: " + GioHienThi);
        TroiThoiGian(giayMoiNgay / 2);
        Debug.Assert(!CuaDangMo && gm.TrangThai == TrangThaiGame.DayRunning, "Còn khách thì chưa được hết ngày");
        KhachRa();
        TroiThoiGian(0f);
        Debug.Assert(gm.TrangThai == TrangThaiGame.DaySummary, "Hết khách phải sang tổng kết");
        BatDauNgayMoi();
        Debug.Assert(Ngay == 2 && GioHienThi == "08:00" && EconomyManager.Instance.Ngay == 2, "Ngày mới sai");
        Debug.Log($"T22 kiểm tra xong: ngày {Ngay}, {GioHienThi}");
    }
}