
using UnityEngine;

public class ShelfInventoryTest : MonoBehaviour
{
    [Header("Sản phẩm cần kiểm tra")]
    public ProductData testProduct;

    [Min(1)]
    public int testQuantity = 3;

    [Header("Kiểm tra lấy hàng")]
    public bool testTakeProduct = true;

    private void Start()
    {
        ShelfInventoryManager manager =
            ShelfInventoryManager.Instance;

        if (manager == null)
        {
            Debug.LogError("Không tìm thấy InventoryManager!");
            return;
        }

        if (testProduct == null)
        {
            Debug.LogError("Chưa gán sản phẩm kiểm tra!");
            return;
        }

        Debug.Log("===== SHELF INVENTORY TEST =====");

        Debug.Log(
            "Sản phẩm cần tìm: " +
            testProduct.productName
        );

        Debug.Log("Số lượng cần mua: " + testQuantity);

        ShelfInventory shelf =
            manager.FindShelfWithProduct(
                testProduct,
                testQuantity
            );

        if (shelf == null)
        {
            Debug.LogWarning(
                "Không tìm thấy kệ có đủ sản phẩm!"
            );

            return;
        }

        Debug.Log("Tìm thấy kệ: " + shelf.shelfName);

        Debug.Log(
            "Điểm đến: " +
            shelf.destinationPoint.gameObject.name
        );

        Debug.Log(
            "Tồn kho trước khi lấy: " +
            shelf.GetStock(testProduct)
        );

        if (testTakeProduct)
        {
            shelf.TakeProduct(testProduct, testQuantity);

            Debug.Log(
                "Tồn kho sau khi lấy: " +
                shelf.GetStock(testProduct)
            );
        }
    }
}
