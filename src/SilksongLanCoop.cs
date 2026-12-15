using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using GlobalEnums;
using HarmonyLib;
using HutongGames.PlayMaker;
using Microsoft.CodeAnalysis;
using Newtonsoft.Json;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.Default | DebuggableAttribute.DebuggingModes.DisableOptimizations | DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints | DebuggableAttribute.DebuggingModes.EnableEditAndContinue)]
[assembly: TargetFramework(".NETStandard,Version=v2.1", FrameworkDisplayName = ".NET Standard 2.1")]
[assembly: AssemblyCompany("ClassLibrary1")]
[assembly: AssemblyConfiguration("Debug")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]
[assembly: AssemblyProduct("ClassLibrary1")]
[assembly: AssemblyTitle("ClassLibrary1")]
[assembly: AssemblyVersion("1.0.0.0")]
namespace Microsoft.CodeAnalysis
{
	[CompilerGenerated]
	[Embedded]
	internal sealed class EmbeddedAttribute : Attribute
	{
	}
}
namespace System.Runtime.CompilerServices
{
	[CompilerGenerated]
	[Embedded]
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event | AttributeTargets.Parameter | AttributeTargets.ReturnValue | AttributeTargets.GenericParameter, AllowMultiple = false, Inherited = false)]
	internal sealed class NullableAttribute : Attribute
	{
		public readonly byte[] NullableFlags;

		public NullableAttribute(byte P_0)
		{
			NullableFlags = new byte[1] { P_0 };
		}

		public NullableAttribute(byte[] P_0)
		{
			NullableFlags = P_0;
		}
	}
	[CompilerGenerated]
	[Embedded]
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method | AttributeTargets.Interface | AttributeTargets.Delegate, AllowMultiple = false, Inherited = false)]
	internal sealed class NullableContextAttribute : Attribute
	{
		public readonly byte Flag;

		public NullableContextAttribute(byte P_0)
		{
			Flag = P_0;
		}
	}
}
namespace SilksongCoop
{
	[BepInPlugin("com.silksong.coop.steamcoop", "Silksong LAN Co-op", "3.4.0")]
	public class SteamCoopPlugin : BaseUnityPlugin
	{
		[Serializable]
		public class Packet<T>
		{
			public string type;

			public T payload;
		}

		[Serializable]
		public class PlayerState
		{
			public Vector3 position;

			public string animation;

			public string scene;

			public bool facingLeft;

			public string entryGate;
		}

		[Serializable]
		public class EnemyDelta
		{
			public string id;

			public Vector3 pos;

			public string scene;

			public string anim;

			public bool facingLeft;

			public bool inCombat;

			public int? hp;

			public bool? dead;
		}

		[Serializable]
		public class AttackRequest
		{
			public string enemyId;

			public SimpleHit hit;

			public string scene;
		}

		[Serializable]
		public class SimpleHit
		{
			public int damageDealt;

			public float direction;

			public float magnitudeMult;

			public int attackType;

			public int nailElement;

			public bool nonLethal;

			public bool critical;

			public bool canWeakHit;

			public float multiplier;

			public int damageScalingLevel;

			public int specialType;

			public bool isHeroDamage;
		}

		[Serializable]
		public class ScenePresence
		{
			public string scene;
		}

		[Serializable]
		public class PlayerDeath
		{
			public string scene;
		}

		[Serializable]
		public class TeleportRequest
		{
			public Vector3 targetPos;

			public string scene;

			public string entryGate;
		}

		[Serializable]
		public class EnemyFsmState
		{
            public string machine;
			public string id;

			public string scene;

			public string stateName;

			public Dictionary<string, string> vars;

			public Vector3 heroPos;

			public bool heroFacingRight;
		}

		[Serializable]
		public class EnemyFsmSnapshot
		{
			public string id;

			public string scene;

			public string stateName;

			public Dictionary<string, string> vars;

			public long timestamp;
		}

		[Serializable]
		public class EnemyFsmTransition
		{
			public string id;

			public string scene;

			public string eventName;

			public string targetState;
		}

		public static class ParseUtils
		{
			public static bool TryParseVector2(string s, out Vector2 result)
			{
				result = Vector2.zero;
				if (string.IsNullOrEmpty(s))
				{
					return false;
				}
				s = s.Trim('(', ')');
				string[] array = s.Split(',');
				if (array.Length < 2)
				{
					return false;
				}
				if (float.TryParse(array[0], out var result2) && float.TryParse(array[1], out var result3))
				{
					result = new Vector2(result2, result3);
					return true;
				}
				return false;
			}

			public static bool TryParseVector3(string s, out Vector3 result)
			{
				result = Vector3.zero;
				if (string.IsNullOrEmpty(s))
				{
					return false;
				}
				s = s.Trim('(', ')');
				string[] array = s.Split(',');
				if (array.Length < 3)
				{
					return false;
				}
				if (float.TryParse(array[0], out var result2) && float.TryParse(array[1], out var result3) && float.TryParse(array[2], out var result4))
				{
					result = new Vector3(result2, result3, result4);
					return true;
				}
				return false;
			}
		}

		public class LookAtCamera : MonoBehaviour
		{
			private void Update()
			{
				if (Camera.main != null)
				{
					transform.forward = Camera.main.transform.forward;
				}
			}
		}

		internal new static ManualLogSource Logger;

		private Callback<LobbyCreated_t> lobbyCreated;

		private Callback<LobbyEnter_t> lobbyEnter;

		private Callback<GameLobbyJoinRequested_t> lobbyJoinRequest;

		private Callback<LobbyChatUpdate_t> lobbyChatUpdate;

		public static CSteamID CurrentLobby;

		private HeroController hero;

		private tk2dSpriteAnimator heroAnim;

		private GameObject partner;

		private tk2dSpriteAnimator partnerAnim;

		private PlayerState lastPartnerState;

		private float playerSyncTimer;

		private float enemyDeltaTimer;

		private float enemyFullTimer;

		private float presenceTimer;

		public const string MSG_PLAYER_DEATH = "PlayerDeath";

