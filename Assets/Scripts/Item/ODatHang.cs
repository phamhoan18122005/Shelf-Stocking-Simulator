using UnityEngine;

public class ODatHang : MonoBehaviour
{
    [Header("Trạng thái")]
    [SerializeField] private bool daDay;
    [SerializeField] private int sucChuaToiDa = 8;

    private int soLuongHienTai;
    private string maSanPham;
    private int giaVonMoiMon;
    private int giaBanLe;

    public bool DaDay => daDay || soLuongHienTai >= sucChuaToiDa;
    public int SoLuongHienTai => soLuongHienTai;
    public string MaSanPham => maSanPham;
    public int GiaVonMoiMon => giaVonMoiMon;
    public int GiaBanLe => giaBanLe;

    public bool DatVat(GameObject vat)
    {
        if (vat == null || DaDay) return false;

        SanPhamHangHoa duLieu = vat.GetComponent<SanPhamHangHoa>();
        if (duLieu != null)
        {
            if (!string.IsNullOrEmpty(maSanPham) && maSanPham != duLieu.MaSanPham)
                return false;

            if (string.IsNullOrEmpty(maSanPham))
            {
                maSanPham = duLieu.MaSanPham;
                giaVonMoiMon = duLieu.GiaVon;
                giaBanLe = duLieu.GiaBanLe;
            }
        }

        vat.transform.SetParent(transform);
        vat.transform.localPosition = ViTriVatPham(soLuongHienTai);
        vat.transform.localRotation = Quaternion.identity;
        soLuongHienTai++;
        daDay = soLuongHienTai >= sucChuaToiDa;
        return true;
    }

    public void LamTrong()
    {
        soLuongHienTai = 0;
        daDay = false;
        maSanPham = null;
        giaVonMoiMon = 0;
        giaBanLe = 0;
    }

    public void CaiDatGiaBan(int gia)
    {
        giaBanLe = Mathf.Max(giaVonMoiMon, gia);
        DayOneNpcBootstrap.Instance?.SyncProductPrice(maSanPham, giaBanLe);
    }

    public bool BanMotMon(out int giaBan)
    {
        giaBan = 0;
        SanPhamHangHoa[] cacMon = GetComponentsInChildren<SanPhamHangHoa>();
        if (cacMon.Length == 0 || soLuongHienTai <= 0) return false;

        giaBan = giaBanLe;
        Destroy(cacMon[cacMon.Length - 1].gameObject);
        soLuongHienTai--;
        daDay = false;
        if (soLuongHienTai == 0)
        {
            maSanPham = null;
            giaVonMoiMon = 0;
            giaBanLe = 0;
        }
        return true;
    }

    private Vector3 ViTriVatPham(int chiSo)
    {
        int cot = chiSo % 2;
        int hang = chiSo / 2;
        return new Vector3((cot - .5f) * .11f, .02f + hang * .005f, (hang - 1.5f) * .045f);
    }

    private void OnDrawGizmos()
    {
        BoxCollider bc = GetComponent<BoxCollider>();
        if (bc == null) return;
        Gizmos.color = DaDay ? Color.red : Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(bc.center, bc.size);
    }
}
