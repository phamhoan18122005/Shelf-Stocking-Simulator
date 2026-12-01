using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace SupermarketWorldUI {
 public class StoreUI : MonoBehaviour {
  public bool isCheckout;
  public GameObject marketPanel,taxPanel;
  public Text balanceText,taxText,cartText,checkoutText,statusText;
  public InputField searchField,cashField;
  public Transform productList;
  public ProductCardUI productCardTemplate;
  readonly Dictionary<int,int> cart=new Dictionary<int,int>();
  readonly List<ProductCardUI> cards=new List<ProductCardUI>();
  void Start(){if(searchField)searchField.onValueChanged.AddListener(_=>BuildProducts());Refresh();}
  public void ShowMarket(){if(marketPanel)marketPanel.SetActive(true);if(taxPanel)taxPanel.SetActive(false);Refresh();}
  public void ShowTax(){if(marketPanel)marketPanel.SetActive(false);if(taxPanel)taxPanel.SetActive(true);Refresh();}
  public int GetQuantity(int i){int q;return cart.TryGetValue(i,out q)?q:0;}
  public void ChangeQuantity(int i,int delta){
   var s=StoreState.Instance;if(s==null||i<0||i>=s.products.Count)return;
   int next=Mathf.Clamp(GetQuantity(i)+delta,0,99);
   if(isCheckout)next=Mathf.Min(next,s.products[i].quantity);
   if(next==0)cart.Remove(i);else cart[i]=next;
   UpdateCart();foreach(var card in cards)if(card)card.UpdateQuantity();
  }
  public void Order(){
   var s=StoreState.Instance;if(s==null)return;
   int total=CartTotal();if(total<=0){Status("Cart is empty");return;}
   if(total>s.balance){Status("Insufficient funds");return;}
   s.balance-=total;foreach(var e in cart)s.products[e.Key].quantity+=e.Value;
   cart.Clear();Refresh();Status("Order received: $"+total);
  }
  public void PayTax(){var s=StoreState.Instance;if(!s)return;if(s.taxDue<=0){Status("No tax due");return;}if(s.balance<s.taxDue){Status("Insufficient funds");return;}s.balance-=s.taxDue;s.taxDue=0;Refresh();Status("Tax paid");}
  public void CheckoutCash(){int total=CartTotal();int paid=0;if(cashField)int.TryParse(cashField.text,out paid);if(total==0){Status("No items scanned");return;}if(paid<total){Status("Not enough cash");return;}if(!CanSell()){Status("Insufficient stock");return;}CompleteSale(total);Status("Paid! Change: $"+(paid-total));}
  public void CheckoutCard(){int total=CartTotal();if(total==0){Status("No items scanned");return;}if(!CanSell()){Status("Insufficient stock");return;}CompleteSale(total);Status("Card payment accepted");}
  bool CanSell(){var s=StoreState.Instance;foreach(var e in cart)if(s.products[e.Key].quantity<e.Value)return false;return true;}
  void CompleteSale(int total){var s=StoreState.Instance;foreach(var e in cart)s.products[e.Key].quantity-=e.Value;s.balance+=total;s.sales+=total;cart.Clear();Refresh();}
  int CartTotal(){var s=StoreState.Instance;if(!s)return 0;int total=0;foreach(var e in cart)total+=s.products[e.Key].price*e.Value;return total;}
  void UpdateCart(){
   var s=StoreState.Instance;if(!s)return;
   string detail="";int count=0;
   foreach(var e in cart){var p=s.products[e.Key];detail+=p.name+" x"+e.Value+"   $"+(p.price*e.Value)+"\n";count+=e.Value;}
   if(cartText)cartText.text="CART ("+count+")\n\n"+(count>0?detail:"No items in cart\n")+"\nTOTAL  $"+CartTotal();
   if(checkoutText)checkoutText.text="SCANNED ("+count+")\n\n"+(count>0?detail:"Select items to scan\n")+"\nTOTAL  $"+CartTotal();
  }
  public void Refresh(){var s=StoreState.Instance;if(!s)return;if(balanceText)balanceText.text="BALANCE  $"+s.balance;if(taxText)taxText.text="TAX DUE   $"+s.taxDue;UpdateCart();BuildProducts();}
  public void BuildProducts(){
   if(!productList||!productCardTemplate||!StoreState.Instance)return;
   foreach(var c in cards)if(c)Destroy(c.gameObject);cards.Clear();
   var s=StoreState.Instance;
   for(int i=0;i<s.products.Count;i++){
    var p=s.products[i];if(searchField&&!string.IsNullOrEmpty(searchField.text)&&p.name.IndexOf(searchField.text,StringComparison.OrdinalIgnoreCase)<0)continue;
    var card=Instantiate(productCardTemplate,productList);card.gameObject.name="Card_"+p.name;card.gameObject.SetActive(true);card.Setup(this,i);cards.Add(card);
   }
  }
  void Status(string value){if(statusText)statusText.text=value;}
 }
}
