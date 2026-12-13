using System;
using UnityEngine;
namespace Catower {
public enum TowerRole { Damage, Control, Support }
public enum UpgradePath { None, A, B }
public sealed class TowerDefinition {
 public BuildingKind kind;public string name,description,asset,pathA,pathB,detailA,detailB;public TowerRole role;public Color color;public int cost;public float damage,range,interval,health,armor;
 public TowerDefinition(BuildingKind k,string n,string d,string a,TowerRole r,string hex,int c,float hit,float reach,float seconds,float hp,string pa,string pb,string da,string db,float defense=0){kind=k;name=n;description=d;asset=a;role=r;ColorUtility.TryParseHtmlString("#"+hex,out color);cost=c;damage=hit;range=reach;interval=seconds;health=hp;armor=defense;pathA=pa;pathB=pb;detailA=da;detailB=db;}
}
public sealed class TowerProfile {
 public float damage,range,interval,health,armor,splash,burn,poison,slow,slowSeconds,vulnerability,heal,shield,haste,guard;public int chains=1,volley=1,pierce=1;public bool beam;public float thorn;
}
public static class TowerCatalog {
 public static readonly TowerDefinition[] All={
 new TowerDefinition(BuildingKind.ArrowTower,"Flechas","Alvo único. Escolha alcance ou várias flechas.","",TowerRole.Damage,"C99564",75,16,9,1,180,"Olho de lince","Chuva de flechas","Mais dano e alcance.","Dispara em vários alvos."),
 new TowerDefinition(BuildingKind.BombTower,"Bombas","Explosões contra grupos. Disparo lento.","",TowerRole.Damage,"A779B9",100,28,10,2.6f,220,"Grande explosão","Estilhaços","Amplia a área da explosão.","Mais dano e maior cadência."),
 new TowerDefinition(BuildingKind.EmberTower,"Brasa de Bigode","Fogo em área e queimadura por 3 s.","Brasa_Bigode",TowerRole.Damage,"F08F58",110,12,8,1.8f,160,"Fogueira","Meteoro","Queimadura mais intensa.","Explosão maior e impacto forte."),
 new TowerDefinition(BuildingKind.FrostTower,"Cristal de Geada","Reduz a velocidade; não paralisa completamente.","Cristal_Geada",TowerRole.Control,"8FCEDB",95,6,8,1.7f,160,"Nevasca","Estilhaço glacial","Lentidão mais forte e duradoura.","Troca parte do controle por dano."),
 new TowerDefinition(BuildingKind.StormTower,"Novelo Trovejante","Relâmpagos saltam entre inimigos próximos.","Novelo_Trovao",TowerRole.Damage,"D5BBF0",135,15,8.5f,1.8f,170,"Tempestade","Sobrecarga","Mais saltos por disparo.","Descarga forte em poucos alvos."),
 new TowerDefinition(BuildingKind.CatnipTower,"Jardim de Catnip","Veneno por 4 s. Combina com dano direto.","Jardim_Catnip",TowerRole.Control,"9CCB88",90,4,8,1.5f,170,"Erva brava","Pó encantado","Veneno mais forte.","Alvos recebem mais dano de toda a guarda."),
 new TowerDefinition(BuildingKind.MoonTower,"Farol Lunar","Feixe de luar; dano extra contra chefes.","Farol_Lunar",TowerRole.Damage,"E8DEAC",145,32,11,2.5f,160,"Lua cheia","Lua crescente","Aumenta dano e alcance.","Feixes mais rápidos."),
 new TowerDefinition(BuildingKind.ScratchTower,"Arranhador Guardião","Curto alcance. Atrai slimes e revida golpes.","Arranhador_Guardiao",TowerRole.Damage,"D7AB79",80,14,4.5f,.9f,360,"Fortaleza","Garras afiadas","Mais vida e armadura para resistir.","Revida com mais dano." , .15f),
 new TowerDefinition(BuildingKind.PurrTower,"Sino do Ronrom","Cura gatos e torres próximos; não ataca.","Sino_Ronrom",TowerRole.Support,"E8B1C4",120,0,6,2,170,"Canção de cura","Ritmo felino","Cura mais vida por pulso.","Acelera ataques de gatos e torres."),
 new TowerDefinition(BuildingKind.TideTower,"Aquário de Marés","Ondas em área desaceleram os slimes.","Aquario_Mares",TowerRole.Control,"78BEC4",115,9,8,2,190,"Maré alta","Água encantada","Área maior e lentidão duradoura.","Aumenta o dano recebido pelos alvos."),
 new TowerDefinition(BuildingKind.LaserTower,"Observatório de Laser","Raio atravessa inimigos alinhados ao alvo.","Observatorio_Laser",TowerRole.Damage,"EB9BBA",155,22,11,2.4f,150,"Prisma","Foco vermelho","Atravessa mais alvos em linha.","Concentra o raio em um único alvo."),
 new TowerDefinition(BuildingKind.LivesTower,"Totem de Nove Vidas","Escudo temporário para gatos e torres próximos.","Totem_NoveVidas",TowerRole.Support,"B3CFA2",125,0,6,3,200,"Guardião ancestral","Vida renovada","Escudo maior e armadura de apoio.","Escudo menor com regeneração por pulso.")
 };
 public static TowerDefinition Get(BuildingKind kind)=>Array.Find(All,d=>d.kind==kind);
 public static bool IsTower(BuildingKind kind)=>Get(kind)!=null;
 public static TowerProfile Profile(BuildingKind kind,int level,UpgradePath path,BattleSettings rules){var d=Get(kind);if(d==null)return new TowerProfile();int step=Mathf.Clamp(level,1,3)-1;bool a=path==UpgradePath.A,b=path==UpgradePath.B;var p=new TowerProfile{damage=d.damage,range=d.range,interval=d.interval,health=d.health*(1+step*.5f),armor=d.armor+step*.05f};
 if(kind==BuildingKind.ArrowTower){p.damage=rules.arrowTowerDamage;p.range=rules.arrowTowerRange;p.interval=rules.arrowTowerInterval;}
 if(kind==BuildingKind.BombTower){p.damage=rules.bombTowerDamage;p.range=rules.bombTowerRange;p.interval=rules.bombTowerInterval;p.splash=rules.bombSplashRadius;}
 p.damage*=1+step*.35f;
 switch(kind){
 case BuildingKind.ArrowTower:if(a){p.damage*=1+step*.2f;p.range+=step*1.5f;}if(b){p.volley=1+step;p.interval*=1-step*.1f;}break;
 case BuildingKind.BombTower:if(a)p.splash+=step*.8f;if(b){p.damage*=1+step*.25f;p.interval*=1-step*.12f;}break;
 case BuildingKind.EmberTower:p.splash=1.4f+(b?step*.6f:0);p.burn=4+(a?step*5:step*2);if(b)p.damage*=1+step*.25f;break;
 case BuildingKind.FrostTower:p.splash=1+(a?step*.4f:0);p.slow=a?.35f+step*.15f:.35f;p.slowSeconds=2+(a?step:0);if(b){p.damage*=1+step*1.5f;p.interval*=1-step*.1f;}break;
 case BuildingKind.StormTower:p.chains=3+(a?step*2:0);if(b){p.chains=2;p.damage*=1+step*.65f;}break;
 case BuildingKind.CatnipTower:p.poison=5+(a?step*5:step*1.5f);if(b)p.vulnerability=step*.12f;break;
 case BuildingKind.MoonTower:p.damage*=1+(a?step*.35f:0);p.range+=a?step:0;if(b)p.interval*=1-step*.23f;break;
 case BuildingKind.ScratchTower:p.thorn=4+(b?step*10:step*2);if(a){p.health+=step*160;p.armor+=step*.1f;}if(b)p.damage*=1+step*.35f;break;
 case BuildingKind.PurrTower:p.heal=8+(a?step*8:step*2);if(b)p.haste=step*.15f;p.range+=step*.5f;break;
 case BuildingKind.TideTower:p.splash=2+(a?step*.65f:0);p.slow=.2f+(a?step*.1f:0);p.slowSeconds=2.5f+(a?step*.5f:0);if(b)p.vulnerability=step*.15f;break;
 case BuildingKind.LaserTower:p.beam=true;p.pierce=b?1:3+step*2;if(b)p.damage*=1+step*.7f;break;
 case BuildingKind.LivesTower:p.shield=16+(a?step*14:step*4);if(a)p.guard=step*.1f;if(b)p.heal=step*7;p.range+=step*.5f;break;
 }
 p.armor=Mathf.Clamp(p.armor,0,.65f);return p;}
}
}
