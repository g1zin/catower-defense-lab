using UnityEngine;
namespace Catower {
public sealed class ProjectileView : MonoBehaviour {
 public TowerShot Shot {get;private set;}Vector3 origin;
 public void Bind(TowerShot shot,Vector3 from){Shot=shot;origin=from;Sync();}
 public void Sync(){if(Shot==null)return;float t=Shot.Progress;var end=Shot.end+Vector3.up*.42f;Vector3 position=Vector3.Lerp(origin,end,t);Vector3 tangent=end-origin;if(Shot.kind==BuildingKind.BombTower){position.y+=Mathf.Sin(t*Mathf.PI)*2.2f;tangent.y+=Mathf.Cos(t*Mathf.PI)*Mathf.PI*2.2f;}transform.position=position;if(tangent.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(tangent);}
}
}
