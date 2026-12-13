using System;
using System.Linq;
using UnityEngine;
namespace Catower.Verification {
// Used only by opt-in verification. It issues the same purchases and orders exposed to players.
public sealed class GuardPolicy {
 readonly BattleModel model;readonly string strategy;int purchases,sector=-1;float nextOrder;
 static readonly BuildingKind[] Mixed={BuildingKind.House,BuildingKind.ArrowTower,BuildingKind.House,BuildingKind.BombTower};
 static readonly BuildingKind[] Towers={BuildingKind.ArrowTower,BuildingKind.ArrowTower,BuildingKind.BombTower};
 public GuardPolicy(BattleModel battle,string build){model=battle;strategy=build;}
 int BestSlot(BuildingKind kind){Vector3 target=model.route[model.ActiveStart];if(model.IsCampaign&&model.Sector>0&&model.CoreSlots.Count>0){int index=purchases%model.CoreSlots.Count;var alive=model.enemyTowers.Where(t=>t.core&&t.body.Alive).OrderBy(t=>Vector3.Distance(t.body.position,target)).FirstOrDefault();target=alive!=null?alive.body.position:model.slots[model.CoreSlots[index]];}
  int chosen=-1;float best=float.MaxValue;for(int i=0;i<model.slots.Length;i++){if(!model.CanBuild(i,kind))continue;float score=Vector3.Distance(model.slots[i],target);if(score<best){chosen=i;best=score;}}return chosen;}
 public void Step(){if(model.Paused||model.Phase==MatchPhase.Victory||model.Phase==MatchPhase.Defeat)return;
  if(model.Phase==MatchPhase.Preparation){if(sector!=model.Sector){sector=model.Sector;if(sector>0&&strategy!="houses"){foreach(var t in model.towers.ToArray())if(Vector3.Distance(model.slots[t.slot],model.route[0])>26)model.SellTower(t.slot);}}
   for(int i=0;i<24;i++){BuildingKind kind=strategy=="houses"?BuildingKind.House:strategy=="towers"?Towers[purchases%Towers.Length]:Mixed[purchases%Mixed.Length];int slot=BestSlot(kind);if(slot<0)break;if(!model.Build(slot,kind))break;purchases++;}
  }
  if(model.Clock>=nextOrder){nextOrder=model.Clock+2;model.TrainMissing();foreach(var house in model.houses)model.SetHouseOrder(house.slot,model.Wave>=4?HouseOrder.Advance:HouseOrder.Defend);}
  if(model.FinalSiege&&strategy!="houses"){foreach(var core in model.enemyTowers.Where(t=>t.core).ToArray()){bool covered=model.towers.Any(t=>Vector3.Distance(model.slots[t.slot],core.body.position)<=model.TowerRange(t));if(covered)continue;int chosen=Enumerable.Range(0,model.slots.Length).Where(i=>model.CanBuild(i,BuildingKind.ArrowTower)).OrderBy(i=>Vector3.Distance(model.slots[i],core.body.position)).DefaultIfEmpty(-1).First();if(chosen>=0)model.Build(chosen,BuildingKind.ArrowTower);}}
  if(model.FinalSiege)foreach(var tower in model.towers)model.SetTowerPriority(tower.slot,TowerPriority.Strongest);
  var fighter=model.units.FirstOrDefault(u=>u.ally&&u.Alive&&u.target!=null);if(fighter!=null)model.CastFury(fighter.position);var hurt=model.units.FirstOrDefault(u=>u.ally&&u.Alive&&u.health.Current<35);if(hurt!=null)model.CastHeal(hurt.position);
 }
}
[Serializable]public sealed class StrategyResult {
 public string strategy,result;public bool bossAlive,protectedKing;public float bossHealth;public int spawned,waveTarget;public int wave,coins,houses,towers,allies,slimes,cores,kills;public float seconds,castle,maxOverlap;public BattleStatistics statistics;
 public static StrategyResult Capture(BattleModel m,string name,float overlap)=>new StrategyResult{strategy=name,result=m.Phase.ToString(),bossAlive=m.Boss!=null&&m.Boss.Alive,protectedKing=m.KingProtected,bossHealth=m.Boss?.health.Current??0,spawned=m.Spawned,waveTarget=m.WaveSize,wave=m.Wave,coins=m.Coins,houses=m.houses.Count,towers=m.towers.Count,allies=m.LivingAllies,slimes=m.LivingWaveEnemies,cores=m.BrokenCoreCount,kills=m.Kills,seconds=m.Clock,castle=m.Castle.Current,maxOverlap=overlap,statistics=m.Stats};
}
[Serializable]public sealed class StrategyResults {public StrategyResult[] strategies;}
}
