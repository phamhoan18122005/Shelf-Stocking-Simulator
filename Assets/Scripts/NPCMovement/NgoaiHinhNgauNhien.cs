using UnityEngine;

/// <summary>
/// Gắn trên prefab khách: khi sinh ra, đổi model nhân vật sang một mẫu ngẫu nhiên,
/// giữ nguyên Animator Controller (Idle/Walking) của model gốc.
/// Chạy trước NPCAnimationController để nó lấy đúng Animator mới.
/// </summary>
[DefaultExecutionOrder(-50)]
public class NgoaiHinhNgauNhien : MonoBehaviour
{
    [SerializeField] private GameObject[] cacMau; // các file model Humanoid trong Assets/NPC/Models

    public GameObject[] CacMau => cacMau;

    private void Awake()
    {
        Animator cu = GetComponentInChildren<Animator>();
        if (cu == null || cacMau == null || cacMau.Length == 0) return;
        int i = Random.Range(0, cacMau.Length + 1); // = Length: giữ model gốc
        if (i == cacMau.Length || cacMau[i] == null) return;

        TaoNgoaiHinh(cacMau[i], transform, cu.transform.localPosition, cu.runtimeAnimatorController);
        cu.gameObject.SetActive(false); // ẩn ngay để GetComponentInChildren<Animator>() bỏ qua model cũ
        Destroy(cu.gameObject);
    }

    public static Animator TaoNgoaiHinh(GameObject mau, Transform cha, Vector3 viTri, RuntimeAnimatorController dieuKhien)
    {
        GameObject moi = Instantiate(mau, cha);
        moi.transform.localPosition = viTri;
        moi.transform.localRotation = Quaternion.identity;
        Animator a = moi.GetComponent<Animator>();
        if (a == null) a = moi.AddComponent<Animator>();
        a.runtimeAnimatorController = dieuKhien;
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        return a;
    }
}
