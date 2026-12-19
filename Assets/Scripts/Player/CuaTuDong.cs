using UnityEngine;

/// <summary>
/// Mở cửa khi người chơi đến gần. Gắn component lên object cửa và kéo phần
/// cánh cửa vào CanhCua nếu pivot của cánh không nằm đúng vị trí bản lề.
/// </summary>
public class CuaTuDong : MonoBehaviour
{
    [Header("Tham chiếu")]
    [SerializeField] private Transform canhCua;
    [SerializeField] private Transform canhCuaThuHai;
    [SerializeField] private Transform nguoiChoi;

    [Header("Cài đặt cửa")]
    [SerializeField] private bool moBangTruot = true;
    [SerializeField] private Vector3 doDichChuyenKhiMo = new Vector3(2f, 0f, 0f);
    [SerializeField] private Vector3 gocXoayKhiMo = new Vector3(0f, 90f, 0f);
    [SerializeField] private float banKinhMoCua = 4.5f;
    [SerializeField] private float tocDoMoDong = 3f;
    [SerializeField] private float thoiGianMoSauKhiGiaoHang = 8f;
    [SerializeField] private bool tatVaChamKhiMo = true;

    private Vector3 viTriDongLocal;
    private Vector3 viTriDongLocalThuHai;
    private Vector3 viTriDongWorld;
    private Vector3 viTriDongWorldThuHai;
    private Vector3 trucTruotCua = Vector3.right;
    private Quaternion gocDongLocal;
    private Quaternion gocDongLocalThuHai;
    private float thoiGianMoConLai;
    private Collider[] cacVaCham;
    private bool[] trangThaiVaChamBanDau;
    private Collider[] cacVaChamCuaThuHai;
    private bool[] trangThaiVaChamCuaThuHaiBanDau;
    private FirstPersonController dieuKhienNguoiChoi;
    private CharacterController vaChamNguoiChoi;
    private Vector3 tamVungCua;
    private float khoangTruot = 1.5f;
    private float nuaKheCua = 1f;

    /// <summary>Hướng ra ngoài: vuông góc mặt tường chứa cửa, quay về phía xa một điểm trong nhà.</summary>
    public Vector3 HuongRaNgoai(Vector3 diemTrongNha)
    {
        Vector3 ra = Vector3.Cross(Vector3.up, TrucNgangCua());
        Vector3 vaoTrong = diemTrongNha - tamVungCua; vaoTrong.y = 0f;
        return Vector3.Dot(ra, vaoTrong) > 0f ? -ra : ra;
    }

    /// <summary>Phía bên cạnh cửa (dọc mặt tường) dùng để xếp thùng giao hàng.</summary>
    public Vector3 HuongBenCanhCua
    {
        get
        {
            if (transform.parent == null) return -transform.forward;
            Vector3 viTriTuongDoi = transform.localPosition;
            if (Mathf.Abs(viTriTuongDoi.z) >= Mathf.Abs(viTriTuongDoi.x))
                return Mathf.Sign(viTriTuongDoi.z) * transform.parent.forward;
            return Mathf.Sign(viTriTuongDoi.x) * transform.parent.right;
        }
    }

    public Vector3 ViTriCua => tamVungCua;
    /// <summary>Trục hai cánh cửa trượt theo (nằm trong mặt tường).</summary>
    public Vector3 TrucTruot => trucTruotCua;
    /// <summary>Nửa bề rộng khe cửa khi mở hết.</summary>
    public float NuaKheCua => nuaKheCua;

    private void Awake()
    {
        if (canhCua == null) canhCua = transform;
        if (canhCuaThuHai == null && transform.parent != null)
            canhCuaThuHai = TimCon(transform.parent, "Cube.010");
        viTriDongLocal = canhCua.localPosition;
        viTriDongWorld = canhCua.position;
        gocDongLocal = canhCua.localRotation;
        if (canhCuaThuHai != null)
        {
            viTriDongLocalThuHai = canhCuaThuHai.localPosition;
            viTriDongWorldThuHai = canhCuaThuHai.position;
            gocDongLocalThuHai = canhCuaThuHai.localRotation;
            cacVaChamCuaThuHai = canhCuaThuHai.GetComponentsInChildren<Collider>(true);
            trangThaiVaChamCuaThuHaiBanDau = new bool[cacVaChamCuaThuHai.Length];
            for (int i = 0; i < cacVaChamCuaThuHai.Length; i++)
                trangThaiVaChamCuaThuHaiBanDau[i] = cacVaChamCuaThuHai[i].enabled;
        }
        cacVaCham = canhCua.GetComponentsInChildren<Collider>(true);
        trangThaiVaChamBanDau = new bool[cacVaCham.Length];
        for (int i = 0; i < cacVaCham.Length; i++)
            trangThaiVaChamBanDau[i] = cacVaCham[i].enabled;
        Vector3 tamCanhMot = TinhTamHinh(canhCua, cacVaCham, canhCua.position);
        tamVungCua = tamCanhMot;
        if (canhCuaThuHai != null)
        {
            Vector3 tamCanhHai = TinhTamHinh(canhCuaThuHai, cacVaChamCuaThuHai, canhCuaThuHai.position);
            Vector3 khoangCachHaiCanh = tamCanhHai - tamCanhMot;
            khoangCachHaiCanh.y = 0f;
            if (khoangCachHaiCanh.sqrMagnitude > .01f)
                trucTruotCua = khoangCachHaiCanh.normalized;
            tamVungCua = (tamCanhMot + tamCanhHai) * .5f;
        }
        else if (transform.parent != null)
            trucTruotCua = transform.parent.right;
        // cánh chỉ trượt đúng bề rộng của nó: cửa sát góc nhà, trượt xa hơn thì cánh lòi ra ngoài tường hông
        Renderer hinhCanh = canhCua.GetComponentInChildren<Renderer>();
        if (hinhCanh != null)
        {
            Vector3 kt = hinhCanh.bounds.size;
            khoangTruot = Mathf.Abs(trucTruotCua.x) * kt.x + Mathf.Abs(trucTruotCua.z) * kt.z;
        }
        nuaKheCua = canhCuaThuHai != null ? khoangTruot : khoangTruot * .5f; // mở hết thì khe = bề rộng các cánh
        TimNguoiChoi();
    }

