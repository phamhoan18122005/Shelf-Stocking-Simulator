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

    [SerializeField] private int tienBanDau = 800000;
    [SerializeField] private int tienThueNgayMot;
    [SerializeField] private Transform diemGiaoHang;
    [SerializeField] private Transform diemThuNgan;
    [SerializeField] private CuaTuDong cuaTuDong;
    [SerializeField] private Light matTroi;
    [SerializeField] private float khoangCachThanhToan = 3f; // người chơi phải đứng trong bán kính này quanh khách ở quầy mới bấm Q được

    private int soDu;
    private int chiPhiNhapHang;
    private int chiPhiMuaKe;
    private int doanhThu;
    private long thuongNhiemVuNgay;
    private long tienVayNgay;
    private long traNoNgay;
    private long vanHanhNgay;
    private long tienMuaDiemNgay;
    private float diemTruNgay, diemHoiNgay;
    private EconomyManager ecoDaDangKy;
    private int soKhachDaTao;
    private int soKhachDaThanhToan;
    private int soKhachBoVe;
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
    private Vector2 cuonHoaDonNpc;
    private readonly Dictionary<NPCCartItem, int> daQuetNpc = new Dictionary<NPCCartItem, int>(); // GDD: quét từng món
    private bool dangChinhGia;
    private string chuoiGia = "";
    private bool hetNgay; // khách đã về hết sau 20:00: người chơi tự nhấn Enter để chốt ngày // ô nhập giá: người chơi gõ số trực tiếp
    private ODatHang oDangChinhGia;
    private int giaDangChinh;
    private FirstPersonController dieuKhienNguoiChoi;
    private ItemPickUp nhatDo;
    private bool daThanhToanThue;
    private bool dangChoKhachKetThucNgay;
    private int ngayHienTai = 1;
    private int capVuaLen; // > 0: lần chốt ngày vừa rồi lên cấp này
    private string thongTinNgayMai = ""; // dòng lên cấp / mở khóa / tiền thuê ngày mai trên bảng tổng kết
    private Texture2D invoicePanelTexture;
    private Texture2D invoiceCardTexture;
    private Texture2D invoiceAccentTexture;
    private Texture2D invoiceButtonTexture;
    private Texture2D invoiceButtonHoverTexture;
    private Texture2D invoiceConfirmTexture;
    private GUIStyle invoiceConfirmStyle;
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
    public float ThoiGianTrongNgay => thoiGianTrongNgay; // 0..480

    // Tên cửa hàng người chơi đặt khi chơi mới; static để còn nguyên khi nạp lại scene (Chơi lại từ đầu)
    public const string TenMacDinh = "Cửa hàng của tôi";
    public const int DoDaiTenToiDa = 24;
    private static string tenCuaHang = TenMacDinh;
    public static string TenCuaHang => tenCuaHang;
    public static event Action<string> OnDoiTenCuaHang;

    public static void DatTenCuaHang(string ten)
    {
        ten = string.IsNullOrWhiteSpace(ten) ? TenMacDinh : ten.Trim();
        if (ten.Length > DoDaiTenToiDa) ten = ten.Substring(0, DoDaiTenToiDa);
        tenCuaHang = ten;
        OnDoiTenCuaHang?.Invoke(ten);
    }
    public long ThuongNhiemVuNgay => thuongNhiemVuNgay;
    /// <summary>Đang mở bảng thanh toán / chỉnh giá: các tương tác khác (máy tính...) phải nhường.</summary>
    public bool DangBan => trangThai == TrangThaiNgay.DangThanhToan || dangChinhGia || dangMoHoaDon;
    public string GioHienTai => GioTrongNgay();
    public TrangThaiNgay TrangThaiHienTai => trangThai;
    private int TongKhachMucTieu => DayOneNpcBootstrap.Instance != null
        ? DayOneNpcBootstrap.Instance.SoKhachMucTieu
        : DonMauKhach.GetLength(0);
    public static bool DangDinhChi => MenuGame.DangMo || Instance != null &&
        (Instance.dangChinhGia || Instance.trangThai == TrangThaiNgay.DangThanhToan);

    public void CapNhatThongBao(string noiDung)
    {
        thongBao = noiDung;
    }

    private float hetBaoLoi;

    /// <summary>GDD 5.1: ô đầy / sai loại / giá dưới vốn: chữ đỏ nhấp nháy và âm từ chối.</summary>
    public void BaoLoi(string noiDung)
    {
        thongBao = noiDung;
        hetBaoLoi = Time.unscaledTime + 2.5f;
        AmThanhGame.Phat(LoaiAmThanh.TuChoi);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CustomerAI.OnKhachBoVe += GhiKhachBoVe;
        if (GetComponent<QuanLyNhiemVu>() == null)
            gameObject.AddComponent<QuanLyNhiemVu>();
        GetComponent<QuanLyNhiemVu>()?.BatDauNgay(ngayHienTai, CapCuaHang);
        if (GetComponent<DayOneNpcBootstrap>() == null)
            gameObject.AddComponent<DayOneNpcBootstrap>();
        if (GetComponent<AmThanhGame>() == null) gameObject.AddComponent<AmThanhGame>();
        if (GetComponent<MenuGame>() == null) gameObject.AddComponent<MenuGame>();
        if (GetComponent<NhanGiaKe>() == null) gameObject.AddComponent<NhanGiaKe>();
        if (GetComponent<QuanLyKe>() == null) gameObject.AddComponent<QuanLyKe>();
        if (GetComponent<NguoiDiDuong>() == null) gameObject.AddComponent<NguoiDiDuong>();
        soDu = (int)EconomyManager.TienDau(tienBanDau);
        if (GetComponent<GameManager>() == null)
            gameObject.AddComponent<GameManager>();
        EconomyManager economy = GetComponent<EconomyManager>();
        if (economy == null) economy = gameObject.AddComponent<EconomyManager>();
        economy.DatSoDuKhoiTao(soDu);
        economy.Ngay = ngayHienTai;
        ecoDaDangKy = economy;
        economy.OnTruDiemHanhVi += BaoTruDiemHanhVi;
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
        nhatDo = FindAnyObjectByType<ItemPickUp>();
    }

    private void GhiKhachBoVe()
    {
        if (trangThai == TrangThaiNgay.DangMoCua || trangThai == TrangThaiNgay.DangThanhToan) soKhachBoVe++;
    }

    private void BaoTruDiemHanhVi(float diem, string lyDo)
    {
        AmThanhGame.Phat(LoaiAmThanh.TuChoi);
        EconomyManager eco = EconomyManager.Instance;
        thongBao = "-" + diem.ToString("0.#").Replace('.', ',') + " điểm hành vi: " + lyDo + ". Còn " + (eco != null ? eco.DiemHanhVi.ToString("0.#").Replace('.', ',') : "?") + "/5"
            + (eco != null && eco.DiemHanhVi <= 2f && !eco.MatGiayPhep ? " — sắp bị thu hồi giấy phép! Mua lại điểm ở máy tính, tab Ngân hàng." : ".");
    }

    /// <summary>Mua 1 điểm hành vi (tab Ngân hàng trên máy tính).</summary>
    public bool MuaDiemHanhVi(out string ketQua)
    {
        EconomyManager eco = EconomyManager.Instance;
        ketQua = "";
        if (eco == null) return false;
        if (trangThai == TrangThaiNgay.TongKet)
        {
            ketQua = "Ngày đã chốt sổ, hãy mua vào ngày mai.";
            return false;
        }
        if (!eco.MuaDiemHanhVi(out long gia))
        {
            AmThanhGame.Phat(LoaiAmThanh.TuChoi);
            ketQua = eco.DiemHanhVi > EconomyManager.DiemHanhViToiDa - 1f
                ? "Điểm hành vi đang " + eco.DiemHanhVi.ToString("0.#").Replace('.', ',') + "/5, chưa cần mua."
                : "Không đủ tiền: cần " + Tien(gia) + " cho 1 điểm.";
            return false;
        }
        soDu = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, eco.SoDu));
        tienMuaDiemNgay += gia;
        AmThanhGame.Phat(LoaiAmThanh.ThuTien);
        ketQua = "Đã mua 1 điểm hành vi (" + Tien(gia) + "). Hiện có " + eco.DiemHanhVi.ToString("0.#").Replace('.', ',') + "/5.";
        thongBao = ketQua;
        return true;
    }

    private void OnDestroy()
    {
        CustomerAI.OnKhachBoVe -= GhiKhachBoVe;
        if (ecoDaDangKy != null) ecoDaDangKy.OnTruDiemHanhVi -= BaoTruDiemHanhVi;
        if (Instance == this) Instance = null;
        Destroy(invoicePanelTexture);
        Destroy(invoiceCardTexture);
        Destroy(invoiceAccentTexture);
        Destroy(invoiceButtonTexture);
        Destroy(invoiceButtonHoverTexture);
        Destroy(invoiceConfirmTexture);
    }

    public static QuanLyNgayMot DamBaoTonTai()
    {
        if (Instance != null) return Instance;
        return new GameObject("Quan Ly Ngay Mot").AddComponent<QuanLyNgayMot>();
    }

    private void Update()
    {
        if (MenuGame.DangMo) return; // tạm dừng: đồng hồ ngày chạy theo unscaled time nên phải dừng tay
        CapNhatMatTroi();
        if (trangThai != TrangThaiNgay.ChuanBi && trangThai != TrangThaiNgay.TongKet)
            thoiGianTrongNgay = Mathf.Min(480f, thoiGianTrongNgay + Time.unscaledDeltaTime * EconomyManager.TocDoNgay);
        if (trangThai == TrangThaiNgay.DangMoCua && thoiGianTrongNgay >= 480f && !dangChoKhachKetThucNgay)
        {
            dangChoKhachKetThucNgay = true;
            DayOneNpcBootstrap.Instance?.StopDayCustomers();
            thongBao = "Đã đến 20:00. Cửa hàng đóng cửa, đang chờ khách rời quầy.";
        }
        if (dangChoKhachKetThucNgay && !hetNgay && trangThai == TrangThaiNgay.DangMoCua &&
            DayOneNpcBootstrap.Instance != null && DayOneNpcBootstrap.Instance.ActiveCustomerCount == 0)
        {
            hetNgay = true;
            AmThanhGame.Phat(LoaiAmThanh.Chuong);
            thongBao = "Hết giờ làm việc. Nhấn Enter khi bạn muốn kết thúc ngày.";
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
            if (Keyboard.current.pKey.wasPressedThisFrame)
                BatDauChinhGia();
            return;
        }

        if (trangThai == TrangThaiNgay.TongKet)
        {
            // Enter = sang ngày mới (cùng việc với nút trên bảng tổng kết); phá sản thì phải bấm chơi lại
            TrangThaiGame tt = GameManager.Instance != null ? GameManager.Instance.TrangThai : TrangThaiGame.DaySummary;
            if (Keyboard.current.enterKey.wasPressedThisFrame && tt != TrangThaiGame.GameOver)
                BatDauNgayTiepTheo(tt == TrangThaiGame.Victory);
            return;
        }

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

        if (hetNgay && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            ChotNgay();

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
            AmThanhGame.Phat(LoaiAmThanh.TuChoi);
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
        AmThanhGame.Phat(LoaiAmThanh.ThuTien);
        if (QuanLyNhiemVu.Instance != null)
            QuanLyNhiemVu.Instance.GhiDatHang();
        thongBao = "Hàng đã giao ngoài cửa. Nhặt thùng bằng E, nhấn F mở nắp, rồi nhìn kệ và nhấn F để xếp từng món.";
        ketQua = "Đặt hàng thành công: " + Tien(tongTien) + ". Hàng đã giao.";
        return true;
    }

    /// <summary>GDD 6.2: tiền mua kệ trừ vào dòng tiền ngày. Không cho mua lúc đã chốt sổ.</summary>
    public bool ChiMuaKe(int gia, out string ketQua)
    {
        ketQua = "";
        if (trangThai == TrangThaiNgay.TongKet)
        {
            ketQua = "Ngày đã kết thúc, hãy mua kệ vào ngày mai.";
            return false;
        }
        if (gia > soDu || EconomyManager.Instance != null && !EconomyManager.Instance.Chi(gia, LoaiGiaoDich.MuaKe))
        {
            AmThanhGame.Phat(LoaiAmThanh.TuChoi);
            ketQua = "Không đủ tiền mua kệ (" + Tien(gia) + "). Số dư: " + Tien(soDu);
            return false;
        }
        soDu -= gia;
        chiPhiMuaKe += gia;
        AmThanhGame.Phat(LoaiAmThanh.ThuTien);
        return true;
    }

    /// <summary>Hủy mua kệ khi chưa đặt xuống: trả lại tiền.</summary>
    public void HoanTienKe(int gia)
    {
        if (gia <= 0) return;
        soDu += gia;
        chiPhiMuaKe = Mathf.Max(0, chiPhiMuaKe - gia);
        EconomyManager.Instance?.Thu(gia, LoaiGiaoDich.MuaKe);
    }

    private void MoCuaHang()
    {
        if (QuanLyKe.DangDiChuyenKe)
        {
            BaoLoi("Hãy đặt kệ đang cầm xuống trước khi mở cửa hàng.");
            return;
        }
        if (DemHangTrenKe() == 0)
        {
            BaoLoi("Hãy xếp ít nhất một mặt hàng lên kệ trước khi mở cửa hàng.");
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
        DayOneNpcBootstrap.Instance?.StartDayOneCustomers();
        AmThanhGame.Phat(LoaiAmThanh.Chuong);
        LuuGame(); // tự lưu lúc mở cửa (thoát qua menu thì lưu lại đúng thời điểm thoát)
        thongBao = "Cửa hàng đã mở. Khách sẽ chọn mặt hàng trên kệ; theo dõi hàng và mục tiêu.";
    }

    /// <summary>Tab NGÂN HÀNG trên máy tính gọi.</summary>
    public bool VayNganHang(out string ketQua)
    {
        EconomyManager eco = EconomyManager.Instance;
        ketQua = "";
        if (eco == null) return false;
        if (trangThai == TrangThaiNgay.TongKet)
        {
            ketQua = "Ngày đã chốt sổ, hãy vay vào ngày mai.";
            return false;
        }
        if (!eco.Vay(out long tien))
        {
            AmThanhGame.Phat(LoaiAmThanh.TuChoi);
            ketQua = "Đang trả góp khoản vay cũ (còn " + Tien(eco.NoConLai) + "). Trả xong mới vay tiếp được.";
            return false;
        }
        soDu = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, eco.SoDu));
        tienVayNgay += tien;
        AmThanhGame.Phat(LoaiAmThanh.ThuTien);
        ketQua = "Đã vay " + Tien(tien) + ". Trả góp " + Tien(eco.KyTraTiepTheo) + " mỗi tối trong " + EconomyManager.SoKyTraGop + " ngày (lãi " + (int)(EconomyManager.LaiSuat * 100) + "%).";
        thongBao = ketQua;
        return true;
    }

    public void GhiNhanKhachNpc(long amount, int quantity)
    {
        if ((trangThai != TrangThaiNgay.DangMoCua && trangThai != TrangThaiNgay.DangThanhToan) || amount <= 0 || quantity <= 0) return;
        doanhThu += (int)Math.Min(amount, (long)int.MaxValue);
        soDu += (int)Math.Min(amount, (long)int.MaxValue);
        soKhachDaThanhToan++;
        if (QuanLyNhiemVu.Instance != null) QuanLyNhiemVu.Instance.GhiThanhToan(amount);
        thongBao = "Đã phục vụ " + soKhachDaThanhToan + "/" + TongKhachMucTieu + " khách hôm nay.";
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
        if (!GanKhachOQuay(customer))
        {
            BaoLoi("Hãy đến gần quầy thu ngân để thanh toán.");
            return;
        }
        if (DangCamDo())
        {
            BaoLoi("Hãy đặt đồ đang cầm xuống trước khi thanh toán.");
            return;
        }

        khachNpcDangThanhToan = customer;
        customer.BatDauQuet();
        tongHoaDonNpc = customer.ShoppingCart.TotalPrice;
        tienKhachNpcDua = Mathf.Max(0, Mathf.CeilToInt(tongHoaDonNpc / 50000f) * 50000);
        tienDaThoiNpc = 0;
        daQuetNpc.Clear();
        cuonHoaDonNpc = Vector2.zero;
        dangMoHoaDon = true;
        trangThai = TrangThaiNgay.DangThanhToan;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
    }

    private bool GanKhachOQuay(CustomerAI customer)
    {
        Transform nguoiChoi = dieuKhienNguoiChoi != null ? dieuKhienNguoiChoi.transform
            : Camera.main != null ? Camera.main.transform : null;
        if (nguoiChoi == null) return false;
        Vector3 lech = nguoiChoi.position - customer.transform.position;
        lech.y = 0f;
        return lech.sqrMagnitude <= khoangCachThanhToan * khoangCachThanhToan;
    }

    private bool DangCamDo() => nhatDo != null && nhatDo.DangCamVat || QuanLyKe.DangDiChuyenKe;

    private void ThemTienThoiNpc(int menhGia)
    {
        int canThoi = Mathf.Max(0, tienKhachNpcDua - (int)Math.Min(tongHoaDonNpc, int.MaxValue));
        if (tienDaThoiNpc + menhGia <= canThoi) { tienDaThoiNpc += menhGia; AmThanhGame.Phat(LoaiAmThanh.ClickTien); }
        else AmThanhGame.Phat(LoaiAmThanh.TuChoi);
    }

    private long TongDaQuetNpc()
    {
        long tong = 0;
        foreach (var kv in daQuetNpc) tong += (long)kv.Key.unitPrice * kv.Value;
        return tong;
    }

    private bool DaQuetHetNpc()
    {
        if (khachNpcDangThanhToan == null || khachNpcDangThanhToan.ShoppingCart == null) return false;
        foreach (NPCCartItem item in khachNpcDangThanhToan.ShoppingCart.CartItems)
            if (item != null && item.product != null && (!daQuetNpc.TryGetValue(item, out int n) || n < item.quantity)) return false;
        return true;
    }

    private void QuetMotMonNpc(NPCCartItem item)
    {
        daQuetNpc.TryGetValue(item, out int n);
        if (n < item.quantity) { daQuetNpc[item] = n + 1; AmThanhGame.Phat(LoaiAmThanh.QuetDo); } // quét trùng không tính
    }

    private void HoanTatHoaDonNpc()
    {
        if (khachNpcDangThanhToan == null)
        {
            DongHoaDonNpc();
            return;
        }

        if (!DaQuetHetNpc())
        {
            BaoLoi("Chưa quét hết các món trong giỏ.");
            return;
        }

        int canThoi = Mathf.Max(0, tienKhachNpcDua - (int)Math.Min(tongHoaDonNpc, int.MaxValue));
        if (tienDaThoiNpc != canThoi)
        {
            BaoLoi(tienDaThoiNpc < canThoi
                ? "Chưa chọn đủ tiền thối cho khách."
                : "Đã chọn thừa tiền thối.");
            return;
        }

        if (!khachNpcDangThanhToan.CompletePlayerCheckout())
        {
            thongBao = "Không thể hoàn tất giao dịch; khách vẫn đang chờ tại quầy.";
            return;
        }

        AmThanhGame.Phat(LoaiAmThanh.ThuTien);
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
        daQuetNpc.Clear();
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
        GameObject doiTuongKhach = ThungHang.TaoKhoi(PrimitiveType.Capsule);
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
        hetNgay = false;
        trangThai = TrangThaiNgay.TongKet;
        if (!daThanhToanThue)
        {
            soDu -= tienThueNgayMot;
            EconomyManager.Instance?.TruTienThue(tienThueNgayMot);
            daThanhToanThue = true;
        }
        EconomyManager economy = EconomyManager.Instance;
        if (economy != null) economy.Ngay = ngayHienTai;
        traNoNgay = economy != null ? economy.TraGopCuoiNgay() : 0;
        soDu -= (int)traNoNgay;
        vanHanhNgay = EconomyManager.ChiPhiVanHanh(CapCuaHang, ngayHienTai); // cấp trong ngày, trước khi xét lên cấp
        soDu -= (int)vanHanhNgay;
        economy?.TruVanHanh(vanHanhNgay);
        diemTruNgay = economy != null ? economy.DiemBiTruHomNay : 0f;
        diemHoiNgay = economy != null ? economy.HoiDiemCuoiNgay() : 0f;
        thuongNhiemVuNgay = QuanLyNhiemVu.Instance != null
            ? QuanLyNhiemVu.Instance.ChotVaTraThuongCuoiNgay()
            : 0;
        if (thuongNhiemVuNgay > 0)
        {
            long balanceAfterReward = (long)soDu + thuongNhiemVuNgay;
            soDu = balanceAfterReward > int.MaxValue ? int.MaxValue : (int)balanceAfterReward;
            economy?.Thu(thuongNhiemVuNgay, LoaiGiaoDich.ThuongNhiemVu);
        }
        int capTruocChot = CapCuaHang;
        economy?.XetKetQuaNgay();
        thongTinNgayMai = TaoThongTinNgayMai(capTruocChot);
        capVuaLen = CapCuaHang > capTruocChot ? CapCuaHang : 0;
        if (capVuaLen > 0) AmThanhGame.Phat(LoaiAmThanh.Chuong);
        if (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.GameOver)
            SaveSystem.Xoa(); // GDD: phá sản thì chơi lại từ đầu, không được tải lại
        if (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.DayRunning)
            GameManager.Instance.DatTrangThai(TrangThaiGame.DaySummary);
        thongBao = "Ngày " + ngayHienTai + " đã kết thúc.";
        // Mở chuột để bấm được các nút trên bảng tổng kết
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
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
        tienVayNgay = 0;
        tienMuaDiemNgay = 0;
        traNoNgay = 0;
        vanHanhNgay = 0;
        chiPhiNhapHang = 0;
        chiPhiMuaKe = 0;
        soKhachDaThanhToan = 0;
        soKhachBoVe = 0;
        soKhachDaTao = 0;
        thoiGianKhachKeTiep = 12f;
        thoiGianTrongNgay = 0f;
        QuanLyNhiemVu.Instance?.BatDauNgay(ngayHienTai, CapCuaHang);
        dangChoKhachKetThucNgay = false;
        daThanhToanThue = false;
        trangThai = TrangThaiNgay.ChuanBi;
        if (GameManager.Instance != null) GameManager.Instance.DatTrangThai(TrangThaiGame.DayPrep);
        int thueToiNay = CapCuaHang == 1 ? 140000 : CapCuaHang == 2 ? 430000 : 630000;
        thongBao = "Ngày " + ngayHienTai + " bắt đầu. Tối nay trừ " + Tien(thueToiNay) + " tiền thuê + " + Tien(EconomyManager.ChiPhiVanHanh(CapCuaHang, ngayHienTai)) + " điện, nước, lương. Bổ sung hàng trước khi mở cửa.";
        if (capVuaLen > 0)
        {
            int soMonMoi = 0;
            ProductDatabase db = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
            if (db != null) foreach (ProductData p in db.TatCa) if (p != null && p.CapMoKhoa == capVuaLen) soMonMoi++;
            thongBao = "CẤP " + capVuaLen + ": máy tính đặt hàng có thêm " + soMonMoi + " mặt hàng mới; khách đông hơn và mua nhiều hơn. 20:00 tối nay trừ " + Tien(thueToiNay) + " tiền thuê.";
            capVuaLen = 0;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
        LuuGame(); // GDD: tự lưu khi bắt đầu ngày tiếp theo
    }

    // ---------------- Lưu / tải (T36) ----------------

    [ContextMenu("Xoa file luu (choi moi)")]
    private void XoaFileLuu() => SaveSystem.Xoa();

    private void ChoiLaiTuDau()
    {
        SaveSystem.Xoa();
        MenuGame.BoQuaMenuLanToi = true;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Menu tạm dừng gọi trước khi về menu chính hoặc thoát game.</summary>
    public void LuuKhiThoat()
    {
        if (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.GameOver)
        {
            SaveSystem.Xoa(); // đã thua thì không cho tải lại để né thua
            return;
        }
        if (trangThai == TrangThaiNgay.TongKet) LuuGame(ngayHienTai + 1); // tiền đã chốt sổ, lưu như sáng hôm sau
        else LuuGame(); // chuẩn bị hoặc đang mở cửa: lưu đúng thời điểm này
    }

    private void LuuGame(int ngayLuu = 0)
    {
        EconomyManager eco = EconomyManager.Instance;
        if (eco == null) return;
        var du = new SaveData
        {
            dayNumber = ngayLuu > 0 ? ngayLuu : ngayHienTai,
            currentMoney = eco.SoDu,
            totalLifetimeRevenue = eco.TotalLifetimeRevenue,
            storeLevel = eco.StoreLevel,
            hasDebtWarning = eco.HasDebtWarning,
            endless = eco.EndlessMode,
            tenCuaHang = tenCuaHang,
            noConLai = eco.NoConLai,
            diemHanhVi = eco.DiemHanhVi,
            soKyTraGop = eco.SoKyConLai,
            soKe = QuanLyKe.Instance != null ? QuanLyKe.Instance.SoKeDaMo : QuanLyKe.SoKeBanDau,
            cacKe = QuanLyKe.Instance != null ? QuanLyKe.Instance.LuuCacKe() : new List<KeLuu>()
        };
        if (QuanLyKe.Instance != null && QuanLyKe.Instance.LuuQuay(out KeLuu quay)) { du.coQuay = true; du.quay = quay; }
        if (ngayLuu <= 0) LuuTrangThaiTrongNgay(du);
        foreach (ODatHang o in FindObjectsByType<ODatHang>())
        {
            if (o.SoLuongHienTai <= 0 || string.IsNullOrEmpty(o.MaSanPham)) continue;
            SanPhamHangHoa mau = o.GetComponentInChildren<SanPhamHangHoa>();
            du.slots.Add(new OKeLuu
            {
                duongDan = DuongDanTrongScene(o.transform), ma = o.MaSanPham,
                ten = mau != null ? mau.TenSanPham : o.MaSanPham,
                soLuong = o.SoLuongHienTai, giaVon = o.GiaVonMoiMon, giaBan = o.GiaBanLe
            });
        }
        // shortcut: món đang cầm trên tay và hàng trong giỏ khách đang ở trong tiệm không được lưu; cần thì lưu thêm giỏ NPC
        foreach (ThungHang t in FindObjectsByType<ThungHang>())
        {
            if (t.SoLuongConLai <= 0) continue;
            du.boxes.Add(new ThungLuu
            {
                ma = t.MaSanPham, ten = t.TenSanPham, giaVon = t.GiaVonMoiMon, giaBan = t.GiaBanLe,
                soLuong = t.SoLuongConLai, napMo = t.NapMo, viTri = t.transform.position, xoay = t.transform.rotation
            });
        }
        ProductDatabase db = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        if (db != null)
            foreach (ProductData p in db.TatCa)
                if (p != null && p.GiaBanLe != p.GiaDeXuat) du.prices.Add(new GiaLuu { ma = p.MaSanPham, gia = p.GiaBanLe });
        SaveSystem.Luu(du);
    }

    private void LuuTrangThaiTrongNgay(SaveData du)
    {
        du.dangMoCua = trangThai == TrangThaiNgay.DangMoCua || trangThai == TrangThaiNgay.DangThanhToan;
        du.thoiGianTrongNgay = thoiGianTrongNgay;
        du.doanhThu = doanhThu;
        du.chiPhiNhapHang = chiPhiNhapHang;
        du.chiPhiMuaKe = chiPhiMuaKe;
        du.tienVayNgay = tienVayNgay;
        du.tienMuaDiemNgay = tienMuaDiemNgay;
        du.soKhachDaThanhToan = soKhachDaThanhToan;
        du.soKhachBoVe = soKhachBoVe;
        du.tienThue = tienThueNgayMot;
        du.daThanhToanThue = daThanhToanThue;
        du.diemBiTruHomNay = EconomyManager.Instance != null ? EconomyManager.Instance.DiemBiTruHomNay : 0f;
        du.mucTieuJson = QuanLyNhiemVu.Instance != null ? QuanLyNhiemVu.Instance.LuuTienDo() : null;
        DayOneNpcBootstrap npc = DayOneNpcBootstrap.Instance;
        if (du.dangMoCua && npc != null)
        {
            du.soKhachMucTieu = npc.SoKhachMucTieu;
            du.soKhachDaVao = Mathf.Max(0, npc.SoKhachDaVao - npc.ActiveCustomerCount); // khách đang trong tiệm sẽ vào lại sau khi tải
        }
    }

    private void TaiTrangThaiTrongNgay(SaveData du)
    {
        doanhThu = du.doanhThu;
        chiPhiNhapHang = du.chiPhiNhapHang;
        chiPhiMuaKe = du.chiPhiMuaKe;
        tienVayNgay = du.tienVayNgay;
        tienMuaDiemNgay = du.tienMuaDiemNgay;
        soKhachDaThanhToan = du.soKhachDaThanhToan;
        soKhachBoVe = du.soKhachBoVe;
        tienThueNgayMot = du.tienThue;
        daThanhToanThue = du.daThanhToanThue;
        EconomyManager.Instance?.NapDiemBiTruHomNay(du.diemBiTruHomNay);
        if (QuanLyNhiemVu.Instance != null && !QuanLyNhiemVu.Instance.NapTienDo(du.mucTieuJson, ngayHienTai, CapCuaHang))
            QuanLyNhiemVu.Instance.BatDauNgay(ngayHienTai, CapCuaHang);
        if (!du.dangMoCua) return;

        trangThai = TrangThaiNgay.DangMoCua;
        thoiGianTrongNgay = Mathf.Clamp(du.thoiGianTrongNgay, 0f, 480f);
        dangChoKhachKetThucNgay = false;
        hetNgay = false;
        if (GameManager.Instance != null) GameManager.Instance.DatTrangThai(TrangThaiGame.DayRunning);
        CapNhatMatTroi();
        DayOneNpcBootstrap.Instance?.TiepTucNgayDaLuu(du.soKhachMucTieu, du.soKhachDaVao, thoiGianTrongNgay);
    }

    /// <summary>Menu chính gọi khi người chơi chọn Tiếp tục.</summary>
    public void TaiGame()
    {
        SaveData du = SaveSystem.Doc();
        if (du == null) return;

        ngayHienTai = Mathf.Max(1, du.dayNumber);
        DatTenCuaHang(du.tenCuaHang); // file lưu cũ chưa có tên thì dùng tên mặc định
        EconomyManager eco = EconomyManager.Instance;
        if (eco != null)
        {
            eco.NapDuLieu(du.currentMoney, du.totalLifetimeRevenue, du.storeLevel, du.hasDebtWarning, du.endless);
            eco.NapKhoanVay(du.noConLai, du.soKyTraGop);
            eco.NapDiemHanhVi(du.diemHanhVi);
            eco.Ngay = ngayHienTai;
            soDu = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, eco.SoDu));
        }

        QuanLyKe.Instance?.TaiCacKe(du.cacKe); // dựng lại kệ trước khi xếp lại hàng vào ô
        if (du.coQuay) QuanLyKe.Instance?.TaiQuay(du.quay);
        var oTheoDuongDan = new Dictionary<string, ODatHang>();
        foreach (ODatHang o in FindObjectsByType<ODatHang>()) oTheoDuongDan[DuongDanTrongScene(o.transform)] = o;
        int oKhongThay = 0;
        foreach (OKeLuu s in du.slots)
        {
            if (oTheoDuongDan.TryGetValue(s.duongDan, out ODatHang o) && o.SoLuongHienTai == 0) XepLaiO(o, s);
            else oKhongThay++;
        }
        foreach (ThungLuu b in du.boxes)
        {
            ThungHang t = TaoThung(b.ma, b.ten, b.giaVon, b.giaBan, b.soLuong, b.viTri, b.xoay);
            if (b.napMo) t.MoNap();
        }
        ProductDatabase db = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        if (db != null)
            foreach (GiaLuu g in du.prices) db.Lay(g.ma)?.SetRuntimeRetailPrice(g.gia);

        TaiTrangThaiTrongNgay(du);
        thongBao = du.dangMoCua
            ? "Đã tải Ngày " + ngayHienTai + " lúc " + GioTrongNgay() + ". Cửa hàng đang mở."
            : "Đã tải ngày " + ngayHienTai + ". Bổ sung hàng trước khi mở cửa.";
        if (oKhongThay > 0) Debug.LogWarning("Tai game: " + oKhongThay + " o ke trong file luu khong con trong scene.", this);
    }

    // Tạo lại đúng số món trong ô bằng một thùng tạm, dùng lại cách xếp hàng sẵn có
    private void XepLaiO(ODatHang o, OKeLuu s)
    {
        // một thùng tạm có giới hạn sức chứa, ô kệ nhỏ chứa tới 24 món nên lặp tới khi đủ số đã lưu
        for (int lan = 0; lan < 10 && o.SoLuongHienTai < s.soLuong && !o.DaDay; lan++)
        {
            ThungHang tam = TaoThung(s.ma, s.ten, s.giaVon, s.giaBan, s.soLuong - o.SoLuongHienTai, o.transform.position, Quaternion.identity);
            tam.MoNap();
            GameObject mon;
            while (o.SoLuongHienTai < s.soLuong && (mon = tam.LayMotMon()) != null)
            {
                if (o.DatVat(mon)) continue;
                Destroy(mon);
                break;
            }
            Destroy(tam.gameObject);
        }
    }

    private static ThungHang TaoThung(string ma, string ten, int giaVon, int giaBan, int soLuong, Vector3 viTri, Quaternion xoay)
    {
        GameObject thung = ThungHang.TaoKhoi(PrimitiveType.Cube);
        thung.transform.SetPositionAndRotation(viTri, xoay);
        thung.transform.localScale = new Vector3(.4f, .32f, .32f);
        thung.layer = Mathf.Max(0, LayerMask.NameToLayer("TuongTac"));
        thung.AddComponent<Rigidbody>();
        ThungHang t = thung.AddComponent<ThungHang>();
        t.CaiDat(ma, ten, giaVon, giaBan, soLuong);
        return t;
    }

    private static string DuongDanTrongScene(Transform t)
    {
        string duongDan = t.name;
        for (Transform cha = t.parent; cha != null; cha = cha.parent) duongDan = cha.name + "/" + duongDan;
        return duongDan;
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
        chuoiGia = giaDangChinh.ToString();
        dangChinhGia = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void XuLyChinhGia()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
            XacNhanGia();
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            HuyChinhGia();
    }

    private void DoiGia(int chenh)
    {
        giaDangChinh = Mathf.Clamp(giaDangChinh + chenh, 0, GiaToiDa);
        chuoiGia = giaDangChinh.ToString();
    }

    private const int GiaToiDa = 99999000;

    private void HuyChinhGia()
    {
        dangChinhGia = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void XacNhanGia()
    {
        int giaSan = oDangChinhGia != null ? oDangChinhGia.GiaVonMoiMon : 0;
        if (giaDangChinh < giaSan)
        {
            BaoLoi("Không thể đặt giá thấp hơn giá vốn " + Tien(giaSan) + ".");
            giaDangChinh = giaSan;
            chuoiGia = giaSan.ToString();
            return;
        }
        if (oDangChinhGia != null) oDangChinhGia.CaiDatGiaBan(giaDangChinh);
        if (oDangChinhGia != null && QuanLyNhiemVu.Instance != null)
            QuanLyNhiemVu.Instance.GhiDinhGia();
        dangChinhGia = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        AmThanhGame.Phat(LoaiAmThanh.DatHang);
        thongBao = "Đã cập nhật giá bán: " + Tien(giaDangChinh) + ".";
    }

    private void GiaoHang(List<MatHangDat> donHang)
    {
        Vector3 gocGiao;
        Vector3 huongGiaoHang;
        if (cuaTuDong != null)
        {
            huongGiaoHang = cuaTuDong.HuongRaNgoai(diemThuNgan != null ? diemThuNgan.position : ViTriMacDinhThuNgan());
            // trên vỉa hè, cách mặt tường ~0,9 m và lệch sang cạnh cửa: không dính tường, không chắn lối đi
            Vector3 benCanh = Vector3.ProjectOnPlane(cuaTuDong.HuongBenCanhCua, huongGiaoHang).normalized;
            gocGiao = cuaTuDong.ViTriCua + huongGiaoHang * .9f + benCanh * 4f + Vector3.up * .2f;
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
                GameObject thung = ThungHang.TaoKhoi(PrimitiveType.Cube);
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
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh || MenuGame.DangMo) return;

        KieuGiaoDien.BatDauVe();
        GUIStyle kieu = KieuGiaoDien.Chu;
        float rong = KieuGiaoDien.Rong, cao = KieuGiaoDien.Cao;

        if (GameManager.Instance != null && GameManager.Instance.TrangThai == TrangThaiGame.GameOver && trangThai != TrangThaiNgay.TongKet)
        {
            VeGameOver(kieu);
            return;
        }
        if (trangThai == TrangThaiNgay.TongKet)
        {
            VeTongKet(kieu);
            return;
        }

        VeBangTien();
        if (EconomyManager.Instance != null && EconomyManager.Instance.HasDebtWarning)
        {
            GUIStyle canhBao = new GUIStyle(KieuGiaoDien.Chu) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            canhBao.normal.textColor = Mathf.Repeat(Time.unscaledTime, 1f) < .6f ? KieuGiaoDien.MauDo : Color.white;
            GUI.Box(new Rect(rong * .5f - 400f, 16f, 800f, 48f), GUIContent.none, KieuGiaoDien.Panel);
            GUI.Label(new Rect(rong * .5f - 400f, 16f, 800f, 48f), "SỐ DƯ ÂM: còn 1 ngày ân hạn để đưa tài khoản về số dương" + (EconomyManager.Instance.DangNo ? "!" : " (vay ở máy tính, tab Ngân hàng)"), canhBao);
        }

        if (dangChinhGia)
        {
            VeChinhGia(kieu);
            return;
        }

        if (trangThai == TrangThaiNgay.DangThanhToan)
        {
            if (khachNpcDangThanhToan != null) VeHoaDonNpc(kieu);
            else if (khachDangCho != null) VeHoaDon(kieu);
            return;
        }

        VeThongBaoDuoi();

        if (trangThai == TrangThaiNgay.ChuanBi)
        {
            if (DangNhinOCoHang(out ODatHang o))
                KieuGiaoDien.VeDongPhim("P", "Chỉnh giá (" + Tien(o.GiaBanLe) + ")", "O", "Mở cửa hàng", "J", "Mục tiêu", "Esc", "Tạm dừng");
            else
                KieuGiaoDien.VeDongPhim("O", "Mở cửa hàng", "J", "Mục tiêu", "Esc", "Tạm dừng");
            return;
        }

        CustomerAI khachDenQuay = CheckoutQueueManager.Instance != null
            ? CheckoutQueueManager.Instance.CurrentCheckoutCustomer
            : null;
        if (trangThai == TrangThaiNgay.DangMoCua && khachDenQuay != null &&
            khachDenQuay.IsWaitingForPlayerCheckout)
        {
            Rect r = new Rect(rong * .5f - 300f, cao - 215f, 600f, 56f);
            if (!GanKhachOQuay(khachDenQuay) || DangCamDo())
            {
                GUIStyle nhac = new GUIStyle(KieuGiaoDien.Chu) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
                GUI.Box(r, GUIContent.none, KieuGiaoDien.Panel);
                GUI.Label(r, DangCamDo() ? "Đặt đồ đang cầm xuống để thanh toán" : "Khách đang chờ ở quầy thu ngân", nhac);
            }
            else
            {
                GUIStyle nhay = new GUIStyle(KieuGiaoDien.NutChinh) { fontSize = 24 };
                if (GUI.Button(r, "[Q]  THANH TOÁN CHO KHÁCH Ở QUẦY", nhay)) ThuMoHoaDonNpc();
            }
        }
        else if (DangNhinOCoHang(out ODatHang o))
            KieuGiaoDien.VeDongPhim("P", "Chỉnh giá (" + Tien(o.GiaBanLe) + ")", "J", "Mục tiêu");
        if (hetNgay)
        {
            KieuGiaoDien.VeDongPhim("Enter", "Kết thúc ngày");
            GUIStyle bang = new GUIStyle(KieuGiaoDien.TieuDe) { fontSize = 24 };
            Rect r = new Rect(rong * .5f - 330f, 76f, 660f, 64f); // dưới dải cảnh báo nợ
            GUI.Box(r, GUIContent.none, KieuGiaoDien.Panel);
            GUI.Label(r, "HẾT GIỜ LÀM VIỆC  •  Nhấn [Enter] để kết thúc ngày", bang);
        }
    }

    private bool DangNhinOCoHang(out ODatHang o)
    {
        o = null;
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        if (cam == null || !Physics.Raycast(cam.position, cam.forward, out RaycastHit trung, 2.5f, ~0, QueryTriggerInteraction.Collide)) return false;
        o = trung.collider.GetComponentInParent<ODatHang>();
        return o != null && o.SoLuongHienTai > 0;
    }

    // Góc trên phải (kiểu Supermarket Simulator): cấp + tiến độ, số dư; bên dưới trạng thái cửa, ngày, giờ
    private void VeBangTien()
    {
        const float w = 400f;
        float x = KieuGiaoDien.Rong - w - 20f;
        GUI.Box(new Rect(x, 16f, w, 78f), GUIContent.none, KieuGiaoDien.Panel);

        long mucTieu = CapCuaHang == 1 ? EconomyManager.MocCap2 : CapCuaHang == 2 ? EconomyManager.MocCap3 : 0L;
        long tichLuy = EconomyManager.Instance != null ? EconomyManager.Instance.TotalLifetimeRevenue : 0L;
        GUIStyle nho = new GUIStyle(KieuGiaoDien.ChuNho) { fontSize = 14 };
        GUIStyle cap = new GUIStyle(KieuGiaoDien.Chu) { fontSize = 17 };
        cap.normal.textColor = KieuGiaoDien.MauNhan;
        GUI.Label(new Rect(x + 16f, 20f, 160f, 24f), "CẤP CỬA HÀNG " + CapCuaHang, cap);
        KieuGiaoDien.VeThanhTienDo(new Rect(x + 16f, 48f, 160f, 10f), mucTieu > 0 ? (float)tichLuy / mucTieu : 1f, KieuGiaoDien.MauNhan);
        GUI.Label(new Rect(x + 16f, 60f, 180f, 22f), mucTieu <= 0 ? "Thắng: " + Tien((long)EconomyManager.TienThang)
            : tichLuy >= mucTieu ? "Đủ! Lên cấp khi chốt ngày"
            : tichLuy.ToString("N0") + " / " + mucTieu.ToString("N0"), nho);

        GUIStyle tien = new GUIStyle(KieuGiaoDien.Tien) { alignment = TextAnchor.MiddleRight, fontSize = 36, wordWrap = false };
        if (soDu < 0) tien.normal.textColor = Mathf.Repeat(Time.unscaledTime, .8f) < .4f ? KieuGiaoDien.MauDo : Color.white;
        GUI.Label(new Rect(x + 190f, 16f, w - 206f, 78f), Tien(soDu), tien);

        bool moCua = (trangThai == TrangThaiNgay.DangMoCua || trangThai == TrangThaiNgay.DangThanhToan) && !dangChoKhachKetThucNgay;
        Rect dong2 = new Rect(x, 100f, w, 50f);
        GUI.Box(dong2, GUIContent.none, KieuGiaoDien.Panel);
        GUIStyle cua = new GUIStyle(KieuGiaoDien.Chu) { fontSize = 17 };
        cua.normal.textColor = moCua ? KieuGiaoDien.MauXanh : KieuGiaoDien.MauDo;
        GUI.Label(new Rect(x + 16f, 100f, 150f, 50f), moCua ? "● ĐANG MỞ" : "● ĐÃ ĐÓNG", cua);
        GUIStyle gio = new GUIStyle(KieuGiaoDien.Chu) { fontSize = 28, alignment = TextAnchor.MiddleRight };
        GUI.Label(new Rect(x + 150f, 100f, w - 166f, 50f), "NGÀY " + ngayHienTai + "   " + GioTrongNgay(), gio);

        // Điểm hành vi: 5 ô, ô nửa = 0,5 điểm; nhấp nháy đỏ khi còn ≤ 2
        EconomyManager ecoHv = EconomyManager.Instance;
        float diem = ecoHv != null ? ecoHv.DiemHanhVi : EconomyManager.DiemHanhViToiDa;
        GUI.Box(new Rect(x, 156f, w, 40f), GUIContent.none, KieuGiaoDien.Panel);
        GUIStyle hv = new GUIStyle(KieuGiaoDien.Chu) { fontSize = 15 };
        bool nguy = diem <= 2f;
        hv.normal.textColor = nguy && Mathf.Repeat(Time.unscaledTime, .8f) < .4f ? KieuGiaoDien.MauDo : KieuGiaoDien.MauChu;
        GUI.Label(new Rect(x + 16f, 156f, 170f, 40f), "ĐIỂM HÀNH VI", hv);
        Color mauDiem = nguy ? KieuGiaoDien.MauDo : KieuGiaoDien.MauXanh;
        for (int i = 0; i < (int)EconomyManager.DiemHanhViToiDa; i++)
        {
            Rect o = new Rect(x + 160f + i * 30f, 166f, 24f, 20f);
            KieuGiaoDien.VeThanhTienDo(o, Mathf.Clamp01(diem - i), mauDiem);
        }
        GUIStyle soHv = new GUIStyle(KieuGiaoDien.Chu) { fontSize = 17, alignment = TextAnchor.MiddleRight };
        GUI.Label(new Rect(x + 16f, 156f, w - 32f, 40f), diem.ToString("0.#").Replace('.', ',') + "/5", soHv);
    }

    // Dòng thông báo ở giữa phía dưới màn hình; lỗi thì nhấp nháy đỏ
    private void VeThongBaoDuoi()
    {
        if (string.IsNullOrEmpty(thongBao)) return;
        GUIStyle kieu = new GUIStyle(KieuThongBao(KieuGiaoDien.Chu)) { alignment = TextAnchor.MiddleCenter };
        float rong = Mathf.Min(1200f, KieuGiaoDien.Rong - 80f);
        float cao = Mathf.Max(52f, kieu.CalcHeight(new GUIContent(thongBao), rong - 40f) + 20f);
        Rect r = new Rect((KieuGiaoDien.Rong - rong) * .5f, KieuGiaoDien.Cao - cao - 24f, rong, cao);
        GUI.Box(r, GUIContent.none, KieuGiaoDien.Panel);
        GUI.Label(new Rect(r.x + 20f, r.y, r.width - 40f, r.height), thongBao, kieu);
    }

    private void VeHoaDonNpc(GUIStyle labelStyle)
    {
        if (khachNpcDangThanhToan == null || khachNpcDangThanhToan.ShoppingCart == null) return;
        TaoStyleHoaDonNeuCan();
        NPCCart cart = khachNpcDangThanhToan.ShoppingCart;
        VeNenToi(.6f);
        float width = Mathf.Min(1280f, KieuGiaoDien.Rong - 80f);
        float height = Mathf.Min(880f, KieuGiaoDien.Cao - 60f);
        float k = height / 590f; // bố cục gốc thiết kế cho cao 590, nhân theo tỉ lệ để phóng to
        Rect panel = new Rect((KieuGiaoDien.Rong - width) * .5f, (KieuGiaoDien.Cao - height) * .5f, width, height);
        float x0 = panel.x, y0 = panel.y;

        GUI.Box(panel, GUIContent.none, invoicePanelStyle);
        GUI.DrawTexture(new Rect(x0, y0, width, 56f * k), invoiceAccentTexture); // thanh tiêu đề xanh như máy tính
        GUI.Label(new Rect(x0 + 32f, y0, width - 64f, 56f * k), "THANH TOÁN ĐƠN HÀNG", invoiceHeadingStyle);
        GUI.Label(new Rect(x0 + 34f, y0 + 60f * k, width - 68f, 28f * k), "Khách: " + khachNpcDangThanhToan.name, invoiceLabelStyle);

        GUI.Box(new Rect(x0 + 28f, y0 + 91f * k, width - 56f, 190f * k), GUIContent.none, invoiceCardStyle);
        GUI.Label(new Rect(x0 + 42f, y0 + 98f * k, width * .4f, 30f * k), "Mặt hàng", invoiceLabelStyle);
        GUI.Label(new Rect(x0 + width * .46f, y0 + 98f * k, width * .14f, 30f * k), "Quét", invoiceLabelStyle);
        GUI.Label(new Rect(x0 + width * .61f, y0 + 98f * k, width * .17f, 30f * k), "Đơn giá", invoiceLabelStyle);
        GUI.Label(new Rect(x0 + width * .8f, y0 + 98f * k, width * .18f, 30f * k), "Thành tiền", invoiceLabelStyle);

        // Danh sách món cuộn được (lăn chuột hoặc kéo thanh cuộn) để hóa đơn dài vẫn quét hết được
        int soDong = 0;
        foreach (NPCCartItem item in cart.CartItems)
            if (item != null && item.product != null) soDong++;
        Rect vungDanhSach = new Rect(x0 + 28f, y0 + 132f * k, width - 56f, 146f * k);
        Rect noiDung = new Rect(0f, 0f, vungDanhSach.width - 24f, Mathf.Max(vungDanhSach.height, soDong * 34f * k));
        cuonHoaDonNpc = GUI.BeginScrollView(vungDanhSach, cuonHoaDonNpc, noiDung, false, false);
        float rowY = 0f;
        float xl = -28f; // cột tính theo mép panel như hàng tiêu đề
        foreach (NPCCartItem item in cart.CartItems)
        {
            if (item == null || item.product == null) continue;
            GUI.Label(new Rect(xl + 42f, rowY, width * .4f, 30f * k), item.product.TenSanPham, invoiceLabelStyle);
            daQuetNpc.TryGetValue(item, out int daQuet);
            Rect oQuet = new Rect(xl + width * .46f, rowY, width * .14f, 30f * k);
            if (daQuet < item.quantity)
            {
                if (GUI.Button(oQuet, "Quét " + daQuet + "/" + item.quantity, invoiceButtonStyle)) QuetMotMonNpc(item);
            }
            else GUI.Label(oQuet, "Đã quét " + item.quantity, invoiceLabelStyle);
            GUI.Label(new Rect(xl + width * .61f, rowY, width * .17f, 30f * k), Tien(item.unitPrice), invoiceLabelStyle);
            GUI.Label(new Rect(xl + width * .8f, rowY, width * .18f - 24f, 30f * k), Tien(item.TotalPrice), invoiceLabelStyle);
            rowY += 34f * k;
        }
        GUI.EndScrollView();

        long changeLong = Math.Max(0L, (long)tienKhachNpcDua - tongHoaDonNpc);
        int changeDue = (int)Math.Min(changeLong, int.MaxValue);
        GUI.Box(new Rect(x0 + 28f, y0 + 288f * k, width - 56f, 108f * k), GUIContent.none, invoiceCardStyle);
        bool daQuetHet = DaQuetHetNpc();
        if (!daQuetHet)
        {
            GUI.Label(new Rect(x0 + 44f, y0 + 294f * k, width - 88f, 32f * k), "CẦN THU: " + Tien(TongDaQuetNpc()), invoiceMoneyStyle);
            GUI.Label(new Rect(x0 + 44f, y0 + 328f * k, width - 88f, 28f * k), "Bấm Quét từng món, quét xong khách mới đưa tiền.", invoiceLabelStyle);
        }
        else
        {
            GUI.Label(new Rect(x0 + 44f, y0 + 294f * k, width - 88f, 32f * k), "CẦN THU: " + Tien(tongHoaDonNpc), invoiceMoneyStyle);
            GUI.Label(new Rect(x0 + 44f, y0 + 328f * k, width - 88f, 28f * k), "Khách đưa: " + Tien(tienKhachNpcDua), invoiceLabelStyle);
            GUI.Label(new Rect(x0 + 44f, y0 + 358f * k, width - 88f, 30f * k), "Tiền thối cần trả: " + Tien(changeDue) + "    |    Đã chọn: " + Tien(tienDaThoiNpc), invoiceMoneyStyle);
        }
        GUI.enabled = daQuetHet;

        int[] denominations = { 1000, 2000, 5000, 10000, 20000, 50000, 100000 };
        float buttonWidth = (width - 80f) / 4f;
        for (int i = 0; i < denominations.Length; i++)
        {
            Rect button = new Rect(x0 + 28f + i % 4 * (buttonWidth + 8f), y0 + (408f + i / 4 * 48f) * k, buttonWidth, 40f * k);
            if (GUI.Button(button, "+ " + Tien(denominations[i]), invoiceButtonStyle)) ThemTienThoiNpc(denominations[i]);
        }

        if (GUI.Button(new Rect(x0 + 28f, y0 + 512f * k, width * .22f, 48f * k), "Xóa tiền thối", invoiceButtonStyle)) tienDaThoiNpc = 0;
        if (GUI.Button(new Rect(x0 + width * .27f, y0 + 512f * k, width * .42f, 48f * k), "XÁC NHẬN  [ENTER]", invoiceConfirmStyle)) HoanTatHoaDonNpc();
        GUI.enabled = true;
        if (GUI.Button(new Rect(x0 + width * .72f, y0 + 512f * k, width * .25f, 48f * k), "ĐÓNG  [ESC]", invoiceButtonStyle)) DongHoaDonNpc();
    }

    // Cùng bảng màu với màn hình máy tính (prefab ManagementScreen): nền xám sáng, tiêu đề xanh dương, nút xác nhận xanh lá
    private void TaoStyleHoaDonNeuCan()
    {
        if (invoicePanelStyle != null) return;
        invoicePanelTexture = TaoTexture(new Color32(232, 237, 243, 255));
        invoiceCardTexture = TaoTexture(new Color32(255, 255, 255, 255));
        invoiceAccentTexture = TaoTexture(new Color32(28, 86, 170, 255));
        invoiceButtonTexture = TaoTexture(new Color32(28, 86, 170, 255));
        invoiceButtonHoverTexture = TaoTexture(new Color32(22, 70, 140, 255));
        invoiceConfirmTexture = TaoTexture(new Color32(34, 160, 90, 255));

        KieuGiaoDien.TaoNeuCan();
        Font readableFont = KieuGiaoDien.Font;
        Color chuToi = new Color32(28, 43, 57, 255);
        invoicePanelStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = invoicePanelTexture, textColor = chuToi },
            border = new RectOffset(4, 4, 4, 4)
        };
        invoiceCardStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = invoiceCardTexture, textColor = chuToi },
            border = new RectOffset(4, 4, 4, 4)
        };
        invoiceHeadingStyle = new GUIStyle(GUI.skin.label)
        {
            font = readableFont,
            fontSize = 34,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = Color.white }
        };
        invoiceLabelStyle = new GUIStyle(GUI.skin.label)
        {
            font = readableFont,
            fontSize = 24,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = chuToi }
        };
        invoiceMoneyStyle = new GUIStyle(invoiceLabelStyle)
        {
            fontSize = 27,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color32(28, 86, 170, 255) }
        };
        invoiceButtonStyle = new GUIStyle(GUI.skin.button)
        {
            font = readableFont,
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { background = invoiceButtonTexture, textColor = Color.white },
            hover = { background = invoiceButtonHoverTexture, textColor = Color.white },
            active = { background = invoiceButtonHoverTexture, textColor = Color.white },
            padding = new RectOffset(8, 8, 6, 6)
        };
        invoiceConfirmStyle = new GUIStyle(invoiceButtonStyle)
        {
            normal = { background = invoiceConfirmTexture, textColor = Color.white },
            hover = { background = invoiceConfirmTexture, textColor = new Color32(230, 255, 235, 255) }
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
        Rect khung = new Rect(KieuGiaoDien.Rong * .5f - 420f, KieuGiaoDien.Cao * .5f - 260f, 840f, 520f);
        GUI.Box(khung, GUIContent.none, KieuGiaoDien.Panel);
        GUI.Label(new Rect(khung.x, khung.y + 14, khung.width, 44), "HÓA ĐƠN THANH TOÁN", KieuGiaoDien.TieuDe);
        GUI.Label(new Rect(khung.x + 32, khung.y + 70, khung.width - 64, 36),
            "Khách " + khachDangCho.ThuTuKhach + "  |  Tổng đơn: " + Tien(tongHoaDon), kieu);
        GUI.Label(new Rect(khung.x + 32, khung.y + 108, khung.width - 64, 36), "Khách đưa: " + Tien(tienKhachDua), kieu);
        GUI.Label(new Rect(khung.x + 32, khung.y + 146, khung.width - 64, 36),
            "Tiền thối cần: " + Tien(tienKhachDua - tongHoaDon) + "  |  Đã chọn: " + Tien(tienDaThoi), KieuGiaoDien.Tien);

        int[] menhGia = { 1000, 2000, 5000, 10000, 20000, 50000, 100000 };
        float rongNut = (khung.width - 64 - 24) / 4f;
        for (int i = 0; i < menhGia.Length; i++)
        {
            Rect nutTien = new Rect(khung.x + 32 + i % 4 * (rongNut + 8), khung.y + 200 + i / 4 * 60, rongNut, 50);
            if (GUI.Button(nutTien, "+ " + Tien(menhGia[i]), KieuGiaoDien.Nut))
                ThemTienThoi(menhGia[i]);
        }

        if (GUI.Button(new Rect(khung.x + 32, khung.y + 340, khung.width - 64, 48), "BỎ CÁC TỜ ĐÃ CHỌN", KieuGiaoDien.NutNguy))
            tienDaThoi = 0;
        if (GUI.Button(new Rect(khung.x + 32, khung.y + 400, khung.width - 64, 60), "XÁC NHẬN THANH TOÁN  [ENTER]", KieuGiaoDien.NutChinh))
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
        Rect khung = new Rect(KieuGiaoDien.Rong * .5f - 260f, KieuGiaoDien.Cao * .5f - 150f, 520f, 300f);
        GUI.Box(khung, GUIContent.none, KieuGiaoDien.Panel);
        GUI.Label(new Rect(khung.x, khung.y + 16, khung.width, 40), "ĐIỀU CHỈNH GIÁ BÁN", KieuGiaoDien.TieuDe);
        SanPhamHangHoa mau = oDangChinhGia != null ? oDangChinhGia.GetComponentInChildren<SanPhamHangHoa>() : null;
        GUIStyle giua = new GUIStyle(kieu) { alignment = TextAnchor.MiddleCenter };
        if (mau != null) GUI.Label(new Rect(khung.x, khung.y + 60, khung.width, 30), mau.TenSanPham, giua);
        // ◀ ▶ đổi 1.000 đ, ô giữa gõ số trực tiếp
        GUIStyle nutGia = new GUIStyle(KieuGiaoDien.Nut) { fontSize = 30 };
        if (GUI.Button(new Rect(khung.x + 40, khung.y + 100, 64, 56), "◀", nutGia)) DoiGia(-1000);
        if (GUI.Button(new Rect(khung.x + khung.width - 104, khung.y + 100, 64, 56), "▶", nutGia)) DoiGia(1000);
        GUIStyle oNhap = new GUIStyle(GUI.skin.textField) { font = KieuGiaoDien.Font, fontSize = 36, alignment = TextAnchor.MiddleCenter };
        oNhap.normal.textColor = oNhap.focused.textColor = KieuGiaoDien.MauXanh;
        GUI.SetNextControlName("OGia");
        string moi = GUI.TextField(new Rect(khung.x + 116, khung.y + 100, khung.width - 232, 56), chuoiGia, 8, oNhap);
        if (moi != chuoiGia)
        {
            string so = "";
            foreach (char c in moi) if (char.IsDigit(c)) so += c;
            chuoiGia = so;
            giaDangChinh = so.Length > 0 ? Mathf.Min(GiaToiDa, int.Parse(so)) : 0;
        }
        if (GUI.GetNameOfFocusedControl() != "OGia") GUI.FocusControl("OGia");
        if (oDangChinhGia != null)
        {
            int von = oDangChinhGia.GiaVonMoiMon;
            int lai = giaDangChinh - von;
            GUIStyle laiKieu = new GUIStyle(KieuGiaoDien.ChuNho) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
            laiKieu.normal.textColor = lai > 0 ? KieuGiaoDien.MauXanh : KieuGiaoDien.MauDo;
            GUI.Label(new Rect(khung.x, khung.y + 160, khung.width, 28), "Giá vốn " + Tien(von) + "   |   Lãi mỗi món " + Tien(lai), laiKieu);
        }
        if (GUI.Button(new Rect(khung.x + 40, khung.y + 212, 210, 56), "LƯU  [Enter]", KieuGiaoDien.NutChinh)) XacNhanGia();
        if (GUI.Button(new Rect(khung.x + khung.width - 250, khung.y + 212, 210, 56), "HỦY  [Esc]", KieuGiaoDien.NutNguy)) HuyChinhGia();
    }

    // Phá sản giữa ngày (kẹt vốn): GDD yêu cầu màn hình Game Over ngay
    private void VeGameOver(GUIStyle kieu)
    {
        if (Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
            SaveSystem.Xoa();
        }
        VeNenToi(.75f);
        Rect khung = new Rect(KieuGiaoDien.Rong * .5f - 330f, KieuGiaoDien.Cao * .5f - 150f, 660f, 300f);
        GUI.Box(khung, GUIContent.none, KieuGiaoDien.Panel);
        GUIStyle tieuDe = new GUIStyle(KieuGiaoDien.TieuDe) { fontSize = 34 };
        tieuDe.normal.textColor = KieuGiaoDien.MauDo;
        GUI.Label(new Rect(khung.x, khung.y + 20, khung.width, 50), "CỬA HÀNG ĐÃ PHÁ SẢN!", tieuDe);
        bool matGiayPhep = EconomyManager.Instance != null && EconomyManager.Instance.MatGiayPhep;
        string lyDo = matGiayPhep ? "Bị thu hồi giấy phép kinh doanh: điểm hành vi về 0."
            : soDu < 0 ? "Không thể thanh toán sau ngày ân hạn." : "Hết vốn và không còn hàng để bán.";
        GUIStyle giua = new GUIStyle(kieu) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(khung.x + 30, khung.y + 84, khung.width - 60, 80), lyDo + "\nCửa hàng chỉ trụ được " + ngayHienTai + " ngày.", giua);
        if (GUI.Button(new Rect(khung.x + 60, khung.y + 200, khung.width - 120, 60), "CHƠI LẠI TỪ ĐẦU", KieuGiaoDien.NutChinh))
            ChoiLaiTuDau();
    }

    private static void VeNenToi(float doToi)
    {
        GUI.color = new Color(0f, 0f, 0f, doToi);
        GUI.DrawTexture(new Rect(0, 0, KieuGiaoDien.Rong, KieuGiaoDien.Cao), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void VeTongKet(GUIStyle kieu)
    {
        int giaTriTon = 0;
        foreach (ODatHang o in FindObjectsByType<ODatHang>())
            foreach (SanPhamHangHoa sanPham in o.GetComponentsInChildren<SanPhamHangHoa>())
                giaTriTon += sanPham.GiaVon;
        foreach (ThungHang thung in FindObjectsByType<ThungHang>())
            giaTriTon += thung.GiaVonMoiMon * thung.SoLuongConLai;

        TrangThaiGame state = GameManager.Instance != null ? GameManager.Instance.TrangThai : TrangThaiGame.DaySummary;
        VeNenToi(.55f);
        if (state == TrangThaiGame.Victory || capVuaLen > 0) VePhaoGiay();

        float rong = 700f, cao = (state == TrangThaiGame.DaySummary ? 650f : 710f) + (tienVayNgay > 0 ? 38f : 0f) + (traNoNgay > 0 ? 38f : 0f) + (vanHanhNgay > 0 ? 38f : 0f) + (tienMuaDiemNgay > 0 ? 38f : 0f) + 38f;
        Rect khung = new Rect((KieuGiaoDien.Rong - rong) * .5f, (KieuGiaoDien.Cao - cao) * .5f, rong, cao);
        GUI.Box(khung, GUIContent.none, KieuGiaoDien.Panel);
        GUI.Label(new Rect(khung.x, khung.y + 16, rong, 44), "TỔNG KẾT NGÀY " + ngayHienTai + (capVuaLen > 0 ? "   •   LÊN CẤP " + capVuaLen + "!" : ""), KieuGiaoDien.TieuDe);

        float x = khung.x + 40f, w = rong - 80f, y = khung.y + 74f;
        DongTongKet(ref y, x, w, "Khách đã thanh toán", soKhachDaThanhToan + " / " + TongKhachMucTieu + "   (bỏ về: " + soKhachBoVe + ")", KieuGiaoDien.MauChu);
        DongTongKet(ref y, x, w, "Doanh thu bán hàng", "+" + Tien(doanhThu), KieuGiaoDien.MauXanh);
        DongTongKet(ref y, x, w, "Tiền nhập hàng", "-" + Tien(chiPhiNhapHang), KieuGiaoDien.MauDo);
        if (chiPhiMuaKe > 0) DongTongKet(ref y, x, w, "Mua kệ", "-" + Tien(chiPhiMuaKe), KieuGiaoDien.MauDo);
        DongTongKet(ref y, x, w, "Tiền thuê mặt bằng", "-" + Tien(tienThueNgayMot), KieuGiaoDien.MauDo);
        if (vanHanhNgay > 0) DongTongKet(ref y, x, w, "Điện, nước, lương", "-" + Tien(vanHanhNgay), KieuGiaoDien.MauDo);
        if (tienMuaDiemNgay > 0) DongTongKet(ref y, x, w, "Mua điểm hành vi", "-" + Tien(tienMuaDiemNgay), KieuGiaoDien.MauDo);
        if (tienVayNgay > 0) DongTongKet(ref y, x, w, "Vay ngân hàng", "+" + Tien(tienVayNgay), KieuGiaoDien.MauChuPhu);
        EconomyManager ecoTk = EconomyManager.Instance;
        if (ecoTk != null)
            DongTongKet(ref y, x, w, "Điểm hành vi (bị trừ -" + diemTruNgay.ToString("0.#").Replace('.', ',') + ", hồi qua đêm +" + diemHoiNgay.ToString("0.#").Replace('.', ',') + ")",
                ecoTk.DiemHanhVi.ToString("0.#").Replace('.', ',') + " / 5", ecoTk.DiemHanhVi <= 2f ? KieuGiaoDien.MauDo : KieuGiaoDien.MauXanh);
        if (traNoNgay > 0) DongTongKet(ref y, x, w, "Trả góp khoản vay" + (ecoTk != null && ecoTk.DangNo ? " (còn " + Tien(ecoTk.NoConLai) + ")" : " (đã trả hết)"), "-" + Tien(traNoNgay), KieuGiaoDien.MauDo);
        int rong0 = (int)(doanhThu - chiPhiNhapHang - tienThueNgayMot - chiPhiMuaKe - traNoNgay - vanHanhNgay - tienMuaDiemNgay);
        y += 6f;
        KieuGiaoDien.VeThanhTienDo(new Rect(x, y, w, 2f), 1f, new Color(1f, 1f, 1f, .25f));
        y += 10f;
        DongTongKet(ref y, x, w, "Dòng tiền ròng", (rong0 >= 0 ? "+" : "") + Tien(rong0), rong0 >= 0 ? KieuGiaoDien.MauXanh : KieuGiaoDien.MauDo);
        DongTongKet(ref y, x, w, "Thưởng mục tiêu", "+" + Tien(thuongNhiemVuNgay), KieuGiaoDien.MauNhan);
        DongTongKet(ref y, x, w, "Tồn kho (theo giá vốn)", Tien(giaTriTon), KieuGiaoDien.MauChuPhu);
        y += 6f;
        GUI.Label(new Rect(x, y, w * .5f, 44f), "Tiền mặt cuối ngày", new GUIStyle(KieuGiaoDien.Chu) { fontStyle = FontStyle.Bold });
        GUIStyle tienCuoi = new GUIStyle(KieuGiaoDien.Tien) { alignment = TextAnchor.MiddleRight, fontSize = 30 };
        if (soDu < 0) tienCuoi.normal.textColor = KieuGiaoDien.MauDo;
        GUI.Label(new Rect(x + w * .5f, y, w * .5f, 44f), Tien(soDu), tienCuoi);
        y += 56f;

        if (!string.IsNullOrEmpty(thongTinNgayMai))
        {
            GUIStyle kieuNgayMai = new GUIStyle(KieuGiaoDien.Chu) { fontSize = 17 };
            if (thongTinNgayMai.StartsWith("LÊN")) kieuNgayMai.normal.textColor = KieuGiaoDien.MauVang;
            float caoThe = kieuNgayMai.CalcHeight(new GUIContent(thongTinNgayMai), w - 28f) + 20f;
            GUI.Box(new Rect(x, y, w, caoThe), GUIContent.none, KieuGiaoDien.The);
            GUI.Label(new Rect(x + 14f, y, w - 28f, caoThe), thongTinNgayMai, kieuNgayMai);
            y += caoThe + 12f;
        }
        if (EconomyManager.Instance != null && EconomyManager.Instance.HasDebtWarning && state != TrangThaiGame.GameOver)
        {
            GUIStyle no = new GUIStyle(KieuGiaoDien.Chu) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            no.normal.textColor = KieuGiaoDien.MauDo;
            GUI.Label(new Rect(x, y, w, 30f), "CẢNH BÁO: số dư âm! Còn 1 ngày ân hạn" + (EconomyManager.Instance.DangNo ? "." : " — có thể vay ở máy tính, tab Ngân hàng."), no);
            y += 34f;
        }

        Rect nut = new Rect(x, khung.yMax - 84f, w, 60f);
        if (state == TrangThaiGame.Victory)
        {
            GUIStyle vang = new GUIStyle(KieuGiaoDien.TieuDe);
            vang.normal.textColor = KieuGiaoDien.MauVang;
            GUI.Label(new Rect(x, nut.y - 50f, w, 44f), "CHÚC MỪNG: BẬC THẦY BÁN LẺ!", vang);
            if (GUI.Button(nut, "TIẾP TỤC CHẾ ĐỘ VÔ TẬN   [Enter]", KieuGiaoDien.NutChinh))
                BatDauNgayTiepTheo(true);
        }
        else if (state == TrangThaiGame.GameOver)
        {
            GUIStyle pha = new GUIStyle(KieuGiaoDien.TieuDe) { fontSize = 24 };
            pha.normal.textColor = KieuGiaoDien.MauDo;
            GUI.Label(new Rect(x, nut.y - 50f, w, 44f), "CỬA HÀNG ĐÃ PHÁ SẢN! Trụ được " + ngayHienTai + " ngày.", pha);
            if (GUI.Button(nut, "CHƠI LẠI TỪ ĐẦU", KieuGiaoDien.NutNguy))
                ChoiLaiTuDau();
        }
        else if (GUI.Button(nut, "BẮT ĐẦU NGÀY " + (ngayHienTai + 1) + "  ▶   [Enter]", KieuGiaoDien.NutChinh))
        {
            BatDauNgayTiepTheo(false);
        }
    }

    private static void DongTongKet(ref float y, float x, float w, string nhan, string giaTri, Color mau)
    {
        GUI.Label(new Rect(x, y, w * .55f, 34f), nhan, KieuGiaoDien.Chu);
        GUIStyle phai = new GUIStyle(KieuGiaoDien.ChuPhai);
        phai.normal.textColor = mau;
        GUI.Label(new Rect(x + w * .45f, y, w * .55f, 34f), giaTri, phai);
        y += 38f;
    }

    private string TaoThongTinNgayMai(int capTruocChot)
    {
        int cap = CapCuaHang;
        int thueMai = cap == 1 ? 140000 : cap == 2 ? 430000 : 630000;
        string ketQua = "";
        if (cap > capTruocChot)
        {
            var moKhoa = new List<string>();
            ProductDatabase db = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
            if (db != null)
                foreach (ProductData p in db.TatCa)
                    if (p != null && p.CapMoKhoa > capTruocChot && p.CapMoKhoa <= cap) moKhoa.Add(p.TenSanPham);
            ketQua = "LÊN CẤP " + cap + "! Mở khóa: " + (moKhoa.Count > 0 ? string.Join(", ", moKhoa) : "không có") + ". ";
        }
        EconomyManager eco = EconomyManager.Instance;
        string traGop = eco != null && eco.DangNo ? " Trả góp vay: " + Tien(eco.KyTraTiepTheo) + " (còn " + eco.SoKyConLai + " kỳ)." : "";
        return ketQua + "Từ ngày mai mỗi tối trừ: tiền thuê " + Tien(thueMai) + " + điện, nước, lương " + Tien(EconomyManager.ChiPhiVanHanh(cap, ngayHienTai + 1)) + "." + traGop;
    }

    private static void VePhaoGiay()
    {
        Color[] mau = { new Color(1f, .85f, .2f), new Color(1f, .3f, .3f), new Color(.3f, .8f, 1f), new Color(.4f, 1f, .4f), new Color(1f, .5f, 1f) };
        float t = Time.unscaledTime;
        for (int i = 0; i < 90; i++)
        {
            float tocDo = 60f + (i * 37 % 90);
            float x = (i * 97.3f % 1f + i * .0113f) % 1f * KieuGiaoDien.Rong + Mathf.Sin(t * 2f + i) * 18f;
            float y = (t * tocDo + i * 53f) % (KieuGiaoDien.Cao + 20f) - 20f;
            GUI.color = mau[i % mau.Length];
            GUI.DrawTexture(new Rect(x, y, 8f, 12f), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;
    }

    private GUIStyle KieuThongBao(GUIStyle kieu)
    {
        if (Time.unscaledTime >= hetBaoLoi) return kieu;
        GUIStyle loi = new GUIStyle(kieu) { fontStyle = FontStyle.Bold };
        loi.normal.textColor = Mathf.Repeat(Time.unscaledTime, .5f) < .3f ? Color.red : new Color(1f, .6f, .6f);
        return loi;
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
