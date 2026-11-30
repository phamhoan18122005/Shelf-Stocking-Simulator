using UnityEngine;

public class SanPhamHangHoa : MonoBehaviour
{
    [SerializeField] private string maSanPham;
    [SerializeField] private string tenSanPham;
    [SerializeField] private int giaVon;
    [SerializeField] private int giaBanLe;

    public string MaSanPham => maSanPham;
    public string TenSanPham => tenSanPham;
    public int GiaVon => giaVon;
    public int GiaBanLe => giaBanLe;

    public void CaiDat(string ma, string ten, int von, int giaBan)
    {
        maSanPham = ma;
        tenSanPham = ten;
        giaVon = von;
        giaBanLe = giaBan;
    }
}
