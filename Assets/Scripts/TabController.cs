
using UnityEngine;

public class FigmaTabController : MonoBehaviour
{
    [Header("Figma Screens")]
    [SerializeField] private GameObject cuaHang;
    [SerializeField] private GameObject thue;
    [SerializeField] private GameObject thanhToan;

    private void Start()
    {
        ShowCuaHang();
    }

    public void ShowCuaHang()
    {
        ShowScreen(cuaHang);
    }

    public void ShowThue()
    {
        ShowScreen(thue);
    }

    public void ShowThanhToan()
    {
        ShowScreen(thanhToan);
    }

    private void ShowScreen(GameObject selected)
    {
        if (cuaHang != null)
            cuaHang.SetActive(cuaHang == selected);

        if (thue != null)
            thue.SetActive(thue == selected);

        if (thanhToan != null)
            thanhToan.SetActive(thanhToan == selected);
    }
}
