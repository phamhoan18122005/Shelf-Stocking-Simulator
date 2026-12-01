using UnityEngine;
namespace SupermarketWorldUI {
 public class ComputerInteraction : MonoBehaviour {
  public Camera playerCamera;
  public float interactionDistance=3f;
  public LayerMask computerLayers=~0;
  public GameObject managementScreen,checkoutScreen;
  public Transform managementFocus,checkoutFocus;
  public MonoBehaviour[] playerMovementScripts;
  public KeyCode interactKey=KeyCode.E;
  private GameObject active;private Vector3 oldPos;private Quaternion oldRot;
  void Update(){if(active!=null){if(Input.GetKeyDown(KeyCode.Escape))Close();return;}if(!Input.GetKeyDown(interactKey)||!playerCamera)return;
   RaycastHit hit;if(Physics.Raycast(playerCamera.transform.position,playerCamera.transform.forward,out hit,interactionDistance,computerLayers)){
    bool checkout=hit.collider.CompareTag("CheckoutComputer");bool management=hit.collider.CompareTag("ManagementComputer");
    if(checkout||management)Open(checkout?checkoutScreen:managementScreen,checkout?checkoutFocus:managementFocus);
   }
  }
  void Open(GameObject screen,Transform focus){if(!screen)return;active=screen;active.SetActive(true);oldPos=playerCamera.transform.position;oldRot=playerCamera.transform.rotation;
   if(focus){playerCamera.transform.position=focus.position;playerCamera.transform.rotation=focus.rotation;}foreach(var c in playerMovementScripts)if(c)c.enabled=false;
   Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
  void Close(){active.SetActive(false);active=null;playerCamera.transform.position=oldPos;playerCamera.transform.rotation=oldRot;foreach(var c in playerMovementScripts)if(c)c.enabled=true;Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
 }}
