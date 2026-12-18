using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Kệ/tủ di chuyển được: bắt đầu 1 kệ nhỏ 8 ngăn, mua thêm ở máy tính theo CacLoai (loại lớn mở khóa theo cấp cửa hàng).
/// Khi cửa hàng đang đóng (chuẩn bị), nhìn vào kệ bấm G để nhấc; R / cuộn chuột xoay, chuột trái đặt, chuột phải hủy.
/// Kệ tường có sẵn trong scene bị ẩn lúc chạy (scene không bị sửa).
/// </summary>
public class QuanLyKe : MonoBehaviour
{
    public const int SoKeBanDau = 1;
    private const string LoaiBanDau = "KeNho";

    public class LoaiKe
    {
        public readonly string Ma, Ten; public readonly int Gia, Cap;
        public LoaiKe(string ma, string ten, int gia, int cap) { Ma = ma; Ten = ten; Gia = gia; Cap = cap; }
    }

    // Ma = tên prefab trong Resources/ShelfStocking
    public static readonly LoaiKe[] CacLoai =
    {
        // Giá hồi vốn khoảng 2-3 ngày lãi ròng của cấp mở khóa; kệ càng lớn càng rẻ trên mỗi ngăn
        new LoaiKe("KeNho", "Kệ nhỏ 8 ngăn", 250000, 1),
        new LoaiKe("TuDongNam", "Tủ đông nằm 4 giỏ", 350000, 2),
        new LoaiKe("KeDai", "Kệ dài 32 ngăn", 900000, 2),
        new LoaiKe("TuMatDung", "Tủ mát đứng 40 ngăn", 1200000, 3),
        new LoaiKe("KeDoi", "Kệ đôi 2 mặt 64 ngăn", 1500000, 3),
    };

    [SerializeField] private int soKeToiDa = 10;
    [SerializeField] private Vector3 viTriKeDau = new Vector3(-.13f, 0f, 2.5f); // chỗ kệ tường cũ
    [SerializeField] private float gocKeDau = 180f;                               // mặt trước quay vào trong cửa hàng
    [SerializeField] private float khoangCachNhin = 3f;

    public static QuanLyKe Instance { get; private set; }
    /// <summary>Tăng mỗi khi thêm/bớt kệ để nơi khác làm mới danh sách ô.</summary>
    public static int PhienBan { get; private set; }
    public static bool DangDiChuyenKe => Instance != null && Instance.keDangCam != null;

    private static readonly Color MauHopLe = new Color(.45f, 1f, .5f);
    private static readonly Color MauSai = new Color(1f, .35f, .35f);

    private readonly List<KeHang> cacKe = new List<KeHang>();
    private readonly Dictionary<string, GameObject> mauKe = new Dictionary<string, GameObject>();
    private Transform goc;
    private Transform cam;
    private ItemPickUp nhatDo;
    private float matSanY;
    private static Collider sanCuaHang; // sàn trong nhà (lấy ở chỗ kệ đầu); kệ chỉ được đặt trên sàn này

    private KeHang keDangCam;
    private KeHang keDangNhin;
    private bool keMoi;
    private Vector3 viTriCu;
    private float gocCu;
    private float gocXoay;
    private bool hopLe;
    private int giaKeMoi; // tiền đã trả cho kệ mới đang cầm, hoàn lại nếu hủy

    // Quầy thu ngân (quay + laptop đặt hàng) được bọc vào một KeHang để nhấc/đặt như kệ, không tính vào số kệ
    private KeHang quay;
    private Matrix4x4 quayGoc; // chỗ quầy lúc vào game; các mốc xếp hàng của khách được tạo theo chỗ này
    private readonly List<Transform> mocQuay = new List<Transform>();
    private readonly List<Vector3> mocViTri = new List<Vector3>();
    private readonly List<Quaternion> mocXoay = new List<Quaternion>();

