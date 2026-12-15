using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using GlobalEnums;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyVersion("0.0.0.0")]
namespace Steamworks;

public sealed class Link : IDisposable
{
	private const int Limit = 2097152;

	private readonly Socket socket;

	private readonly Queue<byte[]> outgoing = new Queue<byte[]>();

	private readonly byte[] buffer = new byte[2097156];

	private int start;

	private int used;

	private int queued;

	public readonly Queue<byte[]> Incoming = new Queue<byte[]>();

	public Link(Socket s)
	{
		socket = s;
		s.NoDelay = true;
		s.Blocking = false;
	}

	public void Send(byte[] data, bool game = false)
	{
		int num = data.Length + (game ? 5 : 0);
		if (num > 2097152 || queued + data.Length > 8388608 || outgoing.Count > 2048)
		{
			throw new IOException("Party connection overloaded");
		}
		byte[] array = new byte[num + 4];
		BitConverter.GetBytes(num).CopyTo(array, 0);
		if (game)
		{
			array[4] = 71;
			BitConverter.GetBytes(Time.realtimeSinceStartup).CopyTo(array, 5);
		}
		data.CopyTo(array, (!game) ? 4 : 9);
		outgoing.Enqueue(array);
		queued += array.Length;
	}

	public byte[] Latest;
    public void Pump(bool read=true)
	{
		try
		{
			for (int i = 0; i < 256; i++)
			{
				if(outgoing.Count==0 && Latest!=null){Send(Latest);Latest=null;}
                if (outgoing.Count <= 0)
				{
					break;
				}
				if (!socket.Poll(0, SelectMode.SelectWrite))
				{
					break;
				}
				byte[] array = outgoing.Peek();
				int num = socket.Send(array, start, array.Length - start, SocketFlags.None);
				if (num == 0)
				{
					throw new IOException("Disconnected");
				}
				queued -= num;
				start += num;
				if (start == array.Length)
				{
					outgoing.Dequeue();
					start = 0;
				}
			}
			if(!read)return;
            for (int j = 0; j < 16; j++)
			{
				if (!socket.Poll(0, SelectMode.SelectRead))
				{
					break;
				}
				int num2 = socket.Receive(buffer, used, buffer.Length - used, SocketFlags.None);
				if (num2 == 0)
				{
					throw new IOException("Party closed");
				}
				used += num2;
				int k;
				int num3;
				for (k = 0; used - k >= 4; k += num3 + 4)
				{
					num3 = BitConverter.ToInt32(buffer, k);
					if (num3 < 0 || num3 > 2097152 || Incoming.Count >= 2048)
					{
						throw new IOException("Invalid party frame");
					}
					if (used - k - 4 < num3)
					{
						break;
					}
					byte[] array2 = new byte[num3];
					Buffer.BlockCopy(buffer, k + 4, array2, 0, num3);
					Incoming.Enqueue(array2);
				}
				if (k > 0)
				{
					used -= k;
					Buffer.BlockCopy(buffer, k, buffer, 0, used);
				}
			}
		}
		catch (SocketException ex)
		{
			if (ex.SocketErrorCode != SocketError.WouldBlock)
			{
				throw;
			}
		}
	}

	public void Dispose()
	{
		socket.Close();
	}
}
public static partial class SteamAPI
{
	private struct Sample
	{
		public float time;

		public Vector3 point;
	}

	private class Location
	{
		public string scene;

		public string gate;

		public float x;

		public float y;

		public float z;
	}

	private class Beacon
	{
		public string Name;

		public float Until;
	}

	private static string root = Environment.GetEnvironmentVariable("SILK_PRIVATE_WORLD");

	internal static float packetClock;
    private static bool mine;

	private static bool duelDamage;

	private static int sent;

	private static int received;

	private static Location leader;

	private static float nextLocation;

	private static bool placing;

	private static bool guestDied;

	private static bool startedWorld;

	private static bool ready;

	private static string loadedRoom;

	private static readonly HashSet<string> personal = new HashSet<string>("HeroCorpseMoneyPool IsSilkSpoolBroken isInvincible FisherWalkerTimer FisherWalkerIdleTimeLeft LastSetFieldName version RevisionBreak date profileID playTime permadeathMode PreMemoryState HasStoredMemoryState health healthBlue prevHealth silk silkParts atBench mapZone hazardRespawnFacing HeroCorpseScene HeroDeathScenePos HeroDeathSceneSize HeroCorpseMarkerGuid HeroCorpseType CurrentCrestID PreviousCrestID dreamReturnScene respawnScene respawnMarkerName respawnType".Split(' '));

	private static readonly Dictionary<string, FieldInfo> shared = SharedFields();

	private static Dictionary<string, JToken> previous;

	private static readonly Queue<JObject> inbound = new Queue<JObject>();

	private static float sample;

