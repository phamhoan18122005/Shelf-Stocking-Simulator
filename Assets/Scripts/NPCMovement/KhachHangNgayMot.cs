using UnityEngine;

public class KhachHangNgayMot : MonoBehaviour
{
    public int ThuTuKhach { get; private set; }
    public float ThoiGianVaoHang { get; private set; }

    public void CaiDat(int thuTu)
    {
        ThuTuKhach = thuTu;
        ThoiGianVaoHang = Time.time;
        gameObject.name = "Khách hàng " + thuTu;
    }
}