    public int SoKeDaMo => cacKe.Count;
    public int SoKeToiDa => soKeToiDa;
    public bool DaMoHet => cacKe.Count >= soKeToiDa;

    private void Awake()
    {
        Instance = this;
        AnKeTuong();
        goc = new GameObject("CacKeHang").transform;
        matSanY = MatSan(viTriKeDau, out sanCuaHang);
        TaoKe(LoaiBanDau, new Vector3(viTriKeDau.x, matSanY, viTriKeDau.z), gocKeDau);
        TaoQuay();
    }

    private void TaoQuay()
    {
        GameObject q = GameObject.Find("quay");
        if (q == null) return;
        var phan = new List<Transform> { q.transform };
        MayTinhTuongTac mt = FindAnyObjectByType<MayTinhTuongTac>();
        if (mt != null) phan.Add(mt.transform);
        Bounds b = new Bounds(q.transform.position, Vector3.zero);
        foreach (Transform t in phan)
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

        // mặt trước (+z) là phía khách đứng thanh toán
        GameObject boc = new GameObject("QuayThuNgan");
        boc.transform.position = new Vector3(b.center.x, matSanY, b.center.z);
        foreach (Transform t in phan) t.SetParent(boc.transform, true);
        UnityEngine.AI.NavMeshObstacle vc = boc.AddComponent<UnityEngine.AI.NavMeshObstacle>(); // thêm trước KeHang để KeHang.Awake lấy được
        vc.carving = true;
        vc.center = new Vector3(0f, b.size.y * .5f, 0f);
        vc.size = b.size;
        quay = boc.AddComponent<KeHang>();
        quay.DatKichThuoc(new Vector3(b.size.x, b.max.y - matSanY, b.size.z));
        quay.Loai = "QUAY";
        quayGoc = boc.transform.localToWorldMatrix;
    }

    public bool LuuQuay(out KeLuu k)
    {
        k = null;
        if (quay == null) return false;
        bool dangNhac = keDangCam == quay;
        Vector3 p = dangNhac ? viTriCu : quay.transform.position;
        k = new KeLuu { x = p.x, y = p.y, z = p.z, goc = dangNhac ? gocCu : quay.transform.eulerAngles.y, loai = quay.Loai };
        return true;
    }

    public void TaiQuay(KeLuu k)
    {
        if (quay == null || k == null) return;
        if (keDangCam == quay) keDangCam = null;
        quay.ToMau(null);
        quay.BatVaCham(true);
        quay.transform.SetPositionAndRotation(new Vector3(k.x, k.y, k.z), Quaternion.Euler(0f, Mathf.Round(k.goc / 90f) * 90f, 0f));
        DoiMocQuay();
    }

    // Dời chỗ đứng thanh toán, hàng chờ và điểm nhìn của khách theo quầy
    private void DoiMocQuay()
    {
        if (mocQuay.Count == 0)
        {
            Matrix4x4 nguoc = quayGoc.inverse;
            Quaternion xoayNguoc = Quaternion.Inverse(quayGoc.rotation);
            var ds = new List<Transform>();
            foreach (CheckoutQueuePoint m in FindObjectsByType<CheckoutQueuePoint>()) ds.Add(m.transform);
            foreach (CheckoutWaitingPoint m in FindObjectsByType<CheckoutWaitingPoint>()) ds.Add(m.transform);
            foreach (NPCDestinationPoint m in FindObjectsByType<NPCDestinationPoint>())
                if (m.destinationType == NPCDestinationPoint.DestinationType.Checkout)
                {
                    ds.Add(m.transform);
                    if (m.lookPoint != null && !m.lookPoint.IsChildOf(m.transform)) ds.Add(m.lookPoint);
                }
            foreach (Transform t in ds)
            {
                mocQuay.Add(t);
                mocViTri.Add(nguoc.MultiplyPoint3x4(t.position));
                mocXoay.Add(xoayNguoc * t.rotation);
            }
        }
        for (int i = 0; i < mocQuay.Count; i++)
            if (mocQuay[i] != null)
                mocQuay[i].SetPositionAndRotation(quay.transform.TransformPoint(mocViTri[i]), quay.transform.rotation * mocXoay[i]);
    }