	private static readonly FieldInfo serializerField = AccessTools.Field(typeof(SaveDataUtility), "_serializer");

	private static readonly FieldInfo rocksField = AccessTools.Field(typeof(SceneData), "geoRocks");

	private static readonly Dictionary<string, FieldInfo> sceneMaps = new Dictionary<string, FieldInfo>();

	private static Dictionary<string, JToken> scanning;

	private static IEnumerator<int> steps;

	private static readonly JsonConverter[] converters = new JsonConverter[1]
	{
		new Coordinates()
	};

	private const string Version = "SilkLAN5/";

	private const int Port = 7777;

	public static string Name = "Player " + Guid.NewGuid().ToString("N").Substring(0, 4);

	public static bool Host;

	public static bool Online;

	public static Link Peer;

	private static UdpClient udp;

	private static string localIP = "";

	private static IPEndPoint target = new IPEndPoint(IPAddress.Broadcast, 7778);

	private static TcpListener server;

	private static TcpClient joining;

	private static IAsyncResult connecting;

	private static string status = "Load a save on each Mac, then create or join.";

	private static string address = "";

	private static string remote = "";

	private static string request = "";

	private static string discovery = "";

	private static bool visible = true;

	private static bool leave;

	private static bool accept;

	private static bool jump;

	private static bool follow = true;

	private static bool cursorWasVisible;

	private static bool showing;

	private static float announce;

	private static float deadline;

	private static float heartbeat;

	private static float stable;

	private static float nextTravel;

	private static string destination = "";

	private static Dictionary<string, Beacon> rooms = new Dictionary<string, Beacon>();

	private static bool reopen;

	private static bool returning;

	private static Vector2 scroll;

	private static bool Guest
	{
		[CompilerGenerated]
		get
		{
			return !string.IsNullOrEmpty(root) && Environment.GetEnvironmentVariable("SILK_LAB") != "host";
		}
	}

	private static string Room
	{
		[CompilerGenerated]
		get
		{
			return SceneManager.GetActiveScene().name;
		}
	}

	private static bool Playing
	{
		[CompilerGenerated]
		get
		{
			return (bool)HeroController.instance && (bool)GameManager.instance && GameManager.instance.IsGameplayScene() && !GameManager.instance.IsInSceneTransition && HeroController.instance.gameObject.activeInHierarchy;
		}
	}

	public static bool Ready
	{
		[CompilerGenerated]
		get
		{
			return Online && ready;
		}
	}

	private static float Now
	{
		[CompilerGenerated]
		get
		{
			return Time.realtimeSinceStartup;
		}
	}

	private static bool Isolated()
	{
		if (string.IsNullOrEmpty(root) || Environment.GetEnvironmentVariable("SILK_REDIRECTED") != root)
		{
			return false;
		}
		DesktopPlatform desktopPlatform = UnityEngine.Object.FindFirstObjectByType<DesktopPlatform>();
		if (!desktopPlatform)
		{
			return false;
		}
		return AccessTools.Field(typeof(DesktopPlatform), "saveDirPath").GetValue(desktopPlatform) is string path && Path.GetFullPath(path).StartsWith(Path.GetFullPath(root) + "/", StringComparison.Ordinal);
	}

	private static string Snapshot()
	{
		return SaveDataUtility.SerializeSaveData(new SaveGameData(PlayerData.instance, SceneData.instance));
	}

    static partial void Trial();
	private static void WorldTick()
	{
	}

	private static void InstallDuel()
	{
		new Harmony("silklan.duel").Patch(AccessTools.Method(typeof(PlayerData), "TakeHealth", new Type[3]
		{
			typeof(int),
			typeof(bool),
			typeof(bool)
		}), new HarmonyMethod(typeof(SteamAPI), "ClampDamage"));
	}

	private static void ClampDamage(ref int __0)
	{
		if (duelDamage && __0 > 0)
		{
			__0 = 1;
		}
	}

	private static void Travel()
	{
		GameManager instance = GameManager.instance;
		HeroController instance2 = HeroController.instance;
		if (Host)
		{
			if (!(Now < nextLocation))
			{
				nextLocation = Now + 0.4f;
				Vector3 position = instance2.transform.position;
				SendWorld('L', Encode(new Location
				{
					scene = Room,
					gate = instance.entryGateName,
					x = position.x,
					y = position.y,
					z = position.z
				}));
			}
		}
		else
		{
			if (leader == null || instance.IsGamePaused() || Time.timeScale <= 0f)
			{
				return;
			}
			if (placing && Room == leader.scene)
			{
				instance2.transform.position = new Vector3(leader.x, leader.y, leader.z);
				placing = false;
				UnityEngine.Debug.Log("SilkLAN arrived " + Room);
			}
			if (Now < nextTravel || Now < stable || (!jump && (!follow || (nextTravel != 0f && Room == leader.scene))))
			{
				return;
			}
			jump = false;
			if (Room != leader.scene)
			{
				if (!Regex.IsMatch(leader.scene, "^[A-Za-z0-9_ ()-]{1,100}$"))
				{
					return;
				}
				UnityEngine.Debug.Log("SilkLAN entering " + leader.scene + " via " + leader.gate);
				instance.BeginSceneTransition(new GameManager.SceneLoadInfo
				{
					SceneName = leader.scene,
					EntryGateName = leader.gate,
					WaitForSceneTransitionCameraFade = true,
					AlwaysUnloadUnusedAssets = true
				});
			}
			placing = true;
			nextTravel = Now + 5f;
		}
	}

