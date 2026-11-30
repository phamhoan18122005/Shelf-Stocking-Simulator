using UnityEngine;
using UnityEngine.UI;
namespace SupermarketWorldUI {
 public class ProductCardUI : MonoBehaviour {
  public Text nameText,priceText,stockText,quantityText;
  public Image productImage;
  public Button plusButton,minusButton;
  int index;
  StoreUI owner;
  public void Setup(StoreUI ui,int productIndex){
   owner=ui;index=productIndex;
   var p=StoreState.Instance.products[index];
   nameText.text=p.name;priceText.text="$"+p.price;stockText.text="Stock: "+p.quantity;
   if(productImage){productImage.sprite=p.icon;productImage.enabled=p.icon!=null;}
   plusButton.onClick.RemoveAllListeners();minusButton.onClick.RemoveAllListeners();
   plusButton.onClick.AddListener(()=>owner.ChangeQuantity(index,1));
   minusButton.onClick.AddListener(()=>owner.ChangeQuantity(index,-1));
   UpdateQuantity();
  }
  public void UpdateQuantity(){if(owner==null)return;quantityText.text=owner.GetQuantity(index).ToString();stockText.text="Stock: "+StoreState.Instance.products[index].quantity;}
 }
}
