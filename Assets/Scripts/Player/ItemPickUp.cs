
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
    private Rigidbody rigidbodyVat;
    private HieuUngChon vienDangChon;
    private float thoiGianDatLienTiep;
    private const float KhoangCachDatLienTiep = 0.16f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi) return;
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
        if (vatDangCam == null || MayTinhTuongTac.NguoiChoiDangMoMayTinh) return;
        ThungHang thungHang = vatDangCam.GetComponent<ThungHang>();
        if (thungHang == null) return;

        string goiY = thungHang.NapMo
            ? "Nhin vao ke va nhan [F] de xep hang | [E] tha thung"
            : "Nhan [F] de mo nap thung | [E] tha thung";
        GUIStyle kieu = new GUIStyle(GUI.skin.label);
        kieu.alignment = TextAnchor.MiddleCenter;
        kieu.fontSize = 20;
        kieu.normal.textColor = Color.white;
        GUI.Label(new Rect(Screen.width * .2f, Screen.height * .84f, Screen.width * .6f, 40f), goiY, kieu);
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
        rigidbodyVat = vat.GetComponent<Rigidbody>();

        if (rigidbodyVat != null) rigidbodyVat.isKinematic = true;
        BatTatCollider(vat, false);

        // gan vat vao tay
        vatDangCam.transform.SetParent(viTriCam);
        vatDangCam.transform.localPosition = Vector3.zero;
        vatDangCam.transform.localRotation = Quaternion.identity;


            
    }

    private void ThaVat()
    {
        vatDangCam.transform.SetParent(null);

        Vector3 goc = vatDangCam.transform.eulerAngles;
        vatDangCam.transform.rotation = Quaternion.Euler(0f, goc.y, 0f);

        BatTatCollider(vatDangCam, true);
        ThungHang thungHang = vatDangCam.GetComponent<ThungHang>();
        if (thungHang != null) thungHang.TatVaChamHangTrongThung();
        if(rigidbodyVat != null)
        {
            rigidbodyVat.isKinematic = false;
        }
        QuenVat();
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

    private void QuenVat()
    {
        vatDangCam = null;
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
                if (QuanLyNgayMot.Instance != null)
                    QuanLyNgayMot.Instance.CapNhatThongBao("Da mo thung. Nhin vao ke va nhan F de xep tung mon.");
                return;
            }

            ODatHang oTrong = TimOTrongGanNhat(thungHang.MaSanPham);
            if (oTrong == null)
            {
                if (QuanLyNgayMot.Instance != null)
                    QuanLyNgayMot.Instance.CapNhatThongBao("Khong tim thay o trong phu hop. Hay nhin vao mot o ke gan hon.");
                return;
            }

            GameObject sanPhamMoi = thungHang.LayMotMon();
            if (sanPhamMoi != null && oTrong.DatVat(sanPhamMoi))
            {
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
