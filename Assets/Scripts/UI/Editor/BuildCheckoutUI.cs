using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BuildCheckoutUI
{
    static readonly Color Navy = Hex("#0D2031");
    static readonly Color Panel = Hex("#194B6D");
    static readonly Color Cyan = Hex("#35DDE9");
    static readonly Color Muted = Hex("#BDD4E2");

    [MenuItem("Tools/Supermarket/Style Checkout UI")]
    public static void Style()
    {
        if (Application.isPlaying) { EditorUtility.DisplayDialog("Checkout", "Stop Play Mode before styling.", "OK"); return; }
        GameObject screen = GameObject.Find("CheckoutScreen");
        if (!screen) { EditorUtility.DisplayDialog("Checkout", "CheckoutScreen was not found in the active scene.", "OK"); return; }
        Transform page = screen.transform.Find("CheckoutPage");
        Transform products = page ? page.Find("ProductsArea") : null;
        Transform cart = page ? page.Find("CartPanel") : null;
        if (!page || !products || !cart) { EditorUtility.DisplayDialog("Checkout", "CheckoutPage/ProductsArea/CartPanel missing.", "OK"); return; }
        Undo.RegisterFullObjectHierarchyUndo(screen, "Style Checkout UI");
        SetRect(products, new Vector2(-225, -10), new Vector2(650, 440));
        SetRect(cart, new Vector2(390, -10), new Vector2(390, 440));
        Tint(products, Panel); Tint(cart, Panel);
        Transform bg = screen.transform.Find("Background"); if (bg) Tint(bg, Navy);
        Label(products, "CheckoutHeader", "TÓM TẮT ĐƠN HÀNG", new Vector2(18, -15), new Vector2(400, 40), 25, Color.white);
        Label(cart, "PaymentHeader", "CHI TIẾT THANH TOÁN", new Vector2(18, -15), new Vector2(350, 40), 25, Color.white);
        // Existing receipt remains bound to StoreUI; move it rather than replace it.
        Transform receipt = cart.Find("Receipt");
        if (receipt) { SetTopLeft(receipt, new Vector2(18, -70), new Vector2(354, 145)); Text t = receipt.GetComponent<Text>(); if (t) { t.fontSize = 18; t.color = Color.white; t.alignment = TextAnchor.UpperLeft; } }
        Transform cash = cart.Find("CashReceived");
        if (cash) SetTopLeft(cash, new Vector2(18, -255), new Vector2(354, 42));
        Label(cart, "CashLabel", "TIỀN KHÁCH ĐƯA", new Vector2(18, -226), new Vector2(350, 26), 16, Muted);
        Transform payCash = cart.Find("PayCash"), payCard = cart.Find("PayCard");
        if (payCash) { SetTopLeft(payCash, new Vector2(18, -315), new Vector2(171, 50)); Tint(payCash, Hex("#169B68")); }
        if (payCard) { SetTopLeft(payCard, new Vector2(201, -315), new Vector2(171, 50)); Tint(payCard, Hex("#246B9A")); }
        if (payCash) StyleButton(payCash); if (payCard) StyleButton(payCard);
        Transform title = screen.transform.Find("Title"); if (title) { Text t = title.GetComponent<Text>(); if (t) { t.fontSize = 27; t.color = Color.white; } }
        EditorUtility.SetDirty(screen);
        EditorSceneManager.MarkSceneDirty(screen.scene);
        Debug.Log("Checkout layout styled. Save the scene (Ctrl+S). Existing StoreUI references were not changed.");
    }
    static void StyleButton(Transform obj) { Text t = obj.GetComponentInChildren<Text>(true); if (t) { t.fontSize = 18; t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; } }
    static void Tint(Transform obj, Color c) { Image img = obj.GetComponent<Image>(); if (img) img.color = c; }
    static void SetRect(Transform obj, Vector2 pos, Vector2 size) { RectTransform r = obj as RectTransform; if (!r) return; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = size; }
    static void SetTopLeft(Transform obj, Vector2 pos, Vector2 size) { RectTransform r = obj as RectTransform; if (!r) return; r.anchorMin = r.anchorMax = new Vector2(0,1); r.pivot = new Vector2(0,1); r.anchoredPosition = pos; r.sizeDelta = size; }
    static void Label(Transform parent, string name, string value, Vector2 pos, Vector2 size, int fontSize, Color color)
    {
        Transform child = parent.Find(name);
        GameObject go;
        if (child) go = child.gameObject;
        else { go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)); Undo.RegisterCreatedObjectUndo(go, "Add Checkout Label"); go.transform.SetParent(parent, false); }
        SetTopLeft(go.transform, pos, size);
        Text t = go.GetComponent<Text>(); t.text = value; t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = fontSize; t.color = color; t.alignment = TextAnchor.MiddleLeft; t.raycastTarget = false;
    }
    static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out Color c); return c; }
}
