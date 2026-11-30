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

    private int soDu;
    private int chiPhiNhapHang;
    private int doanhThu;
    private int soKhachDaTao;
    private int soKhachDaThanhToan;
    private float thoiGianTrongNgay;
    private float thoiGianKhachKeTiep = 12f;
    private TrangThaiNgay trangThai = TrangThaiNgay.ChuanBi;
    private string thongBao = "Dùng máy tính đặt hàng, sau đó xếp hàng lên kệ.";
    private KhachHangNgayMot khachDangCho;
    private bool dangMoHoaDon;
    private int tongHoaDon;
    private int tienKhachDua;
    private int tienDaThoi;
    private bool dangChinhGia;
    private ODatHang oDangChinhGia;
    private int giaDangChinh;
    private FirstPersonController dieuKhienNguoiChoi;

    public int SoDu => soDu;
    public TrangThaiNgay TrangThaiHienTai => trangThai;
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
        soDu = tienBanDau;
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
    }

    public static QuanLyNgayMot DamBaoTonTai()
    {
        if (Instance != null) return Instance;
        return new GameObject("Quan Ly Ngay Mot").AddComponent<QuanLyNgayMot>();
    }

    private void Update()
    {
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

        thoiGianTrongNgay += Time.unscaledDeltaTime;
        if (trangThai == TrangThaiNgay.DangThanhToan)
        {
            if (Keyboard.current.enterKey.wasPressedThisFrame)
                HoanTatHoaDon();
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
                DongHoaDon();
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

        if (khachDangCho != null && Time.time - khachDangCho.ThoiGianVaoHang >= 45f)
            KhachRoiDi();

        if (soKhachDaTao < DonMauKhach.GetLength(0) && thoiGianTrongNgay >= thoiGianKhachKeTiep)
            TaoKhach();

        if (thoiGianTrongNgay >= 480f && khachDangCho == null)
            ChotNgay();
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

        soDu -= tongTien;
        chiPhiNhapHang += tongTien;
        GiaoHang(donHang);
        thongBao = "Hang da giao ngoai cua. Nhat thung bang E, nhan F mo nap, sau do nhin ke va nhan F de xep tung mon.";
        ketQua = "Đặt hàng thành công: " + Tien(tongTien) + ". Hàng đã giao.";
        return true;
    }

    private void MoCuaHang()
    {
        if (DemHangTrenKe() == 0)
        {
            thongBao = "Hãy nhập hàng và xếp ít nhất một sản phẩm lên kệ trước.";
            return;
        }

        trangThai = TrangThaiNgay.DangMoCua;
        thoiGianTrongNgay = 0f;
        thongBao = "Cửa hàng đã mở. Nhìn khách ở quầy và nhấn E để thanh toán.";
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
        soKhachDaThanhToan++;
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
        soDu -= tienThueNgayMot;
        thongBao = "Ngày 1 đã kết thúc.";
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
                    matHang.giaVonMoiMon, matHang.giaBanLe, matHang.soLuongMoiThung);
                thung.GetComponent<Renderer>().material.color = MauTheoMa(matHang.ma);
                viTriThung++;
            }
        }
    }

    private void OnGUI()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh) return;

        GUIStyle kieu = new GUIStyle(GUI.skin.label);
        kieu.fontSize = 18;
        kieu.normal.textColor = Color.white;
        GUI.Label(new Rect(18, 16, 440, 30), "Tiền: " + Tien(soDu), kieu);

        if (dangChinhGia)
        {
            VeChinhGia(kieu);
            return;
        }

        if (trangThai == TrangThaiNgay.ChuanBi)
        {
            string goiY = thongBao + "  [O] Mở cửa hàng";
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

        GUI.Label(new Rect(18, 46, 700, 30), "Ngày 1  |  " + GioTrongNgay() + "  |  Khách: " + soKhachDaTao + "/7", kieu);
        GUI.Label(new Rect(18, 76, 1100, 30), thongBao, kieu);

        if (trangThai == TrangThaiNgay.DangThanhToan && khachDangCho != null)
            VeHoaDon(kieu);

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
        Rect khung = new Rect(Screen.width * .3f, Screen.height * .2f, Screen.width * .4f, 390);
        GUI.Box(khung, "TỔNG KẾT NGÀY 1");
        int giaTriTon = 0;
        foreach (ODatHang o in FindObjectsByType<ODatHang>())
            foreach (SanPhamHangHoa sanPham in o.GetComponentsInChildren<SanPhamHangHoa>())
                giaTriTon += sanPham.GiaVon;
        foreach (ThungHang thung in FindObjectsByType<ThungHang>())
            giaTriTon += thung.GiaVonMoiMon * thung.SoLuongConLai;

        GUI.Label(new Rect(khung.x + 28, khung.y + 56, khung.width - 56, 32), "Khách đã thanh toán: " + soKhachDaThanhToan + "/7", kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 94, khung.width - 56, 32), "Doanh thu: " + Tien(doanhThu), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 132, khung.width - 56, 32), "Tiền nhập hàng: " + Tien(chiPhiNhapHang), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 170, khung.width - 56, 32), "Tiền thuê: " + Tien(tienThueNgayMot), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 208, khung.width - 56, 32), "Dòng tiền ròng: " + Tien(doanhThu - chiPhiNhapHang - tienThueNgayMot), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 246, khung.width - 56, 32), "Tồn kho theo giá vốn: " + Tien(giaTriTon), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 284, khung.width - 56, 32), "Tiền mặt cuối ngày: " + Tien(soDu), kieu);
        GUI.Label(new Rect(khung.x + 28, khung.y + 330, khung.width - 56, 32), "Ngày 1 kết thúc.", kieu);
    }

    private string GioTrongNgay()
    {
        int tongPhut = 8 * 60 + Mathf.FloorToInt(thoiGianTrongNgay / 480f * 12f * 60f);
        return (tongPhut / 60).ToString("00") + ":" + (tongPhut % 60).ToString("00");
    }

    private static string Tien(int gia) => gia.ToString("N0") + " đ";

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
