using UnityEngine;
namespace Catower {
public sealed class UnitView : MonoBehaviour {
 [System.NonSerialized] public Fighter unit; public Animator animator;public Transform visual;int attack,damage,heal; bool died; Vector3 restScale;Renderer[] renderers;MaterialPropertyBlock flash;float flashUntil;
 public Bounds WorldBounds{get{var bounds=new Bounds(transform.position+Vector3.up*.7f,Vector3.one);if(renderers!=null&&renderers.Length>0){bounds=renderers[0].bounds;foreach(var r in renderers)if(r&&r.enabled)bounds.Encapsulate(r.bounds);}return bounds;}}
 public void Bind(Fighter f){unit=f;animator=GetComponentInChildren<Animator>();visual=transform.GetChild(0);restScale=visual.localScale;renderers=GetComponentsInChildren<Renderer>();flash=new MaterialPropertyBlock();if(animator){animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;}}
 public void Sync(bool paused,bool fury){
  transform.position=unit.position;if(unit.facing.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(unit.facing),.25f);
  if(animator){animator.speed=paused?0:1;animator.SetFloat("Speed",unit.moving?1:0);if(attack!=unit.attackSerial){attack=unit.attackSerial;animator.SetTrigger("Attack");}if(!unit.Alive&&!died){died=true;if(unit.ally)animator.SetTrigger("Die");}}
  if(!unit.Alive){float t=Mathf.Clamp01((unit.deathAge-.7f)/.65f);visual.localScale=restScale*(1-t);if(!unit.ally)visual.localRotation=Quaternion.Euler(0,0,unit.deathAge*90);}
  else if(heal!=unit.healSerial){heal=unit.healSerial;BattleFeedback.Pulse(unit.position,new Color(.4f,1,.7f),unit.radius*1.7f);}
  if(damage!=unit.damageSerial){damage=unit.damageSerial;flashUntil=ArenaGame.Active.Model.Clock+.12f;BattleFeedback.Pulse(unit.position,new Color(1,.72f,.4f),unit.radius*.7f);}
  foreach(var r in renderers){if(ArenaGame.Active.Model.Clock<flashUntil){flash.SetColor("_BaseColor",new Color(1.8f,1.4f,1.1f));r.SetPropertyBlock(flash);}else r.SetPropertyBlock(null);}
 }
}
public sealed class BattleFeedback : MonoBehaviour {
 LineRenderer line;float age,radius;Color color;bool slash;
 public static void Beam(Vector3 from,Vector3 to,Color color){var g=new GameObject("Feixe mágico");var f=g.AddComponent<BattleFeedback>();f.slash=true;f.line=g.AddComponent<LineRenderer>();f.line.useWorldSpace=true;f.line.positionCount=2;f.line.sharedMaterial=ArenaGame.Active.feedbackMaterial;f.line.SetPositions(new[]{from+Vector3.up*.6f,to+Vector3.up*.5f});f.line.startColor=f.line.endColor=color;f.line.startWidth=.08f;f.line.endWidth=.04f;}
 public static void Slash(Vector3 position,float size=1){var g=new GameObject("Rastro do golpe");g.transform.position=position;g.transform.localScale=Vector3.one*size;var f=g.AddComponent<BattleFeedback>();f.slash=true;f.line=g.AddComponent<LineRenderer>();f.line.useWorldSpace=false;f.line.positionCount=5;f.line.sharedMaterial=ArenaGame.Active.feedbackMaterial;f.line.startColor=new Color(1,.97f,.7f);f.line.endColor=new Color(1,.55f,.2f,0);f.line.startWidth=.14f;f.line.endWidth=.02f;var camera=ArenaGame.Active.arenaCamera;g.transform.rotation=camera.transform.rotation;for(int i=0;i<5;i++){float t=i/4f;f.line.SetPosition(i,new Vector3((t-.5f)*1.8f,Mathf.Sin(t*Mathf.PI)*.5f,0));}}
 public static void Pulse(Vector3 position,Color c,float size){var g=new GameObject("Impacto");g.transform.position=position+Vector3.up*.15f;var f=g.AddComponent<BattleFeedback>();f.color=c;f.radius=size;
 f.line=g.AddComponent<LineRenderer>();f.line.useWorldSpace=false;f.line.sharedMaterial=ArenaGame.Active.feedbackMaterial;f.line.loop=true;f.line.positionCount=24;f.line.startWidth=f.line.endWidth=.07f;f.line.material.color=c;
 }
 void Update(){if(ArenaGame.Active&&ArenaGame.Active.Model.Paused)return;age+=Time.deltaTime;if(slash){if(age>.16f)Destroy(gameObject);return;}if(age>.5f){Destroy(gameObject);return;}for(int i=0;i<24;i++){float a=i*Mathf.PI*2/24;line.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*(.25f+age*2));}line.startWidth=line.endWidth=.08f*(1-age*2);}
 void OnDestroy(){if(line&&!slash)Destroy(line.material);}
}
}
