using System;
using System.Collections.Generic;
using UnityEngine;
namespace Catower {
public enum MatchPhase { Preparation,Wave,Victory,Defeat }
public sealed class Health {
 public float Maximum {get;} public float Current {get;private set;} public bool Invulnerable {get;set;} public bool Alive=>Current>0;
 public Health(float maximum){Maximum=maximum;Current=maximum;}
 public void Damage(float amount){if(Alive&&!Invulnerable)Current=Mathf.Max(0,Current-Mathf.Max(0,amount));}
 public float Heal(float amount){if(!Alive)return 0;float before=Current;Current=Mathf.Min(Maximum,Current+Mathf.Max(0,amount));return Current-before;}
}
public sealed class Fighter {
 public float slow,slowUntil,burnDps,burnUntil,poisonDps,poisonUntil,vulnerability,vulnerableUntil,shield,shieldUntil,haste,guard;public SlimeKind slimeKind;public int id,house=-1,waypoint,attackSerial,damageSerial,healSerial; public bool ally,boss,king,onRoad,structure,returnToRoad;public float blockedTime;public int lane;public float radius,roadDistance; public Vector3 position,rally,facing=Vector3.forward; public Health health;
 public Fighter target,pendingTarget; public bool pendingCastle;public float cooldown,windup,deathAge,furyUntil; public bool moving;public float damage,interval,speed;
 public bool Alive=>health.Alive;
}
public sealed class HouseState { public int slot,queued; public float timer;public HouseOrder order;public Vector3 rally; }
public sealed partial class BattleModel {
 public readonly BattleSettings rules;public readonly Vector3[] route,slots,rallies;public readonly List<Fighter> units=new List<Fighter>();public readonly List<HouseState> houses=new List<HouseState>();
 public Health Castle {get;private set;} public int Coins {get;private set;}public int Wave {get;private set;} public int Spawned {get;private set;}public int Kills {get;private set;}public int AttackCount {get;private set;}
 public float Clock {get;private set;}public float FuryUntil {get;private set;}public float FuryReady {get;private set;}public float HealReady {get;private set;} public bool Paused {get;private set;}
 public int Sector {get;private set;} public int BossesDefeated {get;private set;} public int ActiveStart {get;private set;} public Fighter Boss {get;private set;}
 public RoadCrowd Crowd {get;private set;}
 public float NextWaveIn {get;private set;}int currentWaveSize;
 public bool EndlessActive {get;private set;} public int KingWave {get;private set;}public float KingStartedAt {get;private set;}
 public int WaveSize=>currentWaveSize>0?currentWaveSize:ClassicWaveSize(Mathf.Max(1,Wave));
 public float CurrentSpawnInterval=>EndlessActive&&KingWave>0?Mathf.Max(.15f,rules.spawnInterval/Mathf.Pow(Mathf.Max(1.01f,rules.kingWaveGrowth),KingWave-1)):rules.spawnInterval;
 int ClassicWaveSize(int wave)=>(rules.waveSizes[(wave-1)%rules.waveSizes.Length]+((wave-1)/rules.waveSizes.Length)*2)*rules.slimeCountMultiplier;
 public int KingWaveSize(int wave){double size=Math.Max(3,rules.kingWaveBase)*Math.Pow(Math.Max(1.01,rules.kingWaveGrowth),Math.Max(0,wave-1));return size>=2147483643?2147483643:Math.Max(3,(int)Math.Ceiling(size/3)*3);}
 readonly Dictionary<Fighter,int> targetLoads=new Dictionary<Fighter,int>();
 public MatchPhase Phase {get;private set;}=MatchPhase.Preparation;public float spawnTimer;int nextId;bool bossPending;
 public bool FuryActive=>units.Exists(IsFurious);
 public bool IsFurious(Fighter u)=>u.ally&&u.Alive&&Clock<u.furyUntil;
 public bool IsSlotUnlocked(int slot)=>slot>=0&&slot<slots.Length&&slots[slot].x+rules.buildCellSize*.5f<=route[ActiveStart].x;
 public HouseState House(int slot)=>houses.Find(h=>h.slot==slot);
 public bool IsOnField(Vector3 p)=>!float.IsNaN(p.x)&&!float.IsNaN(p.z)&&p.x>=0&&p.x<=route[ActiveStart].x+2&&Mathf.Abs(p.z)<=13;
 public int LivingEnemies=>units.FindAll(x=>!x.ally&&x.Alive).Count;
 public int LivingWaveEnemies=>units.FindAll(x=>!x.ally&&!x.boss&&!x.structure&&x.Alive).Count;
 public int LivingAllies=>units.FindAll(x=>x.ally&&!x.structure&&x.Alive).Count;
 public event Action<string> Signal;
 public event Action<Fighter,Fighter,float> Hit;
 public BattleModel(BattleSettings settings,Vector3[] path,Vector3[] buildSlots,Vector3[] defense){rules=settings;route=path;slots=buildSlots;rallies=defense;Crowd=new RoadCrowd(path,settings,units);Reset();}
 int Nearest(Vector3 position){int result=0;float best=float.MaxValue;for(int i=0;i<route.Length;i++){float d=(route[i]-position).sqrMagnitude;if(d<best){best=d;result=i;}}return result;}
 int SectorStart(int sector)=>sector>=rules.sectors-1?0:Nearest(new Vector3(rules.firstSectorEndX,.06f,7));
 public void Reset(){units.Clear();houses.Clear();ResetTowers();EndlessActive=false;KingWave=currentWaveSize=0;KingStartedAt=0;targetLoads.Clear();Castle=new Health(rules.castleHealth);Coins=StartingCoins;Wave=Spawned=Kills=AttackCount=nextId=Sector=BossesDefeated=0;Clock=FuryUntil=FuryReady=HealReady=spawnTimer=0;NextWaveIn=rules.initialDelay;Paused=false;Phase=MatchPhase.Preparation;ActiveStart=SectorStart(0);Crowd.StartIndex=ActiveStart;Crowd.AllyStartReserve=0;Boss=null;bossPending=true;ResetPlaybook();}
 public bool CanBuild(int slot)=>!Paused&&(Phase==MatchPhase.Preparation||Phase==MatchPhase.Wave)&&IsSlotUnlocked(slot)&&houses.Count<rules.maxHouses&&Coins>=rules.houseCost&&!IsOccupied(slot)&&!IsCoreReserved(slot);
 public bool Build(int slot){if(!CanBuild(slot))return false;Coins-=rules.houseCost;Stats.spent+=rules.houseCost;Stats.housesBuilt++;houses.Add(new HouseState{slot=slot,timer=0,order=HasTactics?HouseOrder.Defend:HouseOrder.Advance,rally=rallies[slot]});Signal?.Invoke("build");return true;}
 // Simulation hook; normal gameplay starts waves from the countdown.
 public bool StartWave(){if(Paused||Phase!=MatchPhase.Preparation)return false;Wave++;if(EndlessActive)KingWave++;currentWaveSize=IsCampaign?PreviewWave(Wave).Total:EndlessActive?KingWaveSize(KingWave):ClassicWaveSize(Wave);if(IsCampaign)BeginCampaignWave();Spawned=0;spawnTimer=0;Phase=MatchPhase.Wave;Signal?.Invoke("wave");return true;}
 public void TogglePause(){if(Phase==MatchPhase.Preparation||Phase==MatchPhase.Wave)Paused=!Paused;}
 bool CanAct=>!Paused&&(Phase==MatchPhase.Wave||Phase==MatchPhase.Preparation);
 public bool CardReady(bool fury)=>CanAct&&Clock>=(fury?FuryReady:HealReady);
 public int AffectedCount(Vector3 center,bool fury){if(!IsOnField(center))return 0;return units.FindAll(u=>u.ally&&!u.structure&&u.Alive&&(fury||u.health.Current<u.health.Maximum)&&HorizontalDistance(u.position,center)<=rules.cardRadius+.001f).Count;}
 static float HorizontalDistance(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
 public event Action<Vector3,float,bool> CardPlayed;
 public bool CastFury(Vector3 center){if(!CardReady(true)||AffectedCount(center,true)==0)return false;foreach(var u in units)if(u.ally&&!u.structure&&u.Alive&&HorizontalDistance(u.position,center)<=rules.cardRadius+.001f)u.furyUntil=Clock+rules.furyDuration;FuryUntil=Clock+rules.furyDuration;FuryReady=Clock+rules.furyCooldown;CardPlayed?.Invoke(center,rules.cardRadius,true);Signal?.Invoke("fury");return true;}
 public bool CastHeal(Vector3 center){if(!CardReady(false)||AffectedCount(center,false)==0)return false;foreach(var u in units)if(u.ally&&!u.structure&&u.Alive&&HorizontalDistance(u.position,center)<=rules.cardRadius+.001f&&u.health.Heal(rules.healAmount)>0)u.healSerial++;HealReady=Clock+rules.healCooldown;CardPlayed?.Invoke(center,rules.cardRadius,false);Signal?.Invoke("heal");return true;}
 public bool CanTrain(int slot){var h=House(slot);return CanAct&&h!=null&&h.queued<rules.trainingQueueCapacity&&units.FindAll(u=>u.ally&&u.Alive&&u.house==slot).Count+h.queued<rules.troopsPerHouse;}
 public bool QueueTroop(int slot){if(!CanTrain(slot))return false;var h=House(slot);if(h.queued==0)h.timer=rules.trainingTime;h.queued++;Signal?.Invoke("train");return true;}
 public float TrainingProgress(int slot){var h=House(slot);return h==null||h.queued==0?0:Mathf.Clamp01(1-h.timer/rules.trainingTime);}
 public Fighter Spawn(bool ally,int house=-1){var unit=TrySpawn(ally,house,true);if(unit==null)throw new InvalidOperationException("No free position for fighter");return unit;}
 Fighter TrySpawn(bool ally,int house,bool extraRoom=false,SlimeKind kind=SlimeKind.Common){float radius=ally?rules.catRadius:kind==SlimeKind.Tank?rules.slimeRadius*1.33f:kind==SlimeKind.Fast?rules.slimeRadius*.85f:rules.slimeRadius;float distance=ally?Crowd.Project(rallies[house]).distance:Crowd.StartDistance+rules.bossRadius+radius+rules.unitGap+.4f;int preferred=Crowd.ChooseLane(ally,distance);Vector3 join=ally?(rallies[house]-slots[house]).normalized:Vector3.zero,side=new Vector3(-join.z,0,join.x);Vector3 position=Vector3.zero;int chosen=preferred;bool free=false;
  for(int row=0;row<(extraRoom?12:1)&&!free;row++)for(int offset=0;offset<3;offset++){int lane=(preferred+offset)%3;Vector3 candidate=ally?slots[house]+join*(rules.buildCellSize*.75f+row*(radius*2+rules.unitGap))+side*Crowd.LaneOffset(lane):Crowd.Sample(distance+row*(radius*2+rules.unitGap),Crowd.LaneOffset(lane));candidate.y=.06f;if(!Crowd.Fits(candidate,radius))continue;position=candidate;chosen=lane;free=true;break;}
  if(!free)return null;var u=new Fighter{id=++nextId,ally=ally,house=house,lane=chosen,radius=radius,position=position,rally=ally?rallies[house]:route[route.Length-1],health=new Health(ally?rules.troopHealth:rules.slimeHealth),damage=ally?rules.troopDamage:rules.slimeDamage,interval=ally?rules.troopAttackInterval:rules.slimeAttackInterval,speed=ally?rules.troopSpeed:rules.slimeSpeed};if(!ally)ConfigureVariant(u,kind);var point=Crowd.Project(position);u.onRoad=point.sqrDistance<=Mathf.Pow(rules.roadWidth*.5f-radius,2);units.Add(u);Crowd.Refresh(u);return u;
 }
 void SpawnBoss(){bool king=IsCampaign?Sector>0:EndlessActive;if(king)KingStartedAt=Clock;Boss=new Fighter{king=king,id=++nextId,boss=true,ally=false,onRoad=true,radius=rules.bossRadius,position=IsCampaign&&!king?Crowd.Sample(Crowd.StartDistance+5.5f):route[ActiveStart],health=new Health(rules.bossHealth*Mathf.Pow(rules.bossHealthGrowth,Sector)){Invulnerable=king&&(!IsCampaign||!CrownBroken)},damage=rules.bossDamage,interval=1.4f,speed=0};units.Add(Boss);Crowd.Refresh(Boss);bossPending=false;Signal?.Invoke("boss");}
 int AttackRank(Fighter a,Fighter b){if(a.target!=b)return 0;var attackers=units.FindAll(u=>u.Alive&&u.target==b&&!u.boss&&!u.structure);attackers.Sort((x,y)=>x.id.CompareTo(y.id));int index=attackers.IndexOf(a);return Mathf.Max(0,index);}
 float AttackRange(Fighter a,Fighter b){float baseRange=Mathf.Max(rules.meleeRange,a.radius+b.radius+rules.unitGap+.1f);return a.ally?baseRange:baseRange+Mathf.Min(3.6f,AttackRank(a,b)/4*.9f);}
 void Hurt(Fighter attacker,Fighter target,float damage,DamageKind source=DamageKind.Troop){if(target==null||!target.Alive)return;float before=target.health.Current;damage*=1-EffectiveArmor(target);if(Clock<target.vulnerableUntil)damage*=1+target.vulnerability;if(Clock<target.shieldUntil&&target.shield>0){float absorbed=Mathf.Min(target.shield,damage);target.shield-=absorbed;damage-=absorbed;}target.health.Damage(damage);float actual=before-target.health.Current;if(actual<=0)return;if(target.ally){if(target.structure){Stats.damageToTowers+=actual;}else{Stats.damageToCats+=actual;if(!target.Alive)Stats.alliedLosses++;}}else Stats.AddDamage(source,actual);target.damageSerial++;Hit?.Invoke(attacker,target,actual);if(target.ally&&target.structure){var hitTower=towers.Find(t=>t.body==target);if(attacker!=null&&attacker.Alive&&hitTower!=null){float thorn=TowerProfile(hitTower).thorn;if(thorn>0)Hurt(null,attacker,thorn,DamageKind.Magic);}if(!target.Alive)DestroyPlayerTower(target);}if(!target.Alive&&!target.ally){if(target.structure){DestroyRoyalTower(target);return;}int reward=target.boss?rules.waveReward*2:rules.killReward;Coins+=reward;Stats.earned+=reward;Kills++;Signal?.Invoke("kill");}}
 void RefreshTargetLoads(){targetLoads.Clear();foreach(var fighter in units)if(fighter.Alive&&fighter.target!=null&&fighter.target.Alive){targetLoads.TryGetValue(fighter.target,out int count);targetLoads[fighter.target]=count+1;}}
 Fighter FindEnemy(Fighter self){Fighter best=null;float score=float.MaxValue;float acquire=self.boss?rules.meleeRange:Mathf.Max(rules.acquireRange,rules.roadWidth+.5f);
  foreach(var enemy in units){if(!enemy.Alive||enemy.ally==self.ally||enemy.health.Invulnerable)continue;float distance=HorizontalDistance(self.position,enemy.position);if(distance>Mathf.Max(acquire,AttackRange(self,enemy)))continue;
   bool reachable=distance<=AttackRange(self,enemy);if(!reachable&&OutsideDefense(self,enemy))continue;
   if(!reachable&&self.onRoad&&enemy.onRoad&&Mathf.Abs(self.roadDistance-enemy.roadDistance)>acquire*1.5f)continue;
   if(!reachable&&!enemy.structure&&self.onRoad&&!enemy.onRoad&&Crowd.Project(enemy.position).sqrDistance>Mathf.Pow(rules.roadWidth*.5f-self.radius+AttackRange(self,enemy)*.9f,2))continue;
   targetLoads.TryGetValue(enemy,out int attackers);float value=distance+(reachable?-100:attackers*.12f)+(enemy.king?.35f:0)+(enemy.structure&&enemy.ally?2f:0) - (!self.ally&&enemy.structure&&towers.Exists(t=>t.body==enemy&&t.kind==BuildingKind.ScratchTower)?4:0);if(value<score){score=value;best=enemy;}
  }return best;
 }
 void Move(Fighter u,Vector3 to,float dt){float speed=u.speed;if(Clock<u.slowUntil)u.speed*=1-Mathf.Min(.65f,u.slow);Crowd.Move(u,to,dt);u.speed=speed;}
 Vector3 AttackSlot(Fighter self,Fighter target){
  // RTS-style surround: stable positions on concentric arcs let large squads engage without sharing one approach point.
  var attackers=units.FindAll(u=>u.Alive&&u.target==target&&!u.boss&&!u.structure);attackers.Sort((a,b)=>a.id.CompareTo(b.id));int index=attackers.IndexOf(self);if(index<0)index=attackers.Count;
  const int slotsPerRing=4;int ring=index/slotsPerRing;int slot=index%slotsPerRing;float phase=target.id%2==0?0f:Mathf.PI/8f;float angle=phase+slot*(Mathf.PI*2/slotsPerRing)+ring*.19f;
  float radius=AttackRange(self,target)*.94f;Vector3 radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));return target.position+radial*radius;
 }
 void Approach(Fighter self,Fighter target,float dt){
  // Leave the narrow road while engaged, then use an assigned flank position.
  if(self.ally){if(target.structure){self.onRoad=false;self.returnToRoad=true;}if(self.onRoad&&target.onRoad&&!Crowd.DirectRoadPath(self.position,target.position,self.radius)){var from=Crowd.Project(self.position,self.waypoint);var to=Crowd.Project(target.position,target.waypoint);float next=Mathf.MoveTowards(from.distance,to.distance,1.2f);float lateral=Mathf.MoveTowards(from.lateral,to.lateral,.4f);Move(self,Crowd.Sample(next,lateral),dt);return;}Vector3 away=self.position-target.position;away.y=0;if(away.sqrMagnitude<.001f)away=Crowd.Project(self.position).normal;Move(self,target.position+away.normalized*(AttackRange(self,target)*.90f),dt);return;} self.onRoad=false;self.returnToRoad=true;Move(self,AttackSlot(self,target),dt);
 }

