using UnityEngine;

public class ODatHang : MonoBehaviour
{
    [Header("Trạng thái")]
    [SerializeField] private bool daDay;
    [SerializeField] private int sucChuaToiDa = 8; // chỉ dùng khi mặt hàng không có trong danh mục

    private int sucChua; // = số món một thùng của mặt hàng đang bày: một thùng đầy lấp vừa một ô

    private int soLuongHienTai;
    private string maSanPham;
    private int giaVonMoiMon;
    private int giaBanLe;

    // Mặt kệ quanh ô (đơn vị local của ô, trục +z hướng ra người chơi): rộng ~0,30 m, sâu ~0,44 m, cao ~0,45 m
    [Header("Bố trí món trên kệ")]
    [SerializeField] private Vector2 kichThuocO = new Vector2(.27f, .40f);   // rộng x sâu vùng xếp hàng (ô gần nhất cách 0,26-0,30 m)
    [SerializeField] private float tamVungXepZ = -.07f;                       // tâm vùng xếp lệch về phía vách sau
    [SerializeField] private float chieuCaoToiDa = .42f;                      // khoảng trống tới tầng kệ trên ~0,45 m
    [SerializeField] private bool namNgang;                                   // tủ đông nằm: đặt món nằm xuống, mặt trước hướng lên
    [SerializeField] private bool tuLanh;                                     // ô của tủ mát / tủ đông: chỉ nhận hàng cần bảo quản lạnh
    private static ProductDatabase danhMuc;
    private float matKeLocalY = float.NaN;

    public bool DaDay => daDay || soLuongHienTai >= SucChua;
    private int SucChua => sucChua > 0 ? sucChua : sucChuaToiDa;
    public bool TuLanh => tuLanh;

    /// <summary>
    /// Mặt hàng có được bày ở loại ô này không, theo nhóm trong bảng mặt hàng:
    /// nhóm 0 snack, 1 mỳ, 3 gia dụng chỉ để kệ; 4 rau quả, 5 sushi/kimbap, 6 thịt chỉ để tủ lạnh; 2 sữa, nước cam để được cả hai.
    /// </summary>
    public static bool HopLoai(string ma, bool oTuLanh)
    {
        if (danhMuc == null) danhMuc = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        ProductData p = danhMuc != null ? danhMuc.Lay(ma) : null;
        if (p == null || p.nhom == 2) return true;
        bool canLanh = p.nhom >= 4;
        return canLanh == oTuLanh;
    }
    public int SoLuongHienTai => soLuongHienTai;
    public string MaSanPham => maSanPham;
    public int GiaVonMoiMon => giaVonMoiMon;
    public int GiaBanLe => giaBanLe;

    public bool DatVat(GameObject vat)
    {
        if (vat == null || DaDay) return false;

        SanPhamHangHoa duLieu = vat.GetComponent<SanPhamHangHoa>();
        if (duLieu != null)
        {
            if (!string.IsNullOrEmpty(maSanPham) && maSanPham != duLieu.MaSanPham)
                return false;
            if (!HopLoai(duLieu.MaSanPham, tuLanh))
                return false;

            if (string.IsNullOrEmpty(maSanPham))
            {
                maSanPham = duLieu.MaSanPham;
                if (danhMuc == null) danhMuc = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
                ProductData p = danhMuc != null ? danhMuc.Lay(maSanPham) : null;
                sucChua = p != null ? p.SoLuongMoiThung : 0;
                giaVonMoiMon = duLieu.GiaVon;
                giaBanLe = p != null ? Mathf.Max(giaVonMoiMon, p.GiaBanLe) : duLieu.GiaBanLe; // giá đang áp cho mặt hàng, không phải giá in trên thùng
            }
        }

        vat.transform.SetParent(transform);
        XepVaoViTri(vat, soLuongHienTai);
        soLuongHienTai++;
        daDay = soLuongHienTai >= SucChua;
        return true;
    }

