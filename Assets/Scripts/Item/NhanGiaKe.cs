using UnityEngine;

/// <summary>Nhãn giá nổi trên các ô kệ đang có hàng ở gần người chơi (GDD 5.2, TC06).</summary>
public class NhanGiaKe : MonoBehaviour
{
    [SerializeField] private float khoangCachHien = 4f;

    private ODatHang[] cacO;
    private GUIStyle kieu;
    private GUIStyle kieuKhoa;

    private void Start()
    {
        cacO = FindObjectsByType<ODatHang>(); // ô kệ nằm sẵn trong scene, không sinh thêm lúc chạy
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || cacO == null) return;
        if (MenuGame.DangMo || MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        if (kieu == null || kieu.normal.background == null)
        {
            KieuGiaoDien.TaoNeuCan();
            kieu = new GUIStyle(KieuGiaoDien.NhanPhim) { fontSize = 14, border = new RectOffset(10, 10, 10, 10) };
            kieuKhoa = new GUIStyle(KieuGiaoDien.The) { font = kieu.font, fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(4, 4, 1, 1), border = new RectOffset(10, 10, 10, 10) };
            kieuKhoa.normal.textColor = KieuGiaoDien.MauChuPhu;
        }

        Vector3 viTriCam = cam.transform.position;
        float gioiHan = khoangCachHien * khoangCachHien;
        foreach (ODatHang o in cacO)
        {
            if (o == null) continue;
            // kệ chưa mua: một nhãn ở ngăn thứ hai từ dưới lên (ngang tầm mắt) cho mỗi cột
            bool nhanKhoa = o.DaKhoa && o.transform.position.y > 1.2f && o.transform.position.y < 1.5f;
            if (!nhanKhoa && o.SoLuongHienTai <= 0) continue;
            Vector3 viTri = o.MepTruocKe;
            if ((viTri - viTriCam).sqrMagnitude > gioiHan) continue;
            Vector3 p = cam.WorldToScreenPoint(viTri);
            if (p.z <= 0f) continue;
            if (nhanKhoa) GUI.Label(new Rect(p.x - 42f, Screen.height - p.y - 2f, 84f, 22f), "CHƯA MUA", kieuKhoa);
            else GUI.Label(new Rect(p.x - 40f, Screen.height - p.y - 2f, 80f, 22f), o.GiaBanLe.ToString("N0") + "đ", kieu);
        }
    }
}
