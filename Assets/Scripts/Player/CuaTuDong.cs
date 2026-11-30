using System.Collections.Generic;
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
    [SerializeField] private Vector3 doDichChuyenKhiMo = new Vector3(1.4f, 0f, 0f);
    [SerializeField] private Vector3 gocXoayKhiMo = new Vector3(0f, 90f, 0f);
    [SerializeField] private float banKinhMoCua = 3.5f;
    [SerializeField] private float tocDoMoDong = 3f;
    [SerializeField] private float thoiGianMoSauKhiGiaoHang = 8f;
    [SerializeField] private bool tatVaChamKhiMo = true;

    private Vector3 viTriDongLocal;
    private Vector3 viTriDongLocalThuHai;
    private Quaternion gocDongLocal;
    private Quaternion gocDongLocalThuHai;
    private float thoiGianMoConLai;
    private Collider[] cacVaCham;
    private bool[] trangThaiVaChamBanDau;
    private Collider[] cacVaChamCuaThuHai;
    private bool[] trangThaiVaChamCuaThuHaiBanDau;
    private Collider[] cacVaChamTrongVungCua;
    private bool[] trangThaiVaChamTrongVungBanDau;
    private Vector3 tamVungCua;

    public Vector3 HuongRaNgoai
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

    private void Awake()
    {
        if (canhCua == null) canhCua = transform;
        if (canhCuaThuHai == null && transform.parent != null)
            canhCuaThuHai = transform.parent.Find("Cube.010");
        viTriDongLocal = canhCua.localPosition;
        gocDongLocal = canhCua.localRotation;
        if (canhCuaThuHai != null)
        {
            viTriDongLocalThuHai = canhCuaThuHai.localPosition;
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
        tamVungCua = TinhTamCua(cacVaCham, canhCua.position);
        if (canhCuaThuHai != null)
        {
            Vector3 tamCanhThuHai = TinhTamCua(cacVaChamCuaThuHai, canhCuaThuHai.position);
            tamVungCua = (tamVungCua + tamCanhThuHai) * .5f;
        }
        ThuThapVaChamTrongVungCua();
        TimNguoiChoi();
    }

    private void Update()
    {
        if (nguoiChoi == null) TimNguoiChoi();

        bool nguoiChoiGanCua = nguoiChoi != null &&
            Vector3.Distance(nguoiChoi.position, tamVungCua) <= banKinhMoCua;

        if (thoiGianMoConLai > 0f)
            thoiGianMoConLai -= Time.deltaTime;

        bool canMo = nguoiChoiGanCua || thoiGianMoConLai > 0f;
        CapNhatVaChamTrongVungCua(canMo);
        CapNhatVaCham(canMo);
        CapNhatVaChamCuaThuHai(canMo);
        if (moBangTruot)
        {
            Vector3 doDichChuyen = new Vector3(Mathf.Abs(doDichChuyenKhiMo.x),
                doDichChuyenKhiMo.y, doDichChuyenKhiMo.z);
            Vector3 viTriDich = canMo ? viTriDongLocal + doDichChuyen : viTriDongLocal;
            canhCua.localPosition = Vector3.Lerp(canhCua.localPosition, viTriDich,
                tocDoMoDong * Time.deltaTime);
            if (canhCuaThuHai != null)
            {
                Vector3 viTriDichThuHai = canMo
                    ? viTriDongLocalThuHai - doDichChuyen
                    : viTriDongLocalThuHai;
                canhCuaThuHai.localPosition = Vector3.Lerp(canhCuaThuHai.localPosition,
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

    private void ThuThapVaChamTrongVungCua()
    {
        Transform gocCua = transform.parent != null ? transform.parent : transform;
        Renderer[] hinhCua = canhCuaThuHai != null
            ? canhCuaThuHai.GetComponentsInChildren<Renderer>(true)
            : new Renderer[0];
        List<Renderer> tatCaHinh = new List<Renderer>(canhCua.GetComponentsInChildren<Renderer>(true));
        tatCaHinh.AddRange(hinhCua);

        Bounds boundsCua = new Bounds(tamVungCua, Vector3.zero);
        bool coBounds = false;
        foreach (Renderer hinh in tatCaHinh)
        {
            if (!coBounds) { boundsCua = hinh.bounds; coBounds = true; }
            else boundsCua.Encapsulate(hinh.bounds);
        }
        if (!coBounds)
        {
            foreach (Collider vaCham in gocCua.GetComponentsInChildren<Collider>(true))
            {
                if (!coBounds) { boundsCua = vaCham.bounds; coBounds = true; }
                else boundsCua.Encapsulate(vaCham.bounds);
            }
        }
        if (!coBounds) return;

        tamVungCua = boundsCua.center;
        // Model Nha có các collider tách/ghép không khớp bounds của mesh cửa.
        // Tắt collider của riêng vỏ Nha khi người chơi ở lối cửa để không bị
        // các collider mặt tiền vô hình chặn lại.
        cacVaChamTrongVungCua = gocCua.GetComponentsInChildren<Collider>(true);
        trangThaiVaChamTrongVungBanDau = new bool[cacVaChamTrongVungCua.Length];
        for (int i = 0; i < cacVaChamTrongVungCua.Length; i++)
            trangThaiVaChamTrongVungBanDau[i] = cacVaChamTrongVungCua[i].enabled;
    }

    private void CapNhatVaChamTrongVungCua(bool canMo)
    {
        if (!tatVaChamKhiMo || cacVaChamTrongVungCua == null) return;
        for (int i = 0; i < cacVaChamTrongVungCua.Length; i++)
        {
            if (cacVaChamTrongVungCua[i] == null) continue;
            bool batVaCham = canMo ? false : trangThaiVaChamTrongVungBanDau[i];
            if (cacVaChamTrongVungCua[i].enabled != batVaCham)
                cacVaChamTrongVungCua[i].enabled = batVaCham;
        }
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
        Camera cameraChinh = Camera.main;
        if (cameraChinh == null) return;
        FirstPersonController dieuKhien = cameraChinh.GetComponentInParent<FirstPersonController>();
        nguoiChoi = dieuKhien != null ? dieuKhien.transform : cameraChinh.transform;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, banKinhMoCua);
    }
}