    public void LamTrong()
    {
        soLuongHienTai = 0;
        daDay = false;
        sucChua = 0;
        maSanPham = null;
        giaVonMoiMon = 0;
        giaBanLe = 0;
    }

    public void CaiDatGiaBan(int gia)
    {
        giaBanLe = Mathf.Max(giaVonMoiMon, gia);
        DayOneNpcBootstrap.Instance?.SyncProductPrice(maSanPham, giaBanLe);
        if (danhMuc == null) danhMuc = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        danhMuc?.Lay(maSanPham)?.SetRuntimeRetailPrice(giaBanLe);
        // một mặt hàng một giá: mọi ô đang bày cùng mã nhận giá mới
        foreach (ODatHang o in FindObjectsByType<ODatHang>())
            if (o != this && o.maSanPham == maSanPham) o.giaBanLe = giaBanLe;
    }

    public bool BanMotMon(out int giaBan)
    {
        giaBan = 0;
        SanPhamHangHoa[] cacMon = GetComponentsInChildren<SanPhamHangHoa>();
        if (cacMon.Length == 0 || soLuongHienTai <= 0) return false;

        giaBan = giaBanLe;
        // tách khỏi ô trước khi hủy: Destroy chỉ chạy cuối frame, khách lấy nhiều món một lúc sẽ hủy trùng một món
        // làm số đếm về 0 trong khi món cũ còn nằm lại, ô bị nhận thêm loại hàng khác
        GameObject mon = cacMon[cacMon.Length - 1].gameObject;
        mon.transform.SetParent(null);
        Destroy(mon);
        soLuongHienTai--;
        daDay = false;
        if (soLuongHienTai == 0)
        {
            sucChua = 0;
            maSanPham = null;
            giaVonMoiMon = 0;
            giaBanLe = 0;
        }
        return true;
    }

    /// <summary>Điểm giữa mép trước mặt kệ của ô (dùng cho nhãn giá).</summary>
    public Vector3 MepTruocKe => transform.TransformPoint(new Vector3(0f, MatKeLocalY, tamVungXepZ + kichThuocO.y * .5f));

    private float MatKeLocalY
    {
        get
        {
            if (!float.IsNaN(matKeLocalY)) return matKeLocalY;
            matKeLocalY = -.198f; // đo trên kệ LongShelf của scene chính
            float cao = float.NegativeInfinity; // RaycastAll không theo thứ tự xa gần: lấy mặt cao nhất ngay dưới ô
            foreach (RaycastHit hit in Physics.RaycastAll(transform.position, Vector3.down, .5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<SanPhamHangHoa>() != null || hit.transform.IsChildOf(transform)) continue;
                cao = Mathf.Max(cao, transform.InverseTransformPoint(hit.point).y);
            }
            if (!float.IsNegativeInfinity(cao)) matKeLocalY = Mathf.Max(-.3f, cao);
            return matKeLocalY;
        }
    }

