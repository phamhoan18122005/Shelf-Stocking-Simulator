using UnityEngine;

public class ProductItem : MonoBehaviour
{
    [Header("Dữ liệu sản phẩm")]
    [SerializeField] private ProductData productData;

    public ProductData Data => productData;

    public string ProductID =>
        productData != null
        ? productData.MaSanPham
        : "";

    public string ProductName =>
        productData != null
        ? productData.TenSanPham
        : "";

    public int Price =>
        productData != null
        ? productData.GiaBanLe
        : 0;
}
