using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(-200)]
public class FirstPersonController : MonoBehaviour
{
    [Header("Di Chuyển")]
    [SerializeField] private float tocDoDi = 4f;
    [SerializeField] private float tocDoChay = 7f;
    [SerializeField] private float trongLuc = -20f;
    // Vùng được đi lại (cửa hàng + vỉa hè trước/cạnh cửa); nhà phố xung quanh không có va chạm nên chặn ở đây
    [SerializeField] private Vector2 gioiHanX = new Vector2(-13.5f, 15.5f);
    [SerializeField] private Vector2 gioiHanZ = new Vector2(-15.5f, 4.2f);


    [Header("Camera")]
    [SerializeField] private Transform cameraNhin;
    [SerializeField] private float doNhayChuot = 0.1f;
    [SerializeField] private float gocNhinToiDa = 85f;

    private CharacterController dieuKhien;
    private float vanTocDoi;
    private float gocCamera;
    private bool nhanDauVao = true;
    private bool dangDiQuaCua;
    private CuaTuDong cuaDangQua;

    private void Awake()
    {
        ThemVaChamMoiTruong("Nha");
        ThemVaChamMoiTruong("space");
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        dieuKhien = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void ThemVaChamMoiTruong(string tenGoc)
    {
        GameObject goc = GameObject.Find(tenGoc);
        if (goc == null) return;

        Rigidbody rigidbodyGoc = goc.GetComponent<Rigidbody>();
        if (rigidbodyGoc != null) rigidbodyGoc.isKinematic = true;

        foreach (MeshFilter meshFilter in goc.GetComponentsInChildren<MeshFilter>(true))
        {
            if (meshFilter.sharedMesh == null) continue;
            Renderer renderer = meshFilter.GetComponent<Renderer>();
            if (renderer == null || !renderer.enabled) continue;

            Rigidbody rigidbodyCha = meshFilter.GetComponentInParent<Rigidbody>();
            if (rigidbodyCha != null && rigidbodyCha != rigidbodyGoc && !rigidbodyCha.isKinematic) continue;

            // Existing BoxColliders on imported models can be only approximate or
            // undersized. Keep them for gameplay and add the rendered mesh shape too.
            bool daCoVaChamMeshDung = false;
            foreach (MeshCollider hienCo in meshFilter.GetComponents<MeshCollider>())
            {
                if (hienCo != null && hienCo.enabled && !hienCo.isTrigger &&
                    hienCo.sharedMesh == meshFilter.sharedMesh)
                {
                    daCoVaChamMeshDung = true;
                    break;
                }
            }
            if (daCoVaChamMeshDung) continue;

            MeshCollider meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = meshFilter.sharedMesh;
            meshCollider.isTrigger = false;
        }
        Physics.SyncTransforms();
    }

    // Update is called once per frame
    void Update()
    {
        if (!nhanDauVao) return;
        if (Mouse.current == null || Keyboard.current == null) return;
        NhinQuanh();
        DiChuyen();
    }

    public float DoNhayChuot { get => doNhayChuot; set => doNhayChuot = Mathf.Max(.01f, value); }

    public void SetInputEnabled(bool enabled)
    {
        nhanDauVao = enabled;
    }

    public bool DangDiQuaCua => dangDiQuaCua;

    public void SetDoorPassThrough(bool enabled, CuaTuDong cua = null)
    {
        dangDiQuaCua = enabled;
        cuaDangQua = enabled ? cua : null;
        if (dieuKhien == null) dieuKhien = GetComponent<CharacterController>();
        if (dieuKhien != null && dieuKhien.enabled == enabled)
            dieuKhien.enabled = !enabled;
    }
    private void NhinQuanh()
    {
        Vector2 dichChuot = Mouse.current.delta.ReadValue() * doNhayChuot;
        transform.Rotate(Vector3.up * dichChuot.x);

        gocCamera = Mathf.Clamp(gocCamera - dichChuot.y, -gocNhinToiDa, gocNhinToiDa);
        cameraNhin.localRotation = Quaternion.Euler(gocCamera, 0f, 0f);
    }

    private void DiChuyen()
    {
        var banPhim = Keyboard.current;
        float ngang = (banPhim.dKey.isPressed ? 1 : 0) - (banPhim.aKey.isPressed ? 1 : 0);
        float doc = (banPhim.wKey.isPressed ? 1 : 0) - (banPhim.sKey.isPressed ? 1 : 0);

        float tocDo = banPhim.leftShiftKey.isPressed ? tocDoChay : tocDoDi;
        Vector3 huongDi = (transform.right * ngang + transform.forward * doc).normalized * tocDo;

        if(dieuKhien.isGrounded && vanTocDoi < 0f)
        {
            vanTocDoi = -2f;
        }
        vanTocDoi += trongLuc * Time.deltaTime;
        huongDi.y = vanTocDoi;
        if (Time.deltaTime > 0f)
        {
            Vector3 viTri = transform.position;
            huongDi.x = (Mathf.Clamp(viTri.x + huongDi.x * Time.deltaTime, gioiHanX.x, gioiHanX.y) - viTri.x) / Time.deltaTime;
            huongDi.z = (Mathf.Clamp(viTri.z + huongDi.z * Time.deltaTime, gioiHanZ.x, gioiHanZ.y) - viTri.z) / Time.deltaTime;
        }
        if (dangDiQuaCua)
        {
            // The imported facade has a collider that spans the doorway. Move the
            // player only inside the door corridor, then restore CharacterController.
            vanTocDoi = 0f;
            huongDi.y = 0f;
            Vector3 viTriMoi = transform.position + huongDi * Time.deltaTime;
            transform.position = cuaDangQua != null ? cuaDangQua.GioiHanTrongKheCua(viTriMoi, dieuKhien.radius) : viTriMoi;
        }
        else
        {
            dieuKhien.Move(huongDi * Time.deltaTime);
        }

        if (banPhim.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
