using UnityEngine;

public class ODatHang : MonoBehaviour
{
    [Header("Trạng thái")]
    [SerializeField] private bool daDay;
    [SerializeField] private int sucChuaToiDa = 8;

    private int soLuongHienTai;
    private string maSanPham;
    private int giaVonMoiMon;
    private int giaBanLe;

    // Mặt kệ quanh ô (đơn vị local của ô, trục +z hướng ra người chơi): rộng ~0,30 m, sâu ~0,44 m, cao ~0,45 m
    [Header("Bố trí món trên kệ")]
    [SerializeField] private Vector2 kichThuocO = new Vector2(.27f, .40f);   // rộng x sâu vùng xếp hàng (ô gần nhất cách 0,26-0,30 m)
    [SerializeField] private float tamVungXepZ = -.07f;                       // tâm vùng xếp lệch về phía vách sau
    [SerializeField] private float chieuCaoToiDa = .42f;                      // khoảng trống tới tầng kệ trên ~0,45 m
    private static ProductDatabase danhMuc;
    private float matKeLocalY = float.NaN;

    public bool DaKhoa => QuanLyKe.Instance != null && !QuanLyKe.Instance.DaMo(this); // kệ chưa mua
    public bool DaDay => daDay || DaKhoa || soLuongHienTai >= sucChuaToiDa;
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

            if (string.IsNullOrEmpty(maSanPham))
            {
                maSanPham = duLieu.MaSanPham;
                giaVonMoiMon = duLieu.GiaVon;
                giaBanLe = duLieu.GiaBanLe;
            }
        }

        vat.transform.SetParent(transform);
        XepVaoViTri(vat, soLuongHienTai);
        soLuongHienTai++;
        daDay = soLuongHienTai >= sucChuaToiDa;
        return true;
    }

    public void LamTrong()
    {
        soLuongHienTai = 0;
        daDay = false;
        maSanPham = null;
        giaVonMoiMon = 0;
        giaBanLe = 0;
    }

    public void CaiDatGiaBan(int gia)
    {
        giaBanLe = Mathf.Max(giaVonMoiMon, gia);
        DayOneNpcBootstrap.Instance?.SyncProductPrice(maSanPham, giaBanLe);
    }

    public bool BanMotMon(out int giaBan)
    {
        giaBan = 0;
        SanPhamHangHoa[] cacMon = GetComponentsInChildren<SanPhamHangHoa>();
        if (cacMon.Length == 0 || soLuongHienTai <= 0) return false;

        giaBan = giaBanLe;
        Destroy(cacMon[cacMon.Length - 1].gameObject);
        soLuongHienTai--;
        daDay = false;
        if (soLuongHienTai == 0)
        {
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
            foreach (RaycastHit hit in Physics.RaycastAll(transform.position, Vector3.down, .5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<SanPhamHangHoa>() != null || hit.transform.IsChildOf(transform)) continue;
                matKeLocalY = Mathf.Max(-.3f, transform.InverseTransformPoint(hit.point).y);
                break;
            }
            return matKeLocalY;
        }
    }

    // Món giữ đúng kích thước gốc của asset (scale của prefab). Chỉ khi ô không đủ chỗ cho đủ sức chứa
    // mới thu nhỏ đều cả 3 chiều, ít nhất có thể. Lưới cột x hàng x lớp tính theo kích thước thật của món.
    // Xếp cột trước, từ vách sau ra trước, rồi mới chồng lớp; BanMotMon lấy món đặt sau cùng nên phía trước/lớp trên vơi trước.
    private void XepVaoViTri(GameObject vat, int chiSo)
    {
        vat.transform.localRotation = Quaternion.identity;
        vat.transform.localScale = TiLeGoc(vat);
        Bounds b = BaoQuanh(vat);
        if (b.size.x < b.size.z) // mặt rộng của món quay ra phía người chơi
        {
            vat.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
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
            if (soCot * soHang * soLop >= sucChuaToiDa) break;
        }
        if (heSo < .999f)
        {
            vat.transform.localScale *= heSo;
            b = BaoQuanh(vat);
        }

        int hangDung = Mathf.Min(soHang, Mathf.CeilToInt(sucChuaToiDa / (float)soCot)); // ưu tiên một lớp, trải kín chiều sâu
        int cot = chiSo % soCot, hang = chiSo / soCot % hangDung, lop = chiSo / (soCot * hangDung);
        Vector3 tamO = new Vector3(
            (cot + .5f) * kichThuocO.x / soCot - kichThuocO.x * .5f,
            MatKeLocalY + lop * (b.size.y + .005f),
            tamVungXepZ - kichThuocO.y * .5f + (hang + .5f) * kichThuocO.y / hangDung);
        Vector3 dich = transform.TransformPoint(tamO) - new Vector3(b.center.x, b.min.y, b.center.z);
        vat.transform.position += dich;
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