    private void Update()
    {
        if (nguoiChoi == null || dieuKhienNguoiChoi == null) TimNguoiChoi();

        Vector3 viTriNguoiChoi = nguoiChoi != null ? nguoiChoi.position : transform.position;
        Vector2 viTriNgangNguoiChoi = new Vector2(viTriNguoiChoi.x, viTriNguoiChoi.z);
        Vector2 viTriNgangCua = new Vector2(tamVungCua.x, tamVungCua.z);
        bool nguoiChoiGanCua = nguoiChoi != null &&
            Vector2.Distance(viTriNgangNguoiChoi, viTriNgangCua) <= banKinhMoCua;

        if (thoiGianMoConLai > 0f)
            thoiGianMoConLai -= Time.deltaTime;

        bool canMo = nguoiChoiGanCua || thoiGianMoConLai > 0f || CoKhachGanCua(viTriNgangCua);
        CapNhatVaCham(canMo);
        CapNhatVaChamCuaThuHai(canMo);
        if (dieuKhienNguoiChoi != null)
            dieuKhienNguoiChoi.SetDoorPassThrough(canMo && NguoiChoiTrongLoDi(), this);
        if (moBangTruot)
        {
            float khoangMo = khoangTruot;
            Vector3 viTriDich = canMo ? viTriDongWorld - trucTruotCua * khoangMo : viTriDongWorld;
            canhCua.position = Vector3.Lerp(canhCua.position, viTriDich,
                tocDoMoDong * Time.deltaTime);
            if (canhCuaThuHai != null)
            {
                Vector3 viTriDichThuHai = canMo
                    ? viTriDongWorldThuHai + trucTruotCua * khoangMo
                    : viTriDongWorldThuHai;
                canhCuaThuHai.position = Vector3.Lerp(canhCuaThuHai.position,
                    viTriDichThuHai, tocDoMoDong * Time.deltaTime);
            }
        }
        else
        {
            Quaternion gocDich = canMo
                ? gocDongLocal * Quaternion.Euler(gocXoayKhiMo)
                : gocDongLocal;
            canhCua.localRotation = Quaternion.Slerp(canhCua.localRotation, gocDich,
                tocDoMoDong * Time.deltaTime);
            if (canhCuaThuHai != null)
            {
                Quaternion gocDichThuHai = canMo
                    ? gocDongLocalThuHai * Quaternion.Euler(-gocXoayKhiMo)
                    : gocDongLocalThuHai;
                canhCuaThuHai.localRotation = Quaternion.Slerp(canhCuaThuHai.localRotation,
                    gocDichThuHai, tocDoMoDong * Time.deltaTime);
            }
        }
    }

    private bool CoKhachGanCua(Vector2 viTriNgangCua)
    {
        var cacKhach = DayOneNpcBootstrap.Instance != null ? DayOneNpcBootstrap.Instance.ActiveCustomers : null;
        if (cacKhach == null) return false;
        float banKinhBinhPhuong = banKinhMoCua * banKinhMoCua;
        for (int i = 0; i < cacKhach.Count; i++)
        {
            if (cacKhach[i] == null) continue;
            Vector3 p = cacKhach[i].transform.position;
            if ((new Vector2(p.x, p.z) - viTriNgangCua).sqrMagnitude <= banKinhBinhPhuong) return true;
        }
        return false;
    }

    private static Vector3 TinhTamCua(Collider[] cacCollider, Vector3 viTriMacDinh)
    {
        if (cacCollider == null || cacCollider.Length == 0) return viTriMacDinh;
        Bounds boundsTong = cacCollider[0].bounds;
        for (int i = 1; i < cacCollider.Length; i++)
        {
            if (cacCollider[i] != null) boundsTong.Encapsulate(cacCollider[i].bounds);
        }
        return boundsTong.center;
    }

