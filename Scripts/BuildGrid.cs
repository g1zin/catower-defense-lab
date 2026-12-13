using System.Collections.Generic;
using UnityEngine;
namespace Catower {
public static class BuildGrid {
 public static float DistanceToRoute(Vector3 p,Vector3[] route){float best=float.MaxValue;p.y=0;for(int i=1;i<route.Length;i++){Vector3 a=route[i-1],v=route[i]-a;a.y=v.y=0;float t=v.sqrMagnitude<.001f?0:Mathf.Clamp01(Vector3.Dot(p-a,v)/v.sqrMagnitude);best=Mathf.Min(best,Vector3.Distance(p,a+v*t));}return best;}
 public static Vector3[] Generate(Vector3[] route,float cell,IEnumerable<Bounds> obstacles){var result=new List<Vector3>();float half=cell*.5f;
  for(float x=cell;x<=70-cell*.5f;x+=cell)for(float z=-11;z<=11;z+=cell){var p=new Vector3(x,.06f,z);if(DistanceToRoute(p,route)<2.48f+half*1.4143f)continue;bool blocked=false;
   foreach(var bounds in obstacles){if(p.x+half>bounds.min.x&&p.x-half<bounds.max.x&&p.z+half>bounds.min.z&&p.z-half<bounds.max.z){blocked=true;break;}}
   if(!blocked)result.Add(p);
  }return result.ToArray();
 }
}
}
