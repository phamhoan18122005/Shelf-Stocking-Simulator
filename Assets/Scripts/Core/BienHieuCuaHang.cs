using TMPro;
using UnityEngine;

/// <summary>
/// Hiển thị tên cửa hàng người chơi đặt lên biển hiệu. Gắn vào đối tượng TextMeshPro (3D) đặt trên mặt tiền;
/// tự cập nhật khi chơi mới đặt tên hoặc khi tải file lưu.
/// </summary>
public class BienHieuCuaHang : MonoBehaviour
{
    [SerializeField] private TMP_Text chu;
    [SerializeField] private bool vietHoa = true;

    private void Awake()
    {
        if (chu == null) chu = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        QuanLyNgayMot.OnDoiTenCuaHang += CapNhat;
        CapNhat(QuanLyNgayMot.TenCuaHang);
    }

    private void OnDisable() => QuanLyNgayMot.OnDoiTenCuaHang -= CapNhat;

    private void CapNhat(string ten)
    {
        if (chu != null) chu.text = vietHoa ? ten.ToUpperInvariant() : ten;
    }
}
