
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
    private Texture2D promptBackground;
    private GUIStyle promptBoxStyle;
    private GUIStyle promptTextStyle;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (quanLyNhiemVu == null)
            quanLyNhiemVu = FindFirstObjectByType<QuanLyNhiemVu>();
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
        if (MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi) return;
        TaoKieuGoiYNhanhNeuCan();

        if (vatDangCam == null)
        {
            VeGoiYNhatThung();
            return;
        }

        ThungHang thungHang = vatDangCam.GetComponent<ThungHang>();
        if (thungHang == null) return;

        string goiY = thungHang.NapMo
            ? "F  Xếp hàng lên kệ       •       E  Thả thùng"
            : "F  Mở nắp thùng       •       E  Thả thùng";
        VeBangGoiY(goiY, 58f);
    }

    private void VeGoiYNhatThung()
    {
        if (camNhin == null || !Physics.Raycast(camNhin.position, camNhin.forward,
                out RaycastHit hit, khoangCachNhat, lopTuongTac, QueryTriggerInteraction.Ignore))
            return;

        ThungHang box = hit.collider.GetComponentInParent<ThungHang>();
        if (box == null || box.SoLuongConLai <= 0) return;
        VeBangGoiY("E  Nhặt thùng hàng  •  " + box.name, 58f);
    }

    private void VeBangGoiY(string message, float height)
    {
        float width = Mathf.Min(720f, Screen.width - 40f);
        Rect rect = new Rect((Screen.width - width) * .5f, Screen.height * .82f, width, height);
        GUI.Box(rect, GUIContent.none, promptBoxStyle);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 5f, rect.width - 28f, rect.height - 10f), message, promptTextStyle);
    }

    private void TaoKieuGoiYNhanhNeuCan()
    {
        if (promptBoxStyle != null) return;
        promptBackground = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        promptBackground.SetPixel(0, 0, new Color32(12, 24, 36, 235));
        promptBackground.Apply();
        GUIStyleState boxState = new GUIStyleState { background = promptBackground };
        promptBoxStyle = new GUIStyle(GUI.skin.box)
        {
            normal = boxState,
            border = new RectOffset(12, 12, 12, 12),
            padding = new RectOffset(10, 10, 6, 6)
        };
        promptTextStyle = new GUIStyle(GUI.skin.label)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
            fontSize = 21,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color32(242, 248, 252, 255) }
        };
    }

    private void OnDestroy()
    {
        if (promptBackground != null) Destroy(promptBackground);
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
            if (o != null && o.DaKhoa)
                return "Kệ này chưa mua. Mua thêm kệ ở máy tính (" + QuanLyKe.Instance.GiaMoiKe.ToString("N0") + " đ/kệ).";
            if (o != null && !string.IsNullOrEmpty(o.MaSanPham) && o.MaSanPham != maSanPham)
                return "Ô này đang bày loại hàng khác. Mỗi ô chỉ chứa một loại sản phẩm.";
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