		public const string MSG_ENEMY_FSM = "EnemyFsm";

		public const string MSG_CHAT = "Chat";

		private const string MSG_PLAYER = "PlayerState";

		private const string MSG_ATTACK = "AttackRequest";

		private const string MSG_ENEMY_DELTA = "EnemyDelta";

		private const string MSG_ENEMY_FULL = "EnemyFull";

		private const string MSG_SCENE = "ScenePresence";

		private const string MSG_TELEPORT = "TeleportRequest";

		private GameObject partnerPointer;

		private Vector3? pendingTeleportPos;

		private string pendingTeleportScene;

		public static bool suppressDeathBroadcast = false;

		public bool partnerLastFaceLeft = false;

		private static Dictionary<string, string> lastEnemyStates = new Dictionary<string, string>();

		internal static Dictionary<string, Queue<string>> TempFsmQueues = new Dictionary<string, Queue<string>>();

		internal static readonly Dictionary<ulong, string> PeerScene = new Dictionary<ulong, string>();

		internal static readonly Dictionary<string, ulong> SceneLastEntrant = new Dictionary<string, ulong>();

		private GameObject partnerNameTag;

		internal static readonly Dictionary<string, Vector3> lastEnemyPositions = new Dictionary<string, Vector3>();

		private int lobbyRetryCount = 0;

		private const int MaxLobbyRetries = 3;

		private static string CurrentSceneName => SceneManager.GetActiveScene().name;

		private void Awake()
		{
SteamAPI.EnemyFrame=EnemyStream.Receive;
			Logger = base.Logger;
			if (!SteamAPI.Init())
			{
				Logger.LogError("LAN initialization failed.");
				return;
			}
			Logger.LogInfo("LAN initialized successfully. User: " + SteamFriends.GetPersonaName());
			lobbyCreated = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
			lobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
			lobbyJoinRequest = Callback<GameLobbyJoinRequested_t>.Create(OnGameLobbyJoinRequested);
			lobbyChatUpdate = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);
			Harmony harmony = new Harmony("com.silksong.coop.harmony");
			harmony.PatchAll();
			SceneManager.sceneLoaded += OnSceneLoaded;
			SendScenePresence(immediate: true);
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			SteamAPI.Shutdown();
			Logger.LogInfo("LAN shutdown.");
		}

