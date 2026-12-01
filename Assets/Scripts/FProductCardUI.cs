
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

public class FProductCardUI : MonoBehaviour
{
    [Header("Thong tin san pham")]
    public TMP_Text tenSanPham;
    public TMP_Text gia;
    public TMP_Text soLuong;

    [Header("Hinh anh")]
    public Image hinhAnh;

    [Header("Nut dieu khien")]
    public Button nutTang;
    public Button nutGiam;

    [Header("Gia san pham")]
    [SerializeField] private float price = 0f;

    private int quantity = 0;

    public event Action<FProductCardUI> OnQuantityChanged;

    public int Quantity => quantity;
    public float Price => price;

    public string ProductName =>
        tenSanPham != null ? tenSanPham.text : "";

    private void Awake()
    {
        if (nutTang != null)
            nutTang.onClick.AddListener(TangSoLuong);
        else
            Debug.LogError("Chua gan nut Tang: " + name, this);

        if (nutGiam != null)
            nutGiam.onClick.AddListener(GiamSoLuong);
        else
            Debug.LogError("Chua gan nut Giam: " + name, this);

        CapNhatSoLuong();
    }

    private void Start()
    {
        CapNhatGia();
    }

    public void Setup(string ten, float giaTien, Sprite icon)
    {
        if (tenSanPham != null)
            tenSanPham.text = ten;

        price = giaTien;

        if (hinhAnh != null && icon != null)
            hinhAnh.sprite = icon;

        quantity = 0;

        CapNhatGia();
        CapNhatSoLuong();

        OnQuantityChanged?.Invoke(this);
    }

    public void TangSoLuong()
    {
        quantity++;

        CapNhatSoLuong();
        OnQuantityChanged?.Invoke(this);

        Debug.Log(name + " - Tang: " + quantity);
    }

    public void GiamSoLuong()
    {
        if (quantity <= 0)
            return;

        quantity--;

        CapNhatSoLuong();
        OnQuantityChanged?.Invoke(this);

        Debug.Log(name + " - Giam: " + quantity);
    }

    private void CapNhatSoLuong()
    {
        if (soLuong != null)
            soLuong.text = quantity.ToString();
    }

    private void CapNhatGia()
    {
        if (gia != null)
            gia.text = "$" + price.ToString("N0");
    }

    private void OnDestroy()
    {
        if (nutTang != null)
            nutTang.onClick.RemoveListener(TangSoLuong);

        if (nutGiam != null)
            nutGiam.onClick.RemoveListener(GiamSoLuong);
    }
}
