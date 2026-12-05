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
        public string productID;
        public int giaMoiThung;
        public int giaBanLe;
        public int soLuongMoiThung = 1;
        public GameObject model;

        public Product(string n, int p)
        {
            name = n;
            price = p;
        }

        public Product(string id, string n, int boxPrice, int retailPrice, int unitsPerBox)
        {
            productID = id;
            name = n;
            price = boxPrice;
            giaMoiThung = boxPrice;
            giaBanLe = retailPrice;
            soLuongMoiThung = Mathf.Max(1, unitsPerBox);
            model = null;
        }

        public Product(string id, string n, int boxPrice, int retailPrice, int unitsPerBox, GameObject modelPrefab)
            : this(id, n, boxPrice, retailPrice, unitsPerBox)
        {
            model = modelPrefab;
        }
    }
}