		private void Update()
		{
			SteamAPI.RunCallbacks();
			if (SteamAPI.Key(KeyCode.F1, hero))
			{
				SteamMatchmaking.CreateLobby(ELobbyType.Friends, 4);
				Logger.LogInfo("Creating Lobby...");
			}
			if (SteamAPI.Key(KeyCode.F2, hero))
			{
				TryLeaveLobby();
			}
			if (SteamAPI.Key(KeyCode.F3, hero))
			{
				if (lastPartnerState == null)
				{
					Logger.LogWarning("[Teleport] No partner state available, cannot teleport.");
				}
				else if (lastPartnerState.scene == CurrentSceneName)
				{
					Logger.LogInfo("[Teleport] Teleporting self to partner in same scene");
					hero.transform.position = lastPartnerState.position;
				}
				else
				{
					Logger.LogInfo("[Teleport] Teleporting self across scene to partner");
					pendingTeleportPos = lastPartnerState.position;
					pendingTeleportScene = lastPartnerState.scene;
					GameManager.SceneLoadInfo info = new GameManager.SceneLoadInfo
					{
						SceneName = lastPartnerState.scene,
						EntryGateName = (string.IsNullOrEmpty(lastPartnerState.entryGate) ? "door_dreamReturn" : lastPartnerState.entryGate),
						PreventCameraFadeOut = false,
						WaitForSceneTransitionCameraFade = true,
						Visualization = GameManager.SceneLoadVisualizations.Default,
						IsFirstLevelForPlayer = false,
						AlwaysUnloadUnusedAssets = true
					};
					GameManager.instance.BeginSceneTransition(info);
				}
			}
			if (SteamAPI.Key(KeyCode.F4, hero) && hero != null)
			{
				Logger.LogInfo("[Teleport] Sending teleport request to bring partner here");
				TeleportRequest payload = new TeleportRequest
				{
					targetPos = hero.transform.position,
					scene = CurrentSceneName,
					entryGate = (GameManager.instance.entryGateName ?? "door_dreamReturn")
				};
				Packet<TeleportRequest> p = new Packet<TeleportRequest>
				{
					type = "TeleportRequest",
					payload = payload
				};
				SendToAll(p, EP2PSend.Reliable);
			}
			if (hero == null)
			{
				hero = UnityEngine.Object.FindObjectOfType<HeroController>();
				if (hero != null)
				{
					heroAnim = hero.GetComponentInChildren<tk2dSpriteAnimator>();
				}
			}
			if (IsLobbyValid())
			{
				presenceTimer += Time.deltaTime;
				if (presenceTimer >= 2f)
				{
					presenceTimer = 0f;
					SendScenePresence(immediate: false);
				}
			}
			if (hero != null && heroAnim != null && IsLobbyValid())
			{
				playerSyncTimer += Time.deltaTime;
				if (playerSyncTimer >= 0.01f)
				{
					playerSyncTimer = 0f;
					PlayerState playerState = new PlayerState();
					playerState.position = hero.transform.position;
					playerState.animation = ((heroAnim.CurrentClip != null) ? heroAnim.CurrentClip.name : "Idle");
					playerState.scene = CurrentSceneName;
					playerState.entryGate = GameManager.instance.entryGateName ?? "door_dreamReturn";
					bool facingLeft = partnerLastFaceLeft;
					if (Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D))
					{
						facingLeft = true;
						partnerLastFaceLeft = true;
					}
					else if (Input.GetKey(KeyCode.D) && !Input.GetKey(KeyCode.A))
					{
						facingLeft = false;
						partnerLastFaceLeft = false;
					}
					playerState.facingLeft = facingLeft;
					Packet<PlayerState> packet = new Packet<PlayerState>();
					packet.type = "PlayerState";
					packet.payload = playerState;
					SendToAll(packet, EP2PSend.Reliable);
				}
			}
while(SteamAPI.Read(out string value,out var sender)){
				Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(value);
				if (dictionary == null || !dictionary.ContainsKey("type"))
				{
					continue;
				}
				string text = ((dictionary["type"] != null) ? dictionary["type"].ToString() : null);
				switch (text)
				{
				case "PlayerState":
				{
					Packet<PlayerState> packet9 = JsonConvert.DeserializeObject<Packet<PlayerState>>(value);
ApplyRemote((int)sender.m_SteamID,packet9.payload);
					break;
				}
				case "AttackRequest":
					if (IsHost())
					{
						Packet<AttackRequest> packet10 = JsonConvert.DeserializeObject<Packet<AttackRequest>>(value);
						if (packet10 != null && packet10.payload != null && packet10.payload.scene == CurrentSceneName)
						{
							HandleAttackRequest(packet10.payload, sender);
						}
					}
					break;
				default:
					if (!(text == "EnemyFull"))
					{
						switch (text)
						{
						case "ScenePresence":
						{
							Packet<ScenePresence> packet6 = JsonConvert.DeserializeObject<Packet<ScenePresence>>(value);
							if (packet6 != null && packet6.payload != null)
							{
								PeerScene[sender.m_SteamID] = packet6.payload.scene ?? "";
							}
							break;
						}
						case "PlayerDeath":
						{
							Packet<PlayerDeath> packet3 = JsonConvert.DeserializeObject<Packet<PlayerDeath>>(value);
							if (packet3 != null && packet3.payload != null)
							{
								Logger.LogInfo("[Sync] Received death event from teammate.");
								ForceLocalDeath();
							}
							break;
						}
						case "TeleportRequest":
						{
							Packet<TeleportRequest> packet5 = JsonConvert.DeserializeObject<Packet<TeleportRequest>>(value);
							if (packet5 == null || packet5.payload == null)
							{
								break;
							}
							if (packet5.payload.scene == CurrentSceneName)
							{
								Logger.LogInfo("[Teleport] Teleporting to position in current scene");
								if (hero != null)
								{
									hero.transform.position = packet5.payload.targetPos;
								}
								break;
							}
							Logger.LogInfo("[Teleport] Changing scene to " + packet5.payload.scene);
							pendingTeleportPos = packet5.payload.targetPos;
							pendingTeleportScene = packet5.payload.scene;
							GameManager.SceneLoadInfo info2 = new GameManager.SceneLoadInfo
							{
								SceneName = packet5.payload.scene,
								EntryGateName = (string.IsNullOrEmpty(packet5.payload.entryGate) ? "door_dreamReturn" : packet5.payload.entryGate),
								PreventCameraFadeOut = false,
								WaitForSceneTransitionCameraFade = true,
								Visualization = GameManager.SceneLoadVisualizations.Default,
								IsFirstLevelForPlayer = false,
								AlwaysUnloadUnusedAssets = true
							};
							GameManager.instance.BeginSceneTransition(info2);
							break;
						}
						case "EnemyFsm":
						{
							Packet<EnemyFsmState> packet4 = JsonConvert.DeserializeObject<Packet<EnemyFsmState>>(value);
							if (packet4?.payload != null && packet4.payload.scene == CurrentSceneName)
							{
								ApplyEnemyFsm(packet4.payload);
							}
							break;
						}
						case "EnemyFsmTransition":
						{
							Packet<EnemyFsmTransition> packet7 = JsonConvert.DeserializeObject<Packet<EnemyFsmTransition>>(value);
							if (packet7?.payload == null || !(packet7.payload.scene == CurrentSceneName))
							{
								break;
							}
							GameObject gameObject = EnemyRegistry.FindById(packet7.payload.id, packet7.payload.scene);
							if (!(gameObject != null))
							{
								break;
							}
                                    PlayMakerFSM component = gameObject.GetComponent<PlayMakerFSM>();
							if (component != null)
							{
								if (!string.IsNullOrEmpty(packet7.payload.eventName))
								{
									component.SendEvent(packet7.payload.eventName);
								}
								if (component.Fsm.ActiveStateName != packet7.payload.targetState && !string.IsNullOrEmpty(packet7.payload.targetState))
								{
									Logger.LogWarning("[FSM Sync] Forcing " + gameObject.name + " to " + packet7.payload.targetState);
									component.SetState(packet7.payload.targetState);
								}
							}
							break;
						}
						case "SceneEnter":
						{
							Packet<ScenePresence> packet2 = JsonConvert.DeserializeObject<Packet<ScenePresence>>(value);
							if (packet2?.payload != null)
							{
								ulong steamID = sender.m_SteamID;
								string scene = packet2.payload.scene;
								SceneLastEntrant[scene] = steamID;
								Logger.LogInfo($"[SceneHost] Scene {scene} last entrant updated → {steamID}");
							}
							break;
						}
						}
						break;
					}
					goto case "EnemyDelta";
				case "EnemyDelta":
				{
					Packet<EnemyDelta> packet8 = JsonConvert.DeserializeObject<Packet<EnemyDelta>>(value);
					if (packet8 != null && packet8.payload != null && packet8.payload.scene == CurrentSceneName)
					{
						EnemySync.ApplyEnemyDelta(packet8.payload);
					}
					break;
				}
				}
			}

		}

		public static void DumpFsmVariables(PlayMakerFSM fsm)
		{
			if (fsm == null)
			{
				UnityEngine.Debug.LogWarning("[FSM Dump] fsm is null");
				return;
			}
			long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			string arg = DateTime.Now.ToString("HH:mm:ss.fff");
			UnityEngine.Debug.Log("[FSM Dump] ===== " + fsm.gameObject.name + "/" + fsm.FsmName + " =====");
			UnityEngine.Debug.Log($"[FSM Dump] Timestamp(ms) = {num}, LocalTime = {arg}");
			NamedVariable[] allNamedVariables = fsm.FsmVariables.GetAllNamedVariables();
			foreach (NamedVariable namedVariable in allNamedVariables)
			{
				string text = "";
				UnityEngine.Debug.Log(string.Concat(str3: (namedVariable is FsmFloat { Value: var value }) ? value.ToString("F3") : ((namedVariable is FsmInt { Value: var value2 }) ? value2.ToString() : ((namedVariable is FsmBool { Value: var value3 }) ? value3.ToString() : ((namedVariable is FsmString fsmString) ? fsmString.Value : ((namedVariable is FsmVector2 { Value: var value4 }) ? value4.ToString() : ((namedVariable is FsmVector3 { Value: var value5 }) ? value5.ToString() : ((!(namedVariable is FsmGameObject fsmGameObject)) ? "(unsupported type)" : ((fsmGameObject.Value != null) ? fsmGameObject.Value.name : "null"))))))), str0: "[FSM Var] ", str1: namedVariable.Name, str2: " = "));
			}
		}

		public static Dictionary<string, string> CollectImportantFsmVars(PlayMakerFSM fsm)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			NamedVariable[] allNamedVariables = fsm.FsmVariables.GetAllNamedVariables();
			foreach (NamedVariable namedVariable in allNamedVariables)
			{
				string text = "";
				if (namedVariable is FsmFloat { Value: var value })
				{
					text = value.ToString("F3");
				}
				else if (namedVariable is FsmInt { Value: var value2 })
				{
					text = value2.ToString();
				}
				else if (namedVariable is FsmBool { Value: var value3 })
				{
					text = value3.ToString();
				}
				else if (namedVariable is FsmString fsmString)
				{
					text = fsmString.Value;
				}
				else if (namedVariable is FsmVector2 { Value: var value4 })
				{
					text = value4.ToString();
				}
				else
				{
					if (!(namedVariable is FsmVector3 { Value: var value5 }))
					{
						continue;
					}
					text = value5.ToString();
				}
				if (namedVariable.Name == "Self X" || namedVariable.Name == "Centre X" || namedVariable.Name == "Facing Right" || namedVariable.Name == "Hero Is Right" || namedVariable.Name == "Lace Is Right" || namedVariable.Name == "Ct Charge" || namedVariable.Name == "Ct Combo" || namedVariable.Name == "Ct CrossSlash" || namedVariable.Name == "Ms Charge" || namedVariable.Name == "Ms Combo" || namedVariable.Name == "Ms J Slash" || namedVariable.Name == "Not Above Hero" || namedVariable.Name == "Below Ground" || namedVariable.Name == "Next Event" || namedVariable.Name == "Stun Timer" || namedVariable.Name == "Rage HP" || namedVariable.Name == "Counter Pause" || namedVariable.Name == "Distance" || namedVariable.Name == "Facing Right" || namedVariable.Name == "Hero Is Right")
				{
					dictionary[namedVariable.Name] = text;
				}
			}
			return dictionary;
		}

		public static void ApplyEnemyFsm(EnemyFsmState state)
		{
			GameObject gameObject = EnemyRegistry.FindById(state.id, state.scene);
			if (gameObject == null)
			{
				return;
			}
			PlayMakerFSM component = Array.Find(gameObject.GetComponents<PlayMakerFSM>(), f=>f.FsmName==state.machine);
			if (!(component == null))
			{
				if (!IsHost())
				{
					component.enabled = true;
				}
				if (component.Fsm.ActiveStateName != state.stateName)
				{
					component.SetState(state.stateName);
				}
			}
		}

		public static bool IsLastEntrantOfScene(string scene = null)
		{
			if (string.IsNullOrEmpty(scene))
			{
				scene = SceneManager.GetActiveScene().name;
			}
			if (SceneLastEntrant.TryGetValue(scene, out var value))
			{
				return value == SteamUser.GetSteamID().m_SteamID;
			}
			return true;
		}

		private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
		{
			EnemyRegistry.RefreshAllIds();
			ulong steamID = SteamUser.GetSteamID().m_SteamID;
			SceneLastEntrant[scene.name] = steamID;
			Logger.LogInfo($"[SceneHost] Player {steamID} entered {scene.name}");
			Packet<ScenePresence> p = new Packet<ScenePresence>
			{
				type = "SceneEnter",
				payload = new ScenePresence
				{
					scene = scene.name
				}
			};
			SendToAll(p, EP2PSend.Reliable);
			SendScenePresence(immediate: true);
			ForceSendPlayerState();
			if (!string.IsNullOrEmpty(pendingTeleportScene) && scene.name == pendingTeleportScene)
			{
				StartCoroutine(ApplyPendingTeleportWhenReady());
			}
		}

		private IEnumerator ApplyPendingTeleportWhenReady()
		{
			GameManager gm = GameManager.instance;
			int safetyFrames = 300;
			while (gm != null && (gm.IsInSceneTransition || !gm.HasFinishedEnteringScene) && safetyFrames-- > 0)
			{
				yield return null;
			}
			yield return new WaitForEndOfFrame();
			if (hero != null && pendingTeleportPos.HasValue && SceneManager.GetActiveScene().name == pendingTeleportScene)
			{
				Logger.LogInfo($"[Teleport] Applying pending teleport at {pendingTeleportPos.Value}");
				hero.transform.position = pendingTeleportPos.Value;
			}
			pendingTeleportScene = null;
			pendingTeleportPos = null;
		}

		private void ForceLocalDeath()
		{
			Logger.LogInfo("[DeathSync] Forcing local death (via TakeDamage)");
			suppressDeathBroadcast = true;
			try
			{
				HeroController instance = HeroController.instance;
				if (instance != null)
				{
					instance.TakeDamage(null, CollisionSide.other, 9999, HazardType.NON_HAZARD);
					Logger.LogInfo("[DeathSync] TakeDamage invoked, should trigger death");
				}
				else
				{
					Logger.LogError("[DeathSync] HeroController.instance is null");
				}
			}
			catch (Exception ex)
			{
				Logger.LogError("[DeathSync] Exception in ForceLocalDeath: " + ex);
			}
			finally
			{
				suppressDeathBroadcast = false;
			}
		}

		private void TryLeaveLobby()
		{
			if (!IsLobbyValid())
			{
				Logger.LogWarning("Not in any Lobby, ignoring leave request.");
				return;
			}
			try
			{

				SteamMatchmaking.LeaveLobby(CurrentLobby);
			}
			catch (Exception ex)
			{
				Logger.LogError("Exception while leaving Lobby: " + ex);
			}
			CurrentLobby = new CSteamID(0uL);
			PeerScene.Clear();
			if (partner != null)
			{
				try
				{
					UnityEngine.Object.Destroy(partner);
				}
				catch
				{
				}
				partner = null;
				partnerAnim = null;
			}
			presenceTimer = 0f;
			lastPartnerState = null;
			pendingTeleportScene = null;
			SteamAPI.RemovePointer(partnerPointer);
			playerSyncTimer = 0f;
			Logger.LogInfo("Left Lobby and cleaned up local state.");
		}

		private void UpdatePartnerPointer(Vector3 partnerWorldPos, string partnerScene)
		{
			if (partnerPointer == null)
			{
				UnityEngine.Debug.LogWarning("[PartnerPointer] partnerPointer is null");
				return;
			}
			Camera main = Camera.main;
			if (main == null)
			{
				UnityEngine.Debug.LogWarning("[PartnerPointer] Camera.main is null");
				partnerPointer.SetActive(value: false);
				return;
			}
			Vector3 vector = main.WorldToViewportPoint(partnerWorldPos);
			bool flag = vector.z > 0f && vector.x > 0f && vector.x < 1f && vector.y > 0f && vector.y < 1f;
			partnerPointer.SetActive(!flag);
			if (!flag)
			{
				Vector3 normalized = (partnerWorldPos - main.transform.position).normalized;
				float z = Mathf.Atan2(normalized.y, normalized.x) * 57.29578f;
				Vector3 vector2 = new Vector3(Mathf.Clamp(vector.x, 0.05f, 0.95f), Mathf.Clamp(vector.y, 0.05f, 0.95f), 0f);
				Vector3 worldPoint = main.ViewportToWorldPoint(new Vector3(vector2.x, vector2.y, vector.z));
				Vector3 position = RectTransformUtility.WorldToScreenPoint(main, worldPoint);
				RectTransform component = partnerPointer.GetComponent<RectTransform>();
				if (component != null)
				{
					component.position = position;
					component.rotation = Quaternion.Euler(0f, 0f, z);
				}
				else
				{
					UnityEngine.Debug.LogWarning("[PartnerPointer] partnerPointer has no RectTransform");
				}
			}
		}

		private void SendScenePresence(bool immediate)
		{
			if (IsLobbyValid())
			{
				ScenePresence scenePresence = new ScenePresence();
				scenePresence.scene = CurrentSceneName;
				Packet<ScenePresence> packet = new Packet<ScenePresence>();
				packet.type = "ScenePresence";
				packet.payload = scenePresence;
				SendToAll(packet, EP2PSend.Unreliable);
			}
		}

