using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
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
  float headerRefreshTimer;
  void Start(){ApplyVietnameseUI();BindButton("MarketPage/CartPanel/Order",Order);BindButton("TaxPage/PayTax",PayTax);BindButton("MarketTab",ShowMarket);BindButton("TaxTab",ShowTax);BindButton("FurnitureTab",ShowFurniture);furniturePanel=transform.Find("FurniturePage")?.gameObject;BindButton("BankTab",ShowBank);BindButton("BankPage/Borrow",Borrow);BindButton("BankPage/BuyPoint",BuyPoint);bankPanel=transform.Find("BankPage")?.gameObject;ShowPage(marketPanel,"MarketTab");BindButton("CheckoutPage/CartPanel/PayCash",CheckoutCash);BindButton("CheckoutPage/CartPanel/PayCard",CheckoutCard);if(searchField)searchField.onValueChanged.AddListener(_=>BuildProducts());Refresh();}
  void ApplyVietnameseUI(){Font font=KieuGiaoDien.Font;foreach(Text label in GetComponentsInChildren<Text>(true)){if(font!=null)label.font=font;switch(label.text){case "SUPERMARKET / MANAGEMENT":label.text="SIÊU THỊ / QUẢN LÝ";break;case "CHECKOUT / POS TERMINAL":label.text="QUẦY THANH TOÁN";break;case "BUSINESS TAX":label.text="THUẾ KINH DOANH";break;case "MARKET":label.text="ĐẶT HÀNG";break;case "TAX":label.text="THUẾ";break;case "PLACE ORDER":label.text="XÁC NHẬN ĐẶT HÀNG";break;case "PAY TAX":label.text="NỘP THUẾ";break;case "PAY CASH":label.text="THANH TOÁN TIỀN MẶT";break;case "PAY CARD":label.text="THANH TOÁN THẺ";break;case "Search products...":label.text="Tìm sản phẩm...";break;case "Cash received":label.text="Tiền khách đưa";break;case "Ready":label.text="Sẵn sàng";break;case "Select items to scan":label.text="Chọn hàng để thanh toán";break;}}}
  void BindButton(string path,UnityAction action){Transform target=transform.Find(path);if(!target)return;Button button=target.GetComponent<Button>();if(!button)return;button.onClick.RemoveAllListeners();button.onClick.AddListener(action);}
  void Update(){headerRefreshTimer+=Time.unscaledDeltaTime;if(headerRefreshTimer<.5f)return;headerRefreshTimer=0;if(StoreState.Instance!=null&&StoreState.Instance.DangKetNoiGameCu)StoreState.Instance.CapNhatTuGameCu();UpdateHeader();foreach(var card in cards)if(card)card.UpdateQuantity();}
  GameObject furniturePanel;
  readonly List<GameObject> furnitureCards=new List<GameObject>();
  public void ShowMarket(){ShowPage(marketPanel,"MarketTab");Refresh();}
  public void ShowTax(){ShowPage(taxPanel,"TaxTab");Refresh();}
  public void ShowFurniture(){ShowPage(furniturePanel,"FurnitureTab");Refresh();BuildFurniture();}
  // tab NGÂN HÀNG: vay một khoản theo cấp cửa hàng, trả góp tự động mỗi tối
  GameObject bankPanel;
  public void ShowBank(){ShowPage(bankPanel,"BankTab");Refresh();UpdateBank();}
  public void Borrow(){if(QuanLyNgayMot.Instance==null)return;QuanLyNgayMot.Instance.VayNganHang(out string kq);Status(kq);Refresh();UpdateBank();}
  public void BuyPoint(){if(QuanLyNgayMot.Instance==null)return;QuanLyNgayMot.Instance.MuaDiemHanhVi(out string kq);Status(kq);Refresh();UpdateBank();}
  void UpdateBank(){
   var eco=EconomyManager.Instance;if(!bankPanel||eco==null)return;
   Text info=bankPanel.transform.Find("BankInfo")?.GetComponent<Text>();Transform nut=bankPanel.transform.Find("Borrow");
   int lai=(int)(EconomyManager.LaiSuat*100);
   if(info)info.text=eco.DangNo
    ?"ĐANG NỢ: "+Money((int)eco.NoConLai)+"\nCòn "+eco.SoKyConLai+" kỳ, kỳ tới trừ "+Money((int)eco.KyTraTiepTheo)+" lúc chốt ngày.\nTrả hết mới vay tiếp được."
    :"HẠN MỨC (CẤP "+eco.StoreLevel+"): "+Money((int)EconomyManager.HanMucVay(eco.StoreLevel))+"\nLãi "+lai+"%, tự trả góp "+EconomyManager.SoKyTraGop+" tối liền cùng tiền thuê: "+Money((int)Math.Round(EconomyManager.HanMucVay(eco.StoreLevel)*(1f+EconomyManager.LaiSuat)/EconomyManager.SoKyTraGop))+"/kỳ.\nKhông trả nổi, số dư âm 2 tối liền là phá sản.";
   if(info)info.text+="\n\nĐIỂM HÀNH VI: "+eco.DiemHanhVi.ToString("0.#").Replace('.', ',')+"/5 (về 0 là bị thu hồi giấy phép)";
   Transform mua=bankPanel.transform.Find("BuyPoint");
   if(mua){bool day=eco.DiemHanhVi>EconomyManager.DiemHanhViToiDa-1f;mua.GetComponent<Button>().interactable=!day;Text t=mua.GetComponentInChildren<Text>();if(t)t.text=day?"ĐIỂM HÀNH VI ĐÃ ĐỦ":"MUA 1 ĐIỂM HÀNH VI  "+Money((int)EconomyManager.GiaMotDiemHanhVi(eco.StoreLevel));}
   if(nut){nut.GetComponent<Button>().interactable=!eco.DangNo;Text t=nut.GetComponentInChildren<Text>();if(t)t.text=eco.DangNo?"ĐANG TRẢ GÓP":"VAY "+Money((int)EconomyManager.HanMucVay(eco.StoreLevel));}
  }
  void ShowPage(GameObject page,string tab){
   if(marketPanel)marketPanel.SetActive(page==marketPanel);if(taxPanel)taxPanel.SetActive(page==taxPanel);if(furniturePanel)furniturePanel.SetActive(page==furniturePanel);if(bankPanel)bankPanel.SetActive(page==bankPanel);
   foreach(string t in new[]{"MarketTab","FurnitureTab","TaxTab","BankTab"}){Transform b=transform.Find(t);if(b&&b.GetComponent<Image>())b.GetComponent<Image>().color=t==tab?new Color32(255,255,255,255):new Color32(28,86,170,255);Text c=b?b.GetComponentInChildren<Text>():null;if(c)c.color=t==tab?new Color32(28,86,170,255):Color.white;}
  }
  // tab NỘI THẤT: thẻ dùng chung mẫu thẻ hàng hóa, nút + thành nút MUA
  public void BuildFurniture(){
   Transform list=furniturePanel?furniturePanel.transform.Find("FurnitureArea/Viewport/Content"):null;
   if(!list||!productCardTemplate||QuanLyKe.Instance==null)return;
   foreach(var c in furnitureCards)if(c)Destroy(c);furnitureCards.Clear();
   int cap=QuanLyNgayMot.Instance!=null?QuanLyNgayMot.Instance.CapCuaHang:1;
   foreach(QuanLyKe.LoaiKe l in QuanLyKe.CacLoai){
    var card=Instantiate(productCardTemplate,list);card.gameObject.SetActive(true);card.gameObject.name="Ke_"+l.Ma;furnitureCards.Add(card.gameObject);
    bool khoa=cap<l.Cap,het=QuanLyKe.Instance.DaMoHet;
    card.nameText.text=l.Ten;card.priceText.text=Money(l.Gia);
    card.stockText.text=khoa?"Mở khóa ở cấp "+l.Cap:"Đã đặt "+QuanLyKe.Instance.SoKeDaMo+"/"+QuanLyKe.Instance.SoKeToiDa+" kệ";
    if(card.productImage){card.productImage.sprite=Resources.Load<Sprite>("Icons/KE_"+l.Ma);card.productImage.enabled=card.productImage.sprite!=null;card.productImage.color=khoa?new Color(1,1,1,.35f):Color.white;}
    card.minusButton.gameObject.SetActive(false);card.quantityText.gameObject.SetActive(false);
    var rt=(RectTransform)card.plusButton.transform;rt.anchorMin=new Vector2(.06f,rt.anchorMin.y);rt.anchorMax=new Vector2(.94f,rt.anchorMax.y);
    card.plusButton.GetComponentInChildren<Text>().text=khoa?"KHÓA":het?"ĐÃ ĐỦ KỆ":"MUA";
    card.plusButton.interactable=!khoa&&!het;
    string ma=l.Ma;card.plusButton.onClick.RemoveAllListeners();card.plusButton.onClick.AddListener(()=>{if(MayTinhTuongTac.Instance!=null)Status(MayTinhTuongTac.Instance.MuaKe(ma));});
    Destroy(card);
   }
  }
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
   if(s.DangKetNoiGameCu){if(!s.DatHangGameCu(cart,out string result)){Status(result);return;}cart.Clear();Refresh();Status(result);return;}
   int total=CartTotal();if(total<=0){Status("Giỏ hàng đang trống");return;}
   if(total>s.balance){Status("Không đủ tiền");return;}
   s.balance-=total;foreach(var e in cart)s.products[e.Key].quantity+=e.Value;
   cart.Clear();Refresh();Status("Đặt hàng thành công: "+Money(total));
  }
  public void PayTax(){var s=StoreState.Instance;if(!s)return;if(s.DangKetNoiGameCu){if(!s.ThanhToanThueGameCu(out string result)){Status(result);return;}Refresh();Status(result);return;}if(s.taxDue<=0){Status("Không có khoản thuế cần nộp");return;}if(s.balance<s.taxDue){Status("Không đủ tiền");return;}s.balance-=s.taxDue;s.taxDue=0;Refresh();Status("Đã nộp thuế");}
  public void CheckoutCash(){int total=CartTotal();int paid=0;if(cashField)int.TryParse(cashField.text,out paid);if(total==0){Status("Chưa có hàng được chọn");return;}if(paid<total){Status("Tiền khách đưa chưa đủ");return;}if(!CanSell()){Status("Hàng trong kho không đủ");return;}CompleteSale(total);Status("Thanh toán xong. Tiền thối: "+Money(paid-total));}
  public void CheckoutCard(){int total=CartTotal();if(total==0){Status("Chưa có hàng được chọn");return;}if(!CanSell()){Status("Hàng trong kho không đủ");return;}CompleteSale(total);Status("Thanh toán thẻ thành công");}
  bool CanSell(){var s=StoreState.Instance;foreach(var e in cart)if(s.products[e.Key].quantity<e.Value)return false;return true;}
  void CompleteSale(int total){var s=StoreState.Instance;foreach(var e in cart)s.products[e.Key].quantity-=e.Value;s.balance+=total;s.sales+=total;cart.Clear();Refresh();}
  int CartTotal(){var s=StoreState.Instance;if(!s)return 0;int total=0;foreach(var e in cart)total+=s.products[e.Key].price*e.Value;return total;}
  void UpdateCart(){
   var s=StoreState.Instance;if(!s)return;
   string detail="";int count=0;
   foreach(var e in cart){var p=s.products[e.Key];detail+=ProductCardUI.TenTiengViet(p.name)+" x"+e.Value+"   "+Money(p.price*e.Value)+"\n";count+=e.Value;}
   if(cartText)cartText.text="GIỎ HÀNG ("+count+")\n\n"+(count>0?detail:"Chưa có sản phẩm\n")+"\nTỔNG CỘNG  "+Money(CartTotal());
   if(checkoutText)checkoutText.text="HÀNG ĐÃ CHỌN ("+count+")\n\n"+(count>0?detail:"Chọn hàng để thanh toán\n")+"\nTỔNG CỘNG  "+Money(CartTotal());
  }
  public void Refresh(){var s=StoreState.Instance;if(!s)return;if(s.DangKetNoiGameCu)s.CapNhatTuGameCu();UpdateHeader();if(taxText)taxText.text="THUẾ CẦN NỘP   "+Money(s.taxDue);UpdateCart();BuildProducts();}
  void UpdateHeader(){var s=StoreState.Instance;if(s==null)return;string clock="";if(QuanLyNgayMot.Instance!=null)clock=QuanLyNgayMot.Instance.GioHienTai;else if(ChuKyNgay.Instance!=null)clock=ChuKyNgay.Instance.GioHienThi;if(balanceText)balanceText.text="SỐ DƯ: "+Money(s.balance)+(string.IsNullOrEmpty(clock)?"":"   |   "+clock);if(taxText)taxText.text="THUẾ CẦN NỘP   "+Money(s.taxDue);}
  public void BuildProducts(){
   if(!productList||!productCardTemplate||!StoreState.Instance)return;
   foreach(var c in cards)if(c)Destroy(c.gameObject);cards.Clear();
   var s=StoreState.Instance;
   for(int i=0;i<s.products.Count;i++){
    var p=s.products[i];if(searchField&&!string.IsNullOrEmpty(searchField.text)&&ProductCardUI.TenTiengViet(p.name).IndexOf(searchField.text,StringComparison.OrdinalIgnoreCase)<0)continue;
    var card=Instantiate(productCardTemplate,productList);card.gameObject.name="Card_"+p.name;card.gameObject.SetActive(true);card.Setup(this,i);cards.Add(card);
   }
  }
  void Status(string value){if(statusText)statusText.text=value;}
  static string Money(int value){return value.ToString("N0")+" đ";}
 }
}
