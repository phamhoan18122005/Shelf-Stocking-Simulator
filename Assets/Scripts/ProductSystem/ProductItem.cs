using UnityEngine;

public class ProductItem : MonoBehaviour
{
    [Header("Dữ liệu sản phẩm")]
    [SerializeField] private ProductData productData;

    public ProductData Data => productData;

    public string ProductID =>
        productData != null
        ? productData.productID
        : "";

    public string ProductName =>
        productData != null
        ? productData.productName
        : "";

    public int Price =>
        productData != null
        ? productData.price
        : 0;
}