class Remote {
 public GameObject body,pointer;
 public tk2dSpriteAnimator animator;
}
readonly Remote[] others={null,new(),new(),new(),new()};
void ApplyRemote(int id,PlayerState s){
 if(!SteamAPI.Present(id)||id==SteamAPI.Local)return;
 var r=others[id];
 partner=r.body;partnerAnim=r.animator;partnerPointer=r.pointer;
 ApplyPartner(id,s);
 r.body=partner;r.animator=partnerAnim;r.pointer=partnerPointer;
}
private void ApplyPartner(int id,PlayerState s)
		{
			lastPartnerState = s;
			if (s == null || s.scene != CurrentSceneName)
			{
				if (partner != null && partner.activeSelf)
				{
					partner.SetActive(value: false);
				}
				if (partnerPointer != null)
				{
					partnerPointer.SetActive(value: false);
				}
				return;
			}
			if (partner == null)
			{
				CreatePartner(id);
			}
			if (partner == null)
			{
				return;
			}
			if (!partner.activeSelf)
			{
				partner.SetActive(value: true);
			}
			if (!(partnerAnim == null))
			{
				SteamAPI.Position(id,partner.transform, s.position);
				string text = s.animation ?? "Idle";
				if (partnerAnim.CurrentClip == null || partnerAnim.CurrentClip.name != text)
				{
					partnerAnim.Play(text);
				}
				tk2dSprite component = partner.GetComponent<tk2dSprite>();
				if (component != null)
				{
					component.FlipX = !s.facingLeft;
				}
				UpdatePartnerPointer(s.position, s.scene);
			}
		}

		private void CreatePartner(int id)
		{
			if (hero == null)
			{
				return;
			}
			partner = new GameObject("PartnerClone");
			tk2dSprite componentInChildren = hero.GetComponentInChildren<tk2dSprite>();
			if (componentInChildren != null)
			{
				tk2dSprite tk2dSprite2 = partner.AddComponent<tk2dSprite>();
				if (tk2dSprite2 != null)
				{
					tk2dSprite2.color = id==1?new Color(1,.83f,.45f):id==2?new Color(.6f,.8f,1):id==3?new Color(.55f,1,.74f):new Color(1,.62f,.86f);
				}
				FieldInfo field = typeof(tk2dBaseSprite).GetField("collection", BindingFlags.Instance | BindingFlags.NonPublic);
				if (field != null)
				{
					object value = field.GetValue(componentInChildren);
					field.SetValue(tk2dSprite2, value);
				}
				tk2dSprite2.spriteId = componentInChildren.spriteId;
			}
			if (heroAnim != null)
			{
				partnerAnim = partner.AddComponent<tk2dSpriteAnimator>();
				partnerAnim.Library = heroAnim.Library;
			}
			CreatePartnerPointer();
			Logger.LogInfo("Partner clone created (scene-aware).");
		}

		private void CreatePartnerPointer()
		{
			if (partnerPointer != null)
			{
				return;
			}
			Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
			if (!(canvas == null))
			{
				partnerPointer = new GameObject("PartnerPointer");
				partnerPointer.transform.SetParent(canvas.transform);
				RectTransform rectTransform = partnerPointer.AddComponent<RectTransform>();
				rectTransform.sizeDelta = new Vector2(40f, 40f);
				Image image = partnerPointer.AddComponent<Image>();
				Sprite sprite = LoadCustomSprite("TeammateIcon.png");
				if (sprite != null)
				{
					image.sprite = sprite;
					image.color = Color.white;
					UnityEngine.Debug.Log("[PartnerPointer] Successfully loaded custom icon.");
				}
				else
				{
					UnityEngine.Debug.LogWarning("[PartnerPointer] Could not find TeammateIcon.png, using cyan square instead.");
					image.color = Color.cyan;
				}
				partnerPointer.SetActive(value: false);
			}
		}

		private Sprite LoadCustomSprite(string fileName)
		{
			try
			{
				string directoryName = Path.GetDirectoryName(typeof(SteamCoopPlugin).Assembly.Location);
				string text = Path.Combine(directoryName, fileName);
				if (!File.Exists(text))
				{
					UnityEngine.Debug.LogWarning("[PartnerPointer] File not found: " + text);
					return null;
				}
				byte[] data = File.ReadAllBytes(text);
				Texture2D texture2D = new Texture2D(2, 2, TextureFormat.ARGB32, mipChain: false);
				if (!texture2D.LoadImage(data))
				{
					UnityEngine.Debug.LogError("[PartnerPointer] LoadImage failed.");
					return null;
				}
				return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogError("[PartnerPointer] Failed to load custom icon: " + ex);
				return null;
			}
		}

		private void HandleAttackRequest(AttackRequest req, CSteamID remote)
		{
			GameObject gameObject = EnemyRegistry.FindById(req.enemyId, req.scene);
			if (!(gameObject == null))
			{
				HealthManager component = gameObject.GetComponent<HealthManager>();
				if (!(component == null) && component.isActiveAndEnabled)
				{
					IHitResponder.HitResponse hitResponse = component.Hit(new HitInstance
					{
						Source = ((hero != null) ? hero.gameObject : null),
						AttackType = (AttackTypes)req.hit.attackType,
						NailElement = (NailElements)req.hit.nailElement,
						DamageDealt = req.hit.damageDealt,
						Direction = req.hit.direction,
						MagnitudeMultiplier = req.hit.magnitudeMult,
						NonLethal = req.hit.nonLethal,
						CriticalHit = req.hit.critical,
						CanWeakHit = req.hit.canWeakHit,
						Multiplier = req.hit.multiplier,
						DamageScalingLevel = req.hit.damageScalingLevel,
						SpecialType = (SpecialTypes)req.hit.specialType,
						IsHeroDamage = req.hit.isHeroDamage
					});

				}
			}
		}

		private static bool IsLobbyValid()
		{
			return CurrentLobby.IsValid();
		}

		public static bool IsHost()
		{
			return SteamAPI.Authority();
		}

