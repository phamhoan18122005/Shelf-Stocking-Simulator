using System.Collections.Generic;
using UnityEngine;

public class ThungHang : MonoBehaviour
{
    private static ProductDatabase productDatabase;
    [SerializeField] private string maSanPham;
    [SerializeField] private string tenSanPham;
    [SerializeField] private int giaVonMoiMon;
    [SerializeField] private int giaBanLe;
    [SerializeField] private int soLuongConLai;
    [SerializeField] private bool napMo;
    private GameObject productModel;

    private readonly List<GameObject> hinhAnhHangTrongThung = new List<GameObject>();
    private Transform napTrai;
    private Transform napPhai;
    private bool daTaoHinh;

    public string MaSanPham => maSanPham;
    public int SoLuongConLai => soLuongConLai;
    public int GiaVonMoiMon => giaVonMoiMon;
    public int GiaBanLe => giaBanLe;
    public string TenSanPham => tenSanPham;
    public bool NapMo => napMo;

    private void Start()
    {
        // thả thùng đè lên thùng khác / mép tường: chỉ đẩy tách chậm, không bắn văng (mặc định Unity 10 m/s)
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.maxDepenetrationVelocity = 1f;
    }

    public void CaiDat(string ma, string ten, int giaVon, int giaBan, int soLuong)
    {
        CaiDat(ma, ten, giaVon, giaBan, soLuong, null);
    }

    public void CaiDat(string ma, string ten, int giaVon, int giaBan, int soLuong, GameObject model)
    {
        maSanPham = ma;
        tenSanPham = ten;
        giaVonMoiMon = giaVon;
        giaBanLe = giaBan;
        soLuongConLai = Mathf.Max(0, soLuong);
        productModel = model;
        gameObject.name = "Thung " + tenSanPham;
        if (!daTaoHinh) TaoHinhThung();
        TaoHinhHangTrongThung();
    }

    public void MoNap()
    {
        napMo = true;
    }

    public void TatVaChamHangTrongThung()
    {
        foreach (GameObject mon in hinhAnhHangTrongThung)
            BatTatCollider(mon, false);
    }

    public GameObject LayMotMon()
    {
        if (!napMo || soLuongConLai <= 0 || hinhAnhHangTrongThung.Count == 0) return null;
        int viTriCuoi = hinhAnhHangTrongThung.Count - 1;
        GameObject monHang = hinhAnhHangTrongThung[viTriCuoi];
        hinhAnhHangTrongThung.RemoveAt(viTriCuoi);
        soLuongConLai--;
        DatLayerDeTuongTac(monHang, LayerMask.NameToLayer("TuongTac"));
        return monHang;
    }

    private void Update()
    {
        if (napTrai != null)
        {
            Quaternion gocMoTrai = napMo ? Quaternion.Euler(0f, 0f, 105f) : Quaternion.identity;
            napTrai.localRotation = Quaternion.Slerp(napTrai.localRotation, gocMoTrai,
                8f * Time.deltaTime);
        }
        if (napPhai != null)
        {
            Quaternion gocMoPhai = napMo ? Quaternion.Euler(0f, 0f, -105f) : Quaternion.identity;
            napPhai.localRotation = Quaternion.Slerp(napPhai.localRotation, gocMoPhai,
                8f * Time.deltaTime);
        }
    }

    private void TaoHinhThung()
    {
        daTaoHinh = true;
        Renderer voThungCu = GetComponent<Renderer>();
        if (voThungCu != null) voThungCu.enabled = false;

        Color mauThung = new Color32(160, 113, 67, 255);
        TaoTam("Day thung", new Vector3(0f, -.43f, 0f), new Vector3(.9f, .08f, .9f), mauThung);
        TaoTam("Thanh thung sau", new Vector3(0f, 0f, -.43f), new Vector3(.9f, .82f, .08f), mauThung);
        TaoTam("Thanh thung truoc", new Vector3(0f, 0f, .43f), new Vector3(.9f, .82f, .08f), mauThung);
        TaoTam("Thanh thung trai", new Vector3(-.43f, 0f, 0f), new Vector3(.08f, .82f, .9f), mauThung);
        TaoTam("Thanh thung phai", new Vector3(.43f, 0f, 0f), new Vector3(.08f, .82f, .9f), mauThung);

        GameObject banLeTrai = new GameObject("Ban le nap trai");
        napTrai = banLeTrai.transform;
        napTrai.SetParent(transform, false);
        napTrai.localPosition = new Vector3(-.43f, .43f, 0f);
        TaoTam("Nap trai", new Vector3(.225f, 0f, 0f), new Vector3(.45f, .08f, .9f), mauThung, napTrai);

        GameObject banLePhai = new GameObject("Ban le nap phai");
        napPhai = banLePhai.transform;
        napPhai.SetParent(transform, false);
        napPhai.localPosition = new Vector3(.43f, .43f, 0f);
        TaoTam("Nap phai", new Vector3(-.225f, 0f, 0f), new Vector3(.45f, .08f, .9f), mauThung, napPhai);
    }

    private void TaoHinhHangTrongThung()
    {
        XoaHinhHangTrongThung();
        int soHang = Mathf.Min(soLuongConLai, 12); // thùng lớn nhất 12 món
        int soCot = soHang > 8 ? 3 : 2;
        for (int i = 0; i < soHang; i++)
        {
            int cot = i % soCot;
            int hang = i / soCot;
            float x = soCot == 2 ? (cot == 0 ? -.2f : .2f) : (cot - 1) * .2f;
            Vector3 viTriTrongThung = new Vector3(x, -.2f, -.27f + hang * .18f);
            GameObject mon = TaoSanPhamTuModel(viTriTrongThung, .11f);
            if (mon == null) continue;
            DatLayerDeTuongTac(mon, 0);
            BatTatCollider(mon, false);
            hinhAnhHangTrongThung.Add(mon);
        }
    }

