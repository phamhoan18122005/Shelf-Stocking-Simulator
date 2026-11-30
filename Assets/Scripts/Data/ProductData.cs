using UnityEngine;

public enum NhomHang { Snack, MiAnLien, DoUong, GiaDung, RauCuQua, DoCheBien, Thit }

[CreateAssetMenu(fileName = "PRD_NEW", menuName = "Shelf Stocking/Product Data")]
public class ProductData : ScriptableObject
{
    [SerializeField] private string maSanPham;
    [SerializeField] private string tenSanPham;
    [SerializeField] private NhomHang nhom;
    [SerializeField] private int giaMoiThung;
    [SerializeField] private int soLuongMoiThung = 8;
    [SerializeField] private int giaBanLe; // giá đề xuất
    [SerializeField] private int capMoKhoa = 1;
    [SerializeField] private GameObject model;

    public string MaSanPham => maSanPham;
    public string TenSanPham => tenSanPham;
    public NhomHang Nhom => nhom;
    public int GiaMoiThung => giaMoiThung;
    public int SoLuongMoiThung => soLuongMoiThung;
    public int GiaBanLe => giaBanLe;
    public int CapMoKhoa => capMoKhoa;
    public GameObject Model => model;

    public int GiaVon => giaMoiThung / Mathf.Max(1, soLuongMoiThung);
    public int SucChuaO => soLuongMoiThung * 2;
}