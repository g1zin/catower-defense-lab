using System;
using System.Collections.Generic;
using UnityEngine;
namespace Catower {
public enum BuildingKind { House, ArrowTower, BombTower, EmberTower, FrostTower, StormTower, CatnipTower, MoonTower, ScratchTower, PurrTower, TideTower, LaserTower, LivesTower }
public sealed class TowerState {
 public int slot,shots,level=1,invested;public UpgradePath path;public bool hostile,core;public TowerPriority priority;public Fighter body;public float readyAt;public BuildingKind kind;public float cooldown,lastShotTime=-100,haste,guard;public Fighter target;public Vector3 aimPosition;
}
public sealed class TowerShot {
 public int id,slot;public bool hostile;public BuildingKind kind;public Fighter target;public Vector3 start,end;public float elapsed,duration,damage,radius;public TowerProfile profile;
 public float Progress=>Mathf.Clamp01(elapsed/duration);
}
public sealed partial class BattleModel {
 public readonly List<TowerState> towers=new List<TowerState>();public readonly List<TowerShot> projectiles=new List<TowerShot>();
 public int TowerAttackCount {get;private set;}public int TowerImpactCount {get;private set;}int nextShotId;
 public event Action<TowerShot> TowerImpact;
 public bool TowerExpansionActive=>rules.towerExpansionEnabled&&HasTactics;
 public TowerState Tower(int slot)=>towers.Find(t=>t.slot==slot);
 public bool IsOccupied(int slot)=>houses.Exists(h=>h.slot==slot)||towers.Exists(t=>t.slot==slot)||enemyTowers.Exists(t=>t.slot==slot);
 public int BuildingCost(BuildingKind kind)=>kind==BuildingKind.House?rules.houseCost:kind==BuildingKind.ArrowTower?rules.arrowTowerCost:kind==BuildingKind.BombTower?rules.bombTowerCost:TowerCatalog.Get(kind)?.cost??int.MaxValue;
 public TowerProfile TowerProfile(TowerState t)=>TowerCatalog.Profile(t.kind,t.level,t.path,rules);
 public float TowerRange(BuildingKind kind)=>TowerCatalog.Profile(kind,1,UpgradePath.None,rules).range;
 public float TowerDamage(BuildingKind kind)=>TowerCatalog.Profile(kind,1,UpgradePath.None,rules).damage;
 public float TowerInterval(BuildingKind kind)=>TowerCatalog.Profile(kind,1,UpgradePath.None,rules).interval;
 public bool CanBuild(int slot,BuildingKind kind){if(kind==BuildingKind.House)return CanBuild(slot);return TowerCatalog.IsTower(kind)&&CanAct&&IsSlotUnlocked(slot)&&!IsOccupied(slot)&&!IsCoreReserved(slot)&&towers.Count<rules.maxTowers&&Coins>=BuildingCost(kind)&&(!TowerExpansionActive||Crowd.Fits(slots[slot],.72f));}
 public bool Build(int slot,BuildingKind kind){if(kind==BuildingKind.House)return Build(slot);if(!CanBuild(slot,kind))return false;int cost=BuildingCost(kind);Coins-=cost;Stats.spent+=cost;Stats.towersBuilt++;var t=new TowerState{slot=slot,kind=kind,invested=cost,priority=HasTactics?TowerPriority.First:TowerPriority.Nearest,aimPosition=rallies[slot]};if(TowerExpansionActive){t.body=new Fighter{id=++nextId,structure=true,ally=true,house=-1,radius=.72f,position=slots[slot],health=new Health(TowerProfile(t).health)};units.Add(t.body);Crowd.Refresh(t.body);}towers.Add(t);Signal?.Invoke("tower_build");return true;}
 void ResetTowers(){towers.Clear();ResetRoyalTowers();projectiles.Clear();TowerAttackCount=TowerImpactCount=nextShotId=0;}
 void EndTowers(){projectiles.Clear();foreach(var t in towers)t.target=null;foreach(var t in enemyTowers)t.target=null;}
 Fighter TowerTarget(TowerState tower,HashSet<Fighter> excluded=null){Fighter best=null;float score=float.MaxValue;foreach(var enemy in units){if(enemy.ally!=tower.hostile||!enemy.Alive||enemy.health.Invulnerable||(excluded!=null&&excluded.Contains(enemy)))continue;float d=HorizontalDistance(slots[tower.slot],enemy.position);if(d>TowerRange(tower))continue;float value=tower.hostile||tower.priority==TowerPriority.Nearest?d:tower.priority==TowerPriority.Strongest?-enemy.health.Maximum:enemy.structure?100000+d:-enemy.roadDistance;if(value<score){score=value;best=enemy;}}return best;}
 void TickTowers(float dt){
 for(int i=projectiles.Count-1;i>=0;i--){var shot=projectiles[i];shot.elapsed+=dt;if(shot.radius<=0&&shot.target!=null&&shot.target.Alive)shot.end=shot.target.position;if(shot.elapsed<shot.duration)continue;ResolveTowerShot(shot);TowerImpactCount++;TowerImpact?.Invoke(shot);projectiles.RemoveAt(i);}
 FireTowers(towers,dt);FireTowers(enemyTowers,dt);
 }
 void FireTowers(List<TowerState> battery,float dt){foreach(var tower in battery){if(Clock<tower.readyAt||(tower.body!=null&&!tower.body.Alive))continue;tower.cooldown=Mathf.Max(0,tower.cooldown-dt);var profile=TowerProfile(tower);bool support=!tower.hostile&&TowerCatalog.Get(tower.kind)?.role==TowerRole.Support;
 if(support){if(tower.cooldown<=0){SupportPulse(tower,profile);tower.cooldown=TowerInterval(tower);tower.lastShotTime=Clock;tower.shots++;}continue;}
 if((HasTactics&&!tower.hostile)||tower.target==null||!tower.target.Alive||tower.target.ally!=tower.hostile||HorizontalDistance(slots[tower.slot],tower.target.position)>TowerRange(tower))tower.target=TowerTarget(tower);
 if(tower.target==null)continue;tower.aimPosition=tower.target.position;if(tower.cooldown>0)continue;
 var used=new HashSet<Fighter>();int volley=tower.hostile?1:profile.volley;for(int i=0;i<volley;i++){var target=i==0?tower.target:TowerTarget(tower,used);if(target==null)break;used.Add(target);bool bomb=tower.kind==BuildingKind.BombTower;Vector3 impact=target.position;if(bomb&&target.moving)impact+=target.facing*target.speed*rules.bombFlightTime;
 projectiles.Add(new TowerShot{id=++nextShotId,slot=tower.slot,hostile=tower.hostile,kind=tower.kind,target=target,start=slots[tower.slot]+Vector3.up*(bomb?1.45f:1.25f),end=impact,duration=profile.beam?.12f:Mathf.Max(.05f,bomb?rules.bombFlightTime:rules.arrowFlightTime),damage=TowerDamage(tower),radius=tower.hostile?(bomb?rules.royalBombSplash:0):profile.splash,profile=profile});}
 tower.cooldown=Mathf.Max(.05f,TowerInterval(tower));tower.lastShotTime=Clock;tower.shots++;TowerAttackCount++;Signal?.Invoke(tower.kind==BuildingKind.BombTower?"bomb_shot":"arrow_shot");
 }}
}
}
