using System.Collections.Generic;
using UnityEngine;

public class GiaoThungHang : MonoBehaviour
{
    [SerializeField] private Transform diemNhanHang;
    [SerializeField] private float khoangCach = 0.55f;

    private HeThongDatHang datHang;
    private int soDaGiao;

    private void Start()
    {
        datHang = HeThongDatHang.Instance;
        if (datHang == null || diemNhanHang == null)
        {
            Debug.LogWarning("GiaoThungHang: thiếu HeThongDatHang hoặc điểm nhận hàng.", this);
            return;
        }
        datHang.OnDatHang += Giao;
    }

    private void OnDestroy()
    {
        if (datHang != null) datHang.OnDatHang -= Giao;
    }

    private void Giao(IReadOnlyDictionary<ProductData, int> don)
    {
        foreach (var kv in don)
            for (int i = 0; i < kv.Value; i++)
                TaoThung(kv.Key);
    }

    private void TaoThung(ProductData sp)
    {
        // Lưới 3 cột x 4 hàng, đầy thì chồng lên tầng trên
        int o = soDaGiao % 12;
        int tang = soDaGiao / 12;
        Vector3 lech = new Vector3((o % 3) * khoangCach, tang * 0.4f, (o / 3) * khoangCach);

        var thung = GameObject.CreatePrimitive(PrimitiveType.Cube);
        thung.transform.position = diemNhanHang.position + diemNhanHang.rotation * lech;
        thung.transform.localScale = new Vector3(0.4f, 0.32f, 0.32f);
        thung.layer = Mathf.Max(0, LayerMask.NameToLayer("TuongTac"));
        thung.AddComponent<Rigidbody>();
        thung.AddComponent<ThungHang>().CaiDat(sp.MaSanPham, sp.TenSanPham, sp.GiaVon, sp.GiaBanLe, sp.SoLuongMoiThung);
        soDaGiao++;
    }

    [ContextMenu("Tự kiểm tra")]
    private void TuKiemTra()
    {
        if (!Application.isPlaying) { Debug.LogWarning("Bấm Play trước."); return; }
        var db = GameManager.Instance.DanhMuc;
        datHang.XoaGio();
        datHang.Them(db.Lay("PRD_MILK"), 2);
        datHang.Them(db.Lay("PRD_ORANGE"), 1);
        bool ok = datHang.XacNhan(out string tb);

        int sua = 0, cam = 0;
        foreach (var t in FindObjectsByType<ThungHang>())
        {
            if (t.MaSanPham == "PRD_MILK" && t.SoLuongConLai == 8) sua++;
            if (t.MaSanPham == "PRD_ORANGE" && t.SoLuongConLai == 8) cam++;
        }
        Debug.Assert(ok && sua == 2 && cam == 1, $"Giao sai: sữa {sua}, cam {cam}, {tb}");
        Debug.Log($"T21 kiểm tra xong: sữa {sua} thùng, nước cam {cam} thùng");
    }
}