    private void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : null;
        nhatDo = FindAnyObjectByType<ItemPickUp>();
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    // ---------------- Mua / lưu / tải ----------------

    public bool MuaKe(string ma, out string ketQua)
    {
        QuanLyNgayMot ql = QuanLyNgayMot.Instance;
        LoaiKe loai = System.Array.Find(CacLoai, l => l.Ma == ma);
        if (loai == null || Mau(ma) == null) { ketQua = "Không có loại kệ này."; return false; }
        if (DaMoHet) { ketQua = "Đã có tối đa " + soKeToiDa + " kệ/tủ."; return false; }
        if (ql == null || !DuocSapXep(ql) || keDangCam != null || cam == null)
        {
            ketQua = keDangCam != null ? "Hãy đặt xong kệ đang cầm trước." : "Không thể mua kệ lúc này.";
            return false;
        }
        if (ql.CapCuaHang < loai.Cap) { ketQua = loai.Ten + " mở khóa khi cửa hàng lên cấp " + loai.Cap + "."; return false; }
        if (!ql.ChiMuaKe(loai.Gia, out ketQua)) return false;

        Vector3 truoc = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        if (truoc.sqrMagnitude < .01f) truoc = Vector3.forward;
        Vector3 viTri = cam.position + truoc * 2.5f;
        KeHang ke = TaoKe(ma, new Vector3(viTri.x, matSanY, viTri.z), Quaternion.LookRotation(-truoc).eulerAngles.y);
        BatDauCam(ke, true);
        giaKeMoi = loai.Gia;
        ketQua = "Đã mua " + loai.Ten + " (" + loai.Gia.ToString("N0") + " đ). Chuột trái để đặt, chuột phải để hủy và hoàn tiền.";
        ql.CapNhatThongBao(ketQua);
        return true;
    }

    public List<KeLuu> LuuCacKe()
    {
        var ds = new List<KeLuu>();
        foreach (KeHang ke in cacKe)
        {
            // kệ đang nhấc thì lưu chỗ cũ (kệ mới mua chưa đặt thì lưu chỗ hiện tại)
            bool dangNhac = ke == keDangCam && !keMoi;
            Vector3 p = dangNhac ? viTriCu : ke.transform.position;
            float g = dangNhac ? gocCu : ke.transform.eulerAngles.y;
            ds.Add(new KeLuu { x = p.x, y = p.y, z = p.z, goc = g, loai = ke.Loai });
        }
        return ds;
    }

    /// <summary>File lưu cũ không có danh sách kệ thì giữ kệ ban đầu.</summary>
    public void TaiCacKe(List<KeLuu> ds)
    {
        if (ds == null || ds.Count == 0) return;
        keDangCam = null;
        foreach (KeHang ke in cacKe)
        {
            ke.gameObject.SetActive(false); // FindObjectsByType bỏ qua ngay, Destroy chạy cuối frame
            Destroy(ke.gameObject);
        }
        cacKe.Clear();
        for (int i = 0; i < ds.Count && i < soKeToiDa; i++)
            TaoKe(string.IsNullOrEmpty(ds[i].loai) ? LoaiBanDau : ds[i].loai, new Vector3(ds[i].x, ds[i].y, ds[i].z), ds[i].goc);
    }

    private GameObject Mau(string ma)
    {
        if (!mauKe.TryGetValue(ma, out GameObject m))
        {
            m = mauKe[ma] = Resources.Load<GameObject>("ShelfStocking/" + ma);
            if (m == null) Debug.LogError("Thiếu prefab Resources/ShelfStocking/" + ma + ".", this);
        }
        return m;
    }

