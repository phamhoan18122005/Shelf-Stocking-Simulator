
using UnityEngine;
using UnityEngine.InputSystem;

public class ItemPickUp : MonoBehaviour
{
    [Header("Tham Chieu")]
    [SerializeField] private Transform camNhin;
    [SerializeField] private Transform viTriCam;
    [SerializeField] private QuanLyNhiemVu quanLyNhiemVu;

    [Header("Cai Dat")]
    [SerializeField] private float khoangCachNhat = 3f;
    [SerializeField] private LayerMask lopTuongTac; // chon layer tuong tac
    [SerializeField] private LayerMask lopODat;
    [SerializeField] private LayerMask lopHang;

    private GameObject vatDangCam;
    private ThungHang thungDangCam;
    // vị trí thùng tính theo camera, lệch phải để không che tâm ngắm; mở nắp thì nghiêng miệng thùng về phía người chơi
    private static readonly Vector3 ViTriThungDong = new Vector3(0.3f, -0.42f, 1.15f);
    private static readonly Vector3 ViTriThungMo = new Vector3(0.3f, -0.36f, 1.1f);
    public bool DangCamVat => vatDangCam != null;
    private Rigidbody rigidbodyVat;
    private CharacterController thanNguoiChoi;
    private Vector3 tiLeGocVat; // Player có scale không đều: gắn/gỡ khỏi camera làm méo thùng dần, nên trả lại tỉ lệ gốc khi thả
    private HieuUngChon vienDangChon;
    private float thoiGianDatLienTiep;
    private const float KhoangCachDatLienTiep = 0.16f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (quanLyNhiemVu == null)
            quanLyNhiemVu = FindFirstObjectByType<QuanLyNhiemVu>();
        thanNguoiChoi = GetComponentInParent<CharacterController>();
    }

    // Update is called once per frame
    void Update()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi || QuanLyKe.DangDiChuyenKe) return;
        if (Keyboard.current == null || Mouse.current == null) return;

        // Give the PC interaction priority over the existing F-to-stock action.
        if (Keyboard.current.fKey.wasPressedThisFrame && MayTinhTuongTac.DangNhinMayTinh(camNhin, 2.5f))
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if(vatDangCam == null)
            {
                NhatVat();
            }
            else
            {
                ThaVat();
            }
        }
        //chuot trai tha vat len ke
        if (Mouse.current.leftButton.wasPressedThisFrame && vatDangCam != null)
        {
            thoiGianDatLienTiep = 0f;
            DatLenKe();
        }
        else if (Mouse.current.leftButton.isPressed && vatDangCam != null
                 && vatDangCam.GetComponent<ThungHang>() != null)
        {
            thoiGianDatLienTiep += Time.deltaTime;
            if (thoiGianDatLienTiep >= KhoangCachDatLienTiep)
            {
                thoiGianDatLienTiep = 0f;
                DatLenKe();
            }
        }

        if(Keyboard.current.fKey.wasPressedThisFrame && vatDangCam != null)
        {
            LayHangDatLenKe();
        }
    }

    private void OnGUI()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi) return;
        if (MenuGame.DangMo) return;
        KieuGiaoDien.BatDauVe();

        if (vatDangCam == null)
        {
            VeGoiYNhatThung();
            return;
        }

        ThungHang thungHang = vatDangCam.GetComponent<ThungHang>();
        if (thungHang == null) return;

        KieuGiaoDien.VeDongPhim("F", thungHang.NapMo ? "Xếp hàng lên kệ" : "Mở nắp thùng", "E", "Thả thùng");
    }

    private void VeGoiYNhatThung()
    {
        if (camNhin == null || !Physics.Raycast(camNhin.position, camNhin.forward,
                out RaycastHit hit, khoangCachNhat, lopTuongTac, QueryTriggerInteraction.Ignore))
            return;

        ThungHang box = hit.collider.GetComponentInParent<ThungHang>();
        if (box == null || box.SoLuongConLai <= 0) return;
        KieuGiaoDien.VeDongPhim("E", "Nhặt thùng " + box.name);
    }

    private void NhatVat()
    {
        Ray tia = new Ray(camNhin.position, camNhin.forward);


        if (!Physics.Raycast(tia, out RaycastHit diemTrung, khoangCachNhat, lopTuongTac))
        {
            return;
        }
        GameObject vat = diemTrung.collider.attachedArticulationBody != null ? diemTrung.collider.attachedArticulationBody.gameObject : diemTrung.collider.gameObject;

        vatDangCam = vat;
        thungDangCam = vat.GetComponent<ThungHang>();
        rigidbodyVat = vat.GetComponent<Rigidbody>();

        if (rigidbodyVat != null) rigidbodyVat.isKinematic = true;
        BatTatCollider(vat, false);

        // gan vat vao tay
        tiLeGocVat = vatDangCam.transform.localScale;
        vatDangCam.transform.SetParent(viTriCam);
        vatDangCam.transform.localPosition = Vector3.zero;
        vatDangCam.transform.localRotation = Quaternion.identity;


            
    }

    private void ThaVat()
    {
        vatDangCam.transform.SetParent(null);
        vatDangCam.transform.localScale = tiLeGocVat;

        Vector3 goc = vatDangCam.transform.eulerAngles;
        vatDangCam.transform.rotation = Quaternion.Euler(0f, goc.y, 0f);

        DatRaNgoaiThanNguoi(vatDangCam.transform);
        BatTatCollider(vatDangCam, true);
        ThungHang thungHang = vatDangCam.GetComponent<ThungHang>();
        if (thungHang != null) thungHang.TatVaChamHangTrongThung();
        if(rigidbodyVat != null)
        {
            rigidbodyVat.isKinematic = false;
            rigidbodyVat.linearVelocity = Vector3.zero;
            rigidbodyVat.angularVelocity = Vector3.zero;
        }
        QuenVat();
    }
    // Nhìn xuống rồi thả: thùng lọt vào thân / dưới chân người chơi, bị giẫm ép xuống đất rồi bật văng. Đưa thùng ra trước mặt.
    private void DatRaNgoaiThanNguoi(Transform vat)
    {
        if (thanNguoiChoi == null) return;
        Vector3 tam = thanNguoiChoi.transform.position;
        Vector3 truoc = Vector3.ProjectOnPlane(camNhin.forward, Vector3.up);
        if (truoc.sqrMagnitude < .01f) truoc = thanNguoiChoi.transform.forward;
        truoc.Normalize();
        Vector3 p = vat.position;
        float doc = Vector3.Dot(p - tam, truoc);
        float can = thanNguoiChoi.radius + .35f; // bán kính thân + nửa đường chéo đáy thùng
        if (doc < can) p += truoc * (can - doc);
        float chan = tam.y + thanNguoiChoi.center.y - thanNguoiChoi.height * .5f;
        p.y = Mathf.Max(p.y, chan + .25f);
        vat.position = p;
    }

    private void DatLenKe()
    {
        Ray tia = new Ray(camNhin.position, camNhin.forward);

        if(Physics.Raycast(tia, out RaycastHit diemTrung, khoangCachNhat, lopODat, QueryTriggerInteraction.Collide))
        {
            ODatHang oDat = diemTrung.collider.GetComponent<ODatHang>();
            if (vatDangCam.GetComponent<ThungHang>() != null)
            {
                LayHangDatLenKe();
                return;
            }

            if(oDat != null && oDat.DatVat(vatDangCam))
            {
                BatTatCollider(vatDangCam, true);
                if (quanLyNhiemVu != null) quanLyNhiemVu.TangTienDo();
                QuenVat();
            }
        }
    }

    private void LateUpdate()
    {
        if (thungDangCam == null || vatDangCam == null || vatDangCam.transform.parent != viTriCam) return;
        bool mo = thungDangCam.NapMo;
        Transform t = vatDangCam.transform;
        float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
        Vector3 dich = viTriCam.InverseTransformPoint(camNhin.TransformPoint(mo ? ViTriThungMo : ViTriThungDong));
        Quaternion goc = Quaternion.Inverse(viTriCam.rotation) * camNhin.rotation * Quaternion.Euler(mo ? -60f : -10f, 0f, 0f);
        t.localPosition = Vector3.Lerp(t.localPosition, dich, k);
        t.localRotation = Quaternion.Slerp(t.localRotation, goc, k);
    }

    private void QuenVat()
    {
        vatDangCam = null;
        thungDangCam = null;
        rigidbodyVat = null;
    }

    private void LayHangDatLenKe()
    {
        if (vatDangCam == null) { Debug.Log("F: chua cam thung"); return; }

        ThungHang thungHang = vatDangCam.GetComponent<ThungHang>();
        if (thungHang != null)
        {
            if (!thungHang.NapMo)
            {
                thungHang.MoNap();
                AmThanhGame.Phat(LoaiAmThanh.MoThung);
                if (QuanLyNgayMot.Instance != null)
                    QuanLyNgayMot.Instance.CapNhatThongBao("Đã mở thùng. Nhìn vào kệ và nhấn F để xếp từng món.");
                return;
            }

            ODatHang oTrong = TimOTrongGanNhat(thungHang.MaSanPham);
            if (oTrong == null)
            {
                if (QuanLyNgayMot.Instance != null)
                    QuanLyNgayMot.Instance.BaoLoi(LyDoKhongXepDuoc(thungHang.MaSanPham));
                return;
            }

            GameObject sanPhamMoi = thungHang.LayMotMon();
            if (sanPhamMoi != null && oTrong.DatVat(sanPhamMoi))
            {
                AmThanhGame.Phat(LoaiAmThanh.DatHang);
                if (quanLyNhiemVu != null) quanLyNhiemVu.TangTienDo();
                if (QuanLyNgayMot.Instance != null)
                    QuanLyNgayMot.Instance.CapNhatThongBao("Đã xếp " + sanPhamMoi.name + " lên kệ.");

                if (thungHang.SoLuongConLai <= 0)
                {
                    Destroy(vatDangCam);
                    QuenVat();
                    if (QuanLyNgayMot.Instance != null)
                        QuanLyNgayMot.Instance.CapNhatThongBao("Thùng đã hết hàng. Bạn có thể ra ngoài lấy thùng khác.");
                }
            }
            else if (sanPhamMoi != null)
            {
                Destroy(sanPhamMoi);
            }
            return;
        }

        ODatHang oDat = TimOTrongGanNhat(null);
        if (oDat == null) { Debug.Log("F: khong co Slot trong nao gan huong nhin"); return; }

        Transform hang = TimHangTrongHop();
        if (hang == null) { Debug.Log("F: thung KHONG con hang layer HangHoa"); return; }

        if (oDat.DatVat(hang.gameObject))
        {
            BatTatCollider(hang.gameObject, true);
            if (quanLyNhiemVu != null) quanLyNhiemVu.TangTienDo();
            Debug.Log("F: dat thanh cong " + hang.name + " vao " + oDat.name);
        }
    }

    // GDD 5.1: nói rõ vì sao không xếp được (ô đầy hay sai loại) thay vì im lặng
    private string LyDoKhongXepDuoc(string maSanPham)
    {
        if (Physics.Raycast(camNhin.position, camNhin.forward, out RaycastHit hit, khoangCachNhat + 1f, lopODat, QueryTriggerInteraction.Collide))
        {
            ODatHang o = hit.collider.GetComponent<ODatHang>();
            if (o != null && !string.IsNullOrEmpty(o.MaSanPham) && o.MaSanPham != maSanPham)
                return "Ô này đang bày loại hàng khác. Mỗi ô chỉ chứa một loại sản phẩm.";
            if (o != null && !ODatHang.HopLoai(maSanPham, o.TuLanh))
                return o.TuLanh ? "Mặt hàng này chỉ bày trên kệ thường, không để trong tủ lạnh."
                    : "Mặt hàng này cần bảo quản lạnh: hãy xếp vào tủ mát hoặc tủ đông.";
            if (o != null && o.DaDay) return "Ô kệ đã đầy.";
        }
        return "Không có ô trống phù hợp gần chỗ bạn nhìn. Hãy lại gần kệ hơn.";
    }

    private ODatHang TimOTrongGanNhat(string maSanPham)
    {
        Collider[] cac0 = Physics.OverlapSphere(camNhin.position, khoangCachNhat + 1f, lopODat, QueryTriggerInteraction.Collide);

        ODatHang tot = null;
        float gocTotNhat = 35f;

        foreach (Collider c in cac0)
        {
            ODatHang o = c.GetComponent<ODatHang>();
            if (o == null || o.DaDay) continue;
            if (!string.IsNullOrEmpty(o.MaSanPham) && o.MaSanPham != maSanPham) continue;
            if (maSanPham != null && !ODatHang.HopLoai(maSanPham, o.TuLanh)) continue;

            float goc = Vector3.Angle(camNhin.forward, c.bounds.center - camNhin.position);
            if (goc < gocTotNhat)
            {
                gocTotNhat = goc;
                tot = o;
            }
        }
        return tot;
    }

    // tim mon hang dau tien con nam trong thung ( dua theo layer hanghoa)
    private Transform TimHangTrongHop()
    {
        foreach (Transform con in vatDangCam.GetComponentsInChildren<Transform>())
        {
            if (con.gameObject == vatDangCam) continue;
            if ((lopHang.value & (1 << con.gameObject.layer)) != 0)
                return con;
        }
        return null;
    }

    private void BatTatCollider(GameObject vat, bool bat)
    {
        if (vat == null) return;
        foreach (Collider c in vat.GetComponentsInChildren<Collider>(true))
            c.enabled = bat;
    }

    
}
