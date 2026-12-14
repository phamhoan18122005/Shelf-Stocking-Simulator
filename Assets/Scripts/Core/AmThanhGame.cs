using UnityEngine;

public enum LoaiAmThanh { Beep, ThuTien, TuChoi, MoThung, DatHang, Chuong, ClickTien }

/// <summary>
/// SFX và nhạc nền Lo-fi (GDD mục 10). Dự án chưa có file âm thanh nên âm được tổng hợp bằng code lúc khởi động.
/// shortcut: âm tổng hợp đơn giản, thay bằng AudioClip thật (kéo vào các field) khi nhóm có asset.
/// </summary>
public class AmThanhGame : MonoBehaviour
{
    public static AmThanhGame Instance { get; private set; }

    [SerializeField] private AudioClip nhacNen;
    [SerializeField, Range(0f, 1f)] private float amLuongNhacMacDinh = .35f;
    [SerializeField, Range(0f, 1f)] private float amLuongSfxMacDinh = .8f;

    private const int TanSo = 22050;
    private AudioSource nguonSfx;
    private AudioSource nguonNhac;
    private AudioClip[] cacAm;

    public static float AmLuongNhac
    {
        get => PlayerPrefs.GetFloat("amLuongNhac", Instance != null ? Instance.amLuongNhacMacDinh : .35f);
        set { PlayerPrefs.SetFloat("amLuongNhac", value); if (Instance != null) Instance.nguonNhac.volume = value; }
    }

    public static float AmLuongSfx
    {
        get => PlayerPrefs.GetFloat("amLuongSfx", Instance != null ? Instance.amLuongSfxMacDinh : .8f);
        set => PlayerPrefs.SetFloat("amLuongSfx", value);
    }

    public static void Phat(LoaiAmThanh loai)
    {
        if (Instance == null || Instance.cacAm == null) return;
        Instance.nguonSfx.PlayOneShot(Instance.cacAm[(int)loai], AmLuongSfx);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        nguonSfx = gameObject.AddComponent<AudioSource>();
        nguonSfx.playOnAwake = false;
        nguonSfx.ignoreListenerPause = true; // menu tạm dừng vẫn có tiếng click

        cacAm = new AudioClip[7];
        cacAm[(int)LoaiAmThanh.Beep] = TaoAm("beep", .09f, t => Song(2200f, t) * .5f);
        cacAm[(int)LoaiAmThanh.ThuTien] = TaoAm("thu_tien", .55f, t =>
            (Song(1318f, t) * Suy(t, 6f) + (t > .12f ? Song(1760f, t - .12f) * Suy(t - .12f, 5f) : 0f)) * .45f);
        cacAm[(int)LoaiAmThanh.TuChoi] = TaoAm("tu_choi", .32f, t => Mathf.Sign(Song(150f, t)) * .25f * Suy(t, 4f));
        cacAm[(int)LoaiAmThanh.MoThung] = TaoAm("mo_thung", .25f, t => (Random.value * 2f - 1f) * .35f * Suy(t, 14f));
        cacAm[(int)LoaiAmThanh.DatHang] = TaoAm("dat_hang", .12f, t => (Random.value * 2f - 1f) * .3f * Suy(t, 40f) + Song(500f, t) * .2f * Suy(t, 30f));
        cacAm[(int)LoaiAmThanh.Chuong] = TaoAm("chuong", .9f, t =>
            (Song(988f, t) + .6f * Song(1976f, t)) * .3f * Suy(t, 3.5f) +
            (t > .25f ? Song(784f, t - .25f) * .3f * Suy(t - .25f, 3.5f) : 0f));
        cacAm[(int)LoaiAmThanh.ClickTien] = TaoAm("click", .06f, t => (Random.value * 2f - 1f) * .3f * Suy(t, 60f));

        nguonNhac = gameObject.AddComponent<AudioSource>();
        nguonNhac.clip = nhacNen != null ? nhacNen : TaoNhacLofi();
        nguonNhac.loop = true;
        nguonNhac.volume = AmLuongNhac;
        nguonNhac.ignoreListenerPause = true;
        nguonNhac.Play();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private static float Song(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
    private static float Suy(float t, float toc) => Mathf.Exp(-toc * t);

    private static AudioClip TaoAm(string ten, float giay, System.Func<float, float> mau)
    {
        int n = Mathf.CeilToInt(giay * TanSo);
        float[] du = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / TanSo;
            float vao = Mathf.Clamp01(i / (TanSo * .003f)); // tránh tiếng "tách" đầu âm
            du[i] = mau(t) * vao;
        }
        AudioClip clip = AudioClip.Create(ten, n, 1, TanSo, false);
        clip.SetData(du, 0);
        return clip;
    }

    // Vòng hợp âm Cmaj7 - Am7 - Fmaj7 - G7, mỗi hợp âm 4 giây, nhịp chậm kiểu Lo-fi
    private static AudioClip TaoNhacLofi()
    {
        float[][] hopAm =
        {
            new[] { 261.6f, 329.6f, 392f, 493.9f },
            new[] { 220f, 261.6f, 329.6f, 392f },
            new[] { 174.6f, 220f, 261.6f, 329.6f },
            new[] { 196f, 246.9f, 293.7f, 349.2f },
        };
        const float giayMoiHopAm = 4f;
        int n = Mathf.CeilToInt(giayMoiHopAm * hopAm.Length * TanSo);
        float[] du = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / TanSo;
            int chiSo = Mathf.Min(hopAm.Length - 1, (int)(t / giayMoiHopAm));
            float tTrong = t - chiSo * giayMoiHopAm;
            float bao = Mathf.Clamp01(tTrong / .4f) * Mathf.Clamp01((giayMoiHopAm - tTrong) / .4f);
            float pad = 0f;
            foreach (float hz in hopAm[chiSo]) pad += Song(hz, t) + .3f * Song(hz * 2f, t);
            float nhip = tTrong % .5f; // nốt rải mỗi nửa giây
            float not = Song(hopAm[chiSo][(int)(tTrong / .5f) % 4] * 2f, t) * Suy(nhip, 6f);
            du[i] = (pad * .045f * bao) + not * .12f;
        }
        AudioClip clip = AudioClip.Create("nhac_lofi", n, 1, TanSo, false);
        clip.SetData(du, 0);
        return clip;
    }
}
