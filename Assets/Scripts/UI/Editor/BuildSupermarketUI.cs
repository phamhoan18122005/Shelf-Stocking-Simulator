using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using SupermarketWorldUI;
public static class BuildSupermarketUI {
 const string Root="Assets/SupermarketWorldUI/Prefabs";
 static Font font;
 static readonly Color navy=new Color(.04f,.10f,.17f),blue=new Color(.075f,.31f,.48f),cardBlue=new Color(.09f,.37f,.56f),cyan=new Color(.03f,.68f,.78f),white=Color.white,green=new Color(.09f,.66f,.32f);
 [MenuItem("Tools/Supermarket UI/Generate V2 Product Cards")]
 public static void Generate(){
  Directory.CreateDirectory(Root);font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  if(!Object.FindAnyObjectByType<StoreState>())new GameObject("StoreState_DEMO").AddComponent<StoreState>();
  if(!Object.FindAnyObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
  foreach(string name in new[]{"ManagementScreen","CheckoutScreen"}){
   var old=GameObject.Find(name);if(old)Object.DestroyImmediate(old);
  }
  Create(false);Create(true);AssetDatabase.SaveAssets();AssetDatabase.Refresh();
  EditorUtility.DisplayDialog("Giao diện siêu thị V2","Đã tạo hai giao diện. Gán Camera chính làm Event Camera rồi nhấn Play.","Đóng");
 }
 static GameObject Rect(string name,Transform parent,Vector2 min,Vector2 max){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;return g;}
 static GameObject Panel(string name,Transform parent,Vector2 min,Vector2 max,Color c){var g=Rect(name,parent,min,max);g.AddComponent<Image>().color=c;return g;}
 static Text Label(string name,Transform parent,string value,int size,Color color,TextAnchor alignment,Vector2 min,Vector2 max){var g=Rect(name,parent,min,max);var t=g.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.alignment=alignment;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
 static Button Btn(string name,Transform parent,string caption,Vector2 min,Vector2 max,Color bg,int size=20){var g=Panel(name,parent,min,max,bg);var b=g.AddComponent<Button>();Label("Text",g.transform,caption,size,white,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one);return b;}
 static InputField Field(string name,Transform parent,string hint,Vector2 min,Vector2 max){var g=Panel(name,parent,min,max,new Color(.92f,.96f,.98f));var f=g.AddComponent<InputField>();f.textComponent=Label("Text",g.transform,"",20,navy,TextAnchor.MiddleLeft,new Vector2(.035f,0),new Vector2(.98f,1));f.placeholder=Label("Placeholder",g.transform,hint,19,Color.gray,TextAnchor.MiddleLeft,new Vector2(.035f,0),new Vector2(.98f,1));return f;}
 static ProductCardUI Card(Transform parent){
  var g=Panel("ProductCardTemplate",parent,Vector2.zero,Vector2.one,cardBlue);
  var c=g.AddComponent<ProductCardUI>();
  c.productImage=Panel("ProductImage",g.transform,new Vector2(.04f,.32f),new Vector2(.34f,.94f),new Color(.13f,.47f,.62f)).GetComponent<Image>();
  c.nameText=Label("ProductName",g.transform,"Product",18,white,TextAnchor.MiddleLeft,new Vector2(.37f,.68f),new Vector2(.98f,.96f));
  c.priceText=Label("Price",g.transform,"$0",19,new Color(.5f,1,.83f),TextAnchor.MiddleLeft,new Vector2(.37f,.45f),new Vector2(.98f,.68f));
  c.stockText=Label("Stock",g.transform,"Tồn kho: 0",14,new Color(.8f,.89f,.94f),TextAnchor.MiddleLeft,new Vector2(.37f,.26f),new Vector2(.98f,.45f));
  c.minusButton=Btn("Minus",g.transform,"−",new Vector2(.05f,.04f),new Vector2(.31f,.26f),blue,24);
  c.quantityText=Label("Quantity",g.transform,"0",21,white,TextAnchor.MiddleCenter,new Vector2(.35f,.04f),new Vector2(.64f,.26f));
  c.plusButton=Btn("Plus",g.transform,"+",new Vector2(.68f,.04f),new Vector2(.95f,.26f),green,24);
  g.SetActive(false);return c;
 }
 static void Create(bool checkout){
  string name=checkout?"CheckoutScreen":"ManagementScreen";
  var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(StoreUI));
  var r=go.GetComponent<RectTransform>();r.sizeDelta=new Vector2(1280,720);
  var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.sortingOrder=20;canvas.worldCamera=Camera.main;
  go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit=10;
  go.transform.localScale=Vector3.one*.003f;
  go.transform.position=new Vector3(checkout?5f:0f,1.5f,0f);
  var ui=go.GetComponent<StoreUI>();ui.isCheckout=checkout;
  Panel("Background",go.transform,Vector2.zero,Vector2.one,navy);
  Label("Title",go.transform,checkout?"QUẦY THANH TOÁN":"SIÊU THỊ / QUẢN LÝ",30,white,TextAnchor.MiddleLeft,new Vector2(.035f,.88f),new Vector2(.76f,.99f));
  ui.balanceText=Label("Balance",go.transform,"SỐ DƯ: 2.500 đ",22,cyan,TextAnchor.MiddleRight,new Vector2(.73f,.88f),new Vector2(.97f,.99f));
  var page=Panel(checkout?"CheckoutPage":"MarketPage",go.transform,new Vector2(0,.09f),new Vector2(1,.855f),navy);
  if(!checkout)ui.marketPanel=page;
  var area=Panel("ProductsArea",page.transform,new Vector2(.035f,.02f),new Vector2(.65f,.85f),blue);
  var scroll=area.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.scrollSensitivity=35;
  var viewport=Panel("Viewport",area.transform,Vector2.zero,Vector2.one,new Color(1,1,1,.01f));viewport.AddComponent<Mask>().showMaskGraphic=false;
  var content=Rect("Content",viewport.transform,new Vector2(0,1),new Vector2(1,1));var cr=content.GetComponent<RectTransform>();cr.pivot=new Vector2(.5f,1);cr.sizeDelta=new Vector2(0,0);
  var grid=content.AddComponent<GridLayoutGroup>();grid.cellSize=new Vector2(225,180);grid.spacing=new Vector2(10,10);grid.padding=new RectOffset(10,10,10,10);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=3;grid.childAlignment=TextAnchor.UpperLeft;
  var fit=content.AddComponent<ContentSizeFitter>();fit.horizontalFit=ContentSizeFitter.FitMode.Unconstrained;fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
  scroll.viewport=viewport.GetComponent<RectTransform>();scroll.content=cr;
  ui.productList=content.transform;ui.productCardTemplate=Card(content.transform);
  var side=Panel("CartPanel",page.transform,new Vector2(.67f,.02f),new Vector2(.97f,.85f),blue);
  if(checkout){
   ui.checkoutText=Label("Receipt",side.transform,"Chọn hàng để thanh toán",21,white,TextAnchor.UpperLeft,new Vector2(.05f,.35f),new Vector2(.96f,.97f));
   ui.cashField=Field("CashReceived",side.transform,"Tiền khách đưa",new Vector2(.05f,.22f),new Vector2(.95f,.32f));
   Btn("PayCash",side.transform,"THANH TOÁN TIỀN MẶT",new Vector2(.05f,.11f),new Vector2(.48f,.2f),green).onClick.AddListener(ui.CheckoutCash);
   Btn("PayCard",side.transform,"THANH TOÁN THẺ",new Vector2(.52f,.11f),new Vector2(.95f,.2f),cyan).onClick.AddListener(ui.CheckoutCard);
  }else{
   ui.cartText=Label("CartDetails",side.transform,"GIỎ HÀNG (0)",21,white,TextAnchor.UpperLeft,new Vector2(.05f,.18f),new Vector2(.95f,.97f));
   Btn("Order",side.transform,"XÁC NHẬN ĐẶT HÀNG",new Vector2(.05f,.04f),new Vector2(.95f,.14f),green).onClick.AddListener(ui.Order);
  }
  ui.searchField=Field("Search",page.transform,"Tìm sản phẩm...",new Vector2(.035f,.87f),new Vector2(.65f,.97f));
  ui.statusText=Label("Status",go.transform,"Sẵn sàng",18,white,TextAnchor.MiddleLeft,new Vector2(.035f,.01f),new Vector2(.95f,.085f));
  if(!checkout){
   ui.taxPanel=Panel("TaxPage",go.transform,new Vector2(0,.09f),new Vector2(1,.855f),navy);
   Label("TaxTitle",ui.taxPanel.transform,"THUẾ KINH DOANH",40,white,TextAnchor.MiddleCenter,new Vector2(.2f,.65f),new Vector2(.8f,.85f));
   ui.taxText=Label("TaxAmount",ui.taxPanel.transform,"THUẾ CẦN NỘP: 150 đ",36,cyan,TextAnchor.MiddleCenter,new Vector2(.2f,.4f),new Vector2(.8f,.63f));
   Btn("PayTax",ui.taxPanel.transform,"NỘP THUẾ",new Vector2(.35f,.22f),new Vector2(.65f,.36f),green).onClick.AddListener(ui.PayTax);
   ui.taxPanel.SetActive(false);
   Btn("MarketTab",go.transform,"ĐẶT HÀNG",new Vector2(.035f,.85f),new Vector2(.18f,.89f),blue).onClick.AddListener(ui.ShowMarket);
   Btn("TaxTab",go.transform,"THUẾ",new Vector2(.19f,.85f),new Vector2(.31f,.89f),blue).onClick.AddListener(ui.ShowTax);
  }
  PrefabUtility.SaveAsPrefabAsset(go,Root+"/"+name+".prefab");Undo.RegisterCreatedObjectUndo(go,"Create "+name);
 }
}
