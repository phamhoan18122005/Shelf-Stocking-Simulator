using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SupermarketWorldUI;

/// <summary>
/// May tinh tuong tac. Gan component nay vao may tinh va gan
/// camera nguoi choi. Giao dien duoc tao luc chay, khong can tao Canvas thu cong.
/// </summary>
public class MayTinhTuongTac : MonoBehaviour
{
    [Serializable]
    public class SanPham
    {
        public string maSanPham;
        public string ten = "Sữa";
        public int giaMoiThung = 64000;
        public int giaBanLe;
        public int soLuongMoiThung = 8;
        public GameObject model;
        public Sprite icon;
    }

    [Header("Tương tác")]
    [SerializeField] private Transform cameraNhin;
    [SerializeField] private float khoangCachTuongTac = 2.5f;
    [SerializeField] private LayerMask lopMayTinh = ~0;
    [SerializeField] private GameObject giaoDienDatHangPrefab;

    [Header("Cửa hàng")]
    [SerializeField] private List<SanPham> danhMuc = new List<SanPham>
    {
        new SanPham { maSanPham = "SUA", ten = "Sữa", giaMoiThung = 64000, giaBanLe = 13000 },
        new SanPham { maSanPham = "NUOC_CAM", ten = "Nước cam", giaMoiThung = 80000, giaBanLe = 18000 },
        new SanPham { maSanPham = "SNACK", ten = "Snack khoai tây", giaMoiThung = 96000, giaBanLe = 20000 }
    };

    private static MayTinhTuongTac dangMo;
    private readonly Dictionary<int, int> gioHang = new Dictionary<int, int>();
    private int soDu;
    private FirstPersonController dieuKhienNguoiChoi;
    private GameObject giaoDien;
    private GameObject cuaSoGiaoDien;
    private Text chuThongBao;
    private Text chuTongTien;
    private Text chuSoDu;
    private Text chuTomTatGio;
    private bool dangMoGiaoDien;
    private StoreUI giaoDienMoi;
    private Text chuNutMuaKe;
    private GameObject bangMuaKe;
    private readonly List<Text> chuLoaiKe = new List<Text>();

    public static MayTinhTuongTac Instance { get; private set; }
    public IReadOnlyList<SanPham> DanhMuc => danhMuc;

    public static bool NguoiChoiDangMoMayTinh => dangMo != null && dangMo.dangMoGiaoDien;

    private void Awake()
    {
        Instance = this;
        ChuanHoaDanhMuc();
        QuanLyNgayMot.DamBaoTonTai();
        soDu = QuanLyNgayMot.Instance.SoDu;
        if (cameraNhin == null && Camera.main != null)
            cameraNhin = Camera.main.transform;
        if (cameraNhin != null)
            dieuKhienNguoiChoi = cameraNhin.GetComponentInParent<FirstPersonController>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (dangMo == this) dangMo = null;
    }

