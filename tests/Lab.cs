using System;
using System.IO;
using UnityEngine;
using GlobalEnums;
namespace Steamworks;
public static partial class SteamAPI {
 static float tick,title,stage,report;
 static int phase;
 static void Log(string s)=>Debug.Log("TRIAL "+Now+" "+Local+" "+s);
 static SaveGameData LoadCopy(string f)=>SaveDataUtility.DeserializeSaveData<SaveGameData>(GameManager.instance.GetJsonForSaveBytes(File.ReadAllBytes(root+"/"+f)));
 static int ProgressCount(PlayerData pd){
  int n=0;for(int i=1;i<=4;i++)if(pd.QuestCompletionData.GetData("SilkTest"+i).IsCompleted)n++;return n;
 }
 static partial void Trial(){
  if(Now<tick)return;tick=Now+.25f;
  if(!Isolated())return;
  var gm=GameManager.instance;
  int avatars=0;
  foreach(var t in tracks)if(t!=null&&t.avatar&&t.avatar.gameObject.activeInHierarchy)avatars++;
  if(Now>report){report=Now+3;Log($"{Room} {phase} ready={Ready} count={Count} avatars={avatars} {status}");}
  if(Room=="Menu_Title"&&phase==0){
   if(title==0){title=Now;QualitySettings.vSyncCount=0;Application.targetFrameRate=40;Application.runInBackground=true;}
   if(Now-title<5)return;
   phase=1;
   if(!Guest){
    var data=LoadCopy("test.dat");
    data.playerData.defeatedMossMother=false;
    data.playerData.encounteredMossMother=true;
    data.sceneData.PersistentBools.SetValue(new PersistentItemData<bool>{SceneName="Tut_03",ID="Battle Scene",Value=false});
    gm.LoadGameFromUI(1,data);
    Ack=(id,v)=>Log("echo "+id+" "+(Now-float.Parse(v,System.Globalization.CultureInfo.InvariantCulture))*1000);
   }
  }
  if(phase==1&&!Guest&&Playing){Create();phase=2;}
  if(phase==1&&Guest&&joining==null&&!Online&&Room=="Menu_Title"&&Now-title>16)Join("127.0.0.1");
  if(Host)foreach(var s in seats)if(s!=null&&s.name!=null&&s.endpoint.StartsWith("127.0.0.1:"))s.approve=true;
  if(!Ready||!Playing||Count!=4)return;
  var pd=PlayerData.instance;var hero=HeroController.instance;
  if(phase<3&&avatars==3){
   phase=3;Vote(true);
   pd.QuestCompletionData.SetData("SilkTest"+Local,QuestCompletionData.Completed);
   Log("start hp="+pd.health);
  }
  if(phase==3&&votes[1]&&votes[2]&&votes[3]&&votes[4]){phase=4;stage=Now;}
  float age=Now-stage;
  if((phase==4&&age>4)||(phase==5&&age>9)){
   int to=Local%4+1;Log("strike "+to+" hp="+pd.health+" quests="+ProgressCount(pd));
   HitTaker.Hit(tracks[to].box.gameObject,new HitInstance{Source=hero.gameObject,AttackType=phase==4?AttackTypes.Spell:AttackTypes.Nail,IsHeroDamage=true,DamageDealt=50,Multiplier=1f});
   phase++;
  }
  if(phase==6&&age>14){
   phase=7;Vote(false);Log("after hp="+pd.health+" quests="+ProgressCount(pd));
   if(Host)gm.BeginSceneTransition(new GameManager.SceneLoadInfo{SceneName="Tut_03",EntryGateName="top1",WaitForSceneTransitionCameraFade=true});
  }
  if(Room!="Tut_03")return;
  if(phase<8){stage=Now;phase=8;return;}
  if(age>6&&age<15)hero.transform.position=new Vector3(40+2*(int)(age-6),17.6f,0);
  if(age>15&&phase==8&&age>16+Local*2){
   foreach(var e in HealthManager.EnumerateActiveEnemies())if(e&&e.name=="Mossbone Mother"){
    Log("boss "+e.hp+" "+e.transform.position+" avatars="+avatars);
    if(e.transform.position.y>50)break;
    e.Hit(new HitInstance{Source=hero.gameObject,AttackType=AttackTypes.Nail,IsHeroDamage=true,DamageDealt=20,Multiplier=1f,IsFirstHit=true});
    Log("post "+e.hp);if(!Host||age<25)phase=9;else tick=Now+2;break;
   }
  }
  if(Host&&phase==9&&age>26&&!pd.defeatedMossMother)phase=8;
  if(phase<=9&&pd.defeatedMossMother){
   Log("victory quests="+ProgressCount(pd));phase=10;stage=Now;
  }
  if(phase==10&&Now-stage>4){
   phase=11;if(Host)gm.SaveGame(ok=>{var p=LoadCopy("default/user1.dat").playerData;Log("saved "+ok+" victory="+p.defeatedMossMother+" quests="+ProgressCount(p));});
  }
 }
}
