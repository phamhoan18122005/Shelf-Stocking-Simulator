using System;
using UnityEngine;

namespace SupermarketWorldUI
{
    [Serializable]
    public class Product
    {
        public string name;
        public int price;
        public int quantity;
        public Sprite icon;

        public Product(string n, int p)
        {
            name = n;
            price = p;
        }
    }
}
