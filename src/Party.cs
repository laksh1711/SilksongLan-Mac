using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
namespace Steamworks;
public static partial class SteamAPI {
    // Connections are assigned by the leader. Slot 1 always owns the world.
    sealed class Seat {
        public int id;
        public Link link;
        public string name,endpoint;
        public float until;
        public bool accepted,active,approve,reject;
        public void Send(char code,string value)=>link.Send(Control(code,value));
    }
    static readonly Seat[] seats=new Seat[5];
    static string[] names=new string[5];
    static readonly Queue<byte[]> inbox=new();
    public static int Local=1;
    public static int Count {get {int n=0;foreach(string s in names)if(s!=null)n++;return n;}}
    public static bool Present(int id)=>id>=1 && id<=4 && names[id]!=null;
    static byte[] Control(char code,string value)=>Encoding.UTF8.GetBytes("!"+code+value);
    static void Broadcast(byte[] bytes,int except=0,bool loading=false){
        if(!Host){Peer.Send(bytes);return;}
        for(int i=2;i<=4;i++){
            var seat=seats[i];
            if(seat==null || i==except || !(loading?seat.accepted:seat.active))continue;
            try{seat.link.Send(bytes);}catch(IOException){seat.reject=true;}
        }
    }
    static void SendWorld(char op,string value)=>Broadcast(Control(op,value),0,op=='P'||op=='N');
    static void Roster(){
        Online=Count>1;
        ready=false;
        foreach(var s in seats)if(s!=null && s.active)ready=true;
        SendWorld('N',JsonConvert.SerializeObject(names));
        SendVotes();
    }
    static void Drop(int id){
        var s=seats[id];if(s==null)return;
        seats[id]=null;s.link.Dispose();
        names[id]=null;votes[id]=false;Forget(id);
        if(s.accepted)Roster();
    }
    static void Accept(Seat s){
        if(!Playing || !s.approve)return;
        string json=Snapshot();
        if(!Online){
            previous=Flatten(Newtonsoft.Json.Linq.JObject.Parse(json));
            steps=null;sample=0;inbound.Clear();
        }
        s.accepted=true;names[s.id]=s.name;
        s.Send('A',s.id.ToString());
        s.Send('S',json);
        Roster();
        status="Party open";visible=Array.Exists(seats,x=>x!=null && x.name!=null && !x.accepted);
        if(Count==2)Entered();
        Debug.Log("SilkLAN accepted "+s.id+" "+s.name);
    }
    static void Entered()=>Callback<LobbyEnter_t>.Fire(new LobbyEnter_t{m_ulSteamIDLobby=1});
    static void SendGame(byte[] data){
        if(!Ready)return;
        var b=new byte[data.Length+6];
        b[0]=71;b[1]=(byte)Local;
        BitConverter.GetBytes(Now).CopyTo(b,2);data.CopyTo(b,6);
        Broadcast(b);
    }
    public static void Game(byte[] data)=>SendGame(data);
    static bool HasType(byte[] b,string type){
        return Encoding.UTF8.GetString(b,6,Math.Min(b.Length-6,96)).Contains("\"type\":\""+type+"\"");
    }
    static void Process(Seat s,byte[] b){
        if(b.Length==0)return;
        if(b[0]==71 && b.Length>6){
            if(!Ready)return;
            if(Host){
                if(!s.active)return;
                b[1]=(byte)s.id;
                if(HasType(b,"PlayerState"))Broadcast(b,s.id);
                else if(!HasType(b,"AttackRequest")&&!HasType(b,"ScenePresence")&&!HasType(b,"SceneEnter"))return;
            }
            if(Present(b[1]) && b[1]!=Local)inbox.Enqueue(b);
            return;
        }
        if(!Host && b[0]=='E'){if(Ready)EnemyFrame?.Invoke(b);return;}
        if(b.Length<2||b[0]!='!')throw new IOException("Invalid packet");
        char op=(char)b[1];string value=Encoding.UTF8.GetString(b,2,b.Length-2);
        if(Host){
            if(op=='R'&&!s.active){
                s.active=true;Roster();nextLocation=0;
                Debug.Log("SilkLAN ready "+s.id);return;
            }
            if(!s.active)return;
            if(op=='P')ReceiveProgress(value);
            if(op=='V'){votes[s.id]=value=="1";SendVotes();}
            if(op=='H')RouteHit(s.id,value);
            if(op=='K')Ack?.Invoke(s.id,value);
            return;
        }
        switch(op){
        case 'A':
            if(Online)throw new IOException("Already joined");
            Local=int.Parse(value);if(Local<2||Local>4)throw new IOException("Invalid slot");
            Online=true;visible=false;status="Joined";Entered();break;
        case 'S':
            if(!Online || startedWorld || Room!="Menu_Title" || !Isolated())throw new IOException("Use Join.command from title");
            var world=SaveDataUtility.DeserializeSaveData<SaveGameData>(value);
            if(world.playerData.version!=Application.version||world.sceneData==null)throw new IOException("Game versions differ");
            startedWorld=true;GameManager.instance.LoadGameFromUI(1,world);break;
        case 'N':
            var next=JsonConvert.DeserializeObject<string[]>(value);
            if(next.Length!=5)throw new IOException("Invalid roster");
            for(int i=1;i<=4;i++)if(names[i]!=next[i])Forget(i);
            names=next;break;
        case 'P':ReceiveProgress(value);break;
        case 'L':LocationUpdate(value);break;
        case 'V':votes=JsonConvert.DeserializeObject<bool[]>(value);break;
        case 'H':ReceiveHit(value);break;
        }
    }
    public static Action<byte[]> EnemyFrame;
    public static Action<int,string> Ack;
    public static void Acknowledge(string value)=>SendWorld('K',value);
    public static void Enemies(byte[] data){
        for(int i=2;i<=4;i++)if(seats[i]?.active==true)seats[i].link.Latest=data;
    }
    // Flush combat events in the frame they are generated, before replaceable movement.
    public static void Flush(){
        if(Host){
            foreach(var s in seats)if(s!=null)try{s.link.Pump(false);}catch(Exception){s.reject=true;}
        }else if(Peer!=null)try{Peer.Pump(false);}catch(Exception ex){Fail(ex.Message);}
    }
    static void Tick(){
        bool beat=Now>=heartbeat;
        if(beat)heartbeat=Now+3;
        if(Host){
            if(server.Pending()){
                var sock=server.AcceptSocket();
                int id=2;while(id<=4 && seats[id]!=null)id++;
                if(id>4)sock.Close();
                else seats[id]=new Seat{id=id,link=new Link(sock),endpoint=sock.RemoteEndPoint.ToString(),until=Now+60};
            }
            for(int i=2;i<=4;i++){
                var s=seats[i];if(s==null)continue;
                try{
                    if(s.reject||Now>s.until){Drop(i);continue;}
                    if(beat&&s.accepted)s.link.Send(Array.Empty<byte>());
                    s.link.Pump();
                    while(s.link.Incoming.Count>0){
                        var b=s.link.Incoming.Dequeue();
                        if(s.name==null){
                            var hello=Encoding.UTF8.GetString(b);
                            if(b.Length>60||!hello.StartsWith(Version,StringComparison.Ordinal))throw new IOException("Version mismatch");
                            s.name=Clean(hello.Substring(Version.Length));
                            if(s.name=="")throw new IOException("Missing name");
                            visible=true;continue;
                        }
                        if(!s.accepted)throw new IOException("Pending approval");
                        s.until=Now+100;Process(s,b);
                    }
                    if(!s.accepted && s.name!=null)Accept(s);
                }catch(Exception e){Debug.LogWarning("Party slot "+i+" "+e);Drop(i);}
            }
        }else{
            if(connecting!=null){
                if(Now>deadline)throw new TimeoutException();
                if(!connecting.IsCompleted)return;
                joining.EndConnect(connecting);connecting=null;
                Peer=new Link(joining.Client);deadline=Now+65;Peer.Send(Encoding.UTF8.GetBytes(Version+Name));
                status="Waiting for approval";
            }
            if(Peer==null)return;
            if(Now>deadline)throw new TimeoutException();
            if(beat && Online)Peer.Send(Array.Empty<byte>());
            Peer.Pump();
            // Retain the newest movement snapshot if multiple ticks arrived together.
            byte[] newest=null;
            foreach(var frame in Peer.Incoming)if(frame.Length>0&&frame[0]=='E')newest=frame;
            while(Peer.Incoming.Count>0){
                var frame=Peer.Incoming.Dequeue();
                deadline=Now+100;
                if(frame.Length>0&&frame[0]=='E'&&frame!=newest)continue;
                Process(null,frame);
            }
        }
        if(Online){
            if(ready && Room=="Menu_Title"){Fail("World closed");return;}
            Exchange();
        }
    }
    static void PartyUI(){
        if(Host)GUILayout.Label("IPv4 "+localIP);
        GUILayout.Label("Party "+Count+"/4");
        for(int i=1;i<=4;i++){
            if(Present(i))GUILayout.Label(i+"   "+names[i]+(i==Local?" (you)":"")+(votes[i]?"  • PvP":""));
            var s=seats[i];if(s==null||s.accepted||s.name==null)continue;
            GUILayout.Label(s.name+" • "+s.endpoint);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Accept"))s.approve=true;
            if(GUILayout.Button("Decline"))s.reject=true;
            GUILayout.EndHorizontal();
        }
    }
}