	private static void LocationUpdate(string json)
	{
		if (Host)
		{
			return;
		}
		Location location = JsonConvert.DeserializeObject<Location>(json);
		if (!string.IsNullOrEmpty(location.scene) && !location.scene.StartsWith("Menu") && !location.scene.StartsWith("Pre_") && Mathf.Abs(location.x) + Mathf.Abs(location.y) + Mathf.Abs(location.z) < 100000f)
		{
			if (destination != location.scene)
			{
				destination = location.scene;
				stable = Now + 1f;
			}
			leader = location;
		}
	}

	private static void Exchange(){
        if (!Host && startedWorld && !ready && Room != "Menu_Title" && Playing)
		{
			ready = true;
			SendWorld('R', "");
		}
		if (ready && Guest && (bool)HeroController.instance && (HeroController.instance.cState.dead || PlayerData.instance.health <= 0))
		{
			guestDied = true;
			steps = null;
		}
		if (!ready || !Playing || HeroController.instance.cState.dead || PlayerData.instance.health <= 0 || GameManager.instance.RespawningHero)
		{
			return;
		}
		if (guestDied)
		{
			PlayerData instance = PlayerData.instance;
			if (previous != null && previous.TryGetValue("geo", out var value))
			{
				instance.geo = (int)value;
			}
			instance.HeroCorpseMoneyPool = 0;
			previous = null;
			steps = null;
			sample = 0f;
			guestDied = false;
			nextTravel = 0f;
			UnityEngine.Debug.Log("SilkLAN guest respawn geo=" + instance.geo);
		}
		if (loadedRoom != Room)
		{
			loadedRoom = Room;
			UnityEngine.Debug.Log("SilkLAN active " + Room);
		}
		Travel();
		Progress();
	}

