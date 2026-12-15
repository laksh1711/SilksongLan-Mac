using System;
using System.Collections.Generic;
using UnityEngine;
using GlobalEnums;
using Newtonsoft.Json;
namespace Steamworks;
public static partial class SteamAPI {
    sealed class Track {
        public Transform avatar;
        public DuelTarget box;
        public readonly List<Sample> samples=new(32);
        public float offset,time;
        public int last;
    }
    static readonly Track[] tracks={null,new(),new(),new(),new()};
    static bool[] votes=new bool[5];
    static bool theirs=>Array.FindAll(votes,x=>x).Length>(mine?1:0);
    static bool Duel=>Ready && mine && theirs;
    static void Forget(int id){
        var t=tracks[id];
        if(t.avatar)UnityEngine.Object.Destroy(t.avatar.gameObject);
        tracks[id]=new Track();
    }
    static void ClearDuel(){
        votes=new bool[5];mine=false;sent=0;
        for(int i=1;i<=4;i++)Forget(i);
    }
    public static void Position(int id,Transform avatar,Vector3 point){
        if(!avatar || !(point.sqrMagnitude<1e10f))return;
        var t=tracks[id];var q=t.samples;
        if(t.avatar!=avatar){
            t.avatar=avatar;
            var obj=new GameObject("PvP "+id);
            obj.SetActive(false);obj.transform.SetParent(avatar,false);
            obj.layer=(int)PhysLayers.ENEMIES;
            var box=obj.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(1.1f,2);
            t.box=obj.AddComponent<DuelTarget>();t.box.slot=id;
            q.Clear();
        }
        if(q.Count==0||packetClock-q[^1].time>.4f||(point-q[^1].point).sqrMagnitude>144){
            avatar.position=point;q.Clear();t.offset=Now-packetClock;t.time=packetClock-.055f;
        }else{
            if(packetClock<=q[^1].time)return;
            t.offset=Math.Min(t.offset+.00003f,Now-packetClock);
        }
        if(q.Count>=32)q.RemoveAt(0);
        q.Add(new Sample{time=packetClock,point=point});
    }
    public static void RenderPartner(){
        for(int i=1;i<=4;i++){
            var t=tracks[i];var q=t.samples;
            if(!t.avatar || q.Count==0)continue;
            bool enabled=Ready&&mine&&votes[i];
            if(t.box && t.box.gameObject.activeSelf!=enabled)t.box.gameObject.SetActive(enabled);
            t.time=Mathf.Max(t.time,Now-t.offset-.055f);
            while(q.Count>1 && q[1].time<=t.time)q.RemoveAt(0);
            t.avatar.position=q.Count==1?q[0].point:Vector3.Lerp(q[0].point,q[1].point,(t.time-q[0].time)/(q[1].time-q[0].time));
        }
    }
    static void SendVotes()=>SendWorld('V',JsonConvert.SerializeObject(votes));
    static void Vote(bool value){
        if(!Ready||mine==value)return;
        mine=value;
        if(Host){votes[1]=value;SendVotes();}
        else SendWorld('V',value?"1":"0");
    }
    internal static bool Strike(DuelTarget source){
        if(!Ready||!mine||!votes[source.slot]||!Playing||HeroController.instance.cState.dead)return false;
        string hit=source.slot+"|"+(++sent)+"|"+Room;
        if(Host)RouteHit(1,hit);else SendWorld('H',hit);
        return true;
    }
    static void RouteHit(int from,string message){
        var p=message.Split('|');
        if(p.Length!=3||!int.TryParse(p[0],out int to)||!Present(to)||from==to||!votes[from]||!votes[to])return;
        var hit=from+"|"+p[1]+"|"+p[2];
        if(to==1)ReceiveHit(hit);else seats[to].Send('H',hit);
    }
    static void ReceiveHit(string message){
        var p=message.Split('|');
        if(!Ready||!mine||!Playing||p.Length!=3||p[2]!=Room||!int.TryParse(p[0],out int from)||!Present(from)||!votes[from])return;
        var t=tracks[from];
        if(!t.avatar||!t.avatar.gameObject.activeInHierarchy||!int.TryParse(p[1],out int seq)||seq<=t.last)return;
        t.last=seq;
        var hero=HeroController.instance;
        if(hero.cState.dead||!hero.CanTakeDamage()||GameManager.instance.IsGamePaused())return;
        var side=t.avatar.position.x<hero.transform.position.x?CollisionSide.left:CollisionSide.right;
        int before=PlayerData.instance.health;
        duelDamage=true;
        try{hero.TakeDamage(t.avatar.gameObject,side,1,HazardType.ENEMY,DamagePropertyFlags.None);}
        finally{duelDamage=false;}
        Debug.Log("SilkLAN duel "+from+" to "+Local+" hp "+before+" -> "+PlayerData.instance.health);
    }
}
