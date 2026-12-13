using System.Collections.Generic;using UnityEngine;
namespace Catower {
[DefaultExecutionOrder(1000)]
public sealed class TreeVisibility : MonoBehaviour {
 public ArenaGame game;public Camera viewCamera;public TreeOccluder[] trees=new TreeOccluder[0];
 [Header("Transparencia")] [Range(.05f,.8f)] public float obstructedOpacity=.22f;[Min(.01f)] public float fadeOutTime=.18f,fadeInTime=.28f;
 [Header("Cobertura visual")] [Min(0)] public float targetPadding=.18f;[Min(0)] public float depthTolerance=.05f;
 readonly List<Bounds> targets=new List<Bounds>();readonly List<Projected> projectedTargets=new List<Projected>();
 struct Projected {public Bounds bounds;public Rect rect;}
 public int FadedCount {get;private set;}public int ObstructingCount {get;private set;}public int ActiveTreeCount {get;private set;}public int TargetCount=>targets.Count;
 public static bool ProjectBounds(Camera camera,Bounds bounds,out Rect rect){float minX=float.MaxValue,minY=float.MaxValue,maxX=float.MinValue,maxY=float.MinValue;bool any=false;for(int i=0;i<8;i++){Vector3 p=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));p=camera.WorldToScreenPoint(p);if(p.z<=camera.nearClipPlane)continue;any=true;minX=Mathf.Min(minX,p.x);minY=Mathf.Min(minY,p.y);maxX=Mathf.Max(maxX,p.x);maxY=Mathf.Max(maxY,p.y);}rect=any?Rect.MinMaxRect(minX,minY,maxX,maxY):default;return any;}
 public bool Occludes(TreeOccluder tree,Bounds target){target.Expand(targetPadding*2);if(!tree.TryGetBounds(out var tb)||!ProjectBounds(viewCamera,tb,out var tr)||!ProjectBounds(viewCamera,target,out var ar))return false;return OverlapRays(tree,target,tr,ar);}
 bool OverlapRays(TreeOccluder tree,Bounds target,Rect treeRect,Rect targetRect){float x0=Mathf.Max(0,treeRect.xMin,targetRect.xMin),x1=Mathf.Min(Screen.width,treeRect.xMax,targetRect.xMax),y0=Mathf.Max(Screen.height*(1-730f/900),treeRect.yMin,targetRect.yMin),y1=Mathf.Min(Screen.height*(1-96f/900),treeRect.yMax,targetRect.yMax);if(x1<=x0||y1<=y0)return false;
  // Nine rays across the actual overlap rectangle cover partial branches and object edges.
  for(int y=0;y<3;y++)for(int x=0;x<3;x++){Vector2 pixel=new Vector2(Mathf.Lerp(x0,x1,(x+.5f)/3),Mathf.Lerp(y0,y1,(y+.5f)/3));var ray=viewCamera.ScreenPointToRay(pixel);if(target.IntersectRay(ray,out float targetDistance)&&tree.RayEntry(ray,out float treeDistance)&&treeDistance+depthTolerance<targetDistance)return true;}return false;
 }
 public void Evaluate(float dt){if(!game||!viewCamera)return;targets.Clear();game.CollectVisibilityTargets(targets);projectedTargets.Clear();foreach(var input in targets){var bounds=input;bounds.Expand(targetPadding*2);if(ProjectBounds(viewCamera,bounds,out var rect))projectedTargets.Add(new Projected{bounds=bounds,rect=rect});}FadedCount=ObstructingCount=ActiveTreeCount=0;
  foreach(var tree in trees){if(!tree)continue;bool obstructed=false;if(tree.TryGetBounds(out var bounds)){ActiveTreeCount++;if(ProjectBounds(viewCamera,bounds,out var treeRect))foreach(var target in projectedTargets){if(!treeRect.Overlaps(target.rect))continue;if(OverlapRays(tree,target.bounds,treeRect,target.rect)){obstructed=true;break;}}}tree.Fade(obstructed,obstructedOpacity,obstructed?fadeOutTime:fadeInTime,dt);if(obstructed)ObstructingCount++;if(tree.Opacity<.999f)FadedCount++;}
 }
 void LateUpdate(){Evaluate(Mathf.Min(Time.unscaledDeltaTime,.1f));}
 void OnDisable(){foreach(var tree in trees)if(tree)tree.RestoreImmediately();}
}
}
