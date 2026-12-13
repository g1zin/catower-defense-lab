using UnityEngine;
namespace Catower {
public sealed class TowerView : MonoBehaviour {
 public Transform muzzle,weapon;public Transform Muzzle=>muzzle;public TowerState State {get;private set;}
 Vector3 weaponRest;Vector3 restScale;int displayedLevel;UpgradePath displayedPath;GameObject upgrade;
 public void SyncUpgrade(GameObject[] models){if(State==null||State.hostile||State.level<2||models==null||models.Length<4)return;if(displayedLevel==State.level&&displayedPath==State.path)return;if(upgrade)Destroy(upgrade);int index=(State.path==UpgradePath.B?2:0)+State.level-2;if(models[index]){upgrade=Instantiate(models[index],transform);upgrade.transform.localPosition=Vector3.zero;}displayedLevel=State.level;displayedPath=State.path;}
 public Bounds WorldBounds {get{var rs=GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var renderer in rs)bounds.Encapsulate(renderer.bounds);return bounds;}}
 public void Bind(TowerState state){State=state;restScale=transform.localScale;if(weapon)weaponRest=weapon.localPosition;}
 public void Sync(float clock){if(State==null)return;if(State.hostile){float p=Mathf.Clamp01(1-(State.readyAt-clock)/2f);transform.localScale=Vector3.Scale(restScale,new Vector3(1,Mathf.Lerp(.1f,1,p),1));}Vector3 direction=State.aimPosition-transform.position;direction.y=0;if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(direction);if(weapon&&muzzle){float kick=Mathf.Clamp01(1-(clock-State.lastShotTime)/.2f);Vector3 back=weapon.parent.InverseTransformDirection((muzzle.position-weapon.position).normalized);weapon.localPosition=weaponRest-back*(kick*.06f);} }
}
}
