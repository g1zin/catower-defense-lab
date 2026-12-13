using UnityEngine;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
namespace Catower {
[DefaultExecutionOrder(500)]
public sealed class CatowerCameraRig : MonoBehaviour {
 [Header("Referencias")] public ArenaGame game;public Camera outputCamera;public Transform interestPoint;public CinemachineCamera virtualCamera;public CinemachineOrbitalFollow orbit;public CinemachineBrain brain;
 [Header("Referencia do video")] public float initialYaw=0,initialPitch=18,initialDistance=50,expandedDistance=84,fieldOfView=38;public Vector3 initialInterest=new Vector3(18,-2,0),expandedInterest=new Vector3(35,-2,0);
 [Header("Limites")] public float minimumPitch=14,maximumPitch=48,minimumDistance=32,maximumDistance=120,minimumCameraHeight=3;
 [Header("Controles")] public float horizontalSensitivity=.23f,verticalSensitivity=.16f,zoomSensitivity=4,dragThreshold=5;
 [Header("Suavizacao")] public float rotationSmoothTime=.09f,zoomSmoothTime=.12f,interestSmoothTime=.3f;
 [System.NonSerialized] public bool ManualStepping;
 public float Yaw=>yaw;public float Pitch=>pitch;public float Distance=>distance;public float TargetYaw=>targetYaw;public float TargetPitch=>targetPitch;public float TargetDistance=>targetDistance;
 public bool PointerCaptured=>rightDown;public bool JustFinishedGesture {get;private set;}public bool IsOrbiting=>rightDown&&!blockedOrigin&&dragged;
 float yaw,pitch,distance,targetYaw,targetPitch,targetDistance,yawVelocity,pitchVelocity,distanceVelocity,dragTravel;Vector3 interestVelocity;Vector2 previousPointer;bool customInterest;Vector3 focusInterest;bool initialized,rightDown,blockedOrigin,dragged;int sector,frameCounter;
 public void Initialize(ArenaGame owner){if(initialized)return;game=owner;outputCamera=owner.arenaCamera;Sanitize();if(!interestPoint){interestPoint=new GameObject("Ponto de interesse").transform;interestPoint.SetParent(transform,false);}if(!virtualCamera){var g=new GameObject("Camera orbital Cinemachine");g.transform.SetParent(transform,false);virtualCamera=g.AddComponent<CinemachineCamera>();}if(!orbit)orbit=virtualCamera.GetComponent<CinemachineOrbitalFollow>()??virtualCamera.gameObject.AddComponent<CinemachineOrbitalFollow>();if(!virtualCamera.GetComponent<CinemachineHardLookAt>())virtualCamera.gameObject.AddComponent<CinemachineHardLookAt>();if(!brain)brain=outputCamera.GetComponent<CinemachineBrain>()??outputCamera.gameObject.AddComponent<CinemachineBrain>();
  brain.UpdateMethod=CinemachineBrain.UpdateMethods.ManualUpdate;brain.IgnoreTimeScale=true;brain.DefaultBlend=new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut,0);virtualCamera.Follow=interestPoint;virtualCamera.LookAt=interestPoint;virtualCamera.Lens.ModeOverride=LensSettings.OverrideModes.Perspective;virtualCamera.Lens.NearClipPlane=.15f;virtualCamera.Lens.FarClipPlane=400;orbit.OrbitStyle=CinemachineOrbitalFollow.OrbitStyles.Sphere;orbit.TrackerSettings.BindingMode=BindingMode.WorldSpace;orbit.TrackerSettings.PositionDamping=Vector3.zero;orbit.TrackerSettings.RotationDamping=Vector3.zero;orbit.HorizontalAxis.Recentering.Enabled=false;orbit.VerticalAxis.Recentering.Enabled=false;orbit.RadialAxis.Recentering.Enabled=false;orbit.HorizontalAxis.Range=new Vector2(-180,180);orbit.HorizontalAxis.Wrap=true;orbit.RadialAxis.Value=1;outputCamera.orthographic=false;sector=game.Model.Sector;initialized=true;frameCounter=Time.frameCount;RestoreReference(true);
 }
 void Sanitize(){minimumPitch=Mathf.Clamp(minimumPitch,8,65);maximumPitch=Mathf.Clamp(maximumPitch,minimumPitch,70);minimumDistance=Mathf.Max(8,minimumDistance);maximumDistance=Mathf.Max(minimumDistance,maximumDistance);fieldOfView=Mathf.Clamp(fieldOfView,20,65);}
 public void SetView(float horizontal,float inclination,float cameraDistance,bool immediate=false){Sanitize();targetYaw=Mathf.Repeat(horizontal+180,360)-180;targetPitch=Mathf.Clamp(inclination,minimumPitch,maximumPitch);targetDistance=Mathf.Clamp(cameraDistance,minimumDistance,maximumDistance);if(immediate){sector=game.Model.Sector;yaw=targetYaw;pitch=targetPitch;distance=targetDistance;yawVelocity=pitchVelocity=distanceVelocity=0;interestVelocity=Vector3.zero;interestPoint.position=customInterest?focusInterest:game.Model.Sector==0?initialInterest:expandedInterest;Step(0,true);}}
 [ContextMenu("Restaurar enquadramento de referencia")]
 public void RestoreReference()=>RestoreReference(false);
 public void FocusAt(Vector3 position){customInterest=true;focusInterest=new Vector3(Mathf.Clamp(position.x,0,70),-1,Mathf.Clamp(position.z,-11,11));targetDistance=Mathf.Clamp(34,minimumDistance,maximumDistance);}
 public void RestoreReference(bool immediate){if(!initialized)return;customInterest=false;sector=game.Model.Sector;SetView(initialYaw,initialPitch,game.Model.Sector==0?initialDistance:expandedDistance,immediate);}
 // Returns true for a right-button tap on the world. A drag is owned by the camera.
 public bool ProcessPointer(Vector2 position,bool pressed,bool held,bool released,float wheel,bool overUI,bool inputAllowed){JustFinishedGesture=false;if(!inputAllowed){CancelInput();return false;}
  if(pressed){rightDown=true;blockedOrigin=overUI;dragged=false;dragTravel=0;previousPointer=position;}
  if(rightDown&&held){Vector2 delta=position-previousPointer;previousPointer=position;dragTravel+=delta.magnitude;if(dragTravel>=dragThreshold)dragged=true;if(!blockedOrigin&&!overUI&&dragged)SetView(targetYaw-delta.x*horizontalSensitivity,targetPitch+delta.y*verticalSensitivity,targetDistance);}
  if(!overUI&&!rightDown&&Mathf.Abs(wheel)>.001f)SetView(targetYaw,targetPitch,targetDistance-wheel*zoomSensitivity);
  if(released&&rightDown){bool tap=!blockedOrigin&&!dragged&&!overUI;rightDown=false;JustFinishedGesture=true;return tap;}return false;
 }
 public void CancelInput(){rightDown=false;dragged=false;blockedOrigin=false;JustFinishedGesture=false;}
 public void Step(float dt,bool immediate=false){if(!initialized||!outputCamera)return;Sanitize();if(game.Model.Sector!=sector){sector=game.Model.Sector;customInterest=false;targetDistance=Mathf.Clamp(targetDistance*(sector==0?initialDistance/expandedDistance:expandedDistance/initialDistance),minimumDistance,maximumDistance);}
  Vector3 wanted=customInterest?focusInterest:sector==0?initialInterest:expandedInterest;if(immediate)interestPoint.position=wanted;else interestPoint.position=Vector3.SmoothDamp(interestPoint.position,wanted,ref interestVelocity,Mathf.Max(.001f,interestSmoothTime),Mathf.Infinity,dt);
  if(!immediate){yaw=Mathf.SmoothDampAngle(yaw,targetYaw,ref yawVelocity,Mathf.Max(.001f,rotationSmoothTime),Mathf.Infinity,dt);pitch=Mathf.SmoothDamp(pitch,targetPitch,ref pitchVelocity,Mathf.Max(.001f,rotationSmoothTime),Mathf.Infinity,dt);distance=Mathf.SmoothDamp(distance,targetDistance,ref distanceVelocity,Mathf.Max(.001f,zoomSmoothTime),Mathf.Infinity,dt);}distance=Mathf.Clamp(distance,minimumDistance,maximumDistance);
  float floorPitch=Mathf.Asin(Mathf.Clamp((minimumCameraHeight-interestPoint.position.y)/distance,0,.98f))*Mathf.Rad2Deg;pitch=Mathf.Clamp(pitch,Mathf.Max(minimumPitch,floorPitch),maximumPitch);orbit.VerticalAxis.Range=new Vector2(minimumPitch,maximumPitch);orbit.HorizontalAxis.Value=yaw;orbit.VerticalAxis.Value=pitch;orbit.RadialAxis.Value=1;orbit.Radius=distance;virtualCamera.Lens.FieldOfView=fieldOfView;virtualCamera.PreviousStateIsValid=!immediate;brain.ManualUpdate(++frameCounter,immediate?-1:dt);
 }
 void LateUpdate(){if(initialized&&!ManualStepping)Step(Mathf.Min(Time.unscaledDeltaTime,.1f));}
 void OnApplicationFocus(bool focused){if(!focused)CancelInput();}
}
}
