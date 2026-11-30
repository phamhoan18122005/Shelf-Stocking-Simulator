
using System.Collections.Generic;
using UnityEngine;

namespace SupermarketWorldUI
{
    public class StoreState : MonoBehaviour
    {
        public static StoreState Instance;

        public int balance = 2500;
        public int taxDue = 150;
        public int sales = 0;

        public List<Product> products = new List<Product>();

        // Tạo sản phẩm ngay trong Unity Editor
        void Reset()
        {
            InitializeProducts();
        }

        // Tạo sản phẩm nếu danh sách đang trống
        void OnValidate()
        {
            if (products == null || products.Count == 0)
            {
                InitializeProducts();
            }
        }

        void InitializeProducts()
        {
            if (products == null)
                products = new List<Product>();

            if (products.Count > 0)
                return;

            string[] names =
            {
                "Kimpab", "Mango", "Noodle2", "Sushi",
                "Strawberry", "Beef", "LaundryDetergent",
                "Noodle1", "LaundryWater", "Pork",
                "Snack2", "Snack1", "OrangeJuice",
                "Vegetable", "Milk", "MouthWash"
            };

            int[] prices =
            {
                8, 5, 4, 12,
                6, 20, 18,
                4, 14, 17,
                5, 4, 7,
                6, 8, 11
            };

            for (int i = 0; i < names.Length; i++)
            {
                products.Add(new Product(names[i], prices[i]));
            }
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Không ghi đè sản phẩm đã cấu hình
            if (products == null || products.Count == 0)
            {
                InitializeProducts();
            }
        }
    }
}