    // Món giữ đúng kích thước gốc của asset (scale của prefab). Chỉ khi ô không đủ chỗ cho đủ sức chứa
    // mới thu nhỏ đều cả 3 chiều, ít nhất có thể. Lưới cột x hàng x lớp tính theo kích thước thật của món.
    // Xếp cột trước, từ vách sau ra trước, rồi mới chồng lớp; BanMotMon lấy món đặt sau cùng nên phía trước/lớp trên vơi trước.
    private void XepVaoViTri(GameObject vat, int chiSo)
    {
        // Đo món theo trục của ô (đặt tạm xoay theo thế giới) để kệ xoay 90° hay mặt sau kệ đôi vẫn xếp đúng
        Quaternion xoay = (namNgang ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity) * GocGoc(vat);
        vat.transform.rotation = xoay;
        vat.transform.localScale = TiLeGoc(vat);
        Bounds b = BaoQuanh(vat);
        if (b.size.x < b.size.z) // mặt rộng của món quay ra phía người chơi
        {
            xoay = Quaternion.Euler(0f, 90f, 0f) * xoay;
            vat.transform.rotation = xoay;
            b = BaoQuanh(vat);
        }
        Vector3 kt = Vector3.Max(b.size, Vector3.one * .01f);

        float heSo = 1f;
        int soCot = 1, soHang = 1, soLop = 1;
        for (; heSo > .05f; heSo -= .02f)
        {
            soCot = Mathf.Max(1, (int)(kichThuocO.x / (kt.x * heSo)));
            soHang = Mathf.Max(1, (int)(kichThuocO.y / (kt.z * heSo)));
            soLop = Mathf.Max(1, (int)(chieuCaoToiDa / (kt.y * heSo)));
            if (soCot * soHang * soLop >= SucChua) break;
        }
        if (heSo < .999f)
        {
            vat.transform.localScale *= heSo;
            b = BaoQuanh(vat);
        }
        Vector3 lech = new Vector3(b.center.x, b.min.y, b.center.z) - vat.transform.position; // từ gốc món tới đáy giữa, theo trục ô

        int hangDung = Mathf.Min(soHang, Mathf.CeilToInt(SucChua / (float)soCot)); // ưu tiên một lớp, trải kín chiều sâu
        int cot = chiSo % soCot, hang = chiSo / soCot % hangDung, lop = chiSo / (soCot * hangDung);
        Vector3 tamO = new Vector3(
            (cot + .5f) * kichThuocO.x / soCot - kichThuocO.x * .5f,
            MatKeLocalY + lop * (b.size.y + .005f),
            tamVungXepZ - kichThuocO.y * .5f + (hang + .5f) * kichThuocO.y / hangDung);
        vat.transform.localRotation = xoay;
        vat.transform.position = transform.TransformPoint(tamO) - transform.rotation * lech;
    }

    // Scale gốc lấy từ prefab model trong danh mục; món trong thùng đã bị thu nhỏ nên không dùng scale hiện tại
    private static Vector3 TiLeGoc(GameObject vat)
    {
        SanPhamHangHoa sanPham = vat.GetComponent<SanPhamHangHoa>();
        if (sanPham != null)
        {
            if (danhMuc == null) danhMuc = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
            GameObject model = danhMuc != null ? danhMuc.Lay(sanPham.MaSanPham)?.Model : null;
            if (model != null) return model.transform.localScale;
        }
        return Vector3.one * vat.transform.localScale.y;
    }

    // Góc dựng đứng của model trong danh mục (vd. chai nước giặt xoay 180° quanh Z), làm tròn 90° để món không nghiêng
    private static Quaternion GocGoc(GameObject vat)
    {
        SanPhamHangHoa sanPham = vat.GetComponent<SanPhamHangHoa>();
        if (sanPham == null) return Quaternion.identity;
        if (danhMuc == null) danhMuc = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
        GameObject model = danhMuc != null ? danhMuc.Lay(sanPham.MaSanPham)?.Model : null;
        if (model == null) return Quaternion.identity;
        Vector3 g = model.transform.localEulerAngles;
        return Quaternion.Euler(Mathf.Round(g.x / 90f) * 90f, Mathf.Round(g.y / 90f) * 90f, Mathf.Round(g.z / 90f) * 90f);
    }

    private static Bounds BaoQuanh(GameObject vat)
    {
        Renderer[] cacHinh = vat.GetComponentsInChildren<Renderer>();
        if (cacHinh.Length == 0) return new Bounds(vat.transform.position, Vector3.zero);
        Bounds b = cacHinh[0].bounds;
        for (int i = 1; i < cacHinh.Length; i++) b.Encapsulate(cacHinh[i].bounds);
        return b;
    }

    private void OnDrawGizmos()
    {
        BoxCollider bc = GetComponent<BoxCollider>();
        if (bc == null) return;
        Gizmos.color = DaDay ? Color.red : Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(bc.center, bc.size);
    }
}
