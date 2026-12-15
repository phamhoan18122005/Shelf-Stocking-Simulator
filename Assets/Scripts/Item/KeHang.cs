using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Gốc của một kệ/tủ di chuyển được (prefab trong Resources/ShelfStocking, xem QuanLyKe.CacLoai). Mặt trước là +z local.
/// QuanLyKe dùng để tắt va chạm khi đang nhấc và tô màu xanh/đỏ báo chỗ đặt hợp lệ.
/// </summary>
public class KeHang : MonoBehaviour
{
    [SerializeField] private Vector3 kichThuoc = new Vector3(1.45f, 2.3f, .62f); // rộng x cao x sâu, đáy tại y = 0
    [SerializeField] private bool haiMat; // kệ đôi: khách lấy hàng ở cả mặt trước và mặt sau

    private Collider[] vaCham;
    private NavMeshObstacle vatCan;
    private Renderer[] hinh;
    private MaterialPropertyBlock mau;

    public Vector3 KichThuoc => kichThuoc;
    public bool HaiMat => haiMat;
    /// <summary>Mã loại (tên prefab) để lưu/tải.</summary>
    public string Loai { get; set; }

    private void Awake()
    {
        vaCham = GetComponents<Collider>(); // chỉ va chạm thân kệ; vùng ô (trigger) nằm ở con
        if (vaCham.Length == 0) // quầy thu ngân: gốc rỗng bọc các mô hình có sẵn trong scene
            vaCham = System.Array.FindAll(GetComponentsInChildren<Collider>(), c => !c.isTrigger);
        vatCan = GetComponent<NavMeshObstacle>();
        hinh = GetComponentsInChildren<Renderer>(); // lấy lúc chưa có hàng nên chỉ gồm mô hình kệ
        mau = new MaterialPropertyBlock();
    }

    /// <summary>Dùng khi gắn KeHang lúc chạy cho vật có sẵn trong scene (quầy thu ngân).</summary>
    public void DatKichThuoc(Vector3 kt) => kichThuoc = kt;

    public void BatVaCham(bool bat)
    {
        foreach (Collider c in vaCham) c.enabled = bat;
        if (vatCan != null) vatCan.enabled = bat;
    }

    /// <summary>null = màu gốc.</summary>
    public void ToMau(Color? m)
    {
        foreach (Renderer r in hinh)
        {
            if (r == null) continue;
            if (m == null) { r.SetPropertyBlock(null); continue; }
            mau.SetColor("_BaseColor", m.Value);
            mau.SetColor("_Color", m.Value);
            mau.SetColor("baseColorFactor", m.Value); // shader glTFast của mô hình .glb
            r.SetPropertyBlock(mau);
        }
    }
}