 void Strike(Fighter u,Fighter target,bool castle){u.target=target;u.pendingTarget=target;u.pendingCastle=castle;u.windup=Mathf.Min(rules.hitDelay,u.interval*.6f);u.cooldown=u.interval/(1+u.haste);u.attackSerial++;AttackCount++;}
 void FollowRoute(Fighter u,float dt){var point=Crowd.Project(u.position,u.waypoint);float end=u.ally?(Defending(u)?RallyDistance(u):AllyAdvanceDistance(u)):Crowd.EndDistance;float lane=Crowd.LaneOffset(u.lane);if(!u.onRoad&&u.returnToRoad){if(point.sqrDistance<=Mathf.Pow(rules.roadWidth*.5f-u.radius,2)){u.onRoad=true;u.returnToRoad=false;}else{Move(u,Crowd.Sample(point.distance,lane),dt);return;}}if(!u.onRoad){Move(u,Crowd.Sample(Mathf.Max(Crowd.StartDistance+Crowd.AllyStartReserve,Crowd.Project(u.rally).distance),lane),dt);return;}
  if(Defending(u)){Move(u,DefenseGoal(u),dt);return;}if(!u.ally&&Vector3.Distance(u.position,route[route.Length-1])<=rules.meleeRange){if(u.cooldown<=0)Strike(u,null,true);return;}float next=Mathf.MoveTowards(point.distance,end,1.2f);Move(u,Crowd.Sample(next,lane),dt);
 }
 public void Tick(float dt){
  if(Paused||Phase==MatchPhase.Victory||Phase==MatchPhase.Defeat||dt<=0)return;
  Clock+=dt;foreach(var u in units)if(!u.Alive)u.deathAge+=dt;units.RemoveAll(u=>!u.Alive&&u.deathAge>2);Crowd.StartIndex=ActiveStart;Crowd.AllyStartReserve=ReserveRoyalEntrance?3.4f:0;Crowd.Resolve();
  if(Phase==MatchPhase.Preparation){NextWaveIn=Mathf.Max(0,NextWaveIn-dt);if(NextWaveIn<=0)StartWave();}
  if(Wave>0&&bossPending)SpawnBoss();
  foreach(var h in houses){if(h.queued==0)continue;h.timer-=dt;while(h.timer<=0&&h.queued>0){if(TrySpawn(true,h.slot)==null){h.timer=0;break;}h.queued--;Stats.trained++;if(h.queued>0)h.timer+=rules.trainingTime;else h.timer=0;Signal?.Invoke("trained");}}
  if(Phase==MatchPhase.Wave){spawnTimer-=dt;if(Spawned<WaveSize&&spawnTimer<=0){int added=0;for(int i=0;i<rules.slimeCountMultiplier&&Spawned<WaveSize&&LivingWaveEnemies<Mathf.Max(3,rules.maxActiveSlimes);i++){if(TrySpawn(false,-1,false,IsCampaign?PreviewWave(Wave).At(Spawned):SlimeKind.Common)==null)break;Spawned++;added++;}spawnTimer=added>0?CurrentSpawnInterval:.1f;}}
  Crowd.Resolve();
  TickTowerAuras();TickTowerStatuses(dt);
  RefreshTargetLoads();
  // Spawning and expansion stay outside this loop; dead targets invalidate immediately.
  foreach(var u in units){u.moving=false;if(!u.Alive||u.structure)continue;u.cooldown=Mathf.Max(0,u.cooldown-dt);
   if(u.windup>0&&!u.pendingCastle&&(u.pendingTarget==null||!u.pendingTarget.Alive)){u.windup=0;u.pendingTarget=null;}
   if(u.windup>0){u.windup-=dt;if(u.windup<=0){float damage=u.damage*(IsFurious(u)?rules.furyMultiplier:1);
     if(u.pendingCastle){if(Vector3.Distance(u.position,route[route.Length-1])<=rules.meleeRange+.1f)RecordCastleHit(damage);}
     else if(u.pendingTarget!=null&&u.pendingTarget.Alive&&Vector3.Distance(u.position,u.pendingTarget.position)<=AttackRange(u,u.pendingTarget)+.15f)Hurt(u,u.pendingTarget,damage);
     u.pendingTarget=null;u.pendingCastle=false;}continue;}
   u.target=FindEnemy(u);
   if(u.target!=null){float distance=Vector3.Distance(u.position,u.target.position);u.facing=(u.target.position-u.position).normalized;if(distance<=AttackRange(u,u.target)){if(u.cooldown<=0)Strike(u,u.target,false);}else if(!u.boss)Approach(u,u.target,dt);continue;}
   if(!u.boss)FollowRoute(u,dt);if(!Castle.Alive)break;
  }
  Crowd.Resolve();
  if(Castle.Alive){TickRoyalConstruction();TickTowers(dt);}
  if(!Castle.Alive){Phase=MatchPhase.Defeat;End();Signal?.Invoke("defeat");return;}
  if(IsCampaign){TickCampaignOutcome();return;}
  if(Boss!=null&&!Boss.Alive){BossesDefeated++;Boss=null;if(BossesDefeated<rules.sectors){Sector++;ActiveStart=SectorStart(Sector);Crowd.StartIndex=ActiveStart;bossPending=true;if((rules.endlessKingMode||Mode==MatchMode.Endless)&&Sector==rules.sectors-1){EndlessActive=true;KingStartedAt=Clock;}Signal?.Invoke("expand");}}
  if(!EndlessActive&&BossesDefeated>=rules.sectors&&LivingWaveEnemies==0){Phase=MatchPhase.Victory;End();Signal?.Invoke("victory");return;}
  if(Phase==MatchPhase.Wave&&Spawned==WaveSize&&LivingWaveEnemies==0){Coins+=rules.waveReward;Stats.earned+=rules.waveReward;Stats.wavesCleared++;Phase=MatchPhase.Preparation;NextWaveIn=rules.interWaveDelay;Signal?.Invoke("clear");}
 }
 void End(){EndTowers();FuryUntil=0;foreach(var u in units){u.furyUntil=0;u.windup=0;u.pendingTarget=null;u.target=null;u.pendingCastle=false;u.moving=false;}}
}
}

