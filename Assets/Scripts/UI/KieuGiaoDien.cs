using UnityEngine;

/// <summary>
/// Bộ style IMGUI dùng chung cho HUD, menu, tổng kết: một bảng màu, panel bo góc, nút có hover.
/// Gọi BatDauVe() đầu mỗi OnGUI để giao diện co giãn theo màn hình (thiết kế ở 1920x1080).
/// </summary>
public static class KieuGiaoDien
{
    public static readonly Color MauNen = new Color32(18, 20, 24, 232);
    public static readonly Color MauThe = new Color32(38, 42, 50, 255);
    public static readonly Color MauNhan = new Color32(255, 178, 46, 255);
    public static readonly Color MauVang = new Color32(255, 222, 96, 255);
    public static readonly Color MauDo = new Color32(240, 96, 96, 255);
    public static readonly Color MauXanh = new Color32(92, 214, 140, 255);
    public static readonly Color MauChu = new Color32(236, 243, 248, 255);
    public static readonly Color MauChuPhu = new Color32(160, 184, 200, 255);

    public static GUIStyle Panel, The, TieuDe, Chu, ChuNho, ChuPhai, Tien, Nut, NutChinh, NutNguy, NhanPhim;

    /// <summary>Font chữ HUD: Baloo 2 ExtraBold (OFL, có dấu tiếng Việt); thiếu file thì dùng font mặc định.</summary>
    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.Load<Font>("Fonts/Baloo2-ExtraBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    private static Font font;

    private static Texture2D texNen;
    private static int khungCot = -1;
    private static EventType suKienCot;
    private static float yCot;
    /// <summary>Mép trái cột phím tắt; bảng mục tiêu mở rộng đẩy cột sang phải để không đè lên nhau.</summary>
    public static float XCotPhim = 16f;

    public static float TiLe => Mathf.Clamp(Screen.height / 1080f, .6f, 2f);
    public static float Rong => Screen.width / TiLe;
    public static float Cao => Screen.height / TiLe;

    /// <summary>Tạo style nếu cần và đặt GUI.matrix để mọi Rect tính theo màn hình chuẩn cao 1080.</summary>
    public static void BatDauVe()
    {
        TaoNeuCan();
        float s = TiLe;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
    }

    public static void TaoNeuCan()
    {
        if (texNen != null) return; // texture bị hủy (đổi scene) thì tạo lại toàn bộ
        Font font = Font;
        texNen = BoGoc(MauNen);

        Panel = new GUIStyle
        {
            normal = { background = texNen, textColor = MauChu },
            border = new RectOffset(12, 12, 12, 12),
            padding = new RectOffset(20, 20, 16, 16)
        };
        The = new GUIStyle(Panel) { normal = { background = BoGoc(MauThe) }, padding = new RectOffset(14, 14, 10, 10) };

        Chu = new GUIStyle { font = font, fontSize = 20, wordWrap = true, richText = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = MauChu } };
        ChuNho = new GUIStyle(Chu) { fontSize = 16, normal = { textColor = MauChuPhu } };
        ChuPhai = new GUIStyle(Chu) { alignment = TextAnchor.MiddleRight };
        TieuDe = new GUIStyle(Chu) { fontSize = 30, alignment = TextAnchor.MiddleCenter, normal = { textColor = MauNhan } };
        Tien = new GUIStyle(Chu) { fontSize = 34, normal = { textColor = MauVang } };
        NhanPhim = new GUIStyle(Chu)
        {
            fontSize = 17, alignment = TextAnchor.MiddleCenter,
            normal = { background = BoGoc(new Color32(236, 243, 248, 255)), textColor = new Color32(20, 32, 44, 255) },
            border = new RectOffset(12, 12, 12, 12), padding = new RectOffset(6, 6, 2, 2)
        };

        Nut = TaoNut(font, new Color32(38, 92, 120, 255));
        NutChinh = TaoNut(font, new Color32(30, 150, 100, 255));
        NutNguy = TaoNut(font, new Color32(176, 64, 64, 255));
    }

    /// <summary>Vẽ "[phím] mô tả" dạng nhãn phím, trả về bề rộng đã dùng.</summary>
    public static float VePhim(float x, float y, string phim, string moTa)
    {
        float rongPhim = Mathf.Max(30f, NhanPhim.CalcSize(new GUIContent(phim)).x + 12f);
        GUI.Label(new Rect(x, y + 3f, rongPhim, 26f), phim, NhanPhim);
        float rongChu = Chu.CalcSize(new GUIContent(moTa)).x;
        GUI.Label(new Rect(x + rongPhim + 8f, y, rongChu + 4f, 32f), moTa, Chu);
        return rongPhim + rongChu + 34f;
    }

    /// <summary>
    /// Cột gợi ý phím bên trái màn hình (kiểu Supermarket Simulator); tham số theo cặp: phím, mô tả.
    /// Nhiều script gọi trong cùng một sự kiện GUI thì các khung xếp nối tiếp nhau, không đè lên nhau.
    /// </summary>
    public static void VeDongPhim(params string[] cap)
    {
        Event e = Event.current;
        if (khungCot != Time.frameCount || suKienCot != e.type)
        {
            khungCot = Time.frameCount;
            suKienCot = e.type;
            yCot = Cao * .5f - 90f;
        }
        float rong = 0f;
        for (int i = 0; i + 1 < cap.Length; i += 2)
            rong = Mathf.Max(rong, Mathf.Max(30f, NhanPhim.CalcSize(new GUIContent(cap[i])).x + 12f) + Chu.CalcSize(new GUIContent(cap[i + 1])).x + 14f);
        float cao = cap.Length / 2 * 40f + 14f;
        GUI.Box(new Rect(XCotPhim, yCot, rong + 28f, cao), GUIContent.none, Panel);
        float y = yCot + 8f;
        for (int i = 0; i + 1 < cap.Length; i += 2, y += 40f)
            VePhim(XCotPhim + 14f, y, cap[i], cap[i + 1]);
        yCot += cao + 10f;
    }

    public static void VeThanhTienDo(Rect r, float tiLe, Color mau)
    {
        Color cu = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, .15f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = mau;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(tiLe), r.height), Texture2D.whiteTexture);
        GUI.color = cu;
    }

    private static GUIStyle TaoNut(Font font, Color mau)
    {
        return new GUIStyle
        {
            font = font, fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true,
            border = new RectOffset(12, 12, 12, 12), padding = new RectOffset(10, 10, 6, 6),
            normal = { background = BoGoc(mau), textColor = Color.white },
            hover = { background = BoGoc(Color.Lerp(mau, Color.white, .2f)), textColor = Color.white },
            active = { background = BoGoc(Color.Lerp(mau, Color.black, .25f)), textColor = Color.white },
            onNormal = { background = BoGoc(mau), textColor = Color.white }
        };
    }

    // Texture 32x32 bo góc bán kính 7 px, dùng 9-slice qua border 12
    private static Texture2D BoGoc(Color mau)
    {
        const int n = 32;
        const float r = 7f;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x - .5f, x + .5f - (n - r)));
                float dy = Mathf.Max(0f, Mathf.Max(r - y - .5f, y + .5f - (n - r)));
                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
                tex.SetPixel(x, y, new Color(mau.r, mau.g, mau.b, mau.a * a));
            }
        tex.Apply();
        return tex;
    }
}