    private GameObject TaoSanPhamTuModel(Vector3 viTriLocal, float kichThuocToiDa)
    {
        string tenModel = TenModelTheoMa(maSanPham);
        if (productModel == null)
        {
            if (productDatabase == null)
                productDatabase = Resources.Load<ProductDatabase>("ShelfStocking/ProductDatabase");
            productModel = productDatabase != null ? productDatabase.Lay(maSanPham)?.Model : null;
        }
        GameObject prefab = productModel != null
            ? productModel
            : string.IsNullOrEmpty(tenModel) ? null : Resources.Load<GameObject>("HangHoa/" + tenModel);
        GameObject mon = prefab != null
            ? Instantiate(prefab, transform, false)
            : ThungHang.TaoKhoi(PrimitiveType.Cube);

        mon.name = tenSanPham;
        mon.transform.SetParent(transform, false);
        mon.transform.localPosition = viTriLocal;
        mon.transform.localRotation = Quaternion.identity;

        Renderer[] cacHinh = mon.GetComponentsInChildren<Renderer>(true);
        if (cacHinh.Length > 0)
        {
            Bounds bounds = cacHinh[0].bounds;
            for (int i = 1; i < cacHinh.Length; i++) bounds.Encapsulate(cacHinh[i].bounds);
            float kichThuocHienTai = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (kichThuocHienTai > .0001f)
                mon.transform.localScale *= kichThuocToiDa / kichThuocHienTai;

            Vector3 tamMongMuon = transform.TransformPoint(viTriLocal);
            bounds = cacHinh[0].bounds;
            for (int i = 1; i < cacHinh.Length; i++) bounds.Encapsulate(cacHinh[i].bounds);
            mon.transform.position += tamMongMuon - bounds.center;
        }
        else
        {
            Renderer hinhMacDinh = mon.GetComponent<Renderer>();
            if (hinhMacDinh != null) hinhMacDinh.material.color = MauTheoMa(maSanPham);
        }

        SanPhamHangHoa duLieu = mon.GetComponent<SanPhamHangHoa>();
        if (duLieu == null) duLieu = mon.AddComponent<SanPhamHangHoa>();
        duLieu.CaiDat(maSanPham, tenSanPham, giaVonMoiMon, giaBanLe);

        if (mon.GetComponentsInChildren<Collider>(true).Length == 0)
        {
            BoxCollider colliderMoi = mon.AddComponent<BoxCollider>();
            colliderMoi.size = Vector3.one * .8f;
        }
        return mon;
    }

    private static Material vatLieuKhoi;

    /// <summary>CreatePrimitive kèm vật liệu URP nằm trong Resources. Vật liệu mặc định của CreatePrimitive
    /// không chắc có shader trong bản build nên khối hiện màu tím.</summary>
    public static GameObject TaoKhoi(PrimitiveType loai)
    {
        GameObject khoi = GameObject.CreatePrimitive(loai);
        if (vatLieuKhoi == null) vatLieuKhoi = Resources.Load<Material>("ShelfStocking/VatLieuKhoi");
        if (vatLieuKhoi != null) khoi.GetComponent<Renderer>().sharedMaterial = vatLieuKhoi;
        return khoi;
    }

    private static string TenModelTheoMa(string ma)
    {
        switch (ma)
        {
            case "SUA": return "Milk";
            case "NUOC_CAM": return "OrangeJuice";
            case "SNACK": return "Snack1";
            case "THIT_BO": return "Beef";
            case "SUSHI": return "Sushi";
            case "KIMBAP": return "Kimpab";
            case "RAU": return "Vegetable";
            default: return null;
        }
    }

    private static void DatLayerDeTuongTac(GameObject doiTuong, int layer)
    {
        if (doiTuong == null || layer < 0) return;
        foreach (Transform thanhPhan in doiTuong.GetComponentsInChildren<Transform>(true))
            thanhPhan.gameObject.layer = layer;
    }

    private static void BatTatCollider(GameObject doiTuong, bool bat)
    {
        foreach (Collider vaCham in doiTuong.GetComponentsInChildren<Collider>(true))
            vaCham.enabled = bat;
    }

    private void XoaHinhHangTrongThung()
    {
        foreach (GameObject mon in hinhAnhHangTrongThung)
            if (mon != null) Destroy(mon);
        hinhAnhHangTrongThung.Clear();
    }

    private void TaoTam(string ten, Vector3 viTri, Vector3 kichThuoc, Color mau, Transform cha = null)
    {
        GameObject tam = ThungHang.TaoKhoi(PrimitiveType.Cube);
        tam.name = ten;
        tam.transform.SetParent(cha != null ? cha : transform, false);
        tam.transform.localPosition = viTri;
        tam.transform.localScale = kichThuoc;
        Renderer hinh = tam.GetComponent<Renderer>();
        hinh.material.color = mau;
    }

    private static Color MauTheoMa(string ma)
    {
        switch (ma)
        {
            case "SUA": return new Color(0.92f, 0.88f, 0.68f);
            case "NUOC_CAM": return new Color(1f, 0.48f, 0.08f);
            case "SNACK": return new Color(0.9f, 0.22f, 0.12f);
            default: return Color.white;
        }
    }
}