	private static Dictionary<string, FieldInfo> SharedFields()
	{
		Dictionary<string, FieldInfo> dictionary = new Dictionary<string, FieldInfo>();
		FieldInfo[] fields = typeof(PlayerData).GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo fieldInfo in fields)
		{
			if (!fieldInfo.IsInitOnly && !fieldInfo.IsNotSerialized && !personal.Contains(fieldInfo.Name))
			{
				dictionary[fieldInfo.Name] = fieldInfo;
			}
		}
		return dictionary;
	}

	private static string SceneKey(string group, JToken item)
	{
		return group + "/" + (string?)item["SceneName"] + "/" + (string?)item["ID"];
	}

	private static Dictionary<string, JToken> Flatten(JObject obj)
	{
		Dictionary<string, JToken> dictionary = new Dictionary<string, JToken>();
		foreach (JProperty item in ((JObject)obj["playerData"]).Properties())
		{
			if (!shared.ContainsKey(item.Name))
			{
				continue;
			}
			if ((item.Value as JObject)?["savedData"] is JArray jArray && shared[item.Name].FieldType.GetMethod("SetData") != null)
			{
				foreach (JToken item2 in jArray)
				{
					dictionary["@" + item.Name + "/" + (string?)item2["Name"]] = item2;
				}
			}
			else
			{
				dictionary[item.Name] = item.Value;
			}
		}
		foreach (JProperty item3 in ((JObject)obj["sceneData"]).Properties())
		{
			if (!(item3.Value["serializedList"] is JArray jArray2))
			{
				continue;
			}
			foreach (JToken item4 in jArray2)
			{
				dictionary[SceneKey(item3.Name, item4)] = item4;
			}
		}
		return dictionary;
	}

	private static bool Equivalent(JToken a, JToken b)
	{
		if (JToken.DeepEquals(a, b))
		{
			return true;
		}
		if (a == null || b == null || a.Type != b.Type)
		{
			return false;
		}
		if (a.Type == JTokenType.Float)
		{
			return ((float)a).Equals((float)b);
		}
		object obj = a as JObject;
		JObject jObject = default;
		if (obj != null)
		{
			jObject = (JObject)obj;
			obj = jObject;
		}
		if (obj != null)
		{
			object obj2 = b as JObject;
			JObject jObject2 = default;
			if (obj2 != null)
			{
				jObject2 = (JObject)obj2;
				obj2 = jObject2;
			}
			if (obj2 != null && jObject.Count == jObject2.Count)
			{
				foreach (JProperty item in jObject.Properties())
				{
					if (!Equivalent(item.Value, jObject2[item.Name]))
					{
						return false;
					}
				}
				return true;
			}
		}
		object obj3 = a as JArray;
		JArray jArray = default;
		if (obj3 != null)
		{
			jArray = (JArray)obj3;
			obj3 = jArray;
		}
		if (obj3 != null)
		{
			object obj4 = b as JArray;
			JArray jArray2 = default;
			if (obj4 != null)
			{
				jArray2 = (JArray)obj4;
				obj4 = jArray2;
			}
			if (obj4 != null && jArray.Count == jArray2.Count)
			{
				for (int i = 0; i < jArray.Count; i++)
				{
					if (!Equivalent(jArray[i], jArray2[i]))
					{
						return false;
					}
				}
				return true;
			}
		}
		return false;
	}

	private static void ReceiveProgress(string json)
	{
		if (inbound.Count >= 32)
		{
			throw new IOException("Progress queue overflow");
		}
		inbound.Enqueue(JObject.Parse(json));
	}

	private static void ApplyEntry(string key, JToken value)
	{
		int num = key.IndexOf('/');
		string key2 = key.Substring(1, num - 1);
		string text = key.Substring(num + 1);
		if (text != (string?)value["Name"] || !shared.ContainsKey(key2))
		{
			throw new IOException("Invalid entry");
		}
		FieldInfo fieldInfo = shared[key2];
		object value2 = fieldInfo.GetValue(PlayerData.instance);
		MethodInfo method = fieldInfo.FieldType.GetMethod("SetData");
		if (method == null || value2 == null)
		{
			throw new IOException("Missing named collection");
		}
		Type parameterType = method.GetParameters()[1].ParameterType;
		object obj = value["Data"].ToObject(parameterType);
		method.Invoke(value2, new object[2] { text, obj });
	}

	private static void ApplyScene(string key, JToken value)
	{
		string text = key.Split('/')[0];
		if (key != SceneKey(text, value))
		{
			throw new IOException("Invalid persistent item");
		}
		SceneData instance = SceneData.instance;
		switch (text)
		{
		case "persistentBools":
			instance.PersistentBools.SetValue(value.ToObject<PersistentItemData<bool>>());
			break;
		case "persistentInts":
			instance.PersistentInts.SetValue(value.ToObject<PersistentItemData<int>>());
			break;
		case "geoRocks":
			instance.SaveMyState(new GeoRockData
			{
				id = (string?)value["ID"],
				sceneName = (string?)value["SceneName"],
				hitsLeft = (int)value["Value"]
			});
			break;
		default:
			throw new IOException("Invalid world field");
		}
	}

	private static void Progress()
	{
		if (steps == null && Now < sample && inbound.Count == 0)
		{
			return;
		}
		Dictionary<string, JToken> dictionary = Capture();
		if (dictionary == null)
		{
			return;
		}
		sample = Now + 0.75f;
		if (previous == null)
		{
			previous = dictionary;
		}
		JObject jObject = new JObject();
		foreach (KeyValuePair<string, JToken> item in dictionary)
		{
			previous.TryGetValue(item.Key, out var value);
			if (!Equivalent(value, item.Value))
			{
				jObject[item.Key] = ((!Host) ? new JArray(value ?? JValue.CreateNull(), item.Value) : item.Value);
			}
		}
		while (inbound.Count > 0)
		{
			JObject jObject2 = inbound.Dequeue();
			JObject jObject3 = new JObject();
			foreach (JProperty item2 in jObject2.Properties())
			{
				string name = item2.Name;
				JToken jToken = item2.Value;
				dictionary.TryGetValue(name, out var value2);
				if (Host)
				{
					if (!(jToken is JArray) || ((JArray)jToken).Count != 2)
					{
						throw new IOException("Invalid proposal");
					}
					if (!Equivalent(value2 ?? JValue.CreateNull(), jToken[0]))
					{
						if (value2 != null)
						{
							jObject[name] = value2;
						}
						continue;
					}
					jToken = (jObject[name] = jToken[1]);
				}
				else
				{
					jObject.Remove(name);
				}
				if (Equivalent(value2, jToken))
				{
					continue;
				}
				if (shared.ContainsKey(name))
				{
					jObject3[name] = jToken;
				}
				else if (name.StartsWith("@"))
				{
					ApplyEntry(name, jToken);
				}
				else
				{
					if (!name.Contains("/"))
					{
						throw new IOException("Unknown progress field");
					}
					ApplyScene(name, jToken);
				}
				dictionary[name] = jToken;
			}
			if (!jObject3.HasValues)
			{
				continue;
			}
			PlayerData obj = SaveDataUtility.DeserializeSaveData<PlayerData>(jObject3.ToString(Formatting.None));
			foreach (JProperty item3 in jObject3.Properties())
			{
				FieldInfo fieldInfo = shared[item3.Name];
				fieldInfo.SetValue(PlayerData.instance, fieldInfo.GetValue(obj));
			}
		}
		previous = dictionary;
		if (jObject.HasValues)
		{
			SendWorld('P', jObject.ToString(Formatting.None));
		}
	}

	private static void ScanScene<T>(string name, object collection)
	{
		if (!sceneMaps.TryGetValue(name, out var value))
		{
			value = (sceneMaps[name] = AccessTools.Field(collection.GetType(), "scenes"));
		}
		Dictionary<string, Dictionary<string, PersistentItemData<T>>> dictionary = (Dictionary<string, Dictionary<string, PersistentItemData<T>>>)value.GetValue(collection);
		if (dictionary == null)
		{
			return;
		}
		foreach (Dictionary<string, PersistentItemData<T>> value3 in dictionary.Values)
		{
			foreach (PersistentItemData<T> value4 in value3.Values)
			{
				if (!value4.IsSemiPersistent)
				{
					string key = name + "/" + value4.SceneName + "/" + value4.ID;
					if (previous.TryGetValue(key, out var value2) && (int)value2["Mutator"] == (int)value4.Mutator && EqualityComparer<T>.Default.Equals(value2["Value"].Value<T>(), value4.Value))
					{
						scanning[key] = value2;
						continue;
					}
					scanning[key] = new JObject
					{
						{ "SceneName", value4.SceneName },
						{ "ID", value4.ID },
						{
							"Value",
							new JValue(value4.Value)
						},
						{
							"Mutator",
							(int)value4.Mutator
						}
					};
				}
			}
		}
	}

	private static IEnumerable<int> Scan()
	{
		JsonSerializer serializer = (JsonSerializer)serializerField.GetValue(null);
		PlayerData pd = PlayerData.instance;
		foreach (KeyValuePair<string, FieldInfo> kv in shared)
		{
			Type type = kv.Value.FieldType;
			if (type.IsPrimitive || type.IsEnum || type == typeof(string))
			{
				continue;
			}
			object raw = kv.Value.GetValue(pd);
			if (raw == null)
			{
				continue;
			}
			JToken value = JToken.FromObject(raw, serializer);
			if ((value as JObject)?["savedData"] is JArray list && type.GetMethod("SetData") != null)
			{
				foreach (JToken item in list)
				{
					scanning["@" + kv.Key + "/" + (string?)item["Name"]] = item;
				}
			}
			else
			{
				scanning[kv.Key] = value;
			}
			yield return 0;
		}
		SceneData scene = SceneData.instance;
		ScanScene<bool>("persistentBools", scene.PersistentBools);
		yield return 0;
		ScanScene<int>("persistentInts", scene.PersistentInts);
		ScanScene<int>("geoRocks", rocksField.GetValue(scene));
		yield return 0;
		foreach (KeyValuePair<string, FieldInfo> item2 in shared)
		{
			Type fieldType = item2.Value.FieldType;
			if (!fieldType.IsPrimitive && !fieldType.IsEnum && fieldType != typeof(string))
			{
				continue;
			}
			object obj = item2.Value.GetValue(pd);
			if (obj != null)
			{
				if (fieldType.IsEnum)
				{
					obj = Convert.ToInt64(obj);
				}
				scanning[item2.Key] = new JValue(obj);
			}
		}
	}

	private static Dictionary<string, JToken> Capture()
	{
		if (previous == null)
		{
			return Flatten(JObject.Parse(Snapshot()));
		}
		if (steps == null)
		{
			scanning = new Dictionary<string, JToken>(previous.Count + 32);
			steps = Scan().GetEnumerator();
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		while (steps.MoveNext())
		{
			if (stopwatch.Elapsed.TotalMilliseconds >= 1.25)
			{
				return null;
			}
		}
		steps.Dispose();
		steps = null;
		return scanning;
	}

	public static string Encode(object value)
	{
		return JsonConvert.SerializeObject(value, converters);
	}

	private static string Clean(string s)
	{
		return Regex.Replace(s, "[^a-zA-Z0-9 _-]", "").Trim();
	}

	public static void RemovePointer(GameObject o)
	{
		if ((bool)o)
		{
			UnityEngine.Object.Destroy(o);
		}
	}

	public static bool Authority()
	{
		return Host;
	}

	public static bool Init()
	{
		Application.runInBackground = true;
		InstallDuel();
		status = ((!Guest) ? "Leader • Load your save, then create a party." : "Guest • Stay at the title screen to join.");
		visible = Guest;
		if (Guest)
		{
			UnityEngine.Debug.Log("SilkLAN guest save redirection installed: " + (Environment.GetEnvironmentVariable("SILK_REDIRECTED") == root));
		}
		try
		{
			udp = new UdpClient(Guest ? 7778 : 0);
			udp.EnableBroadcast = true;
			udp.Client.Blocking = false;
		}
		catch (Exception ex)
		{
			discovery = "Discovery unavailable. Use IPv4.";
			UnityEngine.Debug.LogWarning(ex.Message);
		}
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (!networkInterface.Name.StartsWith("en"))
				{
					continue;
				}
				foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
				{
					if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork)
					{
						localIP = localIP + " " + unicastAddress.Address;
					}
				}
			}
		}
		catch (Exception ex2)
		{
			UnityEngine.Debug.LogWarning(ex2.Message);
		}
		return true;
	}

	private static void RestoreParty()
	{
		if (reopen && !Host)
		{
			if (Room == "Menu_Title")
			{
				reopen = false;
				return;
			}
			if (Playing)
			{
				reopen = false;
				Create();
			}
		}
		if (Guest && startedWorld && !Online && !leave)
		{
			if (Room == "Menu_Title")
			{
				startedWorld = (returning = false);
				status = "Choose a party to rejoin.";
				rooms.Clear();
			}
			else if (!returning && Playing && !HeroController.instance.cState.dead)
			{
				returning = true;
				GameManager.instance.ReturnToMainMenuNoSave();
			}
		}
	}

	public static void Shutdown()
	{
		Reset();
		if (udp != null)
		{
			udp.Close();
		}
		udp = null;
	}

	public static void Reset()
	{
		if (server != null)
		{
			server.Stop();
		}
		server = null;
		if (Peer != null)
		{
			Peer.Dispose();
		}
		Peer = null;
		if (joining != null)
		{
			joining.Close();
		}
		joining = null;
		connecting = null;
		ClearDuel();inbox.Clear();inbound.Clear();previous=null;steps=null;sample=0;leader=null;placing=guestDied=false;
        for(int i=2;i<=4;i++){seats[i]?.link.Dispose();seats[i]=null;}
        names=new string[5];
		ready = false;
		loadedRoom = null;
		Host = (Online = (leave = (accept = (jump = false))));
		remote = (request = (destination = ""));
		nextTravel = 0f;
		visible = true;
	}

	public static void Fail(string message)
	{
		UnityEngine.Debug.LogWarning("SilkLAN: " + message);
		status = message;
		visible = true;
		reopen = Host && Online && Room != "Menu_Title";
		if (Online || Host)
		{
			leave = true;
		}
		else
		{
			Reset();
		}
	}

	private static void Discover()
	{
		if (udp == null)
		{
			return;
		}
		try
		{
			if (Now >= announce)
			{
				announce = Now + 1f;
				foreach (string item in new List<string>(rooms.Keys))
				{
					if (rooms[item].Until < Now)
					{
						rooms.Remove(item);
					}
				}
				if (Host && Count<4 && Environment.GetEnvironmentVariable("SILK_LAB")!="host")
				{
					byte[] bytes = Encoding.UTF8.GetBytes("SilkLAN5/" + Name);
					udp.Send(bytes, bytes.Length, target);
				}
			}
			for (int i = 0; i < 20; i++)
			{
				if (udp.Available <= 0)
				{
					break;
				}
				IPEndPoint remoteEP = null;
				byte[] array = udp.Receive(ref remoteEP);
				if (array.Length <= 48 && !Host && rooms.Count < 64)
				{
					string text = Encoding.UTF8.GetString(array);
					if (text.StartsWith("SilkLAN5/", StringComparison.Ordinal))
					{
						rooms[remoteEP.Address.ToString()] = new Beacon
						{
							Name = Clean(text.Substring("SilkLAN5/".Length)),
							Until = Now + 4f
						};
					}
				}
			}
		}
		catch (SocketException)
		{
			discovery = "Broadcast unavailable. Use IPv4.";
		}
	}

	public static void Create()
	{
		if (Guest || !Playing)
		{
			status = "Load a leader save first.";
		}
		else
		{
			if (Clean(Name) == "")
			{
				return;
			}
			Name = Clean(Name);
			if (!Host && joining == null && Peer == null)
			{
				try
				{
					server = new TcpListener(Environment.GetEnvironmentVariable("SILK_LAB")=="host"?IPAddress.Loopback:IPAddress.Any, 7777);
					server.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
					server.Start(4);Local=1;names[1]=Name;
					Host = true;
					rooms.Clear();
					visible = true;
					status = "Waiting for a player…";
					Callback<LobbyCreated_t>.Fire(new LobbyCreated_t
					{
						m_eResult = EResult.OK,
						m_ulSteamIDLobby = 1uL
					});
				}
				catch (Exception ex)
				{
					Reset();
					Fail(ex.Message);
				}
			}
		}
	}

	private static void Join(string ip)
	{
		if (!Guest || !Isolated() || Room != "Menu_Title" || startedWorld)
		{
			status = "Use Join.command and stay at the title screen.";
			return;
		}
		if (!IPAddress.TryParse(ip, out var iPAddress) || iPAddress.AddressFamily != AddressFamily.InterNetwork)
		{
			status = "Enter a valid IPv4 address.";
			return;
		}
		try
		{
			joining = new TcpClient(AddressFamily.InterNetwork);
			connecting = joining.BeginConnect(iPAddress, 7777, null, null);
			deadline = Now + 8f;
			status = "Connecting to " + ip;
		}
		catch (Exception ex)
		{
			Fail(ex.Message);
		}
	}

	public static void RunCallbacks()
	{
		RestoreParty();
		WorldTick();Trial();
		if (Ready && Input.GetKeyDown(KeyCode.F5))
		{
			Vote(!mine);
		}
		if (Input.GetKeyDown(KeyCode.F6))
		{
			visible = !visible;
		}
		if (visible)
		{
			if (!showing)
			{
				cursorWasVisible = Cursor.visible;
			}
			Cursor.visible = true;
		}
		else if (showing)
		{
			Cursor.visible = cursorWasVisible;
		}
		showing = visible;
		Discover();
		if (leave)
		{
			return;
		}
		try
		{
			Tick();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogException(ex);{Fail(ex.Message);
			}
		}
	}

	public static bool Key(KeyCode key, Component hero)
	{
		switch (key)
		{
		case KeyCode.F2:
			if (Input.GetKeyDown(key))
			{
				status = "Left party";
				leave = true;
			}
			if (!leave)
			{
				return false;
			}
			if (!Online && !Host)
			{
				Reset();
				return false;
			}
			leave = false;
			return true;
		case KeyCode.F1:
			return Input.GetKeyDown(key);
		case KeyCode.F3:
			if (!Host && Online)
			{
				if (Input.GetKeyDown(key))
				{
					jump = true;
				}
				return false;
			}
			goto default;
		default:
			return false;
		}
	}

	public static void Draw()
	{
		if (!visible)
		{
			if (GUI.Button(new Rect(14f, 14f, 205f, 30f), (!Online) ? "F6   •   LAN co-op" : ("F6   •   " + Count + "/4" + (Duel ? "   PvP" : ((!theirs) ? "" : "   PvP?")))))
			{
				visible = true;
			}
			return;
		}
		GUILayout.BeginArea(new Rect(16f, 16f, Math.Min(380, Screen.width - 32), Math.Min(540, Screen.height - 32)), GUI.skin.box);
		GUILayout.BeginHorizontal();
		GUILayout.Label("SILKSONG    /    LAN CO-OP");
		if (GUILayout.Button("Hide   F6", GUILayout.Width(85f)))
		{
			visible = false;
		}
		GUILayout.EndHorizontal();
		GUILayout.Label(status);
		if (!Online && !Host && joining == null)
		{
			GUILayout.Label("Your name");
			Name = GUILayout.TextField(Name, 20);
			GUI.enabled = Clean(Name) != "";
			if (!Guest)
			{
				GUILayout.Label("Accepting a guest sends a copy of your world. Guest actions can change your save.");
				if (GUILayout.Button("Create party   F1", GUILayout.Height(34f)))
				{
					Create();
				}
			}
			else if (startedWorld)
			{
				GUILayout.Label("Returning to the title screen to rejoin…");
			}
			else
			{
				GUILayout.Label("Nearby parties");
				scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(105f));
				if (rooms.Count == 0)
				{
					GUILayout.Label("Looking for hosts on your network…");
				}
				foreach (KeyValuePair<string, Beacon> room in rooms)
				{
					if (GUILayout.Button("Join   " + room.Value.Name + "   /   " + room.Key))
					{
						Name = Clean(Name);
						Join(room.Key);
					}
				}
				GUILayout.EndScrollView();
				GUILayout.Label((!(discovery == "")) ? discovery : "Or enter the host’s IPv4 address");
				GUILayout.BeginHorizontal();
				address = GUILayout.TextField(address, 15, GUILayout.Width(215f));
				if (GUILayout.Button("Join"))
				{
					Name = Clean(Name);
					Join(address);
				}
				GUILayout.EndHorizontal();
			}
			GUI.enabled = true;
		}
		else
		{
			PartyUI();
            if (Ready)
			{
				Vote(GUILayout.Toggle(mine, " Enable PvP   F5"));
				string text;
				if (Duel)
				{
					text = "PvP active • 1 mask per hit";
				}
				else if (theirs)
				{
					text = "Another player enabled PvP";
				}
				else
				{
					text = ((!mine) ? "Friendly fire off" : "Waiting for another player to enable PvP");
				}
				GUILayout.Label(text);
			}
			if (Online && !Host)
			{
				GUILayout.Label((!(destination == "")) ? ("Leader’s room   " + destination) : "Waiting for leader to enter the world…");
				follow = GUILayout.Toggle(follow, " Follow leader across rooms");
				if (GUILayout.Button("Travel to leader   F3"))
				{
					jump = true;
				}
			}
			if (GUILayout.Button((!Host) ? "Leave   F2" : "Close party   F2"))
			{
				leave = true;
				status = "Left party";
			}
		}
		GUILayout.EndArea();
	}
}
public class DuelTarget : MonoBehaviour, IHitResponder
{
 public int slot;
	public bool HitRecurseUpwards
	{
		[CompilerGenerated]
		get
		{
			return false;
		}
	}

