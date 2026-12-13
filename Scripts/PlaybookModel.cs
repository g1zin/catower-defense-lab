using System;
using System.Collections.Generic;
using UnityEngine;
namespace Catower {
public enum MatchMode { Legacy, Campaign, Endless }
public enum HouseOrder { Advance, Defend }
public enum SlimeKind { Common, Fast, Tank }
public enum TowerPriority { Nearest, First, Strongest }
public enum DamageKind { Troop, Arrow, Bomb, Magic }
[Serializable]public sealed class BattleStatistics {
 public int spent,earned,refunds,housesBuilt,towersBuilt,towersSold,towerUpgrades,towerRepairs,towersLost,trained,alliedLosses,wavesCleared;
 public float troopDamage,arrowDamage,bombDamage,damageToCats,magicDamage,damageToTowers,supportHealing;
 public void AddDamage(DamageKind source,float amount){if(source==DamageKind.Arrow)arrowDamage+=amount;else if(source==DamageKind.Bomb)bombDamage+=amount;else if(source==DamageKind.Magic)magicDamage+=amount;else troopDamage+=amount;}
}
public sealed class WavePlan {
 public readonly string title;public readonly int common,fast,tank;public int Total=>common+fast+tank;readonly SlimeKind[] pattern;
 public WavePlan(string name,int c,int f,int t){title=name;common=c;fast=f;tank=t;pattern=new SlimeKind[f+t>0?Total:0];
  void Spread(SlimeKind kind,int count){for(int i=0;i<count;i++){int index=Mathf.Min(Total-1,Mathf.FloorToInt((i+.5f)*Total/count));while(pattern[index]!=SlimeKind.Common)index=(index+1)%Total;pattern[index]=kind;}}
  if(t>0)Spread(SlimeKind.Tank,t);if(f>0)Spread(SlimeKind.Fast,f);
 }
 public SlimeKind At(int index)=>pattern.Length==0?SlimeKind.Common:pattern[Mathf.Clamp(index,0,pattern.Length-1)];
}
public sealed partial class BattleModel {
 public MatchMode Mode {get;private set;}=MatchMode.Legacy;
 public bool IsCampaign=>Mode==MatchMode.Campaign;public bool HasTactics=>Mode!=MatchMode.Legacy;
 public bool RoyalActive=>EndlessActive||(IsCampaign&&Sector>0);
 public bool KingProtected=>Boss!=null&&Boss.king&&Boss.health.Invulnerable;
 public bool ReserveRoyalEntrance=>EndlessActive||(IsCampaign&&Sector>0&&(Boss==null||!Boss.king||!Boss.Alive||Boss.health.Invulnerable));
 public bool FinalSiege {get;private set;}public bool CrownBroken {get;private set;}
 public BattleStatistics Stats {get;private set;}=new BattleStatistics();
 public float LastCastleHitAt {get;private set;}=-100;public Vector3 LastRoyalPosition {get;private set;}
 public int StartingCoins=>IsCampaign?rules.campaignInitialCoins:rules.initialCoins;
 public int TotalCampaignWaves=>10;
 readonly List<int> coreSlots=new List<int>();readonly List<float> coreDistances=new List<float>();readonly HashSet<int> brokenCores=new HashSet<int>();
 public IReadOnlyList<int> CoreSlots=>coreSlots;public int BrokenCoreCount=>brokenCores.Count;
 public int IdleHouses {get{int n=0;foreach(var h in houses)if(h.queued==0&&LivingAtHouse(h.slot)<rules.troopsPerHouse)n++;return n;}}
 public event Action<Vector3,float> CastleHit;
 static readonly WavePlan[] campaignWaves={new WavePlan("Primeiros pingos",6,0,0),new WavePlan("Passos leves",6,3,0),new WavePlan("Gelatina em grupo",12,0,0),new WavePlan("Peso no caminho",9,0,3),new WavePlan("O guardiao da curva",12,3,3),new WavePlan("Portoes reais",12,6,3),new WavePlan("Corrida pegajosa",9,12,3),new WavePlan("Muralha de geleia",12,6,6),new WavePlan("O cerco se fecha",15,9,6),new WavePlan("A coroa de slime",18,12,6)};
 public WavePlan PreviewWave(int wave){if(IsCampaign)return campaignWaves[Mathf.Clamp(wave-1,0,9)];int count=EndlessActive?KingWaveSize(Mathf.Max(1,KingWave+(Phase==MatchPhase.Preparation?1:0))):ClassicWaveSize(Mathf.Max(1,wave));return new WavePlan("Onda de slimes",count,0,0);}
 public string Objective=>IsCampaign?(FinalSiege?(CrownBroken?"Coroa quebrada: derrote o Rei e limpe a onda!":"Destrua as duas torres-selo: "+BrokenCoreCount+" / 2"):(Sector==0?(Wave==5&&Phase==MatchPhase.Wave?"Miniboss na estrada: use Avancar para enfrenta-lo.":"Prepare a guarda. Miniboss na onda 5."):"Avance pelo setor real. Confronto na onda 10.")):"Sobreviva as ondas crescentes. O Rei e imortal.";
 public void Reset(MatchMode mode){Mode=mode;Reset();}
 void ResetPlaybook(){Stats=new BattleStatistics();FinalSiege=CrownBroken=false;coreSlots.Clear();coreDistances.Clear();brokenCores.Clear();LastCastleHitAt=-100;LastRoyalPosition=Vector3.zero;
  if(!IsCampaign)return;NextWaveIn=rules.campaignInitialDelay;bossPending=false;
  int previous=Crowd.StartIndex;Crowd.StartIndex=0;var candidates=new List<int>();for(int i=0;i<slots.Length;i++)if(IsRoyalTowerSlot(i))candidates.Add(i);candidates.Sort((a,b)=>HorizontalDistance(slots[a],route[0]).CompareTo(HorizontalDistance(slots[b],route[0])));
  foreach(int slot in candidates){int access=0;for(int i=0;i<slots.Length;i++)if(i!=slot&&HorizontalDistance(slots[i],slots[slot])<=rules.arrowTowerRange-.25f)access++;if(access<2)continue;bool close=false;foreach(int other in coreSlots)if(HorizontalDistance(slots[slot],slots[other])<rules.royalTowerSpacing-.01f)close=true;if(close)continue;coreSlots.Add(slot);coreDistances.Add(Crowd.Project(slots[slot]).distance);if(coreSlots.Count==2)break;}Crowd.StartIndex=previous;
 }
 public bool IsCoreReserved(int slot)=>IsCampaign&&coreSlots.Contains(slot)&&!brokenCores.Contains(slot);
 public int LivingAtHouse(int slot){int n=0;foreach(var u in units)if(u.ally&&u.Alive&&u.house==slot)n++;return n;}
 public int TrainMissing(int slot=-1){if(!CanAct)return 0;int added=0;foreach(var h in houses){if(slot>=0&&slot!=h.slot)continue;while(CanTrain(h.slot)){QueueTroop(h.slot);added++;}}return added;}
 public bool SetHouseOrder(int slot,HouseOrder order){var h=House(slot);if(!HasTactics||!CanAct||h==null)return false;if(h.order==order)return true;h.order=order;foreach(var u in units)if(u.ally&&u.house==slot){u.target=null;u.pendingTarget=null;u.windup=0;}Signal?.Invoke(order==HouseOrder.Defend?"defend":"advance");return true;}
 public bool CanSetRally(int slot,Vector3 point){var h=House(slot);if(!HasTactics||!CanAct||h==null||float.IsNaN(point.x)||float.IsInfinity(point.x)||float.IsNaN(point.z)||float.IsInfinity(point.z))return false;var p=Crowd.Project(point);var home=Crowd.Project(rallies[slot]);return p.sqrDistance<=Mathf.Pow(rules.roadWidth*.5f+.15f,2)&&Mathf.Abs(p.distance-home.distance)<=rules.rallyReach&&p.distance>=Crowd.StartDistance+(ReserveRoyalEntrance?3.4f:0);}
 public bool SetRally(int slot,Vector3 point){if(!CanSetRally(slot,point))return false;var h=House(slot);h.rally=Crowd.Project(point).center;h.order=HouseOrder.Defend;foreach(var u in units)if(u.ally&&u.house==slot){u.target=null;u.pendingTarget=null;u.windup=0;}Signal?.Invoke("rally");return true;}
 bool Defending(Fighter u)=>HasTactics&&u.ally&&House(u.house)?.order==HouseOrder.Defend;
 float RallyDistance(Fighter u)=>Mathf.Max(Crowd.StartDistance+(ReserveRoyalEntrance?3.4f:0),Crowd.Project(House(u.house)?.rally??u.rally).distance);
 bool OutsideDefense(Fighter u,Fighter enemy){if(!Defending(u))return false;return Mathf.Abs(Crowd.Project(enemy.position,enemy.waypoint).distance-RallyDistance(u))>rules.defendRadius;}
 float AllyAdvanceDistance(Fighter u){float goal=Crowd.StartDistance+(ReserveRoyalEntrance?3.4f:0);if(HasTactics&&ReserveRoyalEntrance){int rank=0;foreach(var other in units)if(other!=u&&other.ally&&!other.structure&&other.Alive&&other.lane==u.lane&&(other.roadDistance<u.roadDistance-.01f||(Mathf.Abs(other.roadDistance-u.roadDistance)<=.01f&&other.id<u.id)))rank++;goal+=rank*(u.radius*2+rules.unitGap+.12f);}if(!IsCampaign||!FinalSiege||CrownBroken)return goal;float nearest=float.MaxValue;for(int i=0;i<coreSlots.Count;i++){if(brokenCores.Contains(coreSlots[i]))continue;float distance=Mathf.Abs(u.roadDistance-coreDistances[i]);if(distance<nearest){nearest=distance;goal=Mathf.Max(goal,coreDistances[i]);}}return goal;}
 Vector3 DefenseGoal(Fighter u){float d=RallyDistance(u),offset=Crowd.LaneOffset(u.lane);Vector3 nearest=Crowd.Sample(d,offset);if(HorizontalDistance(u.position,nearest)<.12f)return u.position;if(Crowd.Fits(nearest,u.radius,u))return nearest;for(int row=1;row<=6;row++)foreach(int sign in new[]{1,-1}){var p=Crowd.Sample(Mathf.Clamp(d+row*.95f*sign,Crowd.StartDistance+(ReserveRoyalEntrance?3.4f:0),Crowd.EndDistance),offset);if(Crowd.Fits(p,u.radius,u))return p;}return u.position;}
 public int SaleRefund(int slot){var tower=Tower(slot);return tower==null?0:Mathf.FloorToInt((tower.invested>0?tower.invested:BuildingCost(tower.kind))*rules.towerRefundFraction);}
 public bool SellTower(int slot){var tower=Tower(slot);if(!HasTactics||!CanAct||tower==null)return false;int refund=SaleRefund(slot);RemovePlayerTowerBody(tower);towers.Remove(tower);Coins+=refund;Stats.refunds+=refund;Stats.towersSold++;Signal?.Invoke("tower_sell");return true;}
 public bool SetTowerPriority(int slot,TowerPriority priority){var tower=Tower(slot);if(!HasTactics||!CanAct||tower==null||!Enum.IsDefined(typeof(TowerPriority),priority))return false;tower.priority=priority;tower.target=null;return true;}
 public string BuildFailure(int slot,BuildingKind kind){if(Paused)return "Continue a partida para construir.";if(Phase==MatchPhase.Victory||Phase==MatchPhase.Defeat)return "A partida terminou.";if(Coins<BuildingCost(kind))return "Faltam "+(BuildingCost(kind)-Coins)+" moedas.";if(slot<0||slot>=slots.Length)return "Solte numa celula livre do gramado.";if(!IsSlotUnlocked(slot))return "Derrote o miniboss para liberar este setor.";if(IsCoreReserved(slot))return "Esta celula pertence a um selo da coroa.";if(IsOccupied(slot))return "Esta celula ja esta ocupada.";return "Limite de construcoes atingido.";}
 void RecordCastleHit(float damage){float before=Castle.Current;Castle.Damage(damage);float actual=before-Castle.Current;if(actual<=0)return;LastCastleHitAt=Clock;CastleHit?.Invoke(route[route.Length-1],actual);Signal?.Invoke("castle_hit");}
 void ConfigureVariant(Fighter u,SlimeKind kind){u.slimeKind=kind;if(kind==SlimeKind.Fast){u.health=new Health(rules.slimeHealth*rules.fastSlimeHealth);u.damage=4;u.interval=1;u.speed=rules.fastSlimeSpeed;}else if(kind==SlimeKind.Tank){u.health=new Health(rules.slimeHealth*rules.tankSlimeHealth);u.damage=10;u.interval=1.6f;u.speed=rules.tankSlimeSpeed;}}
 void BeginCampaignWave(){if(Wave==5||Wave==6)bossPending=true;if(Wave==10){FinalSiege=true;foreach(var t in enemyTowers)if(coreSlots.Contains(t.slot))t.core=true;Signal?.Invoke("final_siege");}}
 void TickCampaignOutcome(){if(Boss!=null&&!Boss.Alive){bool wasKing=Boss.king;BossesDefeated++;Boss=null;if(!wasKing){Sector=1;ActiveStart=0;Crowd.StartIndex=0;Signal?.Invoke("expand");}}
  if(Phase!=MatchPhase.Wave||Spawned<WaveSize||LivingWaveEnemies>0)return;if(Wave==5&&BossesDefeated<1)return;if(Wave==10&&BossesDefeated<2)return;
  Coins+=rules.waveReward;Stats.earned+=rules.waveReward;Stats.wavesCleared++;if(Wave>=10){Phase=MatchPhase.Victory;End();Signal?.Invoke("victory");}else{Phase=MatchPhase.Preparation;NextWaveIn=rules.campaignInterWaveDelay;Signal?.Invoke("clear");}
 }
 void CoreDestroyed(TowerState tower){if(!IsCampaign||!FinalSiege||!tower.core||!brokenCores.Add(tower.slot))return;Signal?.Invoke("core_broken");if(brokenCores.Count<coreSlots.Count||coreSlots.Count<2)return;CrownBroken=true;if(Boss!=null&&Boss.king)Boss.health.Invulnerable=false;Signal?.Invoke("crown_broken");}
}
}
