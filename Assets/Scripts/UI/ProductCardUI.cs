using UnityEngine;
using UnityEngine.UI;

namespace SupermarketWorldUI
{
    public class ProductCardUI : MonoBehaviour
    {
        public Text nameText, priceText, stockText, quantityText;
        public Image productImage;
        public Button plusButton, minusButton;
        private int index;
        private StoreUI owner;

        public void Setup(StoreUI ui, int productIndex)
        {
            owner = ui;
            index = productIndex;
            Product product = StoreState.Instance.products[index];
            nameText.text = TenTiengViet(product.name);
            priceText.text = product.price.ToString("N0") + " đ / thùng " + product.soLuongMoiThung + " món";
            stockText.text = "Tồn kho: " + product.quantity;

            if (productImage)
            {
                productImage.sprite = product.icon;
                productImage.enabled = product.icon != null;
            }

            plusButton.onClick.RemoveAllListeners();
            minusButton.onClick.RemoveAllListeners();
            plusButton.onClick.AddListener(() => owner.ChangeQuantity(index, 1));
            minusButton.onClick.AddListener(() => owner.ChangeQuantity(index, -1));
            UpdateQuantity();
        }

        public void UpdateQuantity()
        {
            if (owner == null) return;
            quantityText.text = owner.GetQuantity(index).ToString();
            stockText.text = "Tồn kho: " + StoreState.Instance.products[index].quantity;
        }

        public static string TenTiengViet(string ten)
        {
            switch (ten)
            {
                case "Kimpab": return "Cơm cuộn Hàn Quốc";
                case "Mango": return "Xoài";
                case "Noodle2": return "Mì gói";
                case "Sushi": return "Sushi";
                case "Strawberry": return "Dâu tây";
                case "Beef": return "Thịt bò";
                case "LaundryDetergent": return "Bột giặt";
                case "Noodle1": return "Mì ăn liền";
                case "LaundryWater": return "Nước giặt";
                case "Pork": return "Thịt heo";
                case "Snack2": return "Snack";
                case "Snack1": return "Khoai tây lát";
                case "OrangeJuice": return "Nước cam";
                case "Vegetable": return "Rau củ";
                case "Milk": return "Sữa";
                case "MouthWash": return "Nước súc miệng";
                default: return ten;
            }
        }
    }
}