    private KeHang TaoKe(string ma, Vector3 viTri, float gocY)
    {
        GameObject m = Mau(ma);
        if (m == null) return null;
        GameObject go = Instantiate(m, viTri, Quaternion.Euler(0f, Mathf.Round(gocY / 90f) * 90f, 0f), goc); // save cũ lệch góc cũng được nắn vuông
        go.name = "Ke_" + cacKe.Count; // tên cố định theo thứ tự để file lưu tìm lại đúng ô
        KeHang ke = go.GetComponent<KeHang>();
        ke.Loai = ma;
        cacKe.Add(ke);
        PhienBan++;
        return ke;
    }

    private static void AnKeTuong()
    {
        Transform cacSlot = GameObject.Find("CacSlot")?.transform;
        if (cacSlot != null)
            foreach (Transform o in cacSlot) o.gameObject.SetActive(false); // giữ CacSlot để NPC lấy mốc quầy/cửa như cũ
        Transform space = GameObject.Find("space")?.transform;
        if (space == null) return;
        foreach (string ten in new[] { "LongShelf", "DoubleShelf", "ShortShelf", "UprightRefrigerator", "ChestRefrigerator" })
        {
            Transform t = space.Find(ten);
            if (t != null) t.gameObject.SetActive(false);
        }
    }

    private static float MatSan(Vector3 p, out Collider san)
    {
        bool trung = Physics.Raycast(new Vector3(p.x, 2f, p.z), Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore);
        san = trung ? hit.collider : null;
        return trung ? hit.point.y : 0f;
    }