internal static void SendToAll<T>(Packet<T> p,EP2PSend sendType){
 if(SteamAPI.Ready)SteamAPI.Game(Encoding.UTF8.GetBytes(SteamAPI.Encode(p)));
}
public static void SendToSceneMembers<T>(Packet<T> p,EP2PSend sendType,string scene)=>SendToAll(p,sendType);
		private static void BroadcastEnemyDelta(HealthManager hm)
		{
			string orAssignId = EnemyRegistry.GetOrAssignId(hm.gameObject);
			if (!string.IsNullOrEmpty(orAssignId))
			{
				EnemyDelta enemyDelta = new EnemyDelta();
				enemyDelta.id = orAssignId;
				enemyDelta.hp = hm.hp;
				enemyDelta.dead = hm.GetIsDead();
				enemyDelta.scene = CurrentSceneName;
				Packet<EnemyDelta> packet = new Packet<EnemyDelta>();
				packet.type = "EnemyDelta";
				packet.payload = enemyDelta;
				Logger.LogInfo($"[BroadcastEnemyDelta] Enemy {orAssignId} hp={enemyDelta.hp} dead={enemyDelta.dead} sent to peers in scene {enemyDelta.scene}");
				SendToSceneMembers(packet, EP2PSend.Unreliable, enemyDelta.scene);
			}
		}

		private void OnLobbyCreated(LobbyCreated_t cb)
		{
			if (cb.m_eResult == EResult.OK)
			{
				CurrentLobby = new CSteamID(cb.m_ulSteamIDLobby);
				Logger.LogInfo("Lobby created: " + CurrentLobby.m_SteamID);
				SendScenePresence(immediate: true);
				lobbyRetryCount = 0;
				return;
			}
			Logger.LogError("Lobby creation failed: " + cb.m_eResult);
			if (lobbyRetryCount < 3)
			{
				lobbyRetryCount++;
				Logger.LogWarning($"[Lobby] Retry {lobbyRetryCount}/{3}...");
				StartCoroutine(RetryCreateLobbyAfterDelay(1f));
			}
			else
			{
				Logger.LogError("[Lobby] Failed to create lobby after multiple attempts.");
				lobbyRetryCount = 0;
			}
		}

		private IEnumerator RetryCreateLobbyAfterDelay(float delay)
		{
			yield return new WaitForSeconds(delay);
			SteamMatchmaking.CreateLobby(ELobbyType.Friends, 4);
		}

		private void OnGameLobbyJoinRequested(GameLobbyJoinRequested_t cb)
		{
			Logger.LogInfo($"[Lobby] Received join request for lobby {cb.m_steamIDLobby}");
			if (IsLobbyValid())
			{
				Logger.LogInfo($"[Lobby] Already in a lobby ({CurrentLobby}), leaving first...");
				TryLeaveLobby();
			}
			SteamMatchmaking.JoinLobby(cb.m_steamIDLobby);
		}

		private void OnLobbyEnter(LobbyEnter_t cb)
		{
			CurrentLobby = new CSteamID(cb.m_ulSteamIDLobby);
			Logger.LogInfo("Entered Lobby: " + CurrentLobby.m_SteamID);
			EnemyRegistry.RefreshAllIds();
			SendScenePresence(immediate: true);
			ForceSendPlayerState();
		}

		private void OnLobbyChatUpdate(LobbyChatUpdate_t cb)
		{
			Logger.LogInfo("Lobby member update: " + cb.m_ulSteamIDUserChanged);
		}

		private void ForceSendPlayerState()
		{
			if (!(hero == null) && !(heroAnim == null) && IsLobbyValid())
			{
				PlayerState payload = new PlayerState
				{
					position = hero.transform.position,
					animation = ((heroAnim.CurrentClip != null) ? heroAnim.CurrentClip.name : "Idle"),
					scene = CurrentSceneName,
					entryGate = (GameManager.instance.entryGateName ?? "door_dreamReturn"),
					facingLeft = partnerLastFaceLeft
				};
				Packet<PlayerState> p = new Packet<PlayerState>
				{
					type = "PlayerState",
					payload = payload
				};
				SendToAll(p, EP2PSend.Reliable);
				Logger.LogInfo("[Sync] Force-sent PlayerState");
			}
		}

		private void OnGUI()
		{
			SteamAPI.Draw();
		}

		private void LateUpdate()
		{
for(int id=1;id<=4;id++){
 var r=others[id];
 if(SteamAPI.Ready&&SteamAPI.Present(id))continue;
 if(r.body)Destroy(r.body);
 if(r.pointer)Destroy(r.pointer);
}
SteamAPI.RenderPartner();
if(SteamAPI.Ready&&IsHost())EnemyStream.Publish();
SteamAPI.Flush();
		}
	}
	public static class EnemyRegistry
	{
		private static readonly Dictionary<string, GameObject> id2go = new Dictionary<string, GameObject>();

		private static readonly Dictionary<GameObject, string> go2id = new Dictionary<GameObject, string>();

		private static float lastRescanTime = -10f;

		public static void RefreshAllIds()
		{
			id2go.Clear();
			go2id.Clear();
			List<HealthManager> list = new List<HealthManager>(HealthManager.EnumerateActiveEnemies());
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					HealthManager healthManager = list[i];
					if (!(healthManager == null))
					{
						GetOrAssignId(healthManager.gameObject);
					}
				}
			}
			HealthManager[] array = UnityEngine.Object.FindObjectsOfType<HealthManager>(includeInactive: true);
			foreach (HealthManager healthManager2 in array)
			{
				if (!(healthManager2 == null))
				{
					GetOrAssignId(healthManager2.gameObject);
				}
			}
		}

		public static string GetOrAssignId(GameObject go)
		{
			if (go == null)
			{
				return null;
			}
			if (go2id.TryGetValue(go, out string value))
			{
				return value;
			}
			value = BuildStableId(go);
			id2go[value] = go;
			go2id[go] = value;
			return value;
		}

		public static GameObject FindById(string id, string expectedScene)
		{
			if (string.IsNullOrEmpty(id))
			{
				return null;
			}
			if (id2go.TryGetValue(id, out GameObject value) && value != null)
			{
				return value;
			}
			if (expectedScene != SceneManager.GetActiveScene().name)
			{
				return null;
			}
if(lastRescanTime==Time.frameCount)return null;
lastRescanTime=Time.frameCount;
foreach(var enemy in HealthManager.EnumerateActiveEnemies())if(enemy)GetOrAssignId(enemy.gameObject);
			if (id2go.TryGetValue(id, out value) && value != null)
			{
				return value;
			}
			return null;
		}

		private static string BuildStableId(GameObject go)
		{
			string text = (go.scene.IsValid() ? go.scene.name : "noscn");
			return text + ":" + GetPath(go.transform);
		}

		private static string GetPath(Transform t)
		{
			List<string> list = new List<string>();
			Transform transform = t;
			while (transform != null)
			{
				list.Add(transform.name + "#" + transform.GetSiblingIndex());
				transform = transform.parent;
			}
			list.Reverse();
			return string.Join("/", list.ToArray());
		}
	}
	public class SyncDeadMarker : MonoBehaviour
	{
	}
	public static class EnemySync
	{
		public static void ApplyEnemyDelta(SteamCoopPlugin.EnemyDelta d)
		{
			GameObject gameObject = EnemyRegistry.FindById(d.id, d.scene);
			if (gameObject == null)
			{
				SteamCoopPlugin.Logger.LogWarning("[EnemySync] Enemy " + d.id + " still not found after refresh.");
				return;
			}
			HealthManager component = gameObject.GetComponent<HealthManager>();
			if (component == null || gameObject.GetComponent<SyncDeadMarker>() != null)
			{
				return;
			}
			if (d.dead.HasValue && d.dead.Value)
			{
				if (!component.GetIsDead())
				{
					component.Die(null, AttackTypes.Generic, ignoreEvasion: true);
				}
				gameObject.SetActive(value: false);
				gameObject.AddComponent<SyncDeadMarker>();
				return;
			}
			if (d.hp.HasValue && !component.GetIsDead())
			{
				component.hp = d.hp.Value;
			}
if(d.hp.HasValue)return;
			LockTransformPosition lockTransformPosition = gameObject.GetComponent<LockTransformPosition>();
			if (lockTransformPosition == null)
			{
				lockTransformPosition = gameObject.AddComponent<LockTransformPosition>();
			}
			lockTransformPosition.UpdateLockedPos(d.pos);
		}
	}
	[HarmonyPatch(typeof(HealthManager), "Hit")]
	public static class Patch_HealthManager_Hit
	{
		private static bool Prefix(HealthManager __instance, ref HitInstance hitInstance)
		{
			if (!SteamAPI.Ready || !SteamCoopPlugin.CurrentLobby.IsValid())
			{
				return true;
			}
			if (SteamCoopPlugin.IsHost())
			{
				SteamCoopPlugin.Logger.LogInfo("You are Host");
				return true;
			}
			SteamCoopPlugin.Logger.LogInfo("Client Attack");
			string orAssignId = EnemyRegistry.GetOrAssignId(__instance.gameObject);
			if (string.IsNullOrEmpty(orAssignId))
			{
				return true;
			}
			SteamCoopPlugin.AttackRequest attackRequest = new SteamCoopPlugin.AttackRequest();
			attackRequest.enemyId = orAssignId;
			attackRequest.scene = SceneManager.GetActiveScene().name;
			SteamCoopPlugin.SimpleHit simpleHit = new SteamCoopPlugin.SimpleHit();
			simpleHit.damageDealt = hitInstance.DamageDealt;
			simpleHit.direction = hitInstance.Direction;
			simpleHit.magnitudeMult = hitInstance.MagnitudeMultiplier;
			simpleHit.attackType = (int)hitInstance.AttackType;
			simpleHit.nailElement = (int)hitInstance.NailElement;
			simpleHit.nonLethal = hitInstance.NonLethal;
			simpleHit.critical = hitInstance.CriticalHit;
			simpleHit.canWeakHit = hitInstance.CanWeakHit;
			simpleHit.multiplier = hitInstance.Multiplier;
			simpleHit.damageScalingLevel = hitInstance.DamageScalingLevel;
			simpleHit.specialType = (int)hitInstance.SpecialType;
			simpleHit.isHeroDamage = hitInstance.IsHeroDamage;
			attackRequest.hit = simpleHit;
			SteamCoopPlugin.Packet<SteamCoopPlugin.AttackRequest> packet = new SteamCoopPlugin.Packet<SteamCoopPlugin.AttackRequest>();
			packet.type = "AttackRequest";
			packet.payload = attackRequest;
			string s = SteamAPI.Encode(packet);
			byte[] bytes = Encoding.UTF8.GetBytes(s);
SteamAPI.Game(bytes);
			return true;
		}

		private static void Postfix(HealthManager __instance, HitInstance hitInstance, IHitResponder.HitResponse __result)
		{
			if (!SteamCoopPlugin.CurrentLobby.IsValid() || !SteamCoopPlugin.IsHost())
			{
				return;
			}
			string orAssignId = EnemyRegistry.GetOrAssignId(__instance.gameObject);
			if (string.IsNullOrEmpty(orAssignId))
			{
				return;
			}
			SteamCoopPlugin.EnemyDelta enemyDelta = new SteamCoopPlugin.EnemyDelta();
			enemyDelta.id = orAssignId;
			enemyDelta.hp = __instance.hp;
			enemyDelta.dead = __instance.GetIsDead();
			enemyDelta.scene = SceneManager.GetActiveScene().name;
			SteamCoopPlugin.Packet<SteamCoopPlugin.EnemyDelta> packet = new SteamCoopPlugin.Packet<SteamCoopPlugin.EnemyDelta>();
			packet.type = "EnemyDelta";
			packet.payload = enemyDelta;
			SteamCoopPlugin.Logger.LogInfo($"[Hit] Enemy {orAssignId} hp={enemyDelta.hp} dead={enemyDelta.dead} sent to peers in scene {enemyDelta.scene}");
			string scene = enemyDelta.scene;
			string s = SteamAPI.Encode(packet);
			byte[] bytes = Encoding.UTF8.GetBytes(s);
SteamAPI.Game(bytes);
		}
	}
	[HarmonyPatch(typeof(Fsm), "DoTransition")]
	public static class Patch_Fsm_DoTransition
	{
		private static void Postfix(Fsm __instance, FsmTransition transition)
		{
			if (!SteamAPI.Ready || !SteamCoopPlugin.IsHost() || transition == null)
			{
				return;
			}
			GameObject gameObject = __instance.GameObject;
			if (gameObject == null || gameObject.GetComponent<HealthManager>() == null)
			{
				return;
			}
			PlayMakerFSM playMakerFSM = null;
			PlayMakerFSM[] components = gameObject.GetComponents<PlayMakerFSM>();
			foreach (PlayMakerFSM playMakerFSM2 in components)
			{
				if (playMakerFSM2 != null && playMakerFSM2.Fsm == __instance)
				{
					playMakerFSM = playMakerFSM2;
					break;
				}
			}
			if (playMakerFSM == null)
			{
				return;
			}
			string orAssignId = EnemyRegistry.GetOrAssignId(gameObject);
			if (!string.IsNullOrEmpty(orAssignId))
			{
				string name = SceneManager.GetActiveScene().name;
				SteamCoopPlugin.EnemyFsmState payload = new SteamCoopPlugin.EnemyFsmState
				{
					id = orAssignId,
					scene = name,
					machine = playMakerFSM.FsmName,
                    stateName = (transition.ToState ?? __instance.ActiveStateName)
				};
				SteamCoopPlugin.Packet<SteamCoopPlugin.EnemyFsmState> p = new SteamCoopPlugin.Packet<SteamCoopPlugin.EnemyFsmState>
				{
					type = "EnemyFsm",
					payload = payload
				};
				SteamCoopPlugin.SendToSceneMembers(p, EP2PSend.Reliable, name);
			}
		}
	}
	public class LockTransformPosition : MonoBehaviour
	{
		public Vector3 lockedPos;

		public bool locked = true;

		private float lastUpdateTime;
Vector3 velocity; float stamp; public void Sample(Vector3 p,float time){float dt=time-stamp;velocity=dt>0&&dt<.1f&&(p-lockedPos).sqrMagnitude<4?Vector3.ClampMagnitude((p-lockedPos)/dt,35):Vector3.zero;stamp=time;UpdateLockedPos(p);}
		public void UpdateLockedPos(Vector3 pos)
		{
			lockedPos = pos;
			lastUpdateTime = Time.realtimeSinceStartup;
			locked = true;
		}

		private void LateUpdate()
		{
			if (locked)
			{
if(Time.realtimeSinceStartup-lastUpdateTime>.14f||!SteamAPI.Ready)
				{
					locked = false;
				}
				else
				{
transform.position=lockedPos+velocity*Mathf.Min(.035f,Time.realtimeSinceStartup-lastUpdateTime);
				}
			}
		}
	}
}
