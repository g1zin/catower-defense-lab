using System.Collections.Generic;
using UnityEngine;
namespace Catower {
public sealed partial class BattleModel {
 public readonly List<TowerState> enemyTowers=new List<TowerState>();
 public int RoyalTowersBuilt {get;private set;}public int RoyalTowersDestroyed {get;private set;}
 public float NextRoyalTowerAt {get;private set;}=-1;
 public TowerState AnyTower(int slot)=>Tower(slot)??enemyTowers.Find(t=>t.slot==slot);
 public float TowerRange(TowerState t)=>!t.hostile?TowerProfile(t).range:t.kind==BuildingKind.BombTower?rules.royalBombRange:rules.royalArrowRange;
 public float TowerDamage(TowerState t)=>!t.hostile?TowerProfile(t).damage:t.kind==BuildingKind.BombTower?rules.royalBombDamage:rules.royalArrowDamage;
 public float TowerInterval(TowerState t)=>!t.hostile?TowerProfile(t).interval/(1+t.haste):t.kind==BuildingKind.BombTower?rules.royalBombInterval:rules.royalArrowInterval;
 void ResetRoyalTowers(){enemyTowers.Clear();RoyalTowersBuilt=RoyalTowersDestroyed=0;NextRoyalTowerAt=-1;}
 public bool IsRoyalTowerSlot(int slot){if(slot<0||slot>=slots.Length)return false;var p=slots[slot];if(p.x<route[0].x-rules.royalDefenseDepth||p.x>route[0].x-3)return false;float distance=Mathf.Sqrt(Crowd.Project(p).sqrDistance);return distance>=rules.roadWidth*.5f+1.15f&&distance<=4.6f;}
 TowerState CreateRoyalTower(int slot,BuildingKind kind,bool core=false){if(IsOccupied(slot)||!Crowd.Fits(slots[slot],.8f))return null;
  var body=new Fighter{id=++nextId,structure=true,ally=false,radius=.8f,position=slots[slot],health=new Health(kind==BuildingKind.BombTower?rules.royalBombHealth:rules.royalArrowHealth),speed=0};units.Add(body);Crowd.Refresh(body);
  var tower=new TowerState{slot=slot,kind=kind,hostile=true,core=core,body=body,readyAt=Clock+Mathf.Max(0,rules.royalBuildTime),aimPosition=rallies[slot]};enemyTowers.Add(tower);RoyalTowersBuilt++;LastRoyalPosition=slots[slot];Signal?.Invoke("royal_build");return tower;
 }
 void TickCampaignCores(){for(int i=0;i<coreSlots.Count;i++){int slot=coreSlots[i];if(brokenCores.Contains(slot))continue;var existing=enemyTowers.Find(t=>t.slot==slot);if(existing!=null){existing.core=true;continue;}CreateRoyalTower(slot,i==0?BuildingKind.ArrowTower:BuildingKind.BombTower,true);}}
 void TickRoyalConstruction(){if(!rules.royalTowersEnabled||!RoyalActive||Boss==null||!Boss.king||!Boss.Alive)return;
  if(IsCampaign&&FinalSiege){TickCampaignCores();return;}
  if(NextRoyalTowerAt<0)NextRoyalTowerAt=Clock+Mathf.Max(0,rules.royalFirstTowerDelay);
  if(Clock<NextRoyalTowerAt||enemyTowers.Count>=Mathf.Max(0,rules.royalTowerLimit))return;
  int arrow=enemyTowers.FindAll(t=>t.kind==BuildingKind.ArrowTower).Count,bomb=enemyTowers.Count-arrow;bool useBomb=bomb<arrow;
  if((useBomb?bomb:arrow)>=Mathf.Max(0,rules.royalTowerTypeLimit))return;
  int chosen=-1;float best=float.MaxValue;
  for(int i=0;i<slots.Length;i++){if(!IsRoyalTowerSlot(i)||IsOccupied(i)||!Crowd.Fits(slots[i],.8f))continue;
   if(IsCampaign){int coreIndex=coreSlots.IndexOf(i);if(coreIndex>=0){if((coreIndex==1)!=useBomb)continue;}else{int same=enemyTowers.FindAll(t=>!coreSlots.Contains(t.slot)&&t.kind==(useBomb?BuildingKind.BombTower:BuildingKind.ArrowTower)).Count;if(same>=1)continue;}}
   bool close=false;foreach(var t in enemyTowers)if(HorizontalDistance(slots[i],slots[t.slot])<rules.royalTowerSpacing-.005f){close=true;break;}if(close)continue;
   float score=HorizontalDistance(slots[i],route[0])+i*.0001f;if(IsCampaign&&coreSlots.Contains(i))score-=1000;if(score<best){best=score;chosen=i;}}
  if(chosen<0){NextRoyalTowerAt=Clock+2;return;}
  CreateRoyalTower(chosen,useBomb?BuildingKind.BombTower:BuildingKind.ArrowTower);NextRoyalTowerAt=Clock+Mathf.Max(.5f,rules.royalTowerInterval);
 }
 void DestroyRoyalTower(Fighter body){var tower=enemyTowers.Find(t=>t.body==body);if(tower==null)return;enemyTowers.Remove(tower);RoyalTowersDestroyed++;Coins+=rules.royalTowerReward;Stats.earned+=rules.royalTowerReward;NextRoyalTowerAt=Mathf.Max(NextRoyalTowerAt,Clock+Mathf.Max(.5f,rules.royalRebuildDelay));CoreDestroyed(tower);Signal?.Invoke("royal_destroy");}
}
}
