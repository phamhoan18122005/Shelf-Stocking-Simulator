using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketWorldUI.EditorTools
{
    public static class BuildTaxUI
    {
        [MenuItem("Tools/Supermarket UI/Build Tax Payment Panel")]
        public static void Build()
        {
            var taxPage = GameObject.Find("TaxPage");
            if (taxPage == null) { Debug.LogError("Cannot find active TaxPage. Enable it in Hierarchy first."); return; }
            var panel = taxPage.transform.Find("PaymentPanel");
            if (panel == null) { Debug.LogError("Create TaxPage/PaymentPanel first."); return; }
            Undo.RegisterFullObjectHierarchyUndo(panel.gameObject, "Build Tax Payment UI");
            for (int i = panel.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(panel.GetChild(i).gameObject);
            var pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(1, .5f); pr.anchorMax = new Vector2(1, .5f);
            pr.pivot = new Vector2(1, .5f); pr.sizeDelta = new Vector2(390, 440);
            pr.anchoredPosition = new Vector2(-20, 0);
            var bg = panel.GetComponent<Image>() ?? Undo.AddComponent<Image>(panel.gameObject);
            bg.color = Hex("#195A83");
            bg.sprite = null; bg.type = Image.Type.Simple;
            TextLine(panel, "PaymentTitle", "TÓM TẮT THANH TOÁN", 20, 20, 350, 32, 21, TextAnchor.MiddleLeft);
            TextLine(panel, "SelectedBillText", "Khoản cần nộp: Chưa chọn", 20, 75, 350, 30, 17, TextAnchor.MiddleLeft);
            TextLine(panel, "AmountDueText", "SỐ TIỀN CẦN NỘP: 0 đ", 20, 120, 350, 30, 18, TextAnchor.MiddleLeft);
            TextLine(panel, "BalanceAfterText", "SỐ DƯ SAU KHI NỘP: 0 đ", 20, 165, 350, 30, 18, TextAnchor.MiddleLeft);
            var inputGO = new GameObject("PaymentInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            Undo.RegisterCreatedObjectUndo(inputGO, "Create Payment Input");
            inputGO.transform.SetParent(panel, false);
            SetRect(inputGO.GetComponent<RectTransform>(), 20, 230, 350, 44);
            inputGO.GetComponent<Image>().color = Hex("#E5ECF0");
            var input = inputGO.GetComponent<InputField>();
            input.contentType = InputField.ContentType.IntegerNumber;
            var inputText = TextLine(inputGO.transform, "Text", "", 12, 4, 326, 36, 18, TextAnchor.MiddleLeft);
            inputText.color = Color.black;
            var placeholder = TextLine(inputGO.transform, "Placeholder", "Nhập số tiền...", 12, 4, 326, 36, 17, TextAnchor.MiddleLeft);
            placeholder.color = new Color(.45f,.49f,.53f,1);
            input.textComponent = inputText; input.placeholder = placeholder;
            var buttonGO = new GameObject("PayButton", typeof(RectTransform), typeof(Image), typeof(Button));
            Undo.RegisterCreatedObjectUndo(buttonGO, "Create Pay Button");
            buttonGO.transform.SetParent(panel, false);
            SetRect(buttonGO.GetComponent<RectTransform>(), 20, 296, 350, 46);
            buttonGO.GetComponent<Image>().color = Hex("#159B59");
            TextLine(buttonGO.transform, "Text", "NỘP NGAY", 0, 0, 350, 46, 19, TextAnchor.MiddleCenter);
            var button = buttonGO.GetComponent<Button>(); button.interactable = false;
            TextLine(panel, "PaymentStatusText", "Chọn khoản cần nộp để tiếp tục", 20, 364, 350, 42, 15, TextAnchor.MiddleLeft);
            var controller = panel.GetComponent<TaxPaymentUI>() ?? Undo.AddComponent<TaxPaymentUI>(panel.gameObject);
            controller.selectedBillText = panel.Find("SelectedBillText").GetComponent<Text>();
            controller.amountDueText = panel.Find("AmountDueText").GetComponent<Text>();
            controller.balanceAfterText = panel.Find("BalanceAfterText").GetComponent<Text>();
            controller.statusText = panel.Find("PaymentStatusText").GetComponent<Text>();
            controller.paymentInput = input;
            controller.payButton = button;
            EditorUtility.SetDirty(panel.gameObject);
            Debug.Log("Tax PaymentPanel built. Save the Scene (Ctrl+S).");
        }
        static Text TextLine(Transform parent, string name, string value, float x, float y, float w, float h, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), x, y, w, h);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = value; t.fontSize = fontSize; t.color = Color.white;
            t.alignment = alignment; t.raycastTarget = false;
            return t;
        }
        static void SetRect(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = new Vector2(0,1); rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(0,1); rect.anchoredPosition = new Vector2(left,-top);
            rect.sizeDelta = new Vector2(width,height);
        }
        static Color Hex(string html) { ColorUtility.TryParseHtmlString(html, out var c); return c; }
    }
}