    private void ChuanHoaDanhMuc()
    {
        ProductDatabase database = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        if (database != null)
        {
            int level = QuanLyNgayMot.Instance != null ? QuanLyNgayMot.Instance.CapCuaHang : 1;
            danhMuc.Clear();
            foreach (ProductData product in database.TatCa)
            {
                if (product == null || product.CapMoKhoa > level) continue;
                danhMuc.Add(new SanPham
                {
                    maSanPham = product.MaSanPham,
                    ten = product.TenSanPham,
                    giaMoiThung = product.GiaMoiThung,
                    giaBanLe = product.GiaBanLe,
                    soLuongMoiThung = product.SoLuongMoiThung,
                    model = product.Model,
                    icon = product.icon
                });
            }
            return;
        }

        string[] maMacDinh = { "SUA", "NUOC_CAM", "SNACK" };
        int[] giaBanMacDinh = { 13000, 18000, 20000 };
        for (int i = 0; i < danhMuc.Count && i < maMacDinh.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(danhMuc[i].maSanPham))
                danhMuc[i].maSanPham = maMacDinh[i];
            if (danhMuc[i].giaBanLe <= 0)
                danhMuc[i].giaBanLe = giaBanMacDinh[i];
        }
    }

    private void Update()
    {
        if (MenuGame.DangMo || cameraNhin == null || Keyboard.current == null) return;

        if (dangMoGiaoDien)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
                DongGiaoDien();
            return;
        }

        if (DangNhinMayTinh(cameraNhin, khoangCachTuongTac, lopMayTinh)
            && Keyboard.current.fKey.wasPressedThisFrame && !DangBan())
            MoGiaoDien();
    }

    private static bool DangBan() => QuanLyNgayMot.Instance != null && QuanLyNgayMot.Instance.DangBan;

    private void OnGUI()
    {
        if (dangMoGiaoDien || cameraNhin == null
            || !DangNhinMayTinh(cameraNhin, khoangCachTuongTac, lopMayTinh))
            return;

        if (QuanLyKe.DangDiChuyenKe || DangBan()) return;
        KieuGiaoDien.BatDauVe();
        KieuGiaoDien.VeDongPhim("F", "Sử dụng máy tính");
    }

    /// <summary>Used by ItemPickUp so F opens the PC instead of placing a product.</summary>
    public static bool DangNhinMayTinh(Transform cameraNguoiChoi, float khoangCach, LayerMask lop)
    {
        if (cameraNguoiChoi == null) return false;

        // Bo qua trigger vo hinh (vi du vung dat hang) de chung khong chan tia nham vao may tinh.
        RaycastHit[] cacDiemTrung = Physics.RaycastAll(cameraNguoiChoi.position,
            cameraNguoiChoi.forward, khoangCach, lop, QueryTriggerInteraction.Ignore);
        Array.Sort(cacDiemTrung, (a, b) => a.distance.CompareTo(b.distance));

        // Vat the vat ly gan nhat phai la may tinh; vat the khac van chan tuong tac binh thuong.
        foreach (RaycastHit diemTrung in cacDiemTrung)
            return diemTrung.collider.GetComponentInParent<MayTinhTuongTac>() != null;

        return false;
    }

    public static bool DangNhinMayTinh(Transform cameraNguoiChoi, float khoangCach)
    {
        return DangNhinMayTinh(cameraNguoiChoi, khoangCach, ~0);
    }

    private void MoGiaoDien()
    {
        int oldCatalogSize = danhMuc.Count;
        ChuanHoaDanhMuc();
        if (giaoDien != null && oldCatalogSize != danhMuc.Count)
        {
            Destroy(giaoDien);
            giaoDien = null;
            giaoDienMoi = null;
            gioHang.Clear();
        }
        if (giaoDien == null)
            TaoGiaoDien();

        if (giaoDienMoi != null && StoreState.Instance != null)
        {
            StoreState.Instance.KetNoiGameCu(this);
            giaoDienMoi.Refresh();
        }

        soDu = QuanLyNgayMot.Instance.SoDu;
        dangMoGiaoDien = true;
        dangMo = this;
        giaoDien.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(false);
        CapNhatGiaoDien();
        if (bangMuaKe != null) bangMuaKe.SetActive(false);
        CapNhatNutMuaKe();
    }

    private void DongGiaoDien()
    {
        dangMoGiaoDien = false;
        dangMo = null;
        giaoDien.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (dieuKhienNguoiChoi != null) dieuKhienNguoiChoi.SetInputEnabled(true);
    }

    private void TaoGiaoDien()
    {
        if (giaoDienDatHangPrefab != null)
        {
            StoreState trangThai = StoreState.Instance;
            if (trangThai == null)
                trangThai = new GameObject("Store State").AddComponent<StoreState>();
            trangThai.KetNoiGameCu(this);

            giaoDien = Instantiate(giaoDienDatHangPrefab);
            giaoDien.name = "Store Computer UI";
            Canvas canvasMoi = giaoDien.GetComponent<Canvas>();
            if (canvasMoi != null)
            {
                canvasMoi.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasMoi.worldCamera = null;
                canvasMoi.sortingOrder = 100;
            }
            giaoDien.transform.SetParent(null, false);
            giaoDien.transform.localPosition = Vector3.zero;
            giaoDien.transform.localRotation = Quaternion.identity;
            giaoDien.transform.localScale = Vector3.one;

            CanvasScaler scaler = giaoDien.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
            }

            giaoDienMoi = giaoDien.GetComponent<StoreUI>();
            if (giaoDienMoi != null)
            {
                if (giaoDienMoi.balanceText != null)
                {
                    RectTransform soDuRect = giaoDienMoi.balanceText.rectTransform;
                    soDuRect.anchorMax = new Vector2(.89f, soDuRect.anchorMax.y);
                }
                AddButton(giaoDien.transform, "×", new Vector2(.955f, .93f), new Vector2(.99f, .99f),
                    new Color32(205, 60, 60, 255), DongGiaoDien).fontSize = 36;
            }
            giaoDien.SetActive(false);
            return;
        }

        GameObject doiTuongCanvas = new GameObject("Store Computer UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas khungCanvas = doiTuongCanvas.GetComponent<Canvas>();
        khungCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler tiLeCanvas = doiTuongCanvas.GetComponent<CanvasScaler>();
        tiLeCanvas.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        tiLeCanvas.referenceResolution = new Vector2(1920, 1080);
        giaoDien = doiTuongCanvas;

        cuaSoGiaoDien = new GameObject("Computer Window", typeof(RectTransform));
        cuaSoGiaoDien.transform.SetParent(doiTuongCanvas.transform, false);
        RectTransform khungCuaSo = cuaSoGiaoDien.GetComponent<RectTransform>();
        khungCuaSo.anchorMin = Vector2.zero;
        khungCuaSo.anchorMax = Vector2.one;
        khungCuaSo.offsetMin = Vector2.zero;
        khungCuaSo.offsetMax = Vector2.zero;

        Image lopNen = CreatePanel(cuaSoGiaoDien.transform, "Dim", new Vector2(0, 0), new Vector2(1, 1), new Color(0.025f, 0.04f, 0.06f, 0.78f));
        lopNen.rectTransform.offsetMin = Vector2.zero;
        lopNen.rectTransform.offsetMax = Vector2.zero;
        Image cuaSo = CreatePanel(cuaSoGiaoDien.transform, "Browser Window", new Vector2(.08f, .08f), new Vector2(.92f, .92f), new Color32(238, 242, 246, 255));

        Image thanhDau = CreatePanel(cuaSo.transform, "Top Bar", new Vector2(0, .89f), new Vector2(1, 1), new Color32(28, 43, 57, 255));
        AddText(thanhDau.transform, "MÁY TÍNH  /  ĐẶT HÀNG", 30, TextAnchor.MiddleLeft, new Vector2(.04f, 0), new Vector2(.72f, 1), Color.white);
        AddButton(thanhDau.transform, "ĐÓNG  [ESC]", new Vector2(.82f, .18f), new Vector2(.97f, .82f), new Color32(71, 87, 101, 255), DongGiaoDien);

        Image bangSanPham = CreatePanel(cuaSo.transform, "Products", new Vector2(.035f, .13f), new Vector2(.65f, .86f), Color.white);
        AddText(bangSanPham.transform, "DANH MỤC HÀNG HÓA", 22, TextAnchor.MiddleLeft, new Vector2(.04f, .86f), new Vector2(.96f, .99f), new Color32(28, 43, 57, 255));
        for (int i = 0; i < danhMuc.Count; i++)
        {
            int chiSo = i;
            float viTriTren = .82f - i * Mathf.Min(.12f, .72f / Mathf.Max(1, danhMuc.Count));
            float chieuCaoDong = Mathf.Min(.105f, .66f / Mathf.Max(1, danhMuc.Count));
            Image dongSanPham = CreatePanel(bangSanPham.transform, "Product " + i, new Vector2(.025f, viTriTren - chieuCaoDong), new Vector2(.975f, viTriTren), new Color32(242, 245, 248, 255));
            AddText(dongSanPham.transform, danhMuc[i].ten + "\n" + Tien(danhMuc[i].giaMoiThung) + " / thùng", 19, TextAnchor.MiddleLeft, new Vector2(.04f, .05f), new Vector2(.69f, .95f), new Color32(35, 48, 59, 255));
            AddButton(dongSanPham.transform, "−", new Vector2(.72f, .2f), new Vector2(.81f, .8f), new Color32(202, 213, 222, 255), () => ThayDoiSoLuong(chiSo, -1));
            AddText(dongSanPham.transform, "0", 20, TextAnchor.MiddleCenter, new Vector2(.815f, .05f), new Vector2(.88f, .95f), new Color32(28, 43, 57, 255)).name = "Quantity " + i;
            AddButton(dongSanPham.transform, "+", new Vector2(.89f, .2f), new Vector2(.98f, .8f), new Color32(55, 130, 184, 255), () => ThayDoiSoLuong(chiSo, 1));
        }

        Image khungGioHang = CreatePanel(cuaSo.transform, "Cart", new Vector2(.68f, .13f), new Vector2(.965f, .86f), new Color32(249, 250, 251, 255));
        AddText(khungGioHang.transform, "ĐƠN HÀNG", 24, TextAnchor.MiddleLeft, new Vector2(.07f, .87f), new Vector2(.93f, .99f), new Color32(28, 43, 57, 255));
        chuTomTatGio = AddText(khungGioHang.transform, "Chưa có sản phẩm", 18, TextAnchor.UpperLeft, new Vector2(.07f, .43f), new Vector2(.93f, .84f), new Color32(55, 67, 78, 255));
        chuTongTien = AddText(khungGioHang.transform, "Tổng: 0 đ", 22, TextAnchor.MiddleLeft, new Vector2(.07f, .29f), new Vector2(.93f, .40f), new Color32(28, 43, 57, 255));
        chuSoDu = AddText(khungGioHang.transform, "Số dư: " + Tien(soDu), 19, TextAnchor.MiddleLeft, new Vector2(.07f, .20f), new Vector2(.93f, .29f), new Color32(28, 43, 57, 255));
        AddButton(khungGioHang.transform, "THANH TOÁN & GIAO HÀNG", new Vector2(.06f, .06f), new Vector2(.94f, .18f), new Color32(34, 145, 96, 255), ThanhToan);

        chuThongBao = AddText(cuaSo.transform, "", 18, TextAnchor.MiddleLeft, new Vector2(.04f, .015f), new Vector2(.96f, .105f), new Color32(176, 62, 52, 255));
        TaoNutMuaKe(cuaSo.transform, new Vector2(.50f, .905f), new Vector2(.80f, .985f), .06f); // tạo cuối để bảng chọn nằm trên cùng
    }

    // Nút cam mở bảng chọn loại kệ/tủ; mỗi dòng một loại trong QuanLyKe.CacLoai
    private void TaoNutMuaKe(Transform cha, Vector2 neoMin, Vector2 neoMax, float caoDong)
    {
        chuNutMuaKe = AddButton(cha, "", neoMin, neoMax, new Color32(196, 120, 40, 255), () => bangMuaKe.SetActive(!bangMuaKe.activeSelf));
        int n = QuanLyKe.CacLoai.Length;
        bangMuaKe = CreatePanel(cha, "Bang Mua Ke", new Vector2(neoMin.x, neoMin.y - n * caoDong - .01f), new Vector2(neoMax.x, neoMin.y),
            new Color32(28, 43, 57, 245)).gameObject;
        chuLoaiKe.Clear();
        for (int i = 0; i < n; i++)
        {
            string ma = QuanLyKe.CacLoai[i].Ma;
            float tren = 1f - (float)i / n, duoi = 1f - (float)(i + 1) / n;
            chuLoaiKe.Add(AddButton(bangMuaKe.transform, "", new Vector2(.03f, duoi + .012f), new Vector2(.97f, tren - .012f),
                new Color32(55, 130, 184, 255), () => MuaKe(ma)));
        }
        bangMuaKe.SetActive(false);
        CapNhatNutMuaKe();
    }

    // GDD 6.1: mua thêm kệ / tủ; trả về thông báo cho màn hình máy tính
    public string MuaKe(string ma)
    {
        if (QuanLyKe.Instance == null) return "";
        if (QuanLyKe.Instance.MuaKe(ma, out string ketQua))
        {
            DongGiaoDien(); // kệ mới đang ở trên tay người chơi, cần đóng máy tính để chọn chỗ đặt
            return ketQua;
        }
        if (chuThongBao != null) chuThongBao.text = ketQua;
        if (giaoDienMoi != null && giaoDienMoi.statusText != null) giaoDienMoi.statusText.text = ketQua;
        soDu = QuanLyNgayMot.Instance.SoDu;
        if (giaoDienMoi != null) giaoDienMoi.Refresh();
        CapNhatGiaoDien();
        CapNhatNutMuaKe();
        return ketQua;
    }

    private void CapNhatNutMuaKe()
    {
        QuanLyKe ke = QuanLyKe.Instance;
        if (chuNutMuaKe == null || ke == null) return;
        chuNutMuaKe.text = ke.DaMoHet
            ? "ĐÃ ĐỦ " + ke.SoKeToiDa + " KỆ / TỦ"
            : "MUA KỆ / TỦ  (" + ke.SoKeDaMo + "/" + ke.SoKeToiDa + ")";
        int cap = QuanLyNgayMot.Instance != null ? QuanLyNgayMot.Instance.CapCuaHang : 1;
        for (int i = 0; i < chuLoaiKe.Count; i++)
        {
            QuanLyKe.LoaiKe l = QuanLyKe.CacLoai[i];
            bool khoa = cap < l.Cap;
            chuLoaiKe[i].text = l.Ten + "   •   " + (khoa ? "KHÓA - MỞ Ở CẤP " + l.Cap : Tien(l.Gia));
            chuLoaiKe[i].transform.parent.GetComponent<Image>().color = khoa ? new Color32(96, 106, 116, 255) : new Color32(55, 130, 184, 255);
        }
    }

    private void ThayDoiSoLuong(int chiSo, int chenhLech)
    {
        int soLuong = gioHang.ContainsKey(chiSo) ? gioHang[chiSo] : 0;
        soLuong = Mathf.Max(0, soLuong + chenhLech);
        gioHang[chiSo] = soLuong;
        CapNhatGiaoDien();
    }

    private void ThanhToan()
    {
        int tongTien = TinhTong();
        if (tongTien == 0) { chuThongBao.text = "Hãy chọn ít nhất một sản phẩm."; return; }
        List<QuanLyNgayMot.MatHangDat> donHang = new List<QuanLyNgayMot.MatHangDat>();
        for (int i = 0; i < danhMuc.Count; i++)
        {
            int soThung = gioHang.ContainsKey(i) ? gioHang[i] : 0;
            if (soThung <= 0) continue;

            SanPham sanPham = danhMuc[i];
            donHang.Add(new QuanLyNgayMot.MatHangDat
            {
                ma = sanPham.maSanPham,
                ten = sanPham.ten,
                giaVonMoiMon = sanPham.giaMoiThung / Mathf.Max(1, sanPham.soLuongMoiThung),
                giaBanLe = sanPham.giaBanLe,
                soThung = soThung,
                soLuongMoiThung = sanPham.soLuongMoiThung,
                model = sanPham.model
            });
        }

        if (!QuanLyNgayMot.Instance.DatHang(donHang, out string ketQua))
        {
            chuThongBao.text = ketQua;
            return;
        }

        soDu = QuanLyNgayMot.Instance.SoDu;
        List<string> chiTiet = new List<string>();
        for (int i = 0; i < danhMuc.Count; i++)
        {
            int soThung = gioHang.ContainsKey(i) ? gioHang[i] : 0;
            if (soThung > 0) chiTiet.Add(danhMuc[i].ten + " × " + soThung);
        }
        chuThongBao.text = string.Join(", ", chiTiet) + ". " + ketQua;
        gioHang.Clear();
        CapNhatGiaoDien();
    }

    private int TinhTong()
    {
        int tongTien = 0;
        foreach (KeyValuePair<int, int> mucGioHang in gioHang)
            if (mucGioHang.Key >= 0 && mucGioHang.Key < danhMuc.Count)
                tongTien += Mathf.Max(0, danhMuc[mucGioHang.Key].giaMoiThung) * mucGioHang.Value;
        return tongTien;
    }

    private void CapNhatGiaoDien()
    {
        if (chuTongTien == null) return;
        for (int i = 0; i < danhMuc.Count; i++)
        {
            Transform oSoLuong = cuaSoGiaoDien.transform.Find("Browser Window/Products/Product " + i + "/Quantity " + i);
            if (oSoLuong != null) oSoLuong.GetComponent<Text>().text = gioHang.ContainsKey(i) ? gioHang[i].ToString() : "0";
        }
        chuTongTien.text = "Tổng: " + Tien(TinhTong());
        chuSoDu.text = "Số dư: " + Tien(soDu);
        List<string> cacDong = new List<string>();
        for (int i = 0; i < danhMuc.Count; i++)
            if (gioHang.ContainsKey(i) && gioHang[i] > 0)
                cacDong.Add(danhMuc[i].ten + " × " + gioHang[i]);
        chuTomTatGio.text = cacDong.Count == 0 ? "Chưa có sản phẩm" : string.Join("\n", cacDong);
    }

    private static string Tien(int noiDung) => noiDung.ToString("N0") + " đ";

    private static Image CreatePanel(Transform doiTuongCha, string tenDoiTuong, Vector2 neoMin, Vector2 neoMax, Color mau)
    {
        GameObject doiTuong = new GameObject(tenDoiTuong, typeof(RectTransform), typeof(Image));
        doiTuong.transform.SetParent(doiTuongCha, false);
        RectTransform khung = doiTuong.GetComponent<RectTransform>();
        khung.anchorMin = neoMin; khung.anchorMax = neoMax; khung.offsetMin = Vector2.zero; khung.offsetMax = Vector2.zero;
        Image hinhAnh = doiTuong.GetComponent<Image>(); hinhAnh.color = mau;
        return hinhAnh;
    }

    private static Text AddText(Transform doiTuongCha, string noiDung, int coChu, TextAnchor canLe, Vector2 neoMin, Vector2 neoMax, Color mau)
    {
        GameObject doiTuong = new GameObject("Text", typeof(RectTransform), typeof(Text));
        doiTuong.transform.SetParent(doiTuongCha, false);
        RectTransform khung = doiTuong.GetComponent<RectTransform>();
        khung.anchorMin = neoMin; khung.anchorMax = neoMax; khung.offsetMin = Vector2.zero; khung.offsetMax = Vector2.zero;
        Text chu = doiTuong.GetComponent<Text>();
        chu.text = noiDung; chu.font = KieuGiaoDien.Font; chu.fontSize = coChu;
        chu.alignment = canLe; chu.color = mau; chu.horizontalOverflow = HorizontalWrapMode.Wrap; chu.verticalOverflow = VerticalWrapMode.Truncate;
        return chu;
    }

    private static Text AddButton(Transform doiTuongCha, string nhanNut, Vector2 neoMin, Vector2 neoMax, Color mau, Action khiBam)
    {
        Image hinhAnh = CreatePanel(doiTuongCha, nhanNut, neoMin, neoMax, mau);
        Button nutBam = hinhAnh.gameObject.AddComponent<Button>();
        ColorBlock cacMau = nutBam.colors; cacMau.highlightedColor = Color.Lerp(mau, Color.white, .18f); cacMau.pressedColor = Color.Lerp(mau, Color.black, .18f); nutBam.colors = cacMau;
        nutBam.onClick.AddListener(() => khiBam());
        return AddText(hinhAnh.transform, nhanNut, 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Color.white);
    }
}
