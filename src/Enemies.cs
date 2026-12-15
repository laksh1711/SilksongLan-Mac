using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Steamworks;
namespace SilksongCoop;
static class EnemyStream {
    static float next,echo;
    public static void Publish(){
        float now=Time.realtimeSinceStartup;
        if(now<next)return;
        next=now+.015f;
        using var m=new MemoryStream(1024);
        using var w=new BinaryWriter(m);
        w.Write((byte)'E');w.Write(now);w.Write(SceneManager.GetActiveScene().name);
        foreach(var enemy in HealthManager.EnumerateActiveEnemies()){
            if(!enemy||enemy.GetIsDead())continue;
            var p=enemy.transform.position;
            w.Write(EnemyRegistry.GetOrAssignId(enemy.gameObject));
            w.Write(p.x);w.Write(p.y);w.Write(p.z);w.Write(enemy.hp);
        }
        SteamAPI.Enemies(m.ToArray());
    }
    public static void Receive(byte[] data){
        using var m=new MemoryStream(data,1,data.Length-1);
        using var r=new BinaryReader(m);
        float time=r.ReadSingle();
        string room=r.ReadString();
        if(room!=SceneManager.GetActiveScene().name)return;
        if(time>echo){echo=time+.5f;SteamAPI.Acknowledge(time.ToString("R",System.Globalization.CultureInfo.InvariantCulture));}
        while(m.Position<m.Length){
            var go=EnemyRegistry.FindById(r.ReadString(),room);
            var p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            int hp=r.ReadInt32();
            if(!go||!go.activeInHierarchy)continue;
            var hm=go.GetComponent<HealthManager>();
            if(!hm||hm.GetIsDead())continue;
            hm.hp=hp;
            var sync=go.GetComponent<LockTransformPosition>()??go.AddComponent<LockTransformPosition>();
            sync.Sample(p,time);
        }
    }
}