    private static bool TrenSanCuaHang(Vector3 p)
    {
        if (sanCuaHang == null) return true;
        return Physics.Raycast(p + Vector3.up * .3f, Vector3.down, out RaycastHit hit, .6f, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.gameObject == sanCuaHang.gameObject; // sàn có cả MeshCollider lẫn BoxCollider trùng nhau, tia trúng cái nào cũng được
    }

    // ---------------- Nhấc / đặt ----------------

    private void Update()
    {
        if (cam == null || Keyboard.current == null || Mouse.current == null) return;
        QuanLyNgayMot ql = QuanLyNgayMot.Instance;
        bool duocSua = ql != null && DuocSapXep(ql)
            && !MenuGame.DangMo && !MayTinhTuongTac.NguoiChoiDangMoMayTinh && !QuanLyNgayMot.DangDinhChi;

        if (keDangCam != null)
        {
            if (duocSua) CapNhatCam();
            return;
        }

        keDangNhin = null;
        if (!duocSua || (nhatDo != null && nhatDo.DangCamVat)) return;
        if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, khoangCachNhin, ~0, QueryTriggerInteraction.Collide))
            keDangNhin = hit.collider.GetComponentInParent<KeHang>();
        if (keDangNhin == null || !Keyboard.current.gKey.wasPressedThisFrame) return;
        CheckoutQueueManager hang = CheckoutQueueManager.Instance;
        if (keDangNhin == quay && hang != null && (hang.CurrentCheckoutCustomer != null || hang.CurrentCustomerCount > 0))
        {
            AmThanhGame.Phat(LoaiAmThanh.TuChoi);
            ql.CapNhatThongBao("Đang có khách xếp hàng ở quầy, chưa di chuyển quầy được.");
            return;
        }
        BatDauCam(keDangNhin, false);
    }

    // sắp xếp được cả trước và trong giờ mở cửa; không được khi đang tính tiền hoặc tổng kết ngày
    private static bool DuocSapXep(QuanLyNgayMot ql) =>
        ql.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.ChuanBi || ql.TrangThaiHienTai == QuanLyNgayMot.TrangThaiNgay.DangMoCua;

    private void BatDauCam(KeHang ke, bool moi)
    {
        keDangCam = ke;
        keMoi = moi;
        viTriCu = ke.transform.position;
        gocCu = ke.transform.eulerAngles.y;
        gocXoay = Mathf.Round(gocCu / 90f) * 90f; // kệ luôn vuông góc để xếp thẳng hàng
        ke.BatVaCham(false);
    }

    private void CapNhatCam()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame) gocXoay += 90f;
        float cuon = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(cuon) > .01f) gocXoay += Mathf.Sign(cuon) * 90f;

        // điểm đặt = giao tia nhìn với mặt sàn, giữ cách người chơi 1,6-3,5 m
        Vector3 phang = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        float khoang = cam.forward.y < -.05f
            ? (matSanY - cam.position.y) / cam.forward.y * new Vector2(cam.forward.x, cam.forward.z).magnitude
            : 2.5f; // nhìn ngang thì giữ kệ cách 2,5 m
        Vector3 p = cam.position + phang * Mathf.Clamp(khoang, 1.6f, 3.5f);
        p = new Vector3(Mathf.Round(p.x * 20f) / 20f, matSanY, Mathf.Round(p.z * 20f) / 20f);
        keDangCam.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, gocXoay, 0f));

        hopLe = ChoTrong(keDangCam, out string lyDo) || TimChoGan(keDangCam, p);
        keDangCam.ToMau(hopLe ? MauHopLe : MauSai);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (hopLe) Dat("Đã đặt kệ.");
            else
            {
                AmThanhGame.Phat(LoaiAmThanh.TuChoi);
                QuanLyNgayMot.Instance?.CapNhatThongBao("Không đặt được: " + lyDo);
            }
        }
        else if (Mouse.current.rightButton.wasPressedThisFrame && keMoi)
            HuyMuaKe();
        else if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            keDangCam.transform.SetPositionAndRotation(viTriCu, Quaternion.Euler(0f, gocCu, 0f));
            Dat("Đã hủy di chuyển kệ.");
        }
    }

    private void HuyMuaKe()
    {
        KeHang ke = keDangCam;
        keDangCam = null;
        cacKe.Remove(ke);
        ke.gameObject.SetActive(false);
        Destroy(ke.gameObject);
        PhienBan++;
        QuanLyNgayMot.Instance?.HoanTienKe(giaKeMoi);
        AmThanhGame.Phat(LoaiAmThanh.Beep);
        QuanLyNgayMot.Instance?.CapNhatThongBao("Đã hủy mua kệ, hoàn lại " + giaKeMoi.ToString("N0") + " đ.");
        giaKeMoi = 0;
    }

    private void Dat(string thongBao)
    {
        if (keDangCam == quay) DoiMocQuay();
        keDangCam.ToMau(null);
        keDangCam.BatVaCham(true);
        keDangCam = null;
        PhienBan++;
        AmThanhGame.Phat(LoaiAmThanh.Beep);
        QuanLyNgayMot.Instance?.CapNhatThongBao(thongBao);
    }

    // Chỗ nhắm bị chắn (thường do lấn vào tường vài cm) thì dò quanh tới 0,6 m theo 4 hướng để áp kệ sát tường / kệ bên cạnh.
    // Chỉ dịch transform rồi kiểm tra bằng toán học (va chạm của kệ đang cầm đã tắt) nên không cần đồng bộ vật lý.
    private static bool TimChoGan(KeHang ke, Vector3 p)
    {
        Vector3[] huong = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        for (int buoc = 1; buoc <= 12; buoc++)
            foreach (Vector3 h in huong)
            {
                ke.transform.position = p + h * (buoc * .05f);
                if (ChoTrong(ke, out _)) return true;
            }
        ke.transform.position = p;
        return false;
    }

    public static bool ChoTrong(KeHang ke) => ChoTrong(ke, out _);

    // Thân kệ không chạm gì (tường, quầy, kệ khác, người) và phía trước (cả sau nếu kệ đôi) còn 0,6 m cho khách đứng lấy hàng
    public static bool ChoTrong(KeHang ke, out string lyDo)
    {
        Vector3 kt = ke.KichThuoc;
        Transform t = ke.transform;
        // 4 góc chân kệ và chỗ khách đứng đều phải nằm trên sàn trong cửa hàng
        lyDo = "chân kệ phải nằm trên sàn trong cửa hàng.";
        foreach (Vector3 diem in new[] {
            new Vector3(-kt.x * .5f, 0f, -kt.z * .5f), new Vector3(kt.x * .5f, 0f, -kt.z * .5f),
            new Vector3(-kt.x * .5f, 0f, kt.z * .5f), new Vector3(kt.x * .5f, 0f, kt.z * .5f) })
            if (!TrenSanCuaHang(t.TransformPoint(diem))) return false;
        Vector3 nuaThan = new Vector3(kt.x * .5f - .02f, kt.y * .5f - .06f, kt.z * .5f - .02f);
        Collider vat = VatCan(ke, t.TransformPoint(new Vector3(0f, kt.y * .5f + .04f, 0f)), nuaThan, t.rotation);
        if (vat != null)
        {
            lyDo = "kệ đang chạm " + TenVatCan(vat) + ".";
            return false;
        }
        Vector3 nuaTruoc = new Vector3(kt.x * .5f - .1f, .7f, .3f);
        lyDo = "mặt trước kệ cần 0,6 m trống cho khách đứng. Bấm R để xoay mặt trước ra lối đi.";
        foreach (float mat in ke.HaiMat ? new[] { 1f, -1f } : new[] { 1f })
        {
            if (!TrenSanCuaHang(t.TransformPoint(new Vector3(0f, 0f, mat * (kt.z * .5f + .6f))))) return false;
            if (VatCan(ke, t.TransformPoint(new Vector3(0f, 1f, mat * (kt.z * .5f + .32f))), nuaTruoc, t.rotation, true) != null) return false;
        }
        lyDo = "";
        return true;
    }

    private static string TenVatCan(Collider c)
    {
        KeHang ke = c.GetComponentInParent<KeHang>();
        if (ke != null) return ke.Loai == "QUAY" ? "quầy thu ngân" : "kệ khác";
        if (c is CharacterController) return "người chơi";
        return c.GetComponentInParent<ThungHang>() != null ? "thùng hàng" : "tường hoặc đồ vật";
    }

    // boQuaNguoiChoi: người chơi đứng ở lối đi trước kệ lúc đặt không tính là vật cản, họ tự bước ra được
    private static Collider VatCan(KeHang ke, Vector3 tam, Vector3 nua, Quaternion xoay, bool boQuaNguoiChoi = false)
    {
        foreach (Collider c in Physics.OverlapBox(tam, nua, xoay, ~0, QueryTriggerInteraction.Ignore))
            if (!c.transform.IsChildOf(ke.transform) && !(boQuaNguoiChoi && c is CharacterController)) return c;
        return null;
    }

    // ---------------- Gợi ý phím ----------------

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (MenuGame.DangMo || MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi) return;
        if (keDangCam == null && keDangNhin == null) return;
        KieuGiaoDien.BatDauVe();
        string ten = (keDangCam ?? keDangNhin) == quay ? "quầy" : "kệ";
        if (keDangCam == null) KieuGiaoDien.VeDongPhim("G", "Di chuyển " + ten);
        else if (keMoi) KieuGiaoDien.VeDongPhim("Chuột trái", hopLe ? "Đặt kệ" : "Chỗ này bị chắn", "R / Cuộn", "Xoay", "Chuột phải", "Hủy mua (hoàn tiền)");
        else KieuGiaoDien.VeDongPhim("Chuột trái", hopLe ? "Đặt " + ten : "Chỗ này bị chắn", "R / Cuộn", "Xoay", "Chuột phải", "Hủy");
    }
}
