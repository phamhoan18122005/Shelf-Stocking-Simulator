using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class QuanLyNgayMot : MonoBehaviour
{
    public enum TrangThaiNgay { ChuanBi, DangMoCua, DangThanhToan, TongKet }

    [Serializable]
    public class MatHangDat
    {
        public string ma;
        public string ten;
        public int giaVonMoiMon;
        public int giaBanLe;
        public int soThung;
        public int soLuongMoiThung;
        public GameObject model;
    }

    private static readonly int[,] DonMauKhach =
    {
        { 0, 2, 0 }, { 1, 1, 1 }, { 1, 0, 2 }, { 1, 1, 1 },
        { 1, 1, 1 }, { 1, 1, 0 }, { 1, 1, 1 }
    };

    public static QuanLyNgayMot Instance { get; private set; }

    [SerializeField] private int tienBanDau = 1000000;
    [SerializeField] private int tienThueNgayMot;
    [SerializeField] private Transform diemGiaoHang;
    [SerializeField] private Transform diemThuNgan;
    [SerializeField] private CuaTuDong cuaTuDong;
    [SerializeField] private Light matTroi;
    [SerializeField, Min(0f)] private float thoiGianTuDongMoToiThieu = 4f;
    [SerializeField, Min(0f)] private float thoiGianTuDongMoToiDa = 9f;

    private int soDu;
    private int chiPhiNhapHang;
    private int doanhThu;
    private long thuongNhiemVuNgay;
    private int soKhachDaTao;
    private int soKhachDaThanhToan;
    private float thoiGianTrongNgay;
    private float cuongDoMatTroiBanDau = 1f;
    private float huongMatTroiBanDau;
    private float thoiGianKhachKeTiep = 12f;
    private TrangThaiNgay trangThai = TrangThaiNgay.ChuanBi;
    private string thongBao = "Dùng máy tính đặt hàng, sau đó xếp hàng lên kệ.";
    private KhachHangNgayMot khachDangCho;
    private CustomerAI khachNpcDangThanhToan;
    private bool dangMoHoaDon;
    private int tongHoaDon;
    private int tienKhachDua;
    private int tienDaThoi;
    private int tienKhachNpcDua;
    private int tienDaThoiNpc;
    private long tongHoaDonNpc;
    private bool dangChinhGia;
    private ODatHang oDangChinhGia;
    private int giaDangChinh;
    private FirstPersonController dieuKhienNguoiChoi;
    private bool daThanhToanThue;
    private bool dangChoKhachKetThucNgay;
    private int ngayHienTai = 1;
    private float thoiGianChoTuDongMo;
    private Texture2D invoicePanelTexture;
    private Texture2D invoiceCardTexture;
    private Texture2D invoiceAccentTexture;
    private Texture2D invoiceButtonTexture;
    private Texture2D invoiceButtonHoverTexture;
    private GUIStyle invoicePanelStyle;
    private GUIStyle invoiceCardStyle;
    private GUIStyle invoiceHeadingStyle;
    private GUIStyle invoiceLabelStyle;
    private GUIStyle invoiceMoneyStyle;
    private GUIStyle invoiceButtonStyle;

    public int SoDu => soDu;
    public int DoanhThu => doanhThu;
    public int SoKhachDaThanhToan => soKhachDaThanhToan;
    public int TienThueConNo => daThanhToanThue ? 0 : Mathf.Max(0, tienThueNgayMot);
    public int CapCuaHang => EconomyManager.Instance != null ? EconomyManager.Instance.StoreLevel : 1;
    public int NgayHienTai => ngayHienTai;
    public long ThuongNhiemVuNgay => thuongNhiemVuNgay;
    public string GioHienTai => GioTrongNgay();
    public TrangThaiNgay TrangThaiHienTai => trangThai;
    private int TongKhachMucTieu => DayOneNpcBootstrap.Instance != null
        ? DayOneNpcBootstrap.Instance.SoKhachMucTieu
        : DonMauKhach.GetLength(0);
    public static bool DangDinhChi => Instance != null &&
        (Instance.dangChinhGia || Instance.trangThai == TrangThaiNgay.DangThanhToan);

    public void CapNhatThongBao(string noiDung)
    {
        thongBao = noiDung;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (GetComponent<QuanLyNhiemVu>() == null)
            gameObject.AddComponent<QuanLyNhiemVu>();
        GetComponent<QuanLyNhiemVu>()?.BatDauNgay(ngayHienTai, CapCuaHang);
        if (GetComponent<DayOneNpcBootstrap>() == null)
            gameObject.AddComponent<DayOneNpcBootstrap>();
        soDu = tienBanDau;
        thoiGianChoTuDongMo = UnityEngine.Random.Range(thoiGianTuDongMoToiThieu,
            Mathf.Max(thoiGianTuDongMoToiThieu, thoiGianTuDongMoToiDa));
        if (GetComponent<GameManager>() == null)
            gameObject.AddComponent<GameManager>();
        EconomyManager economy = GetComponent<EconomyManager>();
        if (economy == null) economy = gameObject.AddComponent<EconomyManager>();
        economy.DatSoDuKhoiTao(soDu);
        economy.Ngay = ngayHienTai;
        TimMatTroi();
        if (cuaTuDong == null)
            cuaTuDong = FindFirstObjectByType<CuaTuDong>();
        if (cuaTuDong == null)
        {
            GameObject nha = GameObject.Find("Nha");
            if (nha != null)
            {
                Transform[] cacThanhPhan = nha.GetComponentsInChildren<Transform>(true);
                foreach (Transform thanhPhan in cacThanhPhan)
                {
                    if (thanhPhan.name != "Cube.009") continue;
                    cuaTuDong = thanhPhan.GetComponent<CuaTuDong>();
                    if (cuaTuDong == null) cuaTuDong = thanhPhan.gameObject.AddComponent<CuaTuDong>();
                    break;
                }

                Rigidbody vatLyNha = nha.GetComponent<Rigidbody>();
                if (vatLyNha != null) vatLyNha.isKinematic = true;
            }
        }
        if (diemGiaoHang == null)
        {
            GameObject diemCoSan = GameObject.Find("DiemGiaoHang");
            if (diemCoSan != null) diemGiaoHang = diemCoSan.transform;
        }
        if (Camera.main != null)
            dieuKhienNguoiChoi = Camera.main.GetComponentInParent<FirstPersonController>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Destroy(invoicePanelTexture);
        Destroy(invoiceCardTexture);
        Destroy(invoiceAccentTexture);
        Destroy(invoiceButtonTexture);
        Destroy(invoiceButtonHoverTexture);
    }

    public static QuanLyNgayMot DamBaoTonTai()
    {
        if (Instance != null) return Instance;
        return new GameObject("Quan Ly Ngay Mot").AddComponent<QuanLyNgayMot>();
    }

    private void Update()
    {
        CapNhatMatTroi();
        if (trangThai != TrangThaiNgay.ChuanBi && trangThai != TrangThaiNgay.TongKet)
            thoiGianTrongNgay = Mathf.Min(480f, thoiGianTrongNgay + Time.unscaledDeltaTime);
        if (trangThai == TrangThaiNgay.DangMoCua && thoiGianTrongNgay >= 480f && !dangChoKhachKetThucNgay)
        {
            dangChoKhachKetThucNgay = true;
            DayOneNpcBootstrap.Instance?.StopDayCustomers();
            thongBao = "Đã đến 20:00. Cửa hàng đóng cửa, đang chờ khách rời quầy.";
        }
        if (dangChoKhachKetThucNgay && trangThai == TrangThaiNgay.DangMoCua &&
            DayOneNpcBootstrap.Instance != null && DayOneNpcBootstrap.Instance.ActiveCustomerCount == 0)
            ChotNgay();

        if (trangThai == TrangThaiNgay.ChuanBi && DemHangTrenKe() > 0 &&
            !MayTinhTuongTac.NguoiChoiDangMoMayTinh && !dangChinhGia)
        {
            thoiGianChoTuDongMo -= Time.unscaledDeltaTime;
            if (thoiGianChoTuDongMo <= 0f)
            {
                MoCuaHang();
                return;
            }
        }
        if (Keyboard.current == null) return;

        if (dangChinhGia)
        {
            XuLyChinhGia();
            return;
        }

        if (trangThai == TrangThaiNgay.ChuanBi)
        {
            if (Keyboard.current.oKey.wasPressedThisFrame)
                MoCuaHang();
            return;
        }

        if (trangThai == TrangThaiNgay.TongKet) return;

        if (trangThai == TrangThaiNgay.DangThanhToan)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame)
            {
                if (khachNpcDangThanhToan != null) HoanTatHoaDonNpc();
                else HoanTatHoaDon();
            }
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (khachNpcDangThanhToan != null) DongHoaDonNpc();
                else DongHoaDon();
            }
            return;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (dangMoHoaDon)
                HoanTatHoaDon();
            else if (dangChinhGia)
                XacNhanGia();
            else
                ThuTuongTac();
        }

        if (Keyboard.current.pKey.wasPressedThisFrame)
            BatDauChinhGia();

        if (Keyboard.current.qKey.wasPressedThisFrame)
            ThuMoHoaDonNpc();

    }

    public bool DatHang(List<MatHangDat> donHang, out string ketQua)
    {
        if (trangThai == TrangThaiNgay.TongKet)
        {
            ketQua = "Ngày đã kết thúc, không thể đặt thêm hàng.";
            return false;
        }

        int tongTien = 0;
        foreach (MatHangDat matHang in donHang)
            tongTien += matHang.soThung * matHang.giaVonMoiMon * matHang.soLuongMoiThung;

        if (donHang.Count == 0 || tongTien <= 0)
        {
            ketQua = "Hãy chọn ít nhất một thùng hàng.";
            return false;
        }
        if (tongTien > soDu)
        {
            ketQua = "Không đủ tiền. Số dư hiện tại: " + Tien(soDu);
            return false;
        }

        if (EconomyManager.Instance != null && !EconomyManager.Instance.Chi(tongTien, LoaiGiaoDich.NhapHang))
        {
            ketQua = "Không đủ tiền theo số dư cửa hàng.";
            return false;
        }

        soDu -= tongTien;
        chiPhiNhapHang += tongTien;
        GiaoHang(donHang);
        if (QuanLyNhiemVu.Instance != null)
            QuanLyNhiemVu.Instance.GhiDatHang();
        thongBao = "Hang da giao ngoai cua. Nhat thung bang E, nhan F mo nap, sau do nhin ke va nhan F de xep tung mon.";
        ketQua = "Đặt hàng thành công: " + Tien(tongTien) + ". Hàng đã giao.";
        return true;
    }

    private void MoCuaHang()
    {
        if (DemHangTrenKe() == 0)
        {
            thongBao = "Hay xep it nhat mot mat hang len ke truoc khi mo cua hang.";
            return;
        }

        trangThai = TrangThaiNgay.DangMoCua;
        dangChoKhachKetThucNgay = false;
        thoiGianTrongNgay = 0f;
        int level = CapCuaHang;
        tienThueNgayMot = ngayHienTai <= 1 ? 0 : level == 1 ? 140000 : level == 2 ? 430000 : 630000;
        if (EconomyManager.Instance != null) EconomyManager.Instance.Ngay = ngayHienTai;
        if (GameManager.Instance != null) GameManager.Instance.DatTrangThai(TrangThaiGame.DayRunning);
        CapNhatMatTroi();
        if (cuaTuDong != null) cuaTuDong.MoTamThoi(600f);
        DayOneNpcBootstrap.Instance?.StartDayOneCustomers();
        thongBao = "Cua hang da mo. Khach se chon ngau nhien mat hang tren ke; theo doi hang va muc tieu.";
    }

    public void GhiNhanKhachNpc(long amount, int quantity)
    {
        if ((trangThai != TrangThaiNgay.DangMoCua && trangThai != TrangThaiNgay.DangThanhToan) || amount <= 0 || quantity <= 0) return;
        doanhThu += (int)Math.Min(amount, (long)int.MaxValue);
        soDu += (int)Math.Min(amount, (long)int.MaxValue);
        soKhachDaThanhToan++;
        if (QuanLyNhiemVu.Instance != null) QuanLyNhiemVu.Instance.GhiThanhToan(amount);
        thongBao = $"NPC checkout completed. Served {soKhachDaThanhToan}/{TongKhachMucTieu} Day 1 customers.";
    }

    private void ThuMoHoaDonNpc()
    {
        CustomerAI customer = CheckoutQueueManager.Instance != null
            ? CheckoutQueueManager.Instance.CurrentCheckoutCustomer
            : null;
        if (trangThai != TrangThaiNgay.DangMoCua || customer == null ||
            !customer.IsWaitingForPlayerCheckout || customer.ShoppingCart == null ||
            customer.ShoppingCart.IsEmpty)
            return;

        khachNpcDangThanhToan = customer;
        tongHoaDonNpc = customer.ShoppingCart.TotalPrice;
        tienKhachNpcDua = Mathf.Max(0, Mathf.CeilToInt(tongHoaDonNpc / 50000f) * 50000);
        tienDaThoiNpc = 0;
        dangMoHoaDon = true;
        trangThai = TrangThaiNgay.DangThanhToan;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
    }

    private void ThemTienThoiNpc(int menhGia)
    {
        int canThoi = Mathf.Max(0, tienKhachNpcDua - (int)Math.Min(tongHoaDonNpc, int.MaxValue));
        if (tienDaThoiNpc + menhGia <= canThoi) tienDaThoiNpc += menhGia;
    }

    private void HoanTatHoaDonNpc()
    {
        if (khachNpcDangThanhToan == null)
        {
            DongHoaDonNpc();
            return;
        }

        int canThoi = Mathf.Max(0, tienKhachNpcDua - (int)Math.Min(tongHoaDonNpc, int.MaxValue));
        if (tienDaThoiNpc != canThoi)
        {
            thongBao = tienDaThoiNpc < canThoi
                ? "Chưa chọn đủ tiền thối cho khách."
                : "Đã chọn thừa tiền thối.";
            return;
        }

        if (!khachNpcDangThanhToan.CompletePlayerCheckout())
        {
            thongBao = "Không thể hoàn tất giao dịch; khách vẫn đang chờ tại quầy.";
            return;
        }

        thongBao = "Thanh toán thành công: " + Tien((int)Math.Min(tongHoaDonNpc, int.MaxValue)) +
            ". Tiền thối: " + Tien(canThoi) + ".";
        DongHoaDonNpc();
    }

    private void DongHoaDonNpc()
    {
        khachNpcDangThanhToan = null;
        dangMoHoaDon = false;
        tienKhachNpcDua = 0;
        tienDaThoiNpc = 0;
        tongHoaDonNpc = 0;
        trangThai = TrangThaiNgay.DangMoCua;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
    }
    private void ThuTuongTac()
    {
        Transform cameraNguoiChoi = Camera.main != null ? Camera.main.transform : null;
        if (cameraNguoiChoi == null) return;

        if (!Physics.Raycast(cameraNguoiChoi.position, cameraNguoiChoi.forward,
                out RaycastHit diemTrung, 2.5f, ~0, QueryTriggerInteraction.Collide))
            return;

        KhachHangNgayMot khach = diemTrung.collider.GetComponentInParent<KhachHangNgayMot>();
        if (khach != null && khach == khachDangCho)
            MoHoaDon(khach);
    }

    private void MoHoaDon(KhachHangNgayMot khach)
    {
        khachDangCho = khach;
        trangThai = TrangThaiNgay.DangThanhToan;
        dangMoHoaDon = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);

        tongHoaDon = TinhDon(khach.ThuTuKhach - 1);
        tienKhachDua = Mathf.Max(50000, ((tongHoaDon / 50000) + 1) * 50000);
        tienDaThoi = 0;
    }

    private void HoanTatHoaDon()
    {
        if (khachDangCho == null)
        {
            DongHoaDon();
            return;
        }

        int tienCanThoi = tienKhachDua - tongHoaDon;
        if (tienDaThoi != tienCanThoi)
        {
            thongBao = tienDaThoi < tienCanThoi
                ? "Chưa thối đủ tiền cho khách."
                : "Đã thối dư tiền cho khách.";
            return;
        }

        int doanhThuDon = BanDon(khachDangCho.ThuTuKhach - 1);
        doanhThu += doanhThuDon;
        soDu += doanhThuDon;
        EconomyManager.Instance?.Thu(doanhThuDon, LoaiGiaoDich.BanHang);
        soKhachDaThanhToan++;
        if (QuanLyNhiemVu.Instance != null)
            QuanLyNhiemVu.Instance.GhiThanhToan(doanhThuDon);
        Destroy(khachDangCho.gameObject);
        khachDangCho = null;
        dangMoHoaDon = false;
        trangThai = TrangThaiNgay.DangMoCua;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
        thongBao = "Thanh toán xong: " + Tien(doanhThuDon) + ". Tiền thối: " + Tien(tienKhachDua - doanhThuDon) + ".";
    }

    private void DongHoaDon()
    {
        dangMoHoaDon = false;
        trangThai = TrangThaiNgay.DangMoCua;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
    }

    private int TinhDon(int chiSoKhach)
    {
        int tong = 0;
        ODatHang[] cacO = FindObjectsByType<ODatHang>();
        string[] maSanPham = { "SUA", "NUOC_CAM", "SNACK" };
        for (int i = 0; i < maSanPham.Length; i++)
        {
            int conLaiCanTinh = DonMauKhach[chiSoKhach, i];
            foreach (ODatHang o in cacO)
            {
                if (o.MaSanPham != maSanPham[i] || conLaiCanTinh == 0) continue;
                int soMon = Mathf.Min(o.SoLuongHienTai, conLaiCanTinh);
                tong += soMon * o.GiaBanLe;
                conLaiCanTinh -= soMon;
            }
        }
        return tong;
    }

    private int BanDon(int chiSoKhach)
    {
        int tong = 0;
        string[] maSanPham = { "SUA", "NUOC_CAM", "SNACK" };
        ODatHang[] cacO = FindObjectsByType<ODatHang>();
        for (int i = 0; i < maSanPham.Length; i++)
        {
            int canMua = DonMauKhach[chiSoKhach, i];
            foreach (ODatHang o in cacO)
            {
                if (o.MaSanPham != maSanPham[i]) continue;
                while (canMua > 0 && o.BanMotMon(out int gia))
                {
                    tong += gia;
                    canMua--;
                }
                if (canMua == 0) break;
            }
        }
        return tong;
    }

    private void TaoKhach()
    {
        if (khachDangCho != null) return;
        Vector3 viTri = diemThuNgan != null ? diemThuNgan.position : ViTriMacDinhThuNgan();
        GameObject doiTuongKhach = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        doiTuongKhach.name = "Khách hàng";
        doiTuongKhach.transform.position = viTri;
        doiTuongKhach.transform.localScale = new Vector3(.45f, .9f, .45f);
        doiTuongKhach.GetComponent<Renderer>().material.color = new Color(.25f, .55f, .85f);
        khachDangCho = doiTuongKhach.AddComponent<KhachHangNgayMot>();
        khachDangCho.CaiDat(soKhachDaTao + 1);
        soKhachDaTao++;
        thoiGianKhachKeTiep += 55f;
        thongBao = "Khách mới đang chờ ở quầy. Nhìn khách và nhấn E.";
    }

    private Vector3 ViTriMacDinhThuNgan()
    {
        GameObject quay = GameObject.Find("quay");
        if (quay != null) return quay.transform.position + quay.transform.forward * 1.2f + Vector3.up;
        Transform cameraNguoiChoi = Camera.main != null ? Camera.main.transform : null;
        return cameraNguoiChoi != null
            ? cameraNguoiChoi.position + cameraNguoiChoi.forward * 2f
            : Vector3.up;
    }

    private void KhachRoiDi()
    {
        if (khachDangCho != null) Destroy(khachDangCho.gameObject);
        khachDangCho = null;
        thongBao = "Khách đã bỏ đi vì chờ quá lâu.";
        if (soKhachDaTao < DonMauKhach.GetLength(0))
            thoiGianKhachKeTiep = thoiGianTrongNgay + 8f;
    }

    private void ChotNgay()
    {
        trangThai = TrangThaiNgay.TongKet;
        if (!daThanhToanThue)
        {
            soDu -= tienThueNgayMot;
            EconomyManager.Instance?.TruTienThue(tienThueNgayMot);
            daThanhToanThue = true;
        }
        EconomyManager economy = EconomyManager.Instance;
        if (economy != null) economy.Ngay = ngayHienTai;
        thuongNhiemVuNgay = QuanLyNhiemVu.Instance != null
            ? QuanLyNhiemVu.Instance.ChotVaTraThuongCuoiNgay()
            : 0;
        if (thuongNhiemVuNgay > 0)
        {
            long balanceAfterReward = (long)soDu + thuongNhiemVuNgay;
            soDu = balanceAfterReward > int.MaxValue ? int.MaxValue : (int)balanceAfterReward;
            economy?.Thu(thuongNhiemVuNgay, LoaiGiaoDich.ThuongNhiemVu);
        }
        economy?.XetKetQuaNgay();
        if (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.DayRunning)
            GameManager.Instance.DatTrangThai(TrangThaiGame.DaySummary);
        thongBao = "Ngày 1 đã kết thúc.";
    }

    private void BatDauNgayTiepTheo(bool endless)
    {
        if (DayOneNpcBootstrap.Instance != null && !DayOneNpcBootstrap.Instance.ResetDailyRun())
        {
            thongBao = "Khách của ngày trước chưa rời hết cửa hàng.";
            return;
        }
        if (endless) EconomyManager.Instance?.BatCheDoVoTan();
        ngayHienTai++;
        if (EconomyManager.Instance != null) EconomyManager.Instance.Ngay = ngayHienTai;
        if (EconomyManager.Instance != null)
        {
            long balance = EconomyManager.Instance.SoDu;
            soDu = balance > int.MaxValue ? int.MaxValue : balance < int.MinValue ? int.MinValue : (int)balance;
        }
        doanhThu = 0;
        thuongNhiemVuNgay = 0;
        chiPhiNhapHang = 0;
        soKhachDaThanhToan = 0;
        soKhachDaTao = 0;
        thoiGianKhachKeTiep = 12f;
        thoiGianTrongNgay = 0f;
        thoiGianChoTuDongMo = UnityEngine.Random.Range(thoiGianTuDongMoToiThieu,
            Mathf.Max(thoiGianTuDongMoToiThieu, thoiGianTuDongMoToiDa));
        QuanLyNhiemVu.Instance?.BatDauNgay(ngayHienTai, CapCuaHang);
        dangChoKhachKetThucNgay = false;
        daThanhToanThue = false;
        trangThai = TrangThaiNgay.ChuanBi;
        if (GameManager.Instance != null) GameManager.Instance.DatTrangThai(TrangThaiGame.DayPrep);
        thongBao = "Ngày " + ngayHienTai + " bắt đầu. Bổ sung hàng trước khi mở cửa.";
    }

    public bool ThanhToanTienThue(out string ketQua)
    {
        if (trangThai == TrangThaiNgay.TongKet)
        {
            ketQua = "Ngày đã chốt sổ.";
            return false;
        }
        if (daThanhToanThue || tienThueNgayMot <= 0)
        {
            ketQua = "Hiện không có khoản thuế đến hạn.";
            return false;
        }

        soDu -= tienThueNgayMot;
        EconomyManager.Instance?.TruTienThue(tienThueNgayMot);
        daThanhToanThue = true;
        ketQua = "Đã thanh toán: " + Tien(tienThueNgayMot);
        thongBao = ketQua;
        return true;
    }

    private int DemHangTrenKe()
    {
        int tong = 0;
        foreach (ODatHang o in FindObjectsByType<ODatHang>()) tong += o.SoLuongHienTai;
        return tong;
    }

    private void BatDauChinhGia()
    {
        Transform cameraNguoiChoi = Camera.main != null ? Camera.main.transform : null;
        if (cameraNguoiChoi == null || !Physics.Raycast(cameraNguoiChoi.position, cameraNguoiChoi.forward,
                out RaycastHit diemTrung, 2.5f, ~0, QueryTriggerInteraction.Collide)) return;

        oDangChinhGia = diemTrung.collider.GetComponentInParent<ODatHang>();
        if (oDangChinhGia == null || oDangChinhGia.SoLuongHienTai == 0) return;
        giaDangChinh = oDangChinhGia.GiaBanLe;
        dangChinhGia = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void XuLyChinhGia()
    {
        if (Keyboard.current.upArrowKey.wasPressedThisFrame) giaDangChinh += 1000;
        if (Keyboard.current.downArrowKey.wasPressedThisFrame)
            giaDangChinh = Mathf.Max(oDangChinhGia != null ? oDangChinhGia.GiaVonMoiMon : 1000, giaDangChinh - 1000);
        if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame)
            XacNhanGia();
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            dangChinhGia = false;
            if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void XacNhanGia()
    {
        if (oDangChinhGia != null) oDangChinhGia.CaiDatGiaBan(giaDangChinh);
        if (oDangChinhGia != null && QuanLyNhiemVu.Instance != null)
            QuanLyNhiemVu.Instance.GhiDinhGia();
        dangChinhGia = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        thongBao = "Đã cập nhật giá bán: " + Tien(giaDangChinh) + ".";
    }

    private void GiaoHang(List<MatHangDat> donHang)
    {
        Vector3 gocGiao;
        Vector3 huongGiaoHang;
        if (cuaTuDong != null)
        {
            huongGiaoHang = cuaTuDong.HuongRaNgoai;
            gocGiao = cuaTuDong.ViTriCua + huongGiaoHang * 5f + Vector3.up * .2f;
        }
        else if (diemGiaoHang != null)
        {
            huongGiaoHang = diemGiaoHang.forward;
            gocGiao = diemGiaoHang.position;
        }
        else
        {
            GameObject nha = GameObject.Find("Nha");
            huongGiaoHang = nha != null ? nha.transform.forward : Vector3.forward;
            Vector3 viTriNha = nha != null ? nha.transform.position : Vector3.zero;
            gocGiao = viTriNha + huongGiaoHang * 5f + Vector3.up * .2f;
            Debug.LogWarning("Chua tim thay cua tu dong hoac DiemGiaoHang; dung vi tri du phong cach Nha 5 m.");
        }

        if (cuaTuDong != null) cuaTuDong.MoTamThoi(8f);
        huongGiaoHang = Vector3.ProjectOnPlane(huongGiaoHang, Vector3.up).normalized;
        if (huongGiaoHang.sqrMagnitude < .001f) huongGiaoHang = Vector3.forward;
        Vector3 huongNgang = Vector3.Cross(Vector3.up, huongGiaoHang).normalized;

        int tongSoThung = 0;
        foreach (MatHangDat matHang in donHang)
            tongSoThung += Mathf.Max(0, matHang.soThung);

        int viTriThung = 0;
        foreach (MatHangDat matHang in donHang)
        {
            for (int i = 0; i < Mathf.Max(0, matHang.soThung); i++)
            {
                GameObject thung = GameObject.CreatePrimitive(PrimitiveType.Cube);
                thung.name = "Thung " + matHang.ten;
                int cot = viTriThung % 3;
                int hang = viTriThung / 3;
                int soCotHang = Mathf.Min(3, tongSoThung - hang * 3);
                float lechNgang = (cot - (soCotHang - 1) * .5f) * .48f;
                thung.transform.position = gocGiao + huongNgang * lechNgang + huongGiaoHang * (hang * .42f);
                thung.transform.localScale = new Vector3(.4f, .32f, .32f);
                thung.layer = LayerMask.NameToLayer("TuongTac");
                if (thung.layer < 0) thung.layer = 0;
                thung.AddComponent<Rigidbody>();
                thung.AddComponent<ThungHang>().CaiDat(matHang.ma, matHang.ten,
                    matHang.giaVonMoiMon, matHang.giaBanLe, matHang.soLuongMoiThung, matHang.model);
                thung.GetComponent<Renderer>().material.color = MauTheoMa(matHang.ma);
                viTriThung++;
            }
        }
    }

    private void OnGUI()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh) return;

        GUI.skin.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GUIStyle kieu = new GUIStyle(GUI.skin.label);
        kieu.fontSize = 20;
        kieu.normal.textColor = Color.white;
        GUI.Label(new Rect(18, 16, 440, 30), "Tiền: " + Tien(soDu), kieu);

        if (dangChinhGia)
        {
            VeChinhGia(kieu);
            return;
        }

        if (trangThai == TrangThaiNgay.ChuanBi)
        {
            string goiY = thongBao + "  [O] Mở ngay | Tự mở sau khi có hàng trên kệ";
            Transform cameraNguoiChoi = Camera.main != null ? Camera.main.transform : null;
            if (cameraNguoiChoi != null && Physics.Raycast(cameraNguoiChoi.position, cameraNguoiChoi.forward,
                    out RaycastHit diemTrung, 2.5f, ~0, QueryTriggerInteraction.Collide))
            {
                ODatHang o = diemTrung.collider.GetComponentInParent<ODatHang>();
                if (o != null && o.SoLuongHienTai > 0)
                    goiY += "  |  Giá: " + Tien(o.GiaBanLe) + "  [P] Chỉnh giá";
            }
            GUI.Label(new Rect(18, 46, 1200, 30), goiY, kieu);
            return;
        }

        if (trangThai == TrangThaiNgay.TongKet)
        {
            VeTongKet(kieu);
            return;
        }

        long nextLevelTarget = CapCuaHang == 1 ? 800000L : CapCuaHang == 2 ? 3500000L : 0L;
        string levelText = nextLevelTarget > 0 && EconomyManager.Instance != null
            ? " | Cấp " + CapCuaHang + "  Doanh thu: " + Tien(EconomyManager.Instance.TotalLifetimeRevenue) + "/" + Tien(nextLevelTarget)
            : " | Cấp " + CapCuaHang;
        GUI.Label(new Rect(18, 46, 1200, 30), "Ngày " + ngayHienTai + " | " + GioTrongNgay() + " | " + (dangChoKhachKetThucNgay ? "ĐÃ ĐÓNG CỬA" : "ĐANG MỞ CỬA") + levelText, kieu);
        GUI.Label(new Rect(18, 76, 1100, 30), thongBao, kieu);

        if (trangThai == TrangThaiNgay.DangThanhToan)
        {
            if (khachNpcDangThanhToan != null) VeHoaDonNpc(kieu);
            else if (khachDangCho != null) VeHoaDon(kieu);
            return;
        }

        CustomerAI khachDenQuay = CheckoutQueueManager.Instance != null
            ? CheckoutQueueManager.Instance.CurrentCheckoutCustomer
            : null;
        if (trangThai == TrangThaiNgay.DangMoCua && khachDenQuay != null &&
            khachDenQuay.IsWaitingForPlayerCheckout)
        {
            GUIStyle prompt = new GUIStyle(kieu)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 24,
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(Screen.width * .25f, Screen.height * .82f,
                Screen.width * .5f, 48f), "[Q] Thanh toán cho " + khachDenQuay.name, prompt);
        }

    }

    private void VeHoaDonNpc(GUIStyle labelStyle)
    {
        if (khachNpcDangThanhToan == null || khachNpcDangThanhToan.ShoppingCart == null) return;
        TaoStyleHoaDonNeuCan();
        NPCCart cart = khachNpcDangThanhToan.ShoppingCart;
        float width = Mathf.Min(900f, Screen.width - 40f);
        float height = 590f;
        Rect panel = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
        GUI.Box(panel, GUIContent.none, invoicePanelStyle);
        GUI.DrawTexture(new Rect(panel.x + 18f, panel.y + 18f, 5f, height - 36f), invoiceAccentTexture);
        GUI.Label(new Rect(panel.x + 32f, panel.y + 20f, width - 64f, 38f), "THANH TOÁN ĐƠN HÀNG", invoiceHeadingStyle);
        GUI.Label(new Rect(panel.x + 34f, panel.y + 61f, width - 68f, 28f), "Khách: " + khachNpcDangThanhToan.name, invoiceLabelStyle);
        GUI.Box(new Rect(panel.x + 28f, panel.y + 91f, width - 56f, 190f), GUIContent.none, invoiceCardStyle);
        GUI.Label(new Rect(panel.x + 42f, panel.y + 100f, width * .4f, 30f), "Mặt hàng", invoiceLabelStyle);
        GUI.Label(new Rect(panel.x + width * .49f, panel.y + 100f, width * .1f, 30f), "SL", invoiceLabelStyle);
        GUI.Label(new Rect(panel.x + width * .61f, panel.y + 100f, width * .17f, 30f), "Đơn giá", invoiceLabelStyle);
        GUI.Label(new Rect(panel.x + width * .8f, panel.y + 100f, width * .18f, 30f), "Thành tiền", invoiceLabelStyle);

        float rowY = panel.y + 138f;
        foreach (NPCCartItem item in cart.CartItems)
        {
            if (item == null || item.product == null) continue;
            GUI.Label(new Rect(panel.x + 42f, rowY, width * .4f, 30f), item.product.TenSanPham, invoiceLabelStyle);
            GUI.Label(new Rect(panel.x + width * .49f, rowY, width * .1f, 30f), "x" + item.quantity, invoiceLabelStyle);
            GUI.Label(new Rect(panel.x + width * .61f, rowY, width * .17f, 30f), Tien(item.unitPrice), invoiceLabelStyle);
            GUI.Label(new Rect(panel.x + width * .8f, rowY, width * .18f, 30f), Tien(item.TotalPrice), invoiceLabelStyle);
            rowY += 34f;
        }

        long changeLong = Math.Max(0L, (long)tienKhachNpcDua - tongHoaDonNpc);
        int changeDue = (int)Math.Min(changeLong, int.MaxValue);
        GUI.Box(new Rect(panel.x + 28f, panel.y + 288f, width - 56f, 108f), GUIContent.none, invoiceCardStyle);
        GUI.Label(new Rect(panel.x + 44f, panel.y + 296f, width - 88f, 32f), "TỔNG ĐƠN: " + Tien(tongHoaDonNpc), invoiceMoneyStyle);
        GUI.Label(new Rect(panel.x + 44f, panel.y + 330f, width - 88f, 28f), "Khách đưa: " + Tien(tienKhachNpcDua), invoiceLabelStyle);
        GUI.Label(new Rect(panel.x + 44f, panel.y + 360f, width - 88f, 30f), "Tiền thối cần trả: " + Tien(changeDue) + "    |    Đã chọn: " + Tien(tienDaThoiNpc), invoiceMoneyStyle);

        int[] denominations = { 1000, 2000, 5000, 10000, 20000, 50000, 100000 };
        for (int i = 0; i < denominations.Length; i++)
        {
            int column = i % 4;
            int row = i / 4;
            float buttonWidth = (width - 80f) / 4f;
            Rect button = new Rect(panel.x + 28f + column * (buttonWidth + 8f), panel.y + 410f + row * 48f, buttonWidth, 40f);
            if (GUI.Button(button, "+ " + Tien(denominations[i]), invoiceButtonStyle)) ThemTienThoiNpc(denominations[i]);
        }

        if (GUI.Button(new Rect(panel.x + 28f, panel.y + 512f, width * .22f, 48f), "Xóa tiền thối", invoiceButtonStyle)) tienDaThoiNpc = 0;
        if (GUI.Button(new Rect(panel.x + width * .27f, panel.y + 512f, width * .42f, 48f), "XÁC NHẬN  [ENTER]", invoiceButtonStyle)) HoanTatHoaDonNpc();
        if (GUI.Button(new Rect(panel.x + width * .72f, panel.y + 512f, width * .25f, 48f), "ĐÓNG  [ESC]", invoiceButtonStyle)) DongHoaDonNpc();
    }

    private void TaoStyleHoaDonNeuCan()
    {
        if (invoicePanelStyle != null) return;
        invoicePanelTexture = TaoTexture(new Color32(14, 25, 38, 250));
        invoiceCardTexture = TaoTexture(new Color32(26, 43, 59, 255));
        invoiceAccentTexture = TaoTexture(new Color32(72, 201, 190, 255));
        invoiceButtonTexture = TaoTexture(new Color32(35, 91, 112, 255));
        invoiceButtonHoverTexture = TaoTexture(new Color32(49, 125, 145, 255));

        Font readableFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        invoicePanelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = invoicePanelTexture, textColor = Color.white },
            border = new RectOffset(14, 14, 14, 14),
            padding = new RectOffset(16, 16, 12, 12)
        };
        invoiceCardStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = invoiceCardTexture, textColor = Color.white },
            border = new RectOffset(10, 10, 10, 10)
        };
        invoiceHeadingStyle = new GUIStyle(GUI.skin.label)
        {
            font = readableFont,
            fontSize = 25,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(120, 232, 220, 255) }
        };
        invoiceLabelStyle = new GUIStyle(GUI.skin.label)
        {
            font = readableFont,
            fontSize = 18,
            normal = { textColor = new Color32(236, 243, 248, 255) }
        };
        invoiceMoneyStyle = new GUIStyle(invoiceLabelStyle)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color32(255, 218, 120, 255) }
        };
        invoiceButtonStyle = new GUIStyle(GUI.skin.button)
        {
            font = readableFont,
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { background = invoiceButtonTexture, textColor = Color.white },
            hover = { background = invoiceButtonHoverTexture, textColor = Color.white },
            active = { background = invoiceAccentTexture, textColor = Color.white },
            padding = new RectOffset(8, 8, 6, 6)
        };
    }

    private static Texture2D TaoTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
    private void VeHoaDon(GUIStyle kieu)
    {
        Rect khung = new Rect(Screen.width * .27f, Screen.height * .18f, Screen.width * .46f, 500);
        GUI.Box(khung, "HÓA ĐƠN THANH TOÁN");
        GUI.Label(new Rect(khung.x + 24, khung.y + 60, khung.width - 48, 36),
            "Khách " + khachDangCho.ThuTuKhach + "  |  Tổng đơn: " + Tien(tongHoaDon), kieu);
        GUI.Label(new Rect(khung.x + 24, khung.y + 100, khung.width - 48, 36),
            "Khách đưa: " + Tien(tienKhachDua), kieu);
        GUI.Label(new Rect(khung.x + 24, khung.y + 140, khung.width - 48, 36),
            "Tiền thối cần: " + Tien(tienKhachDua - tongHoaDon) + "  |  Đã chọn: " + Tien(tienDaThoi), kieu);

        int[] menhGia = { 1000, 2000, 5000, 10000, 20000, 50000, 100000 };
        for (int i = 0; i < menhGia.Length; i++)
        {
            int cot = i % 4;
            int hang = i / 4;
            Rect nutTien = new Rect(khung.x + 24 + cot * (khung.width - 64) / 4,
                khung.y + 195 + hang * 58, (khung.width - 80) / 4, 48);
            if (GUI.Button(nutTien, "+ " + Tien(menhGia[i])))
                ThemTienThoi(menhGia[i]);
        }

        if (GUI.Button(new Rect(khung.x + 24, khung.y + 330, khung.width - 48, 44), "BỎ CÁC TỜ ĐÃ CHỌN"))
            tienDaThoi = 0;
        if (GUI.Button(new Rect(khung.x + 24, khung.y + 390, khung.width - 48, 54), "XÁC NHẬN THANH TOÁN  [ENTER]"))
            HoanTatHoaDon();
    }

    private void ThemTienThoi(int menhGia)
    {
        int tienCanThoi = tienKhachDua - tongHoaDon;
        if (tienDaThoi + menhGia <= tienCanThoi)
            tienDaThoi += menhGia;
    }

    private void VeChinhGia(GUIStyle kieu)
    {
        Rect khung = new Rect(Screen.width * .36f, Screen.height * .35f, Screen.width * .28f, 170);
        GUI.Box(khung, "ĐIỀU CHỈNH GIÁ BÁN");
        GUI.Label(new Rect(khung.x + 20, khung.y + 55, khung.width - 40, 34),
            Tien(giaDangChinh) + "   [↑/↓] mỗi lần 1.000 đ", kieu);
        GUI.Label(new Rect(khung.x + 20, khung.y + 95, khung.width - 40, 34), "[ENTER] Lưu     [ESC] Hủy", kieu);
    }

    private void VeTongKet(GUIStyle kieu)
    {
        Rect khung = new Rect(Screen.width * .3f, Screen.height * .14f, Screen.width * .4f, 500);
        GUI.Box(khung, "TỔNG KẾT NGÀY " + ngayHienTai);
        int giaTriTon = 0;
        foreach (ODatHang o in FindObjectsByType<ODatHang>())
            foreach (SanPhamHangHoa sanPham in o.GetComponentsInChildren<SanPhamHangHoa>())
                giaTriTon += sanPham.GiaVon;
        foreach (ThungHang thung in FindObjectsByType<ThungHang>())
            giaTriTon += thung.GiaVonMoiMon * thung.SoLuongConLai;

        GUI.Label(new Rect(khung.x + 28, khung.y + 56, khung.width - 56, 32), "Customers served: " + soKhachDaThanhToan + "/" + TongKhachMucTieu, kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 94, khung.width - 56, 32), "Doanh thu: " + Tien(doanhThu), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 132, khung.width - 56, 32), "Tiền nhập hàng: " + Tien(chiPhiNhapHang), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 170, khung.width - 56, 32), "Tiền thuê: " + Tien(tienThueNgayMot), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 208, khung.width - 56, 32), "Dòng tiền ròng: " + Tien(doanhThu - chiPhiNhapHang - tienThueNgayMot), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 246, khung.width - 56, 32), "Tồn kho theo giá vốn: " + Tien(giaTriTon), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 284, khung.width - 56, 32), "Tiền mặt cuối ngày: " + Tien(soDu), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 330, khung.width - 56, 32), "Ngày " + ngayHienTai + " kết thúc.", kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 362, khung.width - 56, 30), "Thưởng mục tiêu: +" + Tien(thuongNhiemVuNgay), kieu);
        TrangThaiGame state = GameManager.Instance != null ? GameManager.Instance.TrangThai : TrangThaiGame.DaySummary;
        if (state == TrangThaiGame.Victory)
        {
            if (GUI.Button(new Rect(khung.x + 28, khung.y + 410, khung.width - 56, 48), "TIẾP TỤC CHẾ ĐỘ VÔ TẬN"))
                BatDauNgayTiepTheo(true);
        }
        else if (state == TrangThaiGame.GameOver)
        {
            GUI.Label(new Rect(khung.x + 28, khung.y + 408, khung.width - 56, 48), "CỬA HÀNG ĐÃ PHÁ SẢN", kieu);
        }
        else if (GUI.Button(new Rect(khung.x + 28, khung.y + 410, khung.width - 56, 48), "BẮT ĐẦU NGÀY " + (ngayHienTai + 1)))
        {
            BatDauNgayTiepTheo(false);
        }
    }

    private string GioTrongNgay()
    {
        int tongPhut = 8 * 60 + Mathf.FloorToInt(thoiGianTrongNgay / 480f * 12f * 60f);
        return (tongPhut / 60).ToString("00") + ":" + (tongPhut % 60).ToString("00");
    }

    private void TimMatTroi()
    {
        if (matTroi == null) matTroi = RenderSettings.sun;
        if (matTroi == null)
        {
            foreach (Light ungVien in FindObjectsByType<Light>())
            {
                if (ungVien.type != LightType.Directional) continue;
                matTroi = ungVien;
                break;
            }
        }

        if (matTroi != null)
        {
            cuongDoMatTroiBanDau = matTroi.intensity;
            huongMatTroiBanDau = matTroi.transform.eulerAngles.y;
        }
    }

    private void CapNhatMatTroi()
    {
        if (matTroi == null) return;

        float phanNgay = Mathf.Clamp01(thoiGianTrongNgay / 480f);
        float doCaoMatTroi = Mathf.Sin(phanNgay * Mathf.PI);
        float gocMatTroi = Mathf.Lerp(0f, 180f, phanNgay);
        matTroi.transform.rotation = Quaternion.Euler(gocMatTroi, huongMatTroiBanDau, 0f);
        matTroi.intensity = cuongDoMatTroiBanDau * Mathf.Lerp(.35f, 1f, doCaoMatTroi);
        matTroi.color = Color.Lerp(new Color(1f, .68f, .42f), Color.white,
            Mathf.SmoothStep(0f, .65f, doCaoMatTroi));
    }

    private static string Tien(int gia) => gia.ToString("N0") + " đ";
    private static string Tien(long gia) => gia.ToString("N0") + " đ";

    private static Color MauTheoMa(string ma)
    {
        switch (ma)
        {
            case "SUA": return new Color(.88f, .78f, .48f);
            case "NUOC_CAM": return new Color(1f, .42f, .06f);
            case "SNACK": return new Color(.83f, .18f, .12f);
            default: return new Color(.55f, .38f, .23f);
        }
    }
}
