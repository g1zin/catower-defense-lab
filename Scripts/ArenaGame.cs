using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Catower {
public sealed partial class ArenaGame : MonoBehaviour {
 public static ArenaGame Active {get;private set;}
 public BattleSettings settings;public Vector3[] route,slots,rallies;public GameObject catPrefab,slimePrefab,housePrefab,kingPrefab;
 public Material feedbackMaterial;public Texture2D furyArt,healArt,houseArt;public Camera arenaCamera;public Font hudFont;
 public Transform lockedSector;public CatowerCameraRig cameraRig;public TreeVisibility treeVisibility;public Renderer[] castleVisibilityRenderers;
 bool suppressLeftUntilRelease,uiLeftCapture,placementAreaActive;Vector3 placementCenter;
 public GameObject BuildingPreview=>ghost;public bool HasPlacementArea=>building&&placementAreaActive;public Bounds PlacementArea=>new Bounds(placementCenter+Vector3.up,new Vector3(settings.buildCellSize,2,settings.buildCellSize));
 public BattleModel Model {get;private set;} public readonly Dictionary<int,UnitView> views=new Dictionary<int,UnitView>();
 readonly Dictionary<int,GameObject> houseViews=new Dictionary<int,GameObject>(); readonly List<GameObject> pads=new List<GameObject>();
 GameObject ghost;AudioSource audioSource;Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
 bool building,dragging,help;int draggedCard=-1;bool cardDragging;Vector2 pointerUI;Vector3 cardCenter;bool cardValid;Mesh areaMesh;LineRenderer areaLine;Renderer areaFill;
 public int SelectedHouse {get;private set;}=-1;public int DraggedCard=>draggedCard;public GameObject CardAreaPreview {get;private set;}
 readonly Dictionary<int,Bounds> houseBounds=new Dictionary<int,Bounds>();
 readonly List<DamageLabel> damageLabels=new List<DamageLabel>();
 sealed class DamageLabel {public Vector3 position;public float born,amount;public bool ally;}
 static readonly Rect HouseCard=new Rect(805,758,305,57),FuryCard=new Rect(28,746,115,142),HealCard=new Rect(394,746,115,142);
 bool CanInteract=>!menuOpen&&!Model.Paused&&!help&&(Model.Phase==MatchPhase.Preparation||Model.Phase==MatchPhase.Wave);
 bool buildingAvailable{get{if(!CanInteract)return false;for(int i=0;i<slots.Length;i++)if(Model.CanBuild(i))return true;return false;}}
 int hover=-1;float messageUntil;string message="Arraste uma casinha para o grid. As ondas começam automaticamente.";GUIStyle normal,small,title,button,big,damageText;Texture2D white;
 [System.NonSerialized] public bool IgnoreHardwareInput; bool testing;public bool Testing {get=>testing;set{testing=value;if(value)menuOpen=false;}} public int hoveredSlot=>hover;public bool IsBuilding=>building;
 const float W=1600,H=900;Color ink=new Color(.23f,.17f,.28f),cream=new Color(.99f,.96f,.88f),purple=new Color(.45f,.29f,.55f),gold=new Color(.95f,.74f,.39f);
 void Awake(){Active=this;Model=new BattleModel(settings,route,slots,rallies);Model.Signal+=OnSignal;Model.Hit+=OnHit;Model.CardPlayed+=OnCardPlayed;Model.TowerImpact+=OnTowerImpact;if(cameraRig)cameraRig.Initialize(this);if(lockedSector)lockedSector.gameObject.SetActive(false);audioSource=gameObject.AddComponent<AudioSource>();audioSource.spatialBlend=0;audioSource.volume=.17f;CreateSounds();CreatePads();CreateCardArea();InitializeExperience();}
 void OnApplicationFocus(bool focused){if(!focused&&!IgnoreHardwareInput){CancelInteraction();if(cameraRig)cameraRig.CancelInput();}}
 void OnDestroy(){if(Active==this)Active=null;if(Model!=null){Model.Signal-=OnSignal;Model.Hit-=OnHit;Model.CardPlayed-=OnCardPlayed;Model.TowerImpact-=OnTowerImpact;}foreach(var c in sounds.Values)Destroy(c);if(white)Destroy(white);if(paperFlute)Destroy(paperFlute);if(areaMesh)Destroy(areaMesh);}
 void CreateSounds(){foreach(string key in new[]{"build","wave","kill","fury","heal","clear","victory","defeat","train","trained","tower_build","arrow_shot","bomb_shot","castle_hit","royal_build","crown_broken"}){
  int rate=22050;float duration=key=="victory"?.7f:.15f;float[] data=new float[(int)(rate*duration)];float freq=key=="heal"?660:key=="fury"?440:key=="kill"?280:520;
  for(int i=0;i<data.Length;i++){float t=(float)i/rate;data[i]=Mathf.Sin(t*freq*Mathf.PI*2*(1+t*.7f))*Mathf.Exp(-t*12)*.4f;}var clip=AudioClip.Create(key,data.Length,1,rate,false);clip.SetData(data,0);sounds[key]=clip;
 }}
 void OnSignal(string key){if(sounds.TryGetValue(key,out var clip)&&!Testing)audioSource.PlayOneShot(clip);switch(key){
  case "royal_build":Toast("O Rei ergueu uma defesa! "+Model.enemyTowers.Count+" / "+settings.royalTowerLimit+" torres. Gatos e torres podem destrui-la.");break;
  case "royal_destroy":Toast("Defesa de slime destruida! +"+settings.royalTowerReward+" moedas. O Rei precisa esperar para reconstruir.");break;
  case "tower_build":Toast("Torre pronta! Ataca automaticamente os slimes no alcance.");break;
  case "build":Toast("Casinha pronta! Selecione e clique em Treinar gatinho.");break;
  case "wave":Toast(Model.EndlessActive?"Rei Slime imortal / onda "+Model.KingWave+" / "+Model.WaveSize+" slimes. Crescimento de 25% por onda.":"Onda "+Model.Wave+"! As tropas continuam avançando.");break;
  case "clear":Toast("Onda vencida! +"+settings.waveReward+" moedas. Próxima em "+settings.interWaveDelay+"s.");break;
  case "expand":if(lockedSector)lockedSector.gameObject.SetActive(true);Toast(Model.EndlessActive?"Miniboss derrotado! Rei Slime imortal: sobreviva às ondas crescentes.":"Miniboss derrotado! Novo trecho liberado. Avance até o próximo!");break;
  case "fury":Toast("Fúria: +50% de dano nos gatos atingidos pela área por 6s.");foreach(var u in Model.units)if(Model.IsFurious(u))BattleFeedback.Pulse(u.position,new Color(1,.65f,.3f),.8f);break;
  case "heal":Toast("Cura aplicada aos gatos feridos dentro da área.");break;
  case "train":Toast("Pedido adicionado à fila. Cada gatinho leva "+settings.trainingTime+" segundos.");break;
 }OnExperienceSignal(key);}
 public float VisualScale(bool ally,bool boss=false)=>ally?settings.catVisualScale:boss?settings.bossVisualScale:settings.slimeVisualScale;
 float StructureHeight(Fighter u){foreach(var v in towerViews.Values)if(v.State.body==u)return v.WorldBounds.size.y;foreach(var v in enemyTowerViews.Values)if(v.State.body==u)return v.WorldBounds.size.y;return 1.6f;}
 public float VisualHeight(Fighter u)=>u.structure?StructureHeight(u):(u.king?2f:u.ally?2.8f:u.slimeKind==SlimeKind.Fast?1.2f:u.slimeKind==SlimeKind.Tank?2f:1.7f)*VisualScale(u.ally,u.boss);
 void OnHit(Fighter attacker,Fighter target,float amount){damageLabels.Add(new DamageLabel{position=target.position+arenaCamera.transform.right*((target.damageSerial%3-1)*target.radius*.7f)+Vector3.up*(VisualHeight(target)+.25f),born=Model.Clock,amount=amount,ally=target.ally});if(damageLabels.Count>100)damageLabels.RemoveAt(0);if(attacker!=null&&attacker.ally)BattleFeedback.Slash(target.position+Vector3.up*(VisualHeight(target)*.55f),settings.catVisualScale/1.15f);}
 void Toast(string text){message=text;messageUntil=Time.unscaledTime+5;}
 
 void CreatePads(){float half=settings.buildCellSize*.5f;for(int i=0;i<slots.Length;i++){var grid=new GameObject("Célula de construção "+(i+1));grid.transform.SetParent(transform,false);grid.transform.position=slots[i]+Vector3.up*.07f;var line=grid.AddComponent<LineRenderer>();line.positionCount=4;line.loop=true;line.useWorldSpace=false;line.startWidth=line.endWidth=.025f;line.sharedMaterial=feedbackMaterial;line.SetPositions(new[]{new Vector3(-half,0,-half),new Vector3(-half,0,half),new Vector3(half,0,half),new Vector3(half,0,-half)});pads.Add(grid);}}
 void CreateCardArea(){CardAreaPreview=new GameObject("Alcance da carta");CardAreaPreview.transform.SetParent(transform,false);areaLine=CardAreaPreview.AddComponent<LineRenderer>();areaLine.positionCount=64;areaLine.loop=true;areaLine.useWorldSpace=false;areaLine.startWidth=areaLine.endWidth=.09f;areaLine.sharedMaterial=feedbackMaterial;
  var fill=new GameObject("Área de efeito");fill.transform.SetParent(CardAreaPreview.transform,false);var filter=fill.AddComponent<MeshFilter>();areaFill=fill.AddComponent<MeshRenderer>();areaFill.sharedMaterial=feedbackMaterial;areaMesh=new Mesh();var vertices=new Vector3[65];var colors=new Color[65];var triangles=new int[64*3];colors[0]=Color.white;
  for(int i=0;i<64;i++){float angle=i*Mathf.PI*2/64;vertices[i+1]=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*settings.cardRadius;colors[i+1]=Color.white;areaLine.SetPosition(i,vertices[i+1]);triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=(i+1)%64+1;}areaMesh.vertices=vertices;areaMesh.colors=colors;areaMesh.triangles=triangles;filter.sharedMesh=areaMesh;CardAreaPreview.SetActive(false);
 }
 void OnCardPlayed(Vector3 center,float radius,bool fury){BattleFeedback.Pulse(center,fury?new Color(1,.72f,.3f):new Color(.3f,1,.65f),radius*.8f);}
 public bool PointerOverUI(Vector2 p)=>(ExperienceUI&&OverExperienceUI(p))||p.y<100||p.y>720||help||Model.Paused||Model.Phase==MatchPhase.Victory||Model.Phase==MatchPhase.Defeat;
 public void SetBuilding(bool value){if(value)selectedBuildKind=BuildingKind.House;building=value;if(value)CancelCard();if(!value){dragging=false;placementAreaActive=false;}hover=-1;if(!value&&ghost){Destroy(ghost);ghost=null;}}
 public void CancelInteraction(){pressedHud=null;SetBuilding(false);CancelCard();rallyPlacement=false;if(rallyGhost)rallyGhost.gameObject.SetActive(false);}
 void CancelCard(){draggedCard=-1;cardDragging=false;cardValid=false;if(CardAreaPreview)CardAreaPreview.SetActive(false);}
 public bool BeginCard(bool fury){if(!CanInteract||!Model.CardReady(fury))return false;SetBuilding(false);CancelCard();draggedCard=fury?0:1;return true;}
 void Update(){
  if(!Testing){if(!IgnoreHardwareInput){ExperienceKeys();if(!menuOpen){if(Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.Space)){Model.TogglePause();CancelInteraction();}if(Input.GetKeyDown(KeyCode.H)){help=!help;CancelInteraction();}
   if(Input.GetKeyDown(KeyCode.Escape)){if(catalogOpen||upgradeOpen){catalogOpen=upgradeOpen=false;CancelInteraction();}else if(building||draggedCard>=0||rallyPlacement)CancelInteraction();else if(help)help=false;else Model.TogglePause();}
   if(CanInteract){if(Input.GetKeyDown(KeyCode.B)){if(building)SetBuilding(false);else if(buildingAvailable)SetBuilding(true);}if(Input.GetKeyDown(KeyCode.Alpha1))BeginCard(true);if(Input.GetKeyDown(KeyCode.Alpha2))BeginCard(false);if(Input.GetKeyDown(KeyCode.Alpha3))BeginBuilding(BuildingKind.ArrowTower);if(Input.GetKeyDown(KeyCode.Alpha4))BeginBuilding(BuildingKind.BombTower);}}
   CameraPointer(Input.mousePosition,Input.GetMouseButtonDown(1),Input.GetMouseButton(1),Input.GetMouseButtonUp(1),Input.mouseScrollDelta.y,Input.GetKeyDown(KeyCode.Home));
   bool hud=ExperienceUI&&HudPointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));if(!hud){if(cameraRig&&(cameraRig.PointerCaptured||cameraRig.JustFinishedGesture)){suppressLeftUntilRelease=true;PlacementPointer(Input.mousePosition,false,false);}else if(suppressLeftUntilRelease){PlacementPointer(Input.mousePosition,false,false);if(!Input.GetMouseButton(0))suppressLeftUntilRelease=false;}else PlacementPointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));}
  }
  if(!menuOpen&&(!ExperienceUI||!help)){float remaining=Mathf.Min(Time.deltaTime,frameSimulationBudget);while(remaining>0){float dt=Mathf.Min(remaining,.025f);Model.Tick(dt);remaining-=dt;}}
  }
  damageLabels.RemoveAll(d=>Model.Clock-d.born>.85f);SyncViews();
 }
 public void CameraPointer(Vector2 position,bool pressed,bool held,bool released,float wheel,bool home=false){if(!cameraRig)return;bool overUI=PointerOverUI(MouseUI(position));if(cameraRig.ProcessPointer(position,pressed,held,released,wheel,overUI,CanInteract))CancelInteraction();if(home&&CanInteract&&!overUI)cameraRig.RestoreReference();}
 public void CollectVisibilityTargets(List<Bounds> targets){foreach(var pair in views)if(pair.Value&&pair.Value.unit.Alive)targets.Add(pair.Value.WorldBounds);foreach(var bounds in houseBounds.Values)targets.Add(bounds);foreach(var bounds in towerBounds.Values)targets.Add(bounds);if(castleVisibilityRenderers!=null&&castleVisibilityRenderers.Length>0){var bounds=castleVisibilityRenderers[0].bounds;foreach(var r in castleVisibilityRenderers)if(r&&r.enabled)bounds.Encapsulate(r.bounds);targets.Add(bounds);}if(ghost&&ghost.activeInHierarchy){var rs=ghost.GetComponentsInChildren<Renderer>();if(rs.Length>0){var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);targets.Add(bounds);}}if(HasPlacementArea)targets.Add(PlacementArea);}
 public Vector2 MouseUI()=>MouseUI(Input.mousePosition);
 Vector2 MouseUI(Vector2 p)=>new Vector2(p.x/Screen.width*W,(Screen.height-p.y)/Screen.height*H);
 public int SnapSlot(Vector3 point){int slot=-1;float best=settings.buildCellSize*.8f;for(int i=0;i<slots.Length;i++){if(!Model.CanBuild(i,selectedBuildKind))continue;float d=Vector3.Distance(point,slots[i]);if(d<best){best=d;slot=i;}}return slot;}
 public bool ReleaseBuilding(Vector3 point,bool overUI){int slot=overUI?-1:SnapSlot(point);var kind=selectedBuildKind;bool built=slot>=0&&Model.Build(slot,kind);SetBuilding(false);if(built){SelectedHouse=kind==BuildingKind.House?slot:-1;SelectedTower=kind==BuildingKind.House?-1:slot;}else if(ExperienceUI){int cell=-1;float best=float.MaxValue;for(int i=0;i<slots.Length;i++){float d=(slots[i]-point).sqrMagnitude;if(d<best){best=d;cell=i;}}Toast(overUI?"Solte a construcao no campo, fora da interface.":Model.BuildFailure(best<settings.buildCellSize*settings.buildCellSize?cell:-1,kind));}else Toast("Solte numa celula livre. Nenhuma moeda foi cobrada.");return built;}
 public void PlacementPointer(Vector2 screenPoint,bool pressed,bool released){pointerUI=MouseUI(screenPoint);if(ExperienceUI&&rallyPlacement){RallyPointer(screenPoint,pressed,released);return;}if(cameraRig&&(cameraRig.PointerCaptured||cameraRig.JustFinishedGesture)){pressed=released=false;}if(pressed)uiLeftCapture=PointerOverUI(pointerUI)&&!(FuryCard.Contains(pointerUI)&&Model.CardReady(true)&&CanInteract)&&!(HealCard.Contains(pointerUI)&&Model.CardReady(false)&&CanInteract)&&!(HouseCard.Contains(pointerUI)&&buildingAvailable)&&!TowerButtonAt(pointerUI);if(catalogOpen)return;if(uiLeftCapture){if(released)uiLeftCapture=false;return;}if(!CanInteract){CancelInteraction();return;}bool ownedGesture=building||draggedCard>=0;
  if(pressed){if(FuryCard.Contains(pointerUI)){if(BeginCard(true))cardDragging=true;}else if(HealCard.Contains(pointerUI)){if(BeginCard(false))cardDragging=true;}else if(TowerButtonAt(pointerUI)){BeginBuilding(ArrowTowerCard.Contains(pointerUI)?BuildingKind.ArrowTower:BuildingKind.BombTower);dragging=true;}else if(HouseCard.Contains(pointerUI)&&buildingAvailable){SetBuilding(true);dragging=true;}else if(!PointerOverUI(pointerUI)){if(building)dragging=true;if(draggedCard>=0)cardDragging=true;}}
  var ray=arenaCamera.ScreenPointToRay(screenPoint);bool onGround=new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float enter)&&!PointerOverUI(pointerUI);Vector3 point=ray.GetPoint(enter);placementAreaActive=building&&onGround&&Model.IsOnField(point);placementCenter=point;
  if(draggedCard>=0){bool fury=draggedCard==0;cardCenter=point;cardValid=onGround&&Model.IsOnField(point)&&Model.AffectedCount(point,fury)>0;CardAreaPreview.SetActive(onGround);CardAreaPreview.transform.position=point+Vector3.up*.12f;Color color=cardValid?(fury?new Color(1,.74f,.22f):new Color(.25f,1,.6f)):new Color(1,.3f,.3f);areaLine.startColor=areaLine.endColor=color;var block=new MaterialPropertyBlock();color.a=.13f;block.SetColor("_BaseColor",color);areaFill.SetPropertyBlock(block);
   if(released){bool cast=cardDragging&&cardValid&&(fury?Model.CastFury(point):Model.CastHeal(point));if(!cast)Toast("Carta cancelada: solte sobre gatos "+(fury?"vivos":"feridos")+" no campo. A recarga foi preservada.");CancelCard();}return;
  }
  hover=-1;if(building){if(onGround){hover=SnapSlot(point);if(hover>=0)placementCenter=slots[hover];if(!ghost){ghost=Instantiate(BuildPrefab(selectedBuildKind));ghost.name="Prévia da construção";foreach(var c in ghost.GetComponentsInChildren<Collider>())c.enabled=false;ghost.transform.position=point;}ghost.SetActive(true);Vector3 target=hover>=0?slots[hover]:point;ghost.transform.position=Vector3.Lerp(ghost.transform.position,target+Vector3.up*.12f,1-Mathf.Exp(-Time.unscaledDeltaTime*24));var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",hover>=0?new Color(.5f,1,.7f):new Color(1,.4f,.35f));foreach(var r in ghost.GetComponentsInChildren<Renderer>())r.SetPropertyBlock(block);}else if(ghost)ghost.SetActive(false);
   if(dragging&&released)ReleaseBuilding(point,!onGround);return;
  }
  if(released&&onGround&&!ownedGesture){SelectHouseAt(screenPoint);upgradeOpen=Model.Tower(SelectedTower)!=null;}
 }
 public void SelectHouseAt(Vector2 screenPoint){SelectedHouse=SelectedTower=-1;float nearest=float.MaxValue;var ray=arenaCamera.ScreenPointToRay(screenPoint);foreach(var pair in houseBounds){var bounds=pair.Value;bounds.Expand(.12f);if(bounds.IntersectRay(ray,out float distance)){Vector2 center=arenaCamera.WorldToScreenPoint(bounds.center);float score=(center-screenPoint).sqrMagnitude;if(score<nearest){nearest=score;SelectedHouse=pair.Key;SelectedTower=-1;}}}foreach(var pair in towerBounds){var bounds=pair.Value;bounds.Expand(.08f);if(bounds.IntersectRay(ray,out float distance)){Vector2 center=arenaCamera.WorldToScreenPoint(bounds.center);float score=(center-screenPoint).sqrMagnitude;if(score<nearest){nearest=score;SelectedHouse=-1;SelectedTower=pair.Key;}}}}
 public bool TrainSelected()=>Model.QueueTroop(SelectedHouse);
 public void SyncViews(){
  foreach(var h in Model.houses)if(!houseViews.ContainsKey(h.slot)){var g=Instantiate(housePrefab,slots[h.slot],housePrefab.transform.rotation);g.name="Casinha "+(h.slot+1);houseViews[h.slot]=g;pads[h.slot].SetActive(false);var rs=g.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);houseBounds[h.slot]=bounds;BattleFeedback.Pulse(slots[h.slot],new Color(.9f,.7f,.4f),.9f);}
  SyncTowerViews();SyncRallyFlags();
  foreach(var u in Model.units){if(u.structure)continue;if(!views.TryGetValue(u.id,out var v)){var g=Instantiate(u.king&&kingPrefab?kingPrefab:u.ally?catPrefab:u.slimeKind==SlimeKind.Fast&&fastSlimePrefab?fastSlimePrefab:u.slimeKind==SlimeKind.Tank&&tankSlimePrefab?tankSlimePrefab:slimePrefab,u.position,Quaternion.identity);g.transform.localScale*=VisualScale(u.ally,u.boss);v=g.GetComponent<UnitView>();v.Bind(u);views[u.id]=v;}v.Sync(Model.Paused||(ExperienceUI&&(menuOpen||help)),Model.IsFurious(u));}
  var removed=new List<int>();foreach(var pair in views)if(!Model.units.Exists(u=>u.id==pair.Key)){Destroy(pair.Value.gameObject);removed.Add(pair.Key);}foreach(int id in removed)views.Remove(id);
  for(int i=0;i<pads.Count;i++){bool occupied=Model.IsOccupied(i);pads[i].SetActive(Model.IsSlotUnlocked(i)&&(!occupied||SelectedHouse==i||SelectedTower==i));var line=pads[i].GetComponent<LineRenderer>();line.startColor=line.endColor=(i==SelectedHouse||i==SelectedTower)?new Color(1,.78f,.2f,.85f):i==hover?new Color(.4f,1,.65f,.8f):new Color(1,.96f,.8f,.16f);}
  if(Model.Phase==MatchPhase.Victory||Model.Phase==MatchPhase.Defeat)CancelInteraction();
 }
 public void Restart(){if(Model.HasTactics)restartMode=Model.Mode;Time.timeScale=1;SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);}
 void Styles(){if(normal!=null)return;white=new Texture2D(1,1);white.SetPixel(0,0,Color.white);white.Apply();normal=new GUIStyle(GUI.skin.label){font=hudFont,fontSize=21,wordWrap=true};normal.normal.textColor=ink;
  damageText=new GUIStyle(normal){fontSize=30,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};damageText.normal.textColor=Color.white;small=new GUIStyle(normal){fontSize=17};title=new GUIStyle(normal){fontSize=28,fontStyle=FontStyle.Bold,wordWrap=false};big=new GUIStyle(title){fontSize=46,alignment=TextAnchor.MiddleCenter};button=new GUIStyle(normal){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
 }
 void Box(Rect r,Color c){Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,white);GUI.color=old;}
 void Label(Rect r,string s,GUIStyle style=null){GUI.Label(r,s,style??normal);}
 bool Button(Rect r,string text,bool enabled=true,Color? color=null){bool was=GUI.enabled;GUI.enabled=enabled;Box(new Rect(r.x,r.y+4,r.width,r.height),new Color(.2f,.12f,.24f,.18f));Box(r,enabled?(color??gold):new Color(.80f,.77f,.75f));bool clicked=GUI.Button(r,text,button);GUI.enabled=was;return clicked;}
 string Seconds(float ready)=>Mathf.Max(0,Mathf.CeilToInt(ready-Model.Clock))+"s";
 void DrawUnitLabels(){
  // World labels are drawn before HUD and all UI hit regions are excluded from placement.
  foreach(var u in Model.units)if(u.Alive){Vector3 p=arenaCamera.WorldToScreenPoint(u.position+Vector3.up*(VisualHeight(u)+.2f));if(p.z<=0)continue;float x=p.x/Screen.width*W,y=(Screen.height-p.y)/Screen.height*H;if(y<105||y>712)continue;float width=u.boss?44:u.ally?28:24;Box(new Rect(x-width*.5f,y,width,5),new Color(.22f,.13f,.24f,.7f));Box(new Rect(x-width*.5f+1,y+1,(width-2)*u.health.Current/u.health.Maximum,3),u.ally?new Color(.5f,.85f,.66f):new Color(.96f,.57f,.61f));if(Model.IsFurious(u))Label(new Rect(x-16,y-22,55,24),"+50%",small);}
  foreach(var d in damageLabels){float age=Model.Clock-d.born;Vector3 p=arenaCamera.WorldToScreenPoint(d.position+Vector3.up*age*1.8f);if(p.z<=0)continue;float x=p.x/Screen.width*W,y=(Screen.height-p.y)/Screen.height*H;if(y<100||y>710)continue;Color old=GUI.color;GUI.color=new Color(0,0,0,Mathf.Clamp01((.85f-age)*4));GUI.Label(new Rect(x-38+2,y+2,90,36),Mathf.CeilToInt(d.amount).ToString(),damageText);GUI.color=new Color(d.ally?1:1,d.ally?.55f:.9f,d.ally?.55f:.55f,Mathf.Clamp01((.85f-age)*4));GUI.Label(new Rect(x-38,y,90,36),Mathf.CeilToInt(d.amount).ToString(),damageText);GUI.color=old;}
  if(Model.Boss!=null&&Model.Boss.Alive){Vector3 p=arenaCamera.WorldToScreenPoint(Model.Boss.position+Vector3.up*(VisualHeight(Model.Boss)+2));float x=p.x/Screen.width*W,y=(Screen.height-p.y)/Screen.height*H;Label(new Rect(x-70,y-10,190,30),Model.Boss.king?KingLabel:"MINIBOSS "+(Model.Sector+1),small);}
 }
 void OnGUI(){if(Model==null)return;Styles();GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/W,Screen.height/H,1));
  if(ExperienceUI){if(Event.current.type==EventType.Repaint)DrawExperienceGUI();return;}DrawUnitLabels();
  Box(new Rect(0,0,W,96),cream);Box(new Rect(0,94,W,3),gold);Label(new Rect(30,16,235,44),"CATOWER",title);Label(new Rect(31,55,240,26),"A guarda do castelinho",small);
  Label(new Rect(286,17,265,28),"CASTELO  "+Mathf.CeilToInt(Model.Castle.Current)+" / "+settings.castleHealth,small);Box(new Rect(286,52,235,12),new Color(.8f,.75f,.71f));Box(new Rect(286,52,235*Model.Castle.Current/Model.Castle.Maximum,12),new Color(.5f,.69f,.53f));
  Label(new Rect(560,19,215,50),Model.Coins+"  moedas",title);Label(new Rect(780,12,410,46),Model.EndlessActive?(Model.KingWave>0?"REI / ONDA "+Model.KingWave:"REI / PREPARO"):"ONDA "+Model.Wave,title);Label(new Rect(781,55,410,27),Model.Phase==MatchPhase.Victory?"Setores concluídos":Model.Phase==MatchPhase.Defeat?"Castelo destruído":Model.Phase==MatchPhase.Wave?Model.Spawned+" / "+Model.WaveSize+" enviados · "+Model.LivingWaveEnemies+" vivos":"Próxima em "+Mathf.CeilToInt(Model.NextWaveIn)+"s",small);
  if(Button(new Rect(1225,23,145,45),Model.Paused?"Continuar":"Pausa  [P]",Model.Phase==MatchPhase.Preparation||Model.Phase==MatchPhase.Wave)){Model.TogglePause();CancelInteraction();}if(Button(new Rect(1390,23,175,45),"Como jogar [H]")){help=!help;CancelInteraction();}
  if(messageUntil>Time.unscaledTime||Model.Wave==0){Box(new Rect(340,110,920,42),new Color(1,.97f,.88f,.94f));Label(new Rect(355,117,900,30),message,small);}
  Box(new Rect(0,730,W,170),cream);Box(new Rect(0,730,W,3),gold);
  DrawCard(new Rect(28,746,115,142),furyArt,true);Label(new Rect(155,754,220,30),"Fúria do Novelo",normal);Label(new Rect(155,786,210,49),"+50% de dano / 6s\nSomente dentro da área",small);Label(new Rect(155,850,205,28),Model.FuryActive?"ATIVA  "+Seconds(Model.FuryUntil):Model.Clock<Model.FuryReady?"Recarga: "+Seconds(Model.FuryReady):"Arraste para usar [1]",small);
  DrawCard(new Rect(394,746,115,142),healArt,false);Label(new Rect(521,754,240,30),"Ronrom Revigorante",normal);Label(new Rect(521,786,230,48),"+25 de vida na área\nArraste até os gatos",small);Label(new Rect(521,850,215,28),Model.Clock<Model.HealReady?"Recarga: "+Seconds(Model.HealReady):"Arraste para usar [2]",small);
  Box(HouseCard,buildingAvailable?gold:new Color(.8f,.77f,.75f));if(houseArt)GUI.DrawTexture(new Rect(811,761,51,51),houseArt,ScaleMode.ScaleToFit);Label(new Rect(863,771,240,38),building?"Solte no grid":"Arraste · "+settings.houseCost+" moedas",button);
  Label(new Rect(809,818,310,24),Model.houses.Count+" / "+settings.maxHouses+" casas | "+Model.towers.Count+" torres",small);DrawTowerButtons();
  DrawTrainingPanel();
  if(draggedCard>=0&&Event.current.type==EventType.Repaint){var art=draggedCard==0?furyArt:healArt;Color old=GUI.color;GUI.color=new Color(1,1,1,.85f);if(art)GUI.DrawTexture(new Rect(pointerUI.x+24,pointerUI.y-100,70,90),art,ScaleMode.ScaleToFit);GUI.color=old;if(CardAreaPreview.activeSelf)Label(new Rect(pointerUI.x+24,pointerUI.y-10,300,55),Model.AffectedCount(cardCenter,draggedCard==0)+" gatos na área / raio "+settings.cardRadius+"m",small);}
  if(Model.Paused||help||Model.Phase==MatchPhase.Victory||Model.Phase==MatchPhase.Defeat)DrawOverlay();
 }
 void DrawCard(Rect r,Texture2D art,bool fury){bool ready=Model.CardReady(fury)&&!help;Color old=GUI.color;GUI.color=ready?Color.white:new Color(.55f,.55f,.55f);if(art)GUI.DrawTexture(r,art,ScaleMode.ScaleToFit);GUI.color=old;}
 void DrawTrainingPanel(){if(DrawTowerInfo())return;var h=Model.House(SelectedHouse);if(h==null){Box(new Rect(1170,748,400,140),new Color(.86f,.9f,.79f));Label(new Rect(1184,759,375,95),"Clique numa casinha no mapa.\nDepois, clique em Treinar gatinho.\nCada pedido leva "+settings.trainingTime+" segundos.",small);return;}
  int living=Model.units.FindAll(u=>u.ally&&u.Alive&&u.house==SelectedHouse).Count;Label(new Rect(1175,745,400,30),"CASINHA "+(SelectedHouse+1)+" / fila "+h.queued+" / vivos "+living+" de "+settings.troopsPerHouse,small);
  if(Button(new Rect(1175,780,390,44),"Treinar gatinho / "+settings.trainingTime+"s",CanInteract&&Model.CanTrain(SelectedHouse),new Color(.65f,.8f,.63f)))TrainSelected();
  Box(new Rect(1175,836,390,10),new Color(.76f,.74f,.68f));Box(new Rect(1175,836,390*Model.TrainingProgress(SelectedHouse),10),gold);Label(new Rect(1175,852,390,30),h.queued>0&&h.timer<=0?"Aguardando espaço na saída...":h.queued>0?"Criando... "+Mathf.CeilToInt(h.timer)+"s / próximos: "+(h.queued-1):living>=settings.troopsPerHouse?"Limite de tropas desta casa atingido.":"Sem pedidos. Clique para treinar.",small);
 }
 void DrawOverlay(){Box(new Rect(0,96,W,634),new Color(.16f,.12f,.22f,.72f));Rect panel=new Rect(420,235,760,380);Box(new Rect(panel.x+8,panel.y+8,panel.width,panel.height),new Color(.12f,.07f,.15f,.25f));Box(panel,cream);
  bool ended=Model.Phase==MatchPhase.Victory||Model.Phase==MatchPhase.Defeat;
  string headline=help?"Como jogar":Model.Phase==MatchPhase.Victory?"Castelinho protegido!":Model.Phase==MatchPhase.Defeat?"O castelo caiu.":"Uma pausa para um ronrom";
  Label(new Rect(445,260,710,70),headline,big);
  string body=help?"Arraste casas ou torres ao grid. Torres atacam sozinhas [3 / 4]; clique numa casa para treinar gatos. Arraste cartas até os alvos.\n\nCâmera: direito + arrastar gira e inclina; roda aproxima; Home restaura. Clique direito ou Esc cancela a ação.\n\nOndas automáticas. Derrote o miniboss para expandir. O Rei Slime é imortal; suas ondas crescem 25% a cada rodada.":ended?(Model.Phase==MatchPhase.Victory?"Os dois minibosses foram derrotados! ":"Construa e encomende seus gatos nas casinhas. ")+"\n"+Model.Kills+" slimes derrotados / "+Model.Coins+" moedas":"A batalha e o treino estão pausados.\n\nAs filas e suas gatinhas esperam você voltar.";
  Label(new Rect(465,345,670,180),body,normal);
  if(ended){if(Button(new Rect(620,538,360,52),"Jogar novamente"))Restart();}else if(Button(new Rect(620,538,360,52),help?"Entendi, vamos jogar!":"Continuar partida")){help=false;if(Model.Paused)Model.TogglePause();}
 }
}
}
