using UnityEngine;
using UnityEngine.UI;

namespace SupermarketWorldUI
{
    public class ManagementTabController : MonoBehaviour
    {
        public GameObject marketPage;
        public GameObject taxPage;
        public GameObject checkoutPage;

        public Button marketTab;
        public Button taxTab;
        public Button checkoutTab;

        void Start()
        {
            if (marketTab != null) marketTab.onClick.AddListener(ShowMarket);
            if (taxTab != null) taxTab.onClick.AddListener(ShowTax);
            if (checkoutTab != null) checkoutTab.onClick.AddListener(ShowCheckout);

            ShowMarket();
        }

        public void ShowMarket() { ShowPage(marketPage); }
        public void ShowTax() { ShowPage(taxPage); }
        public void ShowCheckout() { ShowPage(checkoutPage); }

        void ShowPage(GameObject selectedPage)
        {
            if (marketPage != null) marketPage.SetActive(marketPage == selectedPage);
            if (taxPage != null) taxPage.SetActive(taxPage == selectedPage);
            if (checkoutPage != null) checkoutPage.SetActive(checkoutPage == selectedPage);
        }
    }
}
