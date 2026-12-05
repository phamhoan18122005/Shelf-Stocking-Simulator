using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProductDatabase", menuName = "Shelf Stocking/Product Database")]
public class ProductDatabase : ScriptableObject
{
    [SerializeField] private List<ProductData> sanPham = new List<ProductData>();

    public IReadOnlyList<ProductData> TatCa => sanPham;
    public ProductData Lay(string ma) => sanPham.Find(p => p != null && p.MaSanPham == ma);

    [ContextMenu("Kiểm tra dữ liệu")]
    private void KiemTra()
    {
        var ma = new HashSet<string>();
        int vonCap1 = 0, loi = 0;
        foreach (var p in sanPham)
        {
            if (p == null || p.Model == null || string.IsNullOrEmpty(p.MaSanPham) || !ma.Add(p.MaSanPham))
            {
                loi++;
                continue;
            }

            if (p.CapMoKhoa == 1) vonCap1 += p.GiaMoiThung;
        }

        Debug.Log($"{sanPham.Count} mặt hàng, {loi} mục lỗi, vốn Cấp 1 = {vonCap1}");
    }
}
