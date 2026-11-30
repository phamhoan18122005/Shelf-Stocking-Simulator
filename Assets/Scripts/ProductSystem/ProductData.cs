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
}