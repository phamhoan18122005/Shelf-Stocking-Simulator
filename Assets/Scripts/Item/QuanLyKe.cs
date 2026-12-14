using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GDD 6.1: mỗi kệ 4 ngăn (4 ô xếp chồng theo một cột của tường kệ). Bắt đầu 2 kệ, mua thêm 400.000 đ/kệ, tối đa 6 kệ.
/// Ô thuộc kệ chưa mua thì khóa: không xếp được hàng (ODatHang.DaDay = true).
/// </summary>
public class QuanLyKe : MonoBehaviour
{
    public const int SoKeBanDau = 2;

    [SerializeField] private int soKeToiDa = 6;
    [SerializeField] private int giaMoiKe = 400000;

    public static QuanLyKe Instance { get; private set; }

    private readonly List<List<ODatHang>> cacKe = new List<List<ODatHang>>(); // xếp từ giữa tường ra hai bên
    private readonly HashSet<ODatHang> oDaMo = new HashSet<ODatHang>();
    private int soKeDaMo;

    public int SoKeDaMo => soKeDaMo;
    public int SoKeToiDa => Mathf.Min(soKeToiDa, cacKe.Count);
    public int GiaMoiKe => giaMoiKe;
    public bool DaMoHet => soKeDaMo >= SoKeToiDa;

    private void Awake()
    {
        Instance = this;
        ChiaKe();
        DatSoKe(SoKeBanDau);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public bool DaMo(ODatHang o) => oDaMo.Contains(o);

    /// <summary>Dùng khi tải game; file lưu cũ không có trường này (0) thì coi như 2 kệ.</summary>
    public void DatSoKe(int soKe)
    {
        soKeDaMo = Mathf.Clamp(soKe <= 0 ? SoKeBanDau : soKe, 0, SoKeToiDa);
        oDaMo.Clear();
        for (int i = 0; i < soKeDaMo; i++) oDaMo.UnionWith(cacKe[i]);
    }

    public bool MuaKe(out string ketQua)
    {
        if (DaMoHet)
        {
            ketQua = "Đã có tối đa " + SoKeToiDa + " kệ.";
            return false;
        }
        QuanLyNgayMot ql = QuanLyNgayMot.Instance;
        ketQua = "";
        if (ql == null || !ql.ChiMuaKe(giaMoiKe, out ketQua)) return false;
        DatSoKe(soKeDaMo + 1);
        ketQua = "Đã mua kệ thứ " + soKeDaMo + " (" + giaMoiKe.ToString("N0") + " đ). Có thêm 4 ô để xếp hàng.";
        ql.CapNhatThongBao(ketQua);
        return true;
    }

    // Gom các ô theo cột (cùng x, cách nhau ~0,30 m); cột gần giữa tường được mở trước để người chơi dễ thấy
    private void ChiaKe()
    {
        var cacO = new List<ODatHang>(FindObjectsByType<ODatHang>());
        if (cacO.Count == 0) return;
        cacO.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        float tongX = 0f;
        foreach (ODatHang o in cacO) tongX += o.transform.position.x;
        float giua = tongX / cacO.Count;

        List<ODatHang> cot = null;
        float xTruoc = float.NegativeInfinity;
        foreach (ODatHang o in cacO)
        {
            float x = o.transform.position.x;
            if (cot == null || x - xTruoc > .15f)
            {
                cot = new List<ODatHang>();
                cacKe.Add(cot);
            }
            cot.Add(o);
            xTruoc = x;
        }
        cacKe.Sort((a, b) => Mathf.Abs(a[0].transform.position.x - giua).CompareTo(Mathf.Abs(b[0].transform.position.x - giua)));
    }
}