	public int HitPriority
	{
		[CompilerGenerated]
		get
		{
			return 0;
		}
	}

	public IHitResponder.HitResponse Hit(HitInstance hit)
	{
		if (!hit.Source || (!hit.IsHeroDamage && !hit.Source.transform.IsChildOf(HeroController.instance.transform)) || !SteamAPI.Strike(this))
		{
			return default;
		}
		return new IHitResponder.HitResponse
		{
			response = IHitResponder.Response.GenericHit,
			consumeCharges = true
		};
	}
}
internal sealed class Coordinates : JsonConverter
{
	public override bool CanRead
	{
		[CompilerGenerated]
		get
		{
			return false;
		}
	}

	public override bool CanConvert(Type t)
	{
		return t == typeof(Vector3) || t == typeof(Vector2) || t == typeof(Quaternion);
	}

	public override object ReadJson(JsonReader r, Type t, object value, JsonSerializer s)
	{
		throw new NotSupportedException();
	}

	public override void WriteJson(JsonWriter w, object value, JsonSerializer s)
	{
		w.WriteStartObject();
		FieldInfo[] fields = value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public);
		foreach (FieldInfo fieldInfo in fields)
		{
			w.WritePropertyName(fieldInfo.Name);
			w.WriteValue((float)fieldInfo.GetValue(value));
		}
		w.WriteEndObject();
	}
}
public enum EResult
{
	OK = 1
}
public enum ELobbyType
{
	Friends = 1
}
public enum EP2PSend
{
	Unreliable,
	ReliableBufferedLegacy,
	Reliable,
	Buffered
}
[StructLayout(LayoutKind.Sequential, Size = 1)]
public struct SteamAPICall_t
{
}
public struct CSteamID(ulong id)
{
	public ulong m_SteamID = id;

