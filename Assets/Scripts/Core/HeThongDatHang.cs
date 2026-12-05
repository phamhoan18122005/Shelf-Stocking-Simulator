using System;
using System.Collections.Generic;
using UnityEngine;

public class HeThongDatHang : MonoBehaviour
{
    public static HeThongDatHang Instance { get; private set; }

    private readonly Dictionary<ProductData, int> gio = new Dictionary<ProductData, int>(); // sản phẩm -> số thùng

    public int CapCuaHang { get; set; } = 1; // T37 sẽ cập nhật
    public IReadOnlyDictionary<ProductData, int> Gio => gio;
    public event Action OnGioDoi;
    public event Action<IReadOnlyDictionary<ProductData, int>> OnDatHang; // T21 nghe để giao thùng

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public long TongTien
    {
        get
        {
            long tong = 0;
            foreach (var kv in gio) tong += (long)kv.Key.GiaMoiThung * kv.Value;
            return tong;
        }
    }

    /// <summary>Thêm thùng vào giỏ. Từ chối hàng chưa mở khóa.</summary>
    public bool Them(ProductData sp, int soThung = 1)
    {
        if (sp == null || soThung <= 0 || sp.CapMoKhoa > CapCuaHang) return false;
        gio.TryGetValue(sp, out int cu);
        gio[sp] = Mathf.Min(99, cu + soThung);
        OnGioDoi?.Invoke();
        return true;
    }

    public void Bot(ProductData sp, int soThung = 1)
    {
        if (sp == null || soThung <= 0 || !gio.TryGetValue(sp, out int cu)) return;
        if (cu <= soThung) gio.Remove(sp);
        else gio[sp] = cu - soThung;
        OnGioDoi?.Invoke();
    }

    public void XoaGio()
    {
        gio.Clear();
        OnGioDoi?.Invoke();
    }

    public bool XacNhan(out string thongBao)
    {
        var eco = EconomyManager.Instance;
        if (gio.Count == 0) { thongBao = "Giỏ hàng đang trống."; return false; }
        if (eco.SoDu < 0) { thongBao = "Đang nợ, không đặt được hàng."; return false; }
        if (!eco.Chi(TongTien, LoaiGiaoDich.NhapHang)) { thongBao = "Không đủ tiền."; return false; }

        var don = new Dictionary<ProductData, int>(gio);
        gio.Clear();
        OnDatHang?.Invoke(don);
        OnGioDoi?.Invoke();
        thongBao = "Đặt hàng thành công.";
        return true;
    }

    [ContextMenu("Tự kiểm tra")]
    private void TuKiemTra()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Bấm Play trước."); return; }
        var db = GameManager.Instance.DanhMuc;
        var eco = EconomyManager.Instance;
        var sua = db.Lay("PRD_MILK");
        long dau = eco.SoDu;

        XoaGio();
        Them(sua, 2);
        Debug.Assert(TongTien == 128000, "Tổng tiền sai: " + TongTien);
        Debug.Assert(!Them(db.Lay("PRD_BEEF")), "Hàng Cấp 3 phải bị khóa");

        bool ok = XacNhan(out string tb);
        Debug.Assert(ok && eco.SoDu == dau - 128000 && gio.Count == 0, "Đặt hàng sai: " + tb);

        Them(sua, 99);
        long truoc = eco.SoDu;
        bool quaTien = XacNhan(out tb);
        Debug.Assert(!quaTien && eco.SoDu == truoc, "Thiếu tiền phải bị từ chối");
        XoaGio();
        Debug.Log("T20 kiểm tra xong, số dư " + EconomyManager.Tien(eco.SoDu) + " | " + tb);
    }
}