    private static Vector3 TinhTamHinh(Transform canh, Collider[] colliders, Vector3 viTriMacDinh)
    {
        Renderer[] renderers = canh.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds.center;
        }
        return TinhTamCua(colliders, viTriMacDinh);
    }

    private const float SauVungQuaCua = 1.2f; // mặt tiền dày ~0,7 m + bán kính người chơi: xa hơn mức này thì va chạm bình thường

    private Vector3 TrucNgangCua()
    {
        Vector3 ngang = trucTruotCua; ngang.y = 0f;
        if (ngang.sqrMagnitude < .01f) ngang = Vector3.right;
        return ngang.normalized;
    }

    /// <summary>Chỉ tắt va chạm khi người chơi đứng đúng trước khe cửa và sát mặt tường;
    /// đứng lệch sang cạnh cửa thì vẫn va chạm tường bình thường (không bị kéo ngang vào khe).</summary>
    private bool NguoiChoiTrongLoDi()
    {
        if (nguoiChoi == null) return false;
        Vector3 lech = nguoiChoi.position - tamVungCua;
        Vector3 ngang = TrucNgangCua();
        if (Mathf.Abs(Vector3.Dot(lech, Vector3.Cross(Vector3.up, ngang))) > SauVungQuaCua) return false;
        if (dieuKhienNguoiChoi != null && dieuKhienNguoiChoi.DangDiQuaCua) return true; // đang qua thì giữ tới khi ra khỏi vùng sâu
        float banKinh = vaChamNguoiChoi != null ? vaChamNguoiChoi.radius : .5f;
        return Mathf.Abs(Vector3.Dot(lech, ngang)) <= Mathf.Max(.05f, nuaKheCua - banKinh) + .1f;
    }

    /// <summary>Khi đang tắt va chạm để qua cửa: giữ người chơi trong khe cửa thật để không lọt vào tường.</summary>
    public Vector3 GioiHanTrongKheCua(Vector3 viTri, float banKinh)
    {
        Vector3 ngang = TrucNgangCua();
        float x = Vector3.Dot(viTri - tamVungCua, ngang);
        float gioiHan = Mathf.Max(.05f, nuaKheCua - banKinh);
        return viTri + ngang * (Mathf.Clamp(x, -gioiHan, gioiHan) - x);
    }

    private static Transform TimCon(Transform goc, string ten)
    {
        foreach (Transform con in goc)
        {
            if (con.name == ten) return con;
            Transform ketQua = TimCon(con, ten);
            if (ketQua != null) return ketQua;
        }
        return null;
    }

    private void CapNhatVaCham(bool canMo)
    {
        if (!tatVaChamKhiMo || cacVaCham == null) return;
        for (int i = 0; i < cacVaCham.Length; i++)
        {
            if (cacVaCham[i] == null) continue;
            bool batVaCham = canMo ? false : trangThaiVaChamBanDau[i];
            if (cacVaCham[i].enabled != batVaCham)
                cacVaCham[i].enabled = batVaCham;
        }
    }

    private void CapNhatVaChamCuaThuHai(bool canMo)
    {
        if (!tatVaChamKhiMo || cacVaChamCuaThuHai == null) return;
        for (int i = 0; i < cacVaChamCuaThuHai.Length; i++)
        {
            if (cacVaChamCuaThuHai[i] == null) continue;
            bool batVaCham = canMo ? false : trangThaiVaChamCuaThuHaiBanDau[i];
            if (cacVaChamCuaThuHai[i].enabled != batVaCham)
                cacVaChamCuaThuHai[i].enabled = batVaCham;
        }
    }

    public void MoTamThoi(float thoiGian)
    {
        thoiGianMoConLai = Mathf.Max(thoiGianMoConLai,
            Mathf.Max(thoiGian, thoiGianMoSauKhiGiaoHang));
    }

    private void TimNguoiChoi()
    {
        if (dieuKhienNguoiChoi == null)
            dieuKhienNguoiChoi = FindFirstObjectByType<FirstPersonController>();
        if (dieuKhienNguoiChoi != null)
        {
            nguoiChoi = dieuKhienNguoiChoi.transform;
            vaChamNguoiChoi = dieuKhienNguoiChoi.GetComponent<CharacterController>();
            return;
        }
        Camera cameraChinh = Camera.main;
        if (cameraChinh == null) return;
        FirstPersonController dieuKhien = cameraChinh.GetComponentInParent<FirstPersonController>();
        nguoiChoi = dieuKhien != null ? dieuKhien.transform : cameraChinh.transform;
    }

    private void OnDestroy()
    {
        if (dieuKhienNguoiChoi != null)
            dieuKhienNguoiChoi.SetDoorPassThrough(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, banKinhMoCua);
    }
}
