using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Người đi bộ trang trí ngoài phố: đi qua lại trên các tuyến vỉa hè quanh cửa hàng,
/// không vào cửa hàng, không mua hàng. Model lấy ngẫu nhiên giống khách (NgoaiHinhNgauNhien trên prefab CustomerNPC).
/// </summary>
public class NguoiDiDuong : MonoBehaviour
{
    [SerializeField, Min(0)] private int soNguoi = 12;
    [SerializeField] private Vector2 khoangTocDo = new Vector2(1.0f, 1.5f);
    [SerializeField] private float lechLanDuong = 0.55f;   // đi bên phải vỉa hè để hai người ngược chiều không đâm nhau
    [SerializeField] private float khoangDungTruocNguoiChoi = 1.1f;

    // shortcut: tuyến vỉa hè ghi cứng theo SampleScene (đo từ ảnh chụp trên cao); đổi bố cục phố thì sửa lại các điểm này
    private static readonly Vector2[][] CacTuyen =
    {
        new[] { new Vector2(-38f, -12.7f), new Vector2(12.8f, -12.7f), new Vector2(12.8f, 30f) },   // trước cửa hàng -> rẽ lên vỉa hè bên phải
        new[] { new Vector2(-38f, -36.5f), new Vector2(13.5f, -36.5f), new Vector2(13.5f, -48f) },  // vỉa hè bên kia đường
        new[] { new Vector2(34.5f, -48f), new Vector2(34.5f, 30f) },                                // vỉa hè bên kia ngã tư
    };

    private sealed class NguoiDi
    {
        public Transform t;
        public Animator a;
        public int tuyen;
        public float s;      // quãng đường đã đi dọc tuyến
        public int huong;    // +1 đi xuôi, -1 đi ngược
        public float tocDo;
    }

    private readonly List<NguoiDi> cacNguoi = new List<NguoiDi>();
    private Vector3[][] diem;   // điểm tuyến đã có độ cao mặt đất
    private float[][] moc;      // quãng đường cộng dồn tới từng điểm
    private Transform nguoiChoi;

    private void Start()
    {
        GameObject mauKhach = Resources.Load<GameObject>("ShelfStocking/CustomerNPC");
        Animator goc = mauKhach != null ? mauKhach.GetComponentInChildren<Animator>(true) : null;
        if (goc == null) { Debug.LogWarning("NguoiDiDuong: không tìm thấy prefab CustomerNPC.", this); return; }

        var cacMau = new List<GameObject> { goc.gameObject };
        NgoaiHinhNgauNhien ngauNhien = mauKhach.GetComponent<NgoaiHinhNgauNhien>();
        if (ngauNhien != null && ngauNhien.CacMau != null)
            foreach (GameObject m in ngauNhien.CacMau) if (m != null) cacMau.Add(m);

        TinhTuyen();
        nguoiChoi = Camera.main != null ? Camera.main.transform : null;
        var cha = new GameObject("Người đi đường").transform;
        for (int i = 0; i < soNguoi; i++)
        {
            var n = new NguoiDi
            {
                tuyen = i % CacTuyen.Length,
                huong = Random.value < .5f ? 1 : -1,
                tocDo = Random.Range(khoangTocDo.x, khoangTocDo.y)
            };
            n.s = Random.Range(0f, DoDai(n.tuyen));
            n.t = new GameObject("NguoiDi " + i).transform;
            n.t.SetParent(cha, false);
            n.a = NgoaiHinhNgauNhien.TaoNgoaiHinh(cacMau[Random.Range(0, cacMau.Count)], n.t, Vector3.zero, goc.runtimeAnimatorController);
            n.t.position = ViTri(n, out Vector3 huongDi);
            n.t.rotation = Quaternion.LookRotation(huongDi);
            cacNguoi.Add(n);
        }
    }

    private void Update()
    {
        foreach (NguoiDi n in cacNguoi)
        {
            float tocDo = n.tocDo;
            if (nguoiChoi != null)
            {
                Vector3 toi = nguoiChoi.position - n.t.position;
                toi.y = 0f;
                if (toi.magnitude < khoangDungTruocNguoiChoi && Vector3.Dot(toi, n.t.forward) > 0f) tocDo = 0f; // nhường người chơi
            }

            n.s += n.huong * tocDo * Time.deltaTime;
            float dai = DoDai(n.tuyen);
            if (n.s >= dai) { n.s = dai; n.huong = -1; }
            else if (n.s <= 0f) { n.s = 0f; n.huong = 1; }

            n.t.position = Vector3.Lerp(n.t.position, ViTri(n, out Vector3 huongDi), 8f * Time.deltaTime); // mượt ở góc rẽ và lúc quay đầu đổi làn
            n.t.rotation = Quaternion.RotateTowards(n.t.rotation, Quaternion.LookRotation(huongDi), 240f * Time.deltaTime);
            n.a.SetFloat("Speed", tocDo);
        }
    }

    private void TinhTuyen()
    {
        diem = new Vector3[CacTuyen.Length][];
        moc = new float[CacTuyen.Length][];
        for (int r = 0; r < CacTuyen.Length; r++)
        {
            diem[r] = new Vector3[CacTuyen[r].Length];
            moc[r] = new float[CacTuyen[r].Length];
            for (int i = 0; i < CacTuyen[r].Length; i++)
            {
                var p = new Vector3(CacTuyen[r][i].x, 1f, CacTuyen[r][i].y);
                p.y = Physics.Raycast(p, Vector3.down, out RaycastHit h, 3f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0.12f;
                diem[r][i] = p;
                if (i > 0) moc[r][i] = moc[r][i - 1] + Vector3.Distance(diem[r][i - 1], p);
            }
        }
    }

    private float DoDai(int tuyen) => moc[tuyen][moc[tuyen].Length - 1];

    private Vector3 ViTri(NguoiDi n, out Vector3 huongDi)
    {
        Vector3[] d = diem[n.tuyen];
        float[] m = moc[n.tuyen];
        int i = 1;
        while (i < d.Length - 1 && n.s > m[i]) i++;
        Vector3 doan = d[i] - d[i - 1];
        float t = Mathf.InverseLerp(m[i - 1], m[i], n.s);
        huongDi = doan.normalized * n.huong;
        Vector3 benPhai = Vector3.Cross(Vector3.up, huongDi);
        return Vector3.Lerp(d[i - 1], d[i], t) + benPhai * lechLanDuong;
    }
}
