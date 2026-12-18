using UnityEngine;

/// <summary>Nhãn giá nổi trên các ô kệ đang có hàng ở gần người chơi (GDD 5.2, TC06).</summary>
public class NhanGiaKe : MonoBehaviour
{
    [SerializeField] private float khoangCachHien = 4f;

    private ODatHang[] cacO;
    private int phienBanKe = -1;
    private GUIStyle kieu;
    private readonly GUIContent noiDung = new GUIContent();

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (MenuGame.DangMo || MayTinhTuongTac.NguoiChoiDangMoMayTinh || QuanLyNgayMot.DangDinhChi) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        if (phienBanKe != QuanLyKe.PhienBan || cacO == null)
        {
            cacO = FindObjectsByType<ODatHang>(); // chỉ tìm lại khi người chơi thêm/bớt kệ
            phienBanKe = QuanLyKe.PhienBan;
        }
        if (kieu == null || kieu.normal.background == null)
        {
            KieuGiaoDien.TaoNeuCan();
            kieu = new GUIStyle(KieuGiaoDien.NhanPhim) { fontSize = 14, border = new RectOffset(10, 10, 10, 10), wordWrap = false, clipping = TextClipping.Overflow };
        }

        Vector3 viTriCam = cam.transform.position;
        float gioiHan = khoangCachHien * khoangCachHien;
        foreach (ODatHang o in cacO)
        {
            if (o == null || o.SoLuongHienTai <= 0) continue;
            Vector3 viTri = o.MepTruocKe;
            if ((viTri - viTriCam).sqrMagnitude > gioiHan) continue;
            Vector3 p = cam.WorldToScreenPoint(viTri);
            if (p.z <= 0f) continue;
            noiDung.text = o.GiaBanLe.ToString("N0") + "đ";
            float rong = Mathf.Max(80f, kieu.CalcSize(noiDung).x + 16f); // giá dài thì nhãn giãn ra, không xuống dòng
            GUI.Label(new Rect(p.x - rong * .5f, Screen.height - p.y - 2f, rong, 22f), noiDung, kieu);
        }
    }
}
