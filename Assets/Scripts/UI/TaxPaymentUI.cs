using UnityEngine;
using UnityEngine.UI;

namespace SupermarketWorldUI
{
    public class TaxPaymentUI : MonoBehaviour
    {
        public Text selectedBillText;
        public Text amountDueText;
        public Text balanceAfterText;
        public Text statusText;
        public InputField paymentInput;
        public Button payButton;

        private string selectedBill;
        private int amountDue;

        void Start()
        {
            if (paymentInput != null) paymentInput.onValueChanged.AddListener(OnAmountChanged);
            if (payButton != null) payButton.onClick.AddListener(Pay);
            Refresh();
        }

        // Call from the bill list once that UI exists.
        public void SelectBill(string billName, int due)
        {
            selectedBill = billName;
            amountDue = Mathf.Max(0, due);
            if (paymentInput != null) paymentInput.text = amountDue.ToString();
            Refresh();
        }

        void OnAmountChanged(string value) { Refresh(); }

        void Refresh()
        {
            int balance = StoreState.Instance != null ? StoreState.Instance.balance : 0;
            int amount = ReadAmount();
            bool selected = !string.IsNullOrEmpty(selectedBill) && amountDue > 0;
            bool valid = selected && amount > 0 && amount <= amountDue && amount <= balance;
            if (selectedBillText != null) selectedBillText.text = "Khoản cần nộp: " + (selected ? TenKhoan(selectedBill) : "Chưa chọn");
            if (amountDueText != null) amountDueText.text = "SỐ TIỀN CẦN NỘP: " + (selected ? amountDue : 0) + " đ";
            if (balanceAfterText != null) balanceAfterText.text = "SỐ DƯ SAU KHI NỘP: " + (balance - (valid ? amount : 0)) + " đ";
            if (payButton != null) payButton.interactable = valid;
            if (statusText != null) statusText.text = !selected ? "Chọn khoản cần nộp để tiếp tục" :
                amount > balance ? "Số dư không đủ" :
                amount > amountDue ? "Số tiền vượt quá khoản còn nợ" :
                amount <= 0 ? "Nhập số tiền cần nộp" : "Sẵn sàng thanh toán";
        }

        private static string TenKhoan(string bill) { return bill == "Store Tax" ? "Thuế cửa hàng" : bill; }

        int ReadAmount()
        {
            int amount;
            return paymentInput != null && int.TryParse(paymentInput.text, out amount) ? amount : 0;
        }

        public void Pay()
        {
            var state = StoreState.Instance;
            int amount = ReadAmount();
            if (state == null || string.IsNullOrEmpty(selectedBill) || amount <= 0 || amount > amountDue || amount > state.balance)
            { Refresh(); return; }

            // Only Store Tax is wired to the existing demo data model.
            // Future bills should be handled by a shared bill/debt service.
            if (selectedBill != "Store Tax")
            {
                if (statusText != null) statusText.text = "Khoản này chưa được kết nối với hệ thống";
                return;
            }
            if (amount > state.taxDue) { Refresh(); return; }
            state.balance -= amount;
            state.taxDue -= amount;
            amountDue = state.taxDue;
            if (amountDue == 0) selectedBill = null;
            if (paymentInput != null) paymentInput.text = "";
            Refresh();
            if (statusText != null) statusText.text = "Nộp thành công: " + amount + " đ";
        }

        // Optional temporary test: call from a UI Button or another script.
        public void SelectDemoTax()
        {
            var state = StoreState.Instance;
            if (state != null) SelectBill("Store Tax", state.taxDue);
        }
    }
}
