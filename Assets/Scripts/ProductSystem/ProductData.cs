using UnityEngine;

public enum ProductCategory
{
    Food,
    Drink,
    Dairy,
    Snack,
    Household,
    Other
}

[CreateAssetMenu(
    fileName = "NewProduct",
    menuName = "Shop/Product Data"
)]
public class ProductData : ScriptableObject
{
    [Header("Thông tin sản phẩm")]
    public string productID;
    public string productName;
    public ProductCategory category;

    [Header("Giá sản phẩm")]
    [Min(0)]
    public int price;

    [Header("Hình ảnh và mô hình")]
    public Sprite icon;
    public GameObject productPrefab;

    // Legacy fields used by the original day, ordering, and delivery systems.
    // Keeping these serialized names allows existing product assets to load unchanged.
    [Header("Legacy store data")]
    public string maSanPham;
    public string tenSanPham;
    public int nhom;

    [Min(0)] public int giaMoiThung;
    [Min(1)] public int soLuongMoiThung = 1;
    [Min(0)] public int giaBanLe;
    [Min(1)] public int capMoKhoa = 1;
    public GameObject model;

    private int giaDeXuatGoc;

    public string MaSanPham => !string.IsNullOrEmpty(maSanPham) ? maSanPham : productID;
    public string TenSanPham => !string.IsNullOrEmpty(tenSanPham) ? tenSanPham : productName;
    public int GiaMoiThung => giaMoiThung;
    public int SoLuongMoiThung => Mathf.Max(1, soLuongMoiThung);
    public int GiaBanLe => giaBanLe > 0 ? giaBanLe : price;
    public int GiaDeXuat => giaDeXuatGoc > 0 ? giaDeXuatGoc : GiaBanLe;
    public int CapMoKhoa => Mathf.Max(1, capMoKhoa);
    public GameObject Model => model != null ? model : productPrefab;
    public int GiaVon => GiaMoiThung > 0 ? GiaMoiThung / SoLuongMoiThung : 0;

    public void SetRuntimeRetailPrice(int value)
    {
        if (giaDeXuatGoc <= 0) giaDeXuatGoc = GiaBanLe;
        giaBanLe = Mathf.Max(GiaVon, value);
        price = giaBanLe;
    }

    private void OnEnable()
    {
        if (giaDeXuatGoc <= 0)
            giaDeXuatGoc = GiaBanLe;
    }
}
