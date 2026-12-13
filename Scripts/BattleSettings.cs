using UnityEngine;
namespace Catower {
[CreateAssetMenu(menuName="Catower/Regras da partida")]
public sealed class BattleSettings : ScriptableObject {
 [Header("Castelo e economia")] public float castleHealth=500; public int initialCoins=100,houseCost=50,maxHouses=24,killReward=5,waveReward=20;
 [Header("Tropas")] public float troopHealth=60,troopDamage=10,troopAttackInterval=1,troopSpeed=3.4f,troopSpawnInterval=5; public int troopsPerHouse=3; public float trainingTime=5; public int trainingQueueCapacity=3;
 [Header("Expansao de torres")] public bool towerExpansionEnabled=true;
 [Header("Torres de ataque T1")] public int arrowTowerCost=75,bombTowerCost=100,maxTowers=24;
 public float arrowTowerRange=9,arrowTowerDamage=16,arrowTowerInterval=1,arrowFlightTime=.25f;
 public float bombTowerRange=10,bombTowerDamage=28,bombTowerInterval=2.6f,bombFlightTime=.85f,bombSplashRadius=2.2f;
 [Header("Grid")] public float buildCellSize=2.2f;
 [Header("Slimes")] public float slimeHealth=35,slimeDamage=6,slimeAttackInterval=1.2f,slimeSpeed=2.7f,spawnInterval=1.5f;
 [Header("Combate")] public float meleeRange=1.65f,acquireRange=2.6f,defendRadius=7,hitDelay=.32f;
 [Header("Escala visual")] public float catVisualScale=.55f,slimeVisualScale=.45f,bossVisualScale=.8f;
 [Header("Formacao e espaco")] public float roadWidth=4.7f,laneSpacing=1.55f,catRadius=.36f,slimeRadius=.36f,bossRadius=.7f,unitGap=.12f;
 [Header("Ondas automaticas")] public int slimeCountMultiplier=3; public int[] waveSizes={4,6,8,10,12}; public float initialDelay=12,interWaveDelay=5;
 [Header("Miniboss e expansao")] public int sectors=2; public float firstSectorEndX=36,bossHealth=180,bossDamage=9,bossHealthGrowth=1.5f;
 [Header("Teste infinito do Rei Slime")] public bool endlessKingMode=true;public int kingWaveBase=18,maxActiveSlimes=90;public float kingWaveGrowth=1.25f;public float groundSurfaceY=.04f;
 [Header("Defesas do Rei Slime")] public bool royalTowersEnabled=true;public int royalTowerLimit=4,royalTowerTypeLimit=2,royalTowerReward=15;
 public float royalFirstTowerDelay=20,royalTowerInterval=30,royalRebuildDelay=45,royalBuildTime=2,royalDefenseDepth=22,royalTowerSpacing=4.4f;
 public float royalArrowHealth=300,royalArrowRange=8,royalArrowDamage=16,royalArrowInterval=1.5f;
 public float royalBombHealth=420,royalBombRange=8.5f,royalBombDamage=6,royalBombInterval=3.8f,royalBombSplash=1.5f;
 [Header("Partida e taticas")] public int campaignInitialCoins=150;public float campaignInitialDelay=30,campaignInterWaveDelay=20,rallyReach=12,towerRefundFraction=.7f;
 public float fastSlimeHealth=.6f,fastSlimeSpeed=3.8f,tankSlimeHealth=2.6f,tankSlimeSpeed=1.75f;
 [Header("Cartas")] public float furyMultiplier=1.5f,furyDuration=6,furyCooldown=20,healAmount=25,healCooldown=15,cardRadius=4.5f;
}
}
