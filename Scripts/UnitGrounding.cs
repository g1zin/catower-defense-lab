using System;using UnityEngine;
namespace Catower {
// Authored sole/ankle and base samples follow skinning; full meshes stay on the GPU.
[DefaultExecutionOrder(200)]
public sealed class UnitGrounding : MonoBehaviour {
 [Serializable]public struct Contact {public int bone0,bone1,bone2,bone3;public Vector3 point0,point1,point2,point3;public Vector4 weights;}
 public Transform visual;public Transform[] bones=Array.Empty<Transform>();public Contact[] contacts=Array.Empty<Contact>();Matrix4x4[] matrices;UnitView view;
 void Awake(){view=GetComponent<UnitView>();}
 static float Height(ref Matrix4x4 m,Vector3 p)=>m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13;
 public float ContactHeight(){if(contacts.Length==0)return transform.position.y;if(matrices==null||matrices.Length!=bones.Length)matrices=new Matrix4x4[bones.Length];for(int i=0;i<bones.Length;i++)matrices[i]=bones[i].localToWorldMatrix;float bottom=float.MaxValue;foreach(var c in contacts){float y=Height(ref matrices[c.bone0],c.point0)*c.weights.x;if(c.weights.y>0)y+=Height(ref matrices[c.bone1],c.point1)*c.weights.y;if(c.weights.z>0)y+=Height(ref matrices[c.bone2],c.point2)*c.weights.z;if(c.weights.w>0)y+=Height(ref matrices[c.bone3],c.point3)*c.weights.w;bottom=Mathf.Min(bottom,y);}return bottom;}
 public void GroundNow(){if(!view)view=GetComponent<UnitView>();if(!view||view.unit==null||!view.unit.Alive||!visual||contacts.Length==0)return;var game=ArenaGame.Active;if(!game)return;bool overRoad=view.unit.onRoad||(view.unit.returnToRoad&&game.Model.Crowd.Project(view.unit.position,view.unit.waypoint).sqrDistance<=game.settings.roadWidth*game.settings.roadWidth*.25f);float floor=overRoad?game.settings.groundSurfaceY:0;visual.position+=Vector3.up*(floor-ContactHeight());}
 void LateUpdate(){GroundNow();}
}
}