	public bool IsValid()
	{
		return m_SteamID != 0;
	}

	public static bool operator ==(CSteamID a, CSteamID b)
	{
		return a.m_SteamID == b.m_SteamID;
	}

	public static bool operator !=(CSteamID a, CSteamID b)
	{
		return !(a == b);
	}

	public override bool Equals(object o)
	{
		return o is CSteamID && this == (CSteamID)o;
	}

	public override int GetHashCode()
	{
		return m_SteamID.GetHashCode();
	}
}
public struct LobbyCreated_t
{
	public ulong m_ulSteamIDLobby;

	public EResult m_eResult;
}
public struct LobbyEnter_t
{
	public ulong m_ulSteamIDLobby;
}
public struct LobbyChatUpdate_t
{
	public ulong m_ulSteamIDUserChanged;
}
public struct GameLobbyJoinRequested_t
{
	public CSteamID m_steamIDLobby;
}
public class Callback<T>
{
	public delegate void DispatchDelegate(T value);

	public static DispatchDelegate Fire;

	public static Callback<T> Create(DispatchDelegate f)
	{
		Fire = f;
		return new Callback<T>();
	}
}
public static class SteamFriends
{
	public static string GetPersonaName()
	{
		return SteamAPI.Name;
	}
}
public static class SteamUser {
    public static CSteamID GetSteamID()=>new CSteamID((ulong)SteamAPI.Local);
}
public static class SteamMatchmaking {
    public static SteamAPICall_t CreateLobby(ELobbyType t,int max){SteamAPI.Create();return default;}
    public static SteamAPICall_t JoinLobby(CSteamID id)=>default;
    public static void LeaveLobby(CSteamID id)=>SteamAPI.Reset();
}
public static partial class SteamAPI {
    public static bool Read(out string json,out CSteamID sender){
        json=null;sender=default;
        if(inbox.Count==0)return false;
        var b=inbox.Dequeue();sender=new CSteamID(b[1]);packetClock=BitConverter.ToSingle(b,2);
        json=Encoding.UTF8.GetString(b,6,b.Length-6);return true;
    }
}
