using System;using System.Collections.Generic;using UnityEngine;
namespace Catower {
public sealed class TreeOccluder : MonoBehaviour {
 [Serializable] public sealed class Part {public Renderer renderer;public Material[] transparentTemplates;[NonSerialized]public Material[] originals,faded;}
 public Part[] parts=new Part[0];public float Opacity {get;private set;}=1;public bool Obstructing {get;private set;}
 readonly Dictionary<Material,Material> copies=new Dictionary<Material,Material>();bool initialized,usingFade;
 public bool TryGetBounds(out Bounds bounds){bounds=default;bool any=false;foreach(var p in parts)if(p.renderer&&p.renderer.enabled&&p.renderer.gameObject.activeInHierarchy){if(!any){bounds=p.renderer.bounds;any=true;}else bounds.Encapsulate(p.renderer.bounds);}return any;}
 void Ensure(){if(initialized)return;foreach(var p in parts){if(!p.renderer)continue;p.originals=p.renderer.sharedMaterials;p.faded=new Material[p.originals.Length];for(int i=0;i<p.faded.Length;i++){var template=i<p.transparentTemplates.Length?p.transparentTemplates[i]:p.originals[i];if(!copies.TryGetValue(template,out var copy)){copy=new Material(template){name=template.name+" / "+name};copies.Add(template,copy);}p.faded[i]=copy;}}initialized=true;}
 public void Fade(bool obstructing,float minimumOpacity,float duration,float dt){Obstructing=obstructing;float wanted=obstructing?Mathf.Clamp(minimumOpacity,.05f,.8f):1;float next=Mathf.MoveTowards(Opacity,wanted,dt/Mathf.Max(.01f,duration));if(Mathf.Approximately(next,Opacity))return;Ensure();Opacity=next;
  if(Opacity<.999f){if(!usingFade){foreach(var p in parts)if(p.renderer)p.renderer.sharedMaterials=p.faded;usingFade=true;}foreach(var pair in copies){Color c=pair.Key.color;c.a*=Opacity;pair.Value.color=c;}}
  else RestoreMaterials();
 }
 void RestoreMaterials(){if(initialized&&usingFade)foreach(var p in parts)if(p.renderer)p.renderer.sharedMaterials=p.originals;usingFade=false;}
 public void RestoreImmediately(){Opacity=1;Obstructing=false;RestoreMaterials();}
 public bool RayEntry(Ray ray,out float entry){entry=float.MaxValue;bool hit=false;foreach(var p in parts)if(p.renderer&&p.renderer.enabled&&p.renderer.gameObject.activeInHierarchy&&p.renderer.bounds.IntersectRay(ray,out float distance)){entry=Mathf.Min(entry,distance);hit=true;}return hit;}
 void OnDisable(){RestoreImmediately();foreach(var m in copies.Values)if(m)Destroy(m);copies.Clear();initialized=false;}
}
}
