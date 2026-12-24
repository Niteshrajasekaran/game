using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MultiverseAllInOneGame : NetworkBehaviour
{
    public enum GameStage
    {
        CharacterSelect,
        ParentArgument,
        ExploringPlot,
        ChoosePower,
        ActiveGameplay,
        TalkingToAlien
    }

    public enum PlayMode { Offline, OnlineHost, OnlineClient }

    public enum PowerType
    {
        Lightning, Fire, Water, Wind, Earth, Nature,
        Plasma, Light, Sand, Ice, Lava, Shadow,
        Gravity, Time, Sound, Cosmic, BlackHole, Sun
    }

    [Header("Stage, Mode & Protagonist")]
    public GameStage stage = GameStage.CharacterSelect;
    public PlayMode playMode = PlayMode.Offline;
    public string heroGender = "Boy";
    public GameObject boyModel;
    public GameObject girlModel;

    [Header("Username & Friend Invites")]
    public string playerUsername = "Player1";
    public string friendUsernameInput = "";
    public string sessionJoinCode = "ROOM-01";

    [Header("Creator Code")]
    public string creatorCode = "king66";
    public bool creatorModeActive = false;

    [Header("Networked Sync (Multiplayer)")]
    public NetworkVariable<int> netLevel = new NetworkVariable<int>(
        1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> netPowerIndex = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> netCreatorUnlocked = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<FixedString64Bytes> netUsername = new NetworkVariable<FixedString64Bytes>(
        "Player1", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Power, Voice & Visual Hooks")]
    public PowerType activePower = PowerType.Lightning;
    public List<PowerType> unlockedPowers = new List<PowerType> { PowerType.Lightning };
    public GameObject weaponAuraEffect;
    public GameObject projectilePrefab;
    public Transform attackSpawnPoint;
    public AudioSource voiceAudioSource;
    public AudioClip voiceCalloutClip;
    public bool voiceTalkEnabled = true;

    [Header("Third-Person Camera")]
    public bool enableThirdPersonCamera = true;
    public Camera controlledCamera;
    public Vector3 cameraPivotOffset = new Vector3(0f, 1.75f, 0f);
    public float cameraDistance = 6.5f;
    public float cameraMinDistance = 2.0f;
    public float cameraMaxDistance = 15.0f;
    public float cameraSensitivityX = 3.0f;
    public float cameraSensitivityY = 2.2f;
    public float cameraMinPitch = -25f;
    public float cameraMaxPitch = 70f;
    public bool requireRightMouseToOrbit = false;

    [Header("Opening Plot, Snake Bite & Skyboxes")]
    public Transform snakeLocation;
    public float snakeBiteDistance = 3f;
    public Material earthSkybox;
    public Material[] spaceSkyboxes;

    [Header("Health, Respawn & Last Won Battle Area")]
    public int currentHP = 120;
    public int maxHP = 120;
    public float enemyDamageRange = 8f;
    public float enemyDamageCooldown = 1.25f;
    public int baseEnemyDamage = 18;
    public Vector3 lastWonBattlePosition;
    public int lastWonBattleUniverse = 0;
    public bool hasWonBattleCheckpoint = false;

    [Header("Level, XP & Stat Points")]
    public int level = 1;
    public int xp = 0;
    public int xpToNextLevel = 100;
    public int statPoints = 3;

    [Header("Allocatable Stats")]
    public int speedStat = 1;
    public int durabilityStat = 1;
    public int strengthStat = 1;
    public int flightStat = 1;
    public int focusStat = 1;

    [Header("Unlocked Attacks & 10-Slot Status Bar")]
    public List<string> unlockedAttacks = new List<string>();
    public string[] mainAttackBar = new string[10];

    [Header("Weapons, Instruments, Money, Allies & 50 Universes")]
    public int money = 150;
    public string activeWeapon = "Plasma Blade";
    public List<string> ownedWeapons = new List<string> { "Plasma Blade" };
    public string activeInstrument = "None";
    public List<string> ownedInstruments = new List<string>();
    public int currentUniverse = 0;
    public const int MAX_UNIVERSES = 50;
    public int defeatedBosses = 0;
    public int alienAllies = 0;

    [Header("Flight, Charge, Mobile, Chat & Tutorials")]
    public bool isFlying = false;
    public float chargePercent = 0f;
    public float maxCharge = 100f;
    public float chargeRate = 55f;
    public bool showMobileControls = true;
    public bool showTutorialOverlay = false;
    public bool showChatBox = true;
    public bool showInviteBox = true;

    private CharacterController controller;
    private Vector3 velocity;
    private string typedCodeBuffer = "";
    private float nextEnemyHitTime = 0f;

    private float mobileMoveX = 0f;
    private float mobileMoveZ = 0f;
    private int currentSlotIndex = 0;

    private float camYaw = 0f;
    private float camPitch = 18f;
    private int tutorialPageIndex = 0;

    private bool isTypingChat = false;
    private string chatDraft = "";
    private readonly List<string> chatHistory = new List<string>
    {
        "System: Press Y to chat. Press V to toggle Voice Talk. Press W to select weapons."
    };

    private bool isCharging = false;
    private bool showStatsMenu = false;
    private bool showAttackBarMenu = false;
    private bool showShopMenu = false;
    private bool showWeaponSelectMenu = false;

    private int dialogueIndex = 0;
    private readonly string[] parentArgumentLines = new string[]
    {
        "Parent: \"Why can't you take your routine and responsibilities seriously?\"",
        "You: \"You don't understand what I'm aiming for. I'm heading outside for some air.\"",
        "You walk past the house toward the quiet empty plot nearby..."
    };

    private readonly string[] tutorialPages = new string[]
    {
        "TUTORIAL 1/5 - START & AWAKENING:\n" +
        "1. Pick Boy or Girl, set your username, and choose Offline, Host Online, or Join Online.\n" +
        "2. Step through the opening argument, then move toward the snake in the plot to awaken your first power.\n" +
        "3. Type 'king66' anytime on your keyboard to unlock max stats, all gear, BlackHole, Sun, Fire & Lightning.",

        "TUTORIAL 2/5 - MOVEMENT, FLIGHT & CAMERA:\n" +
        "1. Walk/steer with WASD or Arrow keys (or mobile Fwd/Back/Right buttons).\n" +
        "2. Press Space to jump; press F to toggle 3D Flight (Space rises, Left Shift descends).\n" +
        "3. Move the mouse to orbit the third-person camera and scroll to zoom in or out.",

        "TUTORIAL 3/5 - COMBAT, WEAPONS, 10-SLOT BAR & STATS:\n" +
        "1. Left-click (or tap Attack) for weapon strikes; press W to open Weapon Select and equip owned weapons.\n" +
        "2. Hold R to charge a power blast and release R to fire; keys 1-9 and 0 trigger the 10-slot bar (C to assign).\n" +
        "3. Press K to open Stat Points and upgrade Speed, Durability, Strength, Flight, or Skill Focus.",

        "TUTORIAL 4/5 - CHAT, VOICE & FRIEND INVITES:\n" +
        "1. Press Y to type in the chat box and press Enter (or Send); press V to toggle Voice Talk.\n" +
        "2. Enter your friend's username and Room Code in the invite box to send a room invite.\n" +
        "3. Walk near an Alien and press E (or tap Talk) to open dialogue and befriend allies (+Allies).",

        "TUTORIAL 5/5 - HP RESPAWN, 50 UNIVERSES & BUILDS:\n" +
        "1. Defeat enemies/bosses to earn rewards and save your checkpoint. If HP hits 0, you respawn there.\n" +
        "2. Press U (or tap Warp) to travel across Universes #1 to #50 and swap skyboxes.\n" +
        "3. Export builds from File > Build Settings for Windows, macOS, and Android (test .apk on phone or LDPlayer)."
    };

    private string selectedAttackToAssign = "";
    private string alienDialogue = "";
    private GameObject currentTalkingAlien;
    private readonly HashSet<GameObject> befriendedAliens = new HashSet<GameObject>();
    private string statusBanner = "";
    private float bannerTimer = 0f;

    private readonly string[] levelUnlockPool = new string[]
    {
        "Chain Surge", "Meteor Crash", "Tidal Slash", "Gale Step", "Stone Wall",
        "Solar Flare", "Void Rift", "Chrono Pulse", "Sonic Boom", "Starfall Nova",
        "Gravity Crush", "Shadow Cloak", "Sandstorm Burst", "Frost Nova", "Magma Spear",
        "Singularity Pull", "Solar Supernova", "Cosmic Reign"
    };

    private readonly string[] shopWeapons = { "Solar Katana", "Void Blaster", "Thunder Spear", "Alien Glaive", "Nova Cannon", "Rift Scythe" };
    private readonly int[] weaponPrices = { 120, 180, 250, 200, 300, 350 };

    private readonly string[] shopInstruments = { "Sonic Flute", "Cosmic Drum", "Starlight Guitar" };
    private readonly int[] instrumentPrices = { 100, 150, 220 };

    private bool IsMultiplayerActive()
    {
        return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
    }

    private bool CanLocalControl()
    {
        return !IsMultiplayerActive() || IsOwner;
    }

    private string DisplayActorName()
    {
        return string.IsNullOrWhiteSpace(playerUsername) ? heroGender : playerUsername.Trim();
    }

    private static MultiverseAllInOneGame activeInstance;

    void Awake()
    {
        // Network player prefab instances are allowed to run independently on their owning clients.
        // The sample scene's non-prefab duplicates are reduced to one controller.
        bool isNetworkPlayerInstance = gameObject.name.EndsWith("(Clone)", StringComparison.Ordinal);

        if (isNetworkPlayerInstance)
            return;

        if (activeInstance == null)
        {
            MultiverseAllInOneGame[] controllers =
                FindObjectsByType<MultiverseAllInOneGame>(FindObjectsSortMode.None);

            foreach (MultiverseAllInOneGame candidate in controllers)
            {
                if (candidate != null && !candidate.gameObject.name.EndsWith("(Clone)", StringComparison.Ordinal) &&
                    string.Equals(candidate.gameObject.name, "player", StringComparison.OrdinalIgnoreCase))
                {
                    activeInstance = candidate;
                    break;
                }
            }

            if (activeInstance == null)
                activeInstance = this;
        }

        if (activeInstance != this)
        {
            enabled = false;
            return;
        }
    }

    void OnDestroy()
    {
        if (activeInstance == this)
            activeInstance = null;
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (controlledCamera == null) controlledCamera = Camera.main;
        if (voiceAudioSource == null) voiceAudioSource = GetComponent<AudioSource>();
        camYaw = transform.eulerAngles.y;

        lastWonBattlePosition = transform.position;
        lastWonBattleUniverse = currentUniverse;

        EnsureDefaultWeapon();
        InitializeAttacks();
        RecalculateStats(true);
        MultiverseSaveSystem.Load(this);
        EnsureOpeningSequenceObjects();
        EnsureCombatVisuals();
        EnsureCombatants();
        ApplyEnvironmentSkybox();
        InvokeRepeating(nameof(SaveProgress), 30f, 30f);
    }

    void EnsureCombatants()
    {
        // Convert scene placeholder targets into reusable gameplay actors at runtime.
        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
        HashSet<GameObject> configured = new HashSet<GameObject>();

        foreach (Collider targetCollider in colliders)
        {
            if (targetCollider == null) continue;
            GameObject target = targetCollider.transform.root.gameObject;
            if (!configured.Add(target)) continue;

            string targetTag = target.tag;
            if (targetTag != "Enemy" && targetTag != "Boss" && targetTag != "Alien") continue;

            MultiverseCombatant combatant = target.GetComponent<MultiverseCombatant>();
            if (combatant == null) combatant = target.AddComponent<MultiverseCombatant>();
            combatant.Configure(targetTag == "Boss", targetTag != "Alien", transform);
        }
    }

    public void SaveProgress()
    {
        if (playMode == PlayMode.Offline || !IsMultiplayerActive())
            MultiverseSaveSystem.Save(this);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveProgress();
    }

    void OnApplicationQuit()
    {
        SaveProgress();
    }

    void EnsureOpeningSequenceObjects()
    {
        // The checked-in sample scene has no assigned character models or snake reference.
        // Generate clear temporary stand-ins so the opening sequence is playable immediately.
        if (boyModel == null)
            boyModel = CreateAvatarStandIn("Generated Boy Avatar", new Color(0.18f, 0.48f, 0.95f), false);

        if (girlModel == null)
            girlModel = CreateAvatarStandIn("Generated Girl Avatar", new Color(0.82f, 0.32f, 0.72f), true);

        boyModel.SetActive(heroGender == "Boy");
        girlModel.SetActive(heroGender != "Boy");

        if (snakeLocation == null)
        {
            GameObject snake = new GameObject("Generated Awakening Snake");
            snake.transform.SetPositionAndRotation(
                transform.position + transform.forward * 8f + Vector3.up * 0.05f,
                Quaternion.LookRotation(-transform.forward));

            CreateVisualPrimitive(PrimitiveType.Capsule, "Snake Body", snake.transform,
                new Vector3(0f, 0.16f, 0f), new Vector3(0.22f, 0.22f, 0.7f),
                new Color(0.12f, 0.42f, 0.2f), Quaternion.Euler(90f, 0f, 0f));
            CreateVisualPrimitive(PrimitiveType.Sphere, "Snake Head", snake.transform,
                new Vector3(0f, 0.2f, 0.52f), new Vector3(0.34f, 0.25f, 0.34f),
                new Color(0.18f, 0.58f, 0.24f), Quaternion.identity);
            CreateVisualPrimitive(PrimitiveType.Sphere, "Snake Left Eye", snake.transform,
                new Vector3(-0.11f, 0.29f, 0.62f), Vector3.one * 0.055f,
                Color.yellow, Quaternion.identity);
            CreateVisualPrimitive(PrimitiveType.Sphere, "Snake Right Eye", snake.transform,
                new Vector3(0.11f, 0.29f, 0.62f), Vector3.one * 0.055f,
                Color.yellow, Quaternion.identity);

            snakeLocation = snake.transform;
        }

        if (attackSpawnPoint == null)
        {
            GameObject spawn = new GameObject("Generated Attack Spawn Point");
            spawn.transform.SetParent(transform, false);
            spawn.transform.localPosition = new Vector3(0f, 1.15f, 0.8f);
            attackSpawnPoint = spawn.transform;
        }
    }

    GameObject CreateAvatarStandIn(string avatarName, Color bodyColor, bool addHair)
    {
        GameObject root = new GameObject(avatarName);
        root.transform.SetParent(transform, false);
        root.transform.localPosition = Vector3.zero;

        CreateVisualPrimitive(PrimitiveType.Capsule, "Body", root.transform,
            new Vector3(0f, 0.92f, 0f), new Vector3(0.72f, 0.92f, 0.48f),
            bodyColor, Quaternion.identity);
        CreateVisualPrimitive(PrimitiveType.Sphere, "Head", root.transform,
            new Vector3(0f, 1.88f, 0f), new Vector3(0.34f, 0.38f, 0.34f),
            new Color(0.78f, 0.61f, 0.47f), Quaternion.identity);
        CreateVisualPrimitive(PrimitiveType.Capsule, "Left Arm", root.transform,
            new Vector3(-0.43f, 0.98f, 0f), new Vector3(0.2f, 0.5f, 0.2f),
            bodyColor * 0.85f, Quaternion.Euler(0f, 0f, -12f));
        CreateVisualPrimitive(PrimitiveType.Capsule, "Right Arm", root.transform,
            new Vector3(0.43f, 0.98f, 0f), new Vector3(0.2f, 0.5f, 0.2f),
            bodyColor * 0.85f, Quaternion.Euler(0f, 0f, 12f));
        if (addHair)
        {
            CreateVisualPrimitive(PrimitiveType.Sphere, "Hair", root.transform,
                new Vector3(0f, 2.08f, -0.04f), new Vector3(0.38f, 0.25f, 0.38f),
                new Color(0.16f, 0.09f, 0.05f), Quaternion.identity);
        }

        root.SetActive(false);
        return root;
    }

    GameObject CreateVisualPrimitive(PrimitiveType type, string objectName, Transform parent,
        Vector3 localPosition, Vector3 localScale, Color color, Quaternion localRotation)
    {
        GameObject visual = GameObject.CreatePrimitive(type);
        visual.name = objectName;
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = localPosition;
        visual.transform.localScale = localScale;
        visual.transform.localRotation = localRotation;

        Collider visualCollider = visual.GetComponent<Collider>();
        if (visualCollider != null)
            Destroy(visualCollider);

        Renderer visualRenderer = visual.GetComponent<Renderer>();
        if (visualRenderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                Material material = new Material(shader);
                material.color = color;
                visualRenderer.material = material;
            }
        }

        return visual;
    }

    void EnsureCombatVisuals()
    {
        if (weaponAuraEffect == null)
        {
            GameObject aura = new GameObject("Generated Weapon Charge Aura");
            aura.transform.SetParent(transform, false);
            aura.transform.localPosition = new Vector3(0f, 1f, 0f);
            ParticleSystem particles = aura.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.startLifetime = 0.55f;
            main.startSpeed = 0.7f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.25f, 0.75f, 1f, 0.8f);
            var emission = particles.emission;
            emission.rateOverTime = 36f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.85f;
            weaponAuraEffect = aura;
            aura.SetActive(false);
        }
    }

    void EnsureDefaultWeapon()
    {
        if (ownedWeapons == null) ownedWeapons = new List<string>();
        if (ownedWeapons.Count == 0) ownedWeapons.Add("Plasma Blade");
        if (string.IsNullOrWhiteSpace(activeWeapon)) activeWeapon = ownedWeapons[0];
        else if (!ownedWeapons.Contains(activeWeapon)) ownedWeapons.Add(activeWeapon);
    }

    public void SelectWeapon(string weaponName)
    {
        if (string.IsNullOrWhiteSpace(weaponName)) return;
        if (!ownedWeapons.Contains(weaponName))
        {
            ShowBanner($"You do not own '{weaponName}' yet. Buy it in the Shop (M).");
            return;
        }
        activeWeapon = weaponName;
        ShowBanner($"Equipped weapon: {activeWeapon}");
        TriggerVoiceTalkLine($"Equipped {activeWeapon}!");
    }

    void InitializeAttacks()
    {
        unlockedAttacks.Clear();
        unlockedAttacks.Add("Power Slash");
        unlockedAttacks.Add("Elemental Bolt");
        unlockedAttacks.Add("Shockwave");

        for (int i = 0; i < mainAttackBar.Length; i++)
        {
            mainAttackBar[i] = i < unlockedAttacks.Count ? unlockedAttacks[i] : "Empty";
        }
        selectedAttackToAssign = unlockedAttacks[0];
    }

    void RecalculateStats(bool healToFull)
    {
        maxHP = 100 + (durabilityStat * 25) + (level * 10);
        if (healToFull || currentHP > maxHP) currentHP = maxHP;
    }

    void SaveWonBattleCheckpoint(Vector3 battleSpot, int universeId)
    {
        lastWonBattlePosition = battleSpot;
        lastWonBattleUniverse = universeId;
        hasWonBattleCheckpoint = true;
    }

    void SyncUsername()
    {
        if (IsMultiplayerActive() && IsSpawned && IsOwner)
        {
            netUsername.Value = DisplayActorName();
        }
    }

    void SendFriendInviteByUsername()
    {
        string targetName = friendUsernameInput.Trim();
        if (string.IsNullOrEmpty(targetName))
        {
            ShowBanner("Enter a friend's username first.");
            return;
        }

        string codeText = string.IsNullOrWhiteSpace(sessionJoinCode) ? "ROOM-01" : sessionJoinCode.Trim();
        string inviteMsg = $"[Invite] {DisplayActorName()} invited '{targetName}' | Code: {codeText}";
        if (IsMultiplayerActive() && IsSpawned)
        {
            SendChatMessageRpc(inviteMsg);
        }
        else
        {
            AppendChatLine(inviteMsg);
        }
        ShowBanner($"Sent invite to '{targetName}' (Code: {codeText})");
    }

    void TriggerVoiceTalkLine(string spokenText)
    {
        if (!voiceTalkEnabled) return;
        if (voiceAudioSource != null && voiceCalloutClip != null)
        {
            voiceAudioSource.PlayOneShot(voiceCalloutClip);
        }
        AppendChatLine($"[Voice] {DisplayActorName()}: {spokenText}");
    }

    void AppendChatLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        chatHistory.Add(line);
        if (chatHistory.Count > 8)
            chatHistory.RemoveAt(0);
    }

    void SubmitChatMessage()
    {
        string trimmed = chatDraft.Trim();
        chatDraft = "";
        isTypingChat = false;
        if (string.IsNullOrEmpty(trimmed)) return;

        string formatted = $"{DisplayActorName()} (U#{currentUniverse}): {trimmed}";
        if (IsMultiplayerActive() && IsSpawned)
        {
            SendChatMessageRpc(formatted);
        }
        else
        {
            AppendChatLine(formatted);
        }
        TriggerVoiceTalkLine(trimmed);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SendChatMessageRpc(string formattedMessage)
    {
        AppendChatLine(formattedMessage);
    }

    void TakeDamageFromEnemies()
    {
        if (Time.time < nextEnemyHitTime || creatorModeActive) return;

        Collider[] nearby = Physics.OverlapSphere(transform.position, enemyDamageRange);
        int incoming = 0;

        foreach (var col in nearby)
        {
            if (befriendedAliens.Contains(col.gameObject)) continue;

            if (col.CompareTag("Boss"))
                incoming += Mathf.Max(8, baseEnemyDamage + (currentUniverse * 3) - (durabilityStat * 2));
            else if (col.CompareTag("Enemy") || col.CompareTag("Alien"))
                incoming += Mathf.Max(4, (baseEnemyDamage / 2) + currentUniverse - durabilityStat);
        }

        if (incoming > 0)
        {
            nextEnemyHitTime = Time.time + enemyDamageCooldown;
            currentHP = Mathf.Max(0, currentHP - incoming);

            if (currentHP <= 0)
            {
                RespawnAtLastWonBattle();
            }
        }
    }

    void RespawnAtLastWonBattle()
    {
        Vector3 respawnPos = hasWonBattleCheckpoint ? lastWonBattlePosition : transform.position;
        int respawnUniverse = hasWonBattleCheckpoint ? lastWonBattleUniverse : currentUniverse;

        if (controller != null) controller.enabled = false;
        transform.position = respawnPos + Vector3.up * 0.5f;
        velocity = Vector3.zero;
        isFlying = false;
        if (controller != null) controller.enabled = true;

        currentUniverse = respawnUniverse;
        ApplyEnvironmentSkybox();
        RecalculateStats(true);
        stage = GameStage.ActiveGameplay;

        ShowBanner($"HP reached 0! Respawned at last won battle area (Universe #{currentUniverse}) with full HP.");
    }

    void ListenForCreatorCode()
    {
        if (isTypingChat || string.IsNullOrEmpty(creatorCode) || string.IsNullOrEmpty(Input.inputString))
            return;

        foreach (char c in Input.inputString)
        {
            if (char.IsLetterOrDigit(c))
            {
                typedCodeBuffer += char.ToLowerInvariant(c);
                int maxLen = creatorCode.Length + 4;
                if (typedCodeBuffer.Length > maxLen)
                {
                    typedCodeBuffer = typedCodeBuffer.Substring(typedCodeBuffer.Length - maxLen);
                }

                if (typedCodeBuffer.EndsWith(creatorCode.ToLowerInvariant()))
                {
                    typedCodeBuffer = "";
                    ActivateCreatorMode();
                    break;
                }
            }
        }
    }

    public void ActivateCreatorMode()
    {
        creatorModeActive = true;
        level = 50;
        xp = 0;
        xpToNextLevel = 9999;
        statPoints = 99;
        money = 999999;
        defeatedBosses = MAX_UNIVERSES;
        alienAllies = 25;

        speedStat = 25;
        durabilityStat = 25;
        strengthStat = 25;
        flightStat = 25;
        focusStat = 25;
        RecalculateStats(true);

        unlockedPowers.Clear();
        foreach (PowerType p in Enum.GetValues(typeof(PowerType)))
        {
            unlockedPowers.Add(p);
        }
        activePower = PowerType.BlackHole;

        ownedWeapons.Clear();
        ownedWeapons.Add("Plasma Blade");
        foreach (string w in shopWeapons)
        {
            if (!ownedWeapons.Contains(w)) ownedWeapons.Add(w);
        }
        activeWeapon = "Rift Scythe";

        ownedInstruments.Clear();
        foreach (string inst in shopInstruments)
        {
            if (!ownedInstruments.Contains(inst)) ownedInstruments.Add(inst);
        }
        activeInstrument = "Starlight Guitar";

        unlockedAttacks.Clear();
        unlockedAttacks.Add("Power Slash");
        unlockedAttacks.Add("Elemental Bolt");
        unlockedAttacks.Add("Shockwave");
        foreach (string atk in levelUnlockPool)
        {
            if (!unlockedAttacks.Contains(atk)) unlockedAttacks.Add(atk);
        }

        string[] creatorBar = new string[]
        {
            "Singularity Pull", "Solar Supernova", "Chain Surge", "Meteor Crash", "Solar Flare",
            "Void Rift", "Chrono Pulse", "Starfall Nova", "Gravity Crush", "Cosmic Reign"
        };
        for (int i = 0; i < mainAttackBar.Length; i++)
        {
            mainAttackBar[i] = i < creatorBar.Length ? creatorBar[i] : unlockedAttacks[i % unlockedAttacks.Count];
        }

        if (currentUniverse == 0) currentUniverse = 1;
        SaveWonBattleCheckpoint(transform.position, currentUniverse);
        ApplyEnvironmentSkybox();

        if (stage == GameStage.CharacterSelect || stage == GameStage.ParentArgument ||
            stage == GameStage.ExploringPlot || stage == GameStage.ChoosePower)
        {
            stage = GameStage.ActiveGameplay;
        }

        SyncNetworkState();

        if (IsMultiplayerActive() && IsSpawned)
        {
            AnnounceCreatorActivationRpc($"{DisplayActorName()} (P#{OwnerClientId}) activated creator code '{creatorCode}'!");
        }
        else
        {
            ShowBanner("CREATOR CODE 'king66' ACTIVATED! Max gear, BlackHole, Sun, Fire & Lightning unlocked!");
        }
    }

    private void SyncNetworkState()
    {
        if (!IsMultiplayerActive() || !IsSpawned || !IsOwner) return;
        netLevel.Value = level;
        netPowerIndex.Value = (int)activePower;
        netCreatorUnlocked.Value = creatorModeActive;
        netUsername.Value = DisplayActorName();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void AnnounceCreatorActivationRpc(string message)
    {
        ShowBanner(message);
    }

    [Rpc(SendTo.Server)]
    private void RequestAttackImpactRpc(ulong targetNetworkObjectId, int damage, bool isBoss, int moneyReward, int xpReward, Vector3 battlePos, int universeId)
    {
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(targetNetworkObjectId, out NetworkObject targetObj))
        {
            if (targetObj != null && targetObj.IsSpawned)
            {
                targetObj.Despawn(true);
            }
        }
        AwardLootClientsRpc(OwnerClientId, damage, isBoss, moneyReward, xpReward, battlePos, universeId);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void AwardLootClientsRpc(ulong recipientClientId, int damage, bool isBoss, int moneyReward, int xpReward, Vector3 battlePos, int universeId)
    {
        if (!IsOwner && NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId != recipientClientId)
            return;

        SaveWonBattleCheckpoint(battlePos, universeId);
        money += moneyReward;
        GainXP(xpReward);
        if (isBoss) defeatedBosses++;
        ShowBanner($"Battle won ({damage} DMG)! Checkpoint saved at Universe #{universeId}. +${moneyReward}, +{xpReward} XP");
    }

    void Update()
    {
        if (!CanLocalControl()) return;

        if (bannerTimer > 0f) bannerTimer -= Time.deltaTime;
        ListenForCreatorCode();

        if (stage == GameStage.CharacterSelect || stage == GameStage.ParentArgument ||
            stage == GameStage.ChoosePower || stage == GameStage.TalkingToAlien)
        {
            return;
        }

        if (isTypingChat)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                SubmitChatMessage();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                isTypingChat = false;
                chatDraft = "";
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Y))
        {
            showChatBox = true;
            isTypingChat = true;
            return;
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            ToggleVoiceTalk();
        }

        if (Input.GetKeyDown(KeyCode.T)) showTutorialOverlay = !showTutorialOverlay;
        if (Input.GetKeyDown(KeyCode.K)) showStatsMenu = !showStatsMenu;
        if (Input.GetKeyDown(KeyCode.C)) showAttackBarMenu = !showAttackBarMenu;
        if (Input.GetKeyDown(KeyCode.M)) showShopMenu = !showShopMenu;
        if (Input.GetKeyDown(KeyCode.W)) showWeaponSelectMenu = !showWeaponSelectMenu;

        if (showStatsMenu || showAttackBarMenu || showShopMenu || showWeaponSelectMenu || showTutorialOverlay) return;

        HandleMovement();

        if (stage == GameStage.ExploringPlot && snakeLocation != null)
        {
            if (Vector3.Distance(transform.position, snakeLocation.position) <= snakeBiteDistance)
            {
                stage = GameStage.ChoosePower;
                ShowBanner("A snake strikes in the empty plot! Choose your awakened power.");
            }
            return;
        }

        TakeDamageFromEnemies();

        if (Input.GetKeyDown(KeyCode.F))
            ToggleFlight();

        if (Input.GetMouseButtonDown(0))
            UseWeaponAttack();

        HandleChargedAttack();

        if (Input.GetKeyDown(KeyCode.Alpha1)) TriggerAttackSlot(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) TriggerAttackSlot(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) TriggerAttackSlot(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) TriggerAttackSlot(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) TriggerAttackSlot(4);
        if (Input.GetKeyDown(KeyCode.Alpha6)) TriggerAttackSlot(5);
        if (Input.GetKeyDown(KeyCode.Alpha7)) TriggerAttackSlot(6);
        if (Input.GetKeyDown(KeyCode.Alpha8)) TriggerAttackSlot(7);
        if (Input.GetKeyDown(KeyCode.Alpha9)) TriggerAttackSlot(8);
        if (Input.GetKeyDown(KeyCode.Alpha0)) TriggerAttackSlot(9);

        if (Input.GetKeyDown(KeyCode.Tab))
            CyclePower();

        if (Input.GetKeyDown(KeyCode.E))
            TalkToNearbyAlien();

        if (Input.GetKeyDown(KeyCode.U))
            TravelNextUniverse();
    }

    void LateUpdate()
    {
        if (!CanLocalControl() || !enableThirdPersonCamera) return;
        if (controlledCamera == null) controlledCamera = Camera.main;
        if (controlledCamera == null || stage == GameStage.CharacterSelect) return;

        bool canOrbit = !requireRightMouseToOrbit || Input.GetMouseButton(1);
        if (canOrbit && !isTypingChat && !showStatsMenu && !showAttackBarMenu && !showShopMenu && !showWeaponSelectMenu && !showTutorialOverlay)
        {
            camYaw += Input.GetAxis("Mouse X") * cameraSensitivityX;
            camPitch -= Input.GetAxis("Mouse Y") * cameraSensitivityY;
            camPitch = Mathf.Clamp(camPitch, cameraMinPitch, cameraMaxPitch);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            cameraDistance = Mathf.Clamp(cameraDistance - scroll * 4f, cameraMinDistance, cameraMaxDistance);
        }

        transform.rotation = Quaternion.Euler(0f, camYaw, 0f);

        Vector3 pivot = transform.position + cameraPivotOffset;
        Quaternion rot = Quaternion.Euler(camPitch, camYaw, 0f);
        Vector3 dir = rot * Vector3.back;

        float dist = cameraDistance;
        if (Physics.SphereCast(pivot, 0.25f, dir, out RaycastHit hit, cameraDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            dist = Mathf.Clamp(hit.distance - 0.15f, cameraMinDistance, cameraDistance);
        }

        controlledCamera.transform.position = Vector3.Lerp(controlledCamera.transform.position, pivot + dir * dist, 14f * Time.deltaTime);
        controlledCamera.transform.rotation = Quaternion.Slerp(controlledCamera.transform.rotation, rot, 18f * Time.deltaTime);
    }

    void ToggleVoiceTalk()
    {
        voiceTalkEnabled = !voiceTalkEnabled;
        ShowBanner(voiceTalkEnabled ? "Voice Talk ON (V)" : "Voice Talk OFF (V)");
    }

    void ToggleFlight()
    {
        isFlying = !isFlying;
        velocity.y = 0f;
        ShowBanner(isFlying ? "Flight ON (Space up, Shift down)" : "Flight OFF");
        TriggerVoiceTalkLine(isFlying ? "Taking flight!" : "Landing.");
    }

    void CyclePower()
    {
        if (unlockedPowers.Count == 0) return;
        int nextIndex = (unlockedPowers.IndexOf(activePower) + 1) % unlockedPowers.Count;
        activePower = unlockedPowers[nextIndex];
        SyncNetworkState();
        ShowBanner($"Switched Power to {activePower}");
        TriggerVoiceTalkLine($"Switched to {activePower} power!");
    }

    void TravelNextUniverse()
    {
        if (currentUniverse >= MAX_UNIVERSES)
        {
            ShowBanner($"Already at Universe #{MAX_UNIVERSES}!");
            return;
        }
        currentUniverse++;
        ApplyEnvironmentSkybox();
        ShowBanner($"Warped to Universe #{currentUniverse} / {MAX_UNIVERSES}");
        TriggerVoiceTalkLine($"Warping to Universe #{currentUniverse}!");
    }

    void HandleMovement()
    {
        float walkSpeed = 7f + (speedStat * 1.2f);
        float flySpeed = 16f + (flightStat * 2.5f);

        float x = Mathf.Clamp(Input.GetAxis("Horizontal") + mobileMoveX, -1f, 1f);
        float z = Mathf.Clamp(Input.GetAxis("Vertical") + mobileMoveZ, -1f, 1f);
        Vector3 move = transform.right * x + transform.forward * z;

        if (isFlying)
        {
            float upDown = 0f;
            if (Input.GetKey(KeyCode.Space)) upDown = 1f;
            if (Input.GetKey(KeyCode.LeftShift)) upDown = -1f;
            controller.Move((move + Vector3.up * upDown).normalized * flySpeed * Time.deltaTime);
        }
        else
        {
            if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
            controller.Move(move * walkSpeed * Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Space) && controller.isGrounded) velocity.y = 8.5f;
            velocity.y -= 20f * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
        }
    }

    string GetPowerSignatureAttack(PowerType power)
    {
        switch (power)
        {
            case PowerType.BlackHole: return "Singularity Pull";
            case PowerType.Sun: return "Solar Supernova";
            case PowerType.Fire: return "Inferno Burst";
            case PowerType.Lightning: return "Thunder Judgment";
            default: return $"{power} Blast";
        }
    }

    void HandleChargedAttack()
    {
        if (Input.GetKey(KeyCode.R))
        {
            isCharging = true;
            chargePercent = Mathf.MoveTowards(chargePercent, maxCharge, chargeRate * Time.deltaTime);
            if (weaponAuraEffect != null && !weaponAuraEffect.activeSelf)
                weaponAuraEffect.SetActive(true);
        }
        else if (isCharging)
        {
            float ratio = chargePercent / maxCharge;
            int dmg = Mathf.RoundToInt((25 + focusStat * 12) * (0.6f + ratio * 1.8f));
            SpawnProjectileVisual(0.6f + ratio * 1.6f);
            string attackLabel = GetPowerSignatureAttack(activePower);
            ShowBanner($"{attackLabel} ({chargePercent:0}%) -> {dmg} DMG!");
            TriggerVoiceTalkLine($"{attackLabel}!");
            CheckEnemyHit(dmg, ratio >= 0.8f);

            chargePercent = 0f;
            isCharging = false;
            if (weaponAuraEffect != null)
                weaponAuraEffect.SetActive(false);
        }
    }

    void SpawnProjectileVisual(float scaleMultiplier)
    {
        Transform origin = attackSpawnPoint != null ? attackSpawnPoint : transform;
        Vector3 spawnPos = origin.position + origin.forward * 1.5f + Vector3.up * 0.35f;
        GameObject proj;

        if (projectilePrefab != null)
        {
            proj = Instantiate(projectilePrefab, spawnPos, origin.rotation);
        }
        else
        {
            // A visible fallback projectile keeps combat readable before custom VFX are assigned.
            proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            proj.name = activePower + " Projectile";
            proj.transform.SetPositionAndRotation(spawnPos, origin.rotation);
            Collider projectileCollider = proj.GetComponent<Collider>();
            if (projectileCollider != null) projectileCollider.isTrigger = true;

            Renderer renderer = proj.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader != null)
                {
                    Material material = new Material(shader);
                    material.color = GetPowerColor(activePower);
                    renderer.material = material;
                }
            }

            Light glow = proj.AddComponent<Light>();
            glow.color = GetPowerColor(activePower);
            glow.range = 4f;
            glow.intensity = 1.5f;
        }

        proj.transform.localScale *= scaleMultiplier;
        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb == null) rb = proj.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = origin.forward * 22f;
        Destroy(proj, 3f);
    }

    Color GetPowerColor(PowerType power)
    {
        switch (power)
        {
            case PowerType.Fire: return new Color(1f, 0.25f, 0.04f);
            case PowerType.Water: return new Color(0.1f, 0.55f, 1f);
            case PowerType.Wind: return new Color(0.65f, 0.95f, 1f);
            case PowerType.Earth: return new Color(0.48f, 0.3f, 0.16f);
            case PowerType.Nature: return new Color(0.2f, 0.85f, 0.25f);
            case PowerType.Plasma: return new Color(0.8f, 0.2f, 1f);
            case PowerType.Light: return new Color(1f, 0.95f, 0.4f);
            case PowerType.Sand: return new Color(0.86f, 0.68f, 0.35f);
            case PowerType.Ice: return new Color(0.45f, 0.9f, 1f);
            case PowerType.Lava: return new Color(1f, 0.22f, 0.02f);
            case PowerType.Shadow: return new Color(0.18f, 0.08f, 0.28f);
            case PowerType.Gravity: return new Color(0.35f, 0.2f, 0.75f);
            case PowerType.Time: return new Color(0.95f, 0.75f, 0.25f);
            case PowerType.Sound: return new Color(0.15f, 0.95f, 0.8f);
            case PowerType.Cosmic: return new Color(0.3f, 0.35f, 1f);
            case PowerType.BlackHole: return new Color(0.12f, 0.04f, 0.2f);
            case PowerType.Sun: return new Color(1f, 0.55f, 0.05f);
            default: return new Color(0.2f, 0.75f, 1f);
        }
    }

    void UseWeaponAttack()
    {
        int dmg = 20 + (strengthStat * 8) + (ownedWeapons.Count * 6) + (ownedInstruments.Count * 5) + (alienAllies * 6);
        string instText = activeInstrument != "None" ? $" + {activeInstrument}" : "";
        ShowBanner($"{activeWeapon}{instText} attack! ({dmg} DMG)");
        CheckEnemyHit(dmg, false);
    }

    void TriggerAttackSlot(int slotIndex)
    {
        currentSlotIndex = Mathf.Clamp(slotIndex, 0, 9);
        string attackName = mainAttackBar[currentSlotIndex];
        if (string.IsNullOrEmpty(attackName) || attackName == "Empty")
        {
            ShowBanner($"Slot {(currentSlotIndex + 1) % 10} is empty. Press C to assign an attack.");
            return;
        }

        int dmg = 30 + (focusStat * 10) + (strengthStat * 4) + (currentSlotIndex * 6) + (alienAllies * 8);
        SpawnProjectileVisual(1f + (currentSlotIndex * 0.1f));
        ShowBanner($"[{activePower}] {attackName} (Key {(currentSlotIndex + 1) % 10}) -> {dmg} DMG!");
        TriggerVoiceTalkLine(attackName);
        CheckEnemyHit(dmg, currentSlotIndex >= 7);
    }

    void CheckEnemyHit(int dmg, bool wideAoE)
    {
        Ray ray = new Ray(transform.position + Vector3.up, transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 32f))
        {
            if (befriendedAliens.Contains(hit.collider.gameObject)) return;

            bool isBoss = hit.collider.CompareTag("Boss");
            if (isBoss || hit.collider.CompareTag("Alien") || hit.collider.CompareTag("Enemy"))
            {
                if (ApplyCombatDamage(hit.collider.gameObject, dmg, isBoss))
                    ResolveTargetDefeat(hit.collider.gameObject, dmg, isBoss);
                return;
            }
        }

        if (wideAoE)
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, 14f);
            foreach (var col in hits)
            {
                if (befriendedAliens.Contains(col.gameObject)) continue;

                bool isBoss = col.CompareTag("Boss");
                if (isBoss || col.CompareTag("Alien") || col.CompareTag("Enemy"))
                {
                    if (ApplyCombatDamage(col.gameObject, dmg, isBoss))
                        ResolveTargetDefeat(col.gameObject, dmg, isBoss);
                    break;
                }
            }
        }
    }

    bool ApplyCombatDamage(GameObject target, int damage, bool isBoss)
    {
        if (target == null) return false;

        MultiverseCombatant combatant = target.GetComponent<MultiverseCombatant>();
        if (combatant == null)
        {
            combatant = target.AddComponent<MultiverseCombatant>();
            combatant.Configure(isBoss, target.tag != "Alien", transform);
        }

        return combatant.ApplyDamage(Mathf.Max(1, damage));
    }

    void ResolveTargetDefeat(GameObject target, int dmg, bool isBoss)
    {
        int rewardMoney = (isBoss ? 160 : 50) + (currentUniverse * 12);
        int rewardXp = isBoss ? 150 : 55;
        Vector3 battleSpot = transform.position;

        NetworkObject netObj = target.GetComponent<NetworkObject>();
        if (IsMultiplayerActive() && IsSpawned && netObj != null && netObj.IsSpawned)
        {
            RequestAttackImpactRpc(netObj.NetworkObjectId, dmg, isBoss, rewardMoney, rewardXp, battleSpot, currentUniverse);
            return;
        }

        SaveWonBattleCheckpoint(battleSpot, currentUniverse);
        LootDefeatedTarget(target, isBoss, rewardMoney, rewardXp);
        befriendedAliens.Remove(target);
        Destroy(target);
    }

    void LootDefeatedTarget(GameObject target, bool isBoss, int rewardMoney, int rewardXp)
    {
        money += rewardMoney;
        GainXP(rewardXp);

        string summary = $"+${rewardMoney}";

        Array allPowers = Enum.GetValues(typeof(PowerType));
        PowerType stolenPower = (PowerType)allPowers.GetValue(UnityEngine.Random.Range(0, allPowers.Length));
        if (!unlockedPowers.Contains(stolenPower) && UnityEngine.Random.value < (isBoss ? 0.85f : 0.4f))
        {
            unlockedPowers.Add(stolenPower);
            activePower = stolenPower;
            SyncNetworkState();
            summary += $" | New Power: {stolenPower}";
        }

        string[] lootWeapons = { "Alien Glaive", "Nova Cannon", "Rift Scythe" };
        string droppedWeapon = lootWeapons[UnityEngine.Random.Range(0, lootWeapons.Length)];
        if (!ownedWeapons.Contains(droppedWeapon) && UnityEngine.Random.value < (isBoss ? 0.75f : 0.35f))
        {
            ownedWeapons.Add(droppedWeapon);
            activeWeapon = droppedWeapon;
            summary += $" | Looted: {droppedWeapon}";
        }

        if (isBoss)
        {
            defeatedBosses++;
            if (defeatedBosses >= MAX_UNIVERSES)
                summary += " | KING OF THE UNIVERSE!";
        }

        ShowBanner($"Won battle vs {target.name}: {summary} (Checkpoint set)");
        TriggerVoiceTalkLine("Victory!");
    }

    void GainXP(int amount)
    {
        xp += amount;
        while (xp >= xpToNextLevel)
        {
            xp -= xpToNextLevel;
            level++;
            xpToNextLevel += 50;
            statPoints += 3;
            RecalculateStats(true);
            SyncNetworkState();

            string newAbility = GetNextLevelUnlockAttack();
            if (!unlockedAttacks.Contains(newAbility))
            {
                unlockedAttacks.Add(newAbility);
                AutoAssignEmptySlot(newAbility);
            }

            ShowBanner($"LEVEL UP ({level})! +3 Stat Points (K) & Unlocked '{newAbility}' (C to set bar)");
        }
    }

    string GetNextLevelUnlockAttack()
    {
        int idx = Math.Max(0, (level - 2) % levelUnlockPool.Length);
        string candidate = levelUnlockPool[idx];
        return !unlockedAttacks.Contains(candidate) ? candidate : $"{activePower} Surge Lv.{level}";
    }

    void AutoAssignEmptySlot(string attackName)
    {
        for (int i = 0; i < mainAttackBar.Length; i++)
        {
            if (mainAttackBar[i] == "Empty")
            {
                mainAttackBar[i] = attackName;
                return;
            }
        }
    }

    void TalkToNearbyAlien()
    {
        Collider[] nearby = Physics.OverlapSphere(transform.position, 6f);
        foreach (var col in nearby)
        {
            if (col.CompareTag("Alien"))
            {
                currentTalkingAlien = col.gameObject;
                stage = GameStage.TalkingToAlien;
                string statusText = befriendedAliens.Contains(currentTalkingAlien) ? "Friendly Ally" : "Neutral Alien";
                alienDialogue = $"Alien ({statusText}, Universe #{currentUniverse}): \"Greetings, {DisplayActorName()} ({heroGender})! Your {activePower} and {activeWeapon} draw attention. Join forces?\"";
                return;
            }
        }
        ShowBanner("Walk closer to an Alien and press E to talk.");
    }

    void BefriendCurrentAlien()
    {
        if (currentTalkingAlien != null && !befriendedAliens.Contains(currentTalkingAlien))
        {
            befriendedAliens.Add(currentTalkingAlien);
        }
        alienAllies++;
        currentTalkingAlien = null;
        stage = GameStage.ActiveGameplay;
        ShowBanner($"Alien joined as a friendly ally! Allies: {alienAllies}");
    }

    void ApplyEnvironmentSkybox()
    {
        if (currentUniverse <= 0)
        {
            if (earthSkybox != null) RenderSettings.skybox = earthSkybox;
        }
        else if (spaceSkyboxes != null && spaceSkyboxes.Length > 0)
        {
            RenderSettings.skybox = spaceSkyboxes[(currentUniverse - 1) % spaceSkyboxes.Length];
        }
        DynamicGI.UpdateEnvironment();
    }

    void ShowBanner(string text)
    {
        statusBanner = text;
        bannerTimer = 4f;
        Debug.Log(text);
    }

    void DrawHealthBar(float x, float y, float width, float height)
    {
        float ratio = maxHP > 0 ? Mathf.Clamp01((float)currentHP / maxHP) : 0f;
        GUI.Box(new Rect(x, y, width, height), "");
        if (ratio > 0f)
        {
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = ratio > 0.35f ? Color.green : Color.red;
            GUI.Box(new Rect(x + 2, y + 2, (width - 4) * ratio, height - 4), "");
            GUI.backgroundColor = prev;
        }
        GUI.Label(new Rect(x + 8, y + 2, width - 16, height - 4), $"HP: {currentHP} / {maxHP}");
    }

    void DrawChatBox(GUIStyle box, GUIStyle btn)
    {
        if (!showChatBox) return;

        float boxW = 340f;
        float boxH = 165f;
        float x = 15f;
        float y = Screen.height - 220f;

        GUI.Box(new Rect(x, y, boxW, boxH), "CHAT & VOICE LOG", box);

        string logText = string.Join("\n", chatHistory);
        GUI.Label(new Rect(x + 8, y + 22, boxW - 16, boxH - 60), logText);

        chatDraft = GUI.TextField(new Rect(x + 8, y + boxH - 34, boxW - 76, 26), chatDraft);
        if (GUI.Button(new Rect(x + boxW - 64, y + boxH - 34, 56, 26), "Send", btn))
        {
            SubmitChatMessage();
        }
    }

    void DrawFriendInviteBox(GUIStyle box, GUIStyle btn)
    {
        if (!showInviteBox) return;

        float w = 310f;
        float h = 135f;
        float x = Screen.width - w - 15f;
        float y = Screen.height - h - 190f;

        GUI.Box(new Rect(x, y, w, h), "FRIEND INVITE (BY USERNAME)", box);
        GUI.Label(new Rect(x + 8, y + 22, 110, 22), "Your Name:");
        playerUsername = GUI.TextField(new Rect(x + 115, y + 22, w - 125, 22), playerUsername);

        GUI.Label(new Rect(x + 8, y + 48, 110, 22), "Friend Name:");
        friendUsernameInput = GUI.TextField(new Rect(x + 115, y + 48, w - 125, 22), friendUsernameInput);

        GUI.Label(new Rect(x + 8, y + 74, 110, 22), "Room Code:");
        sessionJoinCode = GUI.TextField(new Rect(x + 115, y + 74, w - 125, 22), sessionJoinCode);

        if (GUI.Button(new Rect(x + 8, y + 101, w - 16, 26), "Invite Friend", btn))
        {
            SyncUsername();
            SendFriendInviteByUsername();
        }
    }

    void DrawTutorialOverlay(GUIStyle box, GUIStyle btn)
    {
        GUI.Box(new Rect(Screen.width / 2 - 330, Screen.height / 2 - 185, 660, 370), tutorialPages[tutorialPageIndex], box);

        if (GUI.Button(new Rect(Screen.width / 2 - 260, Screen.height / 2 + 125, 140, 36), "Previous", btn))
        {
            tutorialPageIndex = (tutorialPageIndex - 1 + tutorialPages.Length) % tutorialPages.Length;
        }

        if (GUI.Button(new Rect(Screen.width / 2 - 70, Screen.height / 2 + 125, 140, 36), "Next", btn))
        {
            tutorialPageIndex = (tutorialPageIndex + 1) % tutorialPages.Length;
        }

        if (GUI.Button(new Rect(Screen.width / 2 + 120, Screen.height / 2 + 125, 140, 36), "Close (T)", btn))
        {
            showTutorialOverlay = false;
        }
    }

    void DrawMobileControls(GUIStyle btn)
    {
        if (!showMobileControls) return;

        // Four-direction touch movement. RepeatButton keeps movement active while held.
        if (GUI.RepeatButton(new Rect(20, Screen.height - 395, 58, 42), "Fwd")) mobileMoveZ = 1f;
        else if (GUI.RepeatButton(new Rect(20, Screen.height - 348, 58, 42), "Back")) mobileMoveZ = -1f;
        else if (!Input.GetKey(KeyCode.W) && !Input.GetKey(KeyCode.S) &&
                 !Input.GetKey(KeyCode.UpArrow) && !Input.GetKey(KeyCode.DownArrow)) mobileMoveZ = 0f;

        if (GUI.RepeatButton(new Rect(84, Screen.height - 372, 58, 42), "Left")) mobileMoveX = -1f;
        else if (GUI.RepeatButton(new Rect(148, Screen.height - 372, 58, 42), "Right")) mobileMoveX = 1f;
        else if (!Input.GetKey(KeyCode.A) && !Input.GetKey(KeyCode.D) &&
                 !Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.RightArrow)) mobileMoveX = 0f;

        if (GUI.Button(new Rect( Screen.width - 268, Screen.height - 466, 120, 34), "Jump", btn) &&
            !isFlying && controller != null && controller.isGrounded)
        {
            velocity.y = 8.5f;
        }

        if (GUI.Button(new Rect(Screen.width - 140, Screen.height - 466, 120, 34), "Attack", btn))
            UseWeaponAttack();

        if (GUI.Button(new Rect(Screen.width - 140, Screen.height - 428, 120, 34), $"Slot {(currentSlotIndex + 1) % 10}", btn))
            TriggerAttackSlot(currentSlotIndex);

        if (GUI.Button(new Rect(Screen.width - 140, Screen.height - 390, 120, 34), isFlying ? "Land (F)" : "Fly (F)", btn))
            ToggleFlight();

        if (GUI.Button(new Rect(Screen.width - 268, Screen.height - 428, 120, 34), "Talk (E)", btn))
            TalkToNearbyAlien();

        if (GUI.Button(new Rect(Screen.width - 268, Screen.height - 390, 120, 34), "Warp (U)", btn))
            TravelNextUniverse();
    }

    void OnGUI()
    {
        if (!CanLocalControl()) return;

        GUIStyle box = new GUIStyle(GUI.skin.box) { fontSize = 13, wordWrap = true };
        GUIStyle btn = new GUIStyle(GUI.skin.button) { fontSize = 13 };

        if (showTutorialOverlay)
        {
            DrawTutorialOverlay(box, btn);
            return;
        }

        if (stage == GameStage.CharacterSelect)
        {
            GUI.Box(new Rect(Screen.width / 2 - 220, Screen.height / 2 - 205, 440, 415), "SOLO & MULTIPLAYER SETUP", box);

            GUI.Label(new Rect(Screen.width / 2 - 170, Screen.height / 2 - 165, 110, 26), "Username:");
            playerUsername = GUI.TextField(new Rect(Screen.width / 2 - 60, Screen.height / 2 - 165, 230, 26), playerUsername);

            if (GUI.Button(new Rect(Screen.width / 2 - 170, Screen.height / 2 - 125, 160, 35), $"Hero: {heroGender}", btn))
            {
                heroGender = heroGender == "Boy" ? "Girl" : "Boy";
                if (boyModel != null) boyModel.SetActive(heroGender == "Boy");
                if (girlModel != null) girlModel.SetActive(heroGender == "Girl");
            }

            if (GUI.Button(new Rect(Screen.width / 2 + 10, Screen.height / 2 - 125, 160, 35), $"Power: {activePower}", btn))
            {
                int next = ((int)activePower + 1) % Enum.GetValues(typeof(PowerType)).Length;
                activePower = (PowerType)next;
                unlockedPowers = new List<PowerType> { activePower };
                SyncNetworkState();
            }

            if (GUI.Button(new Rect(Screen.width / 2 - 160, Screen.height / 2 - 72, 320, 36), "Play Offline (Solo)", btn))
            {
                playMode = PlayMode.Offline;
                stage = GameStage.ParentArgument;
            }

            if (GUI.Button(new Rect(Screen.width / 2 - 160, Screen.height / 2 - 28, 320, 36), "Host Online Multiplayer", btn))
            {
                if (NetworkManager.Singleton == null)
                {
                    ShowBanner("Online play is not configured yet: add a NetworkManager and Unity Transport to the scene.");
                }
                else if (NetworkManager.Singleton.NetworkConfig.NetworkTransport == null)
                {
                    ShowBanner("Online play needs a configured Network Transport. Offline mode is still available.");
                }
                else
                {
                    playMode = PlayMode.OnlineHost;
                    SyncUsername();
                    if (NetworkManager.Singleton.StartHost())
                    {
                        SyncNetworkState();
                        stage = GameStage.ParentArgument;
                    }
                    else
                    {
                        ShowBanner("Could not start host. Check the NetworkManager and transport settings.");
                    }
                }
            }

            if (GUI.Button(new Rect(Screen.width / 2 - 160, Screen.height / 2 + 16, 320, 36), "Join Online Multiplayer", btn))
            {
                if (NetworkManager.Singleton == null || NetworkManager.Singleton.NetworkConfig.NetworkTransport == null)
                {
                    ShowBanner("Online play is not configured yet: add a NetworkManager and Unity Transport to the scene.");
                }
                else
                {
                    playMode = PlayMode.OnlineClient;
                    SyncUsername();
                    if (NetworkManager.Singleton.StartClient())
                    {
                        stage = GameStage.ParentArgument;
                    }
                    else
                    {
                        ShowBanner("Could not connect. Check the host address and Network Transport settings.");
                    }
                }
            }

            if (GUI.Button(new Rect(Screen.width / 2 - 160, Screen.height / 2 + 60, 320, 36), "Text Tutorial (T)", btn))
            {
                showTutorialOverlay = true;
            }
            return;
        }

        if (stage == GameStage.ParentArgument)
        {
            GUI.Box(new Rect(Screen.width / 2 - 270, Screen.height - 165, 540, 125), parentArgumentLines[dialogueIndex], box);
            if (GUI.Button(new Rect(Screen.width / 2 - 70, Screen.height - 78, 140, 35), "Continue", btn))
            {
                dialogueIndex++;
                if (dialogueIndex >= parentArgumentLines.Length)
                    stage = GameStage.ExploringPlot;
            }
            return;
        }

        if (stage == GameStage.ChoosePower)
        {
            GUI.Box(new Rect(Screen.width / 2 - 210, Screen.height / 2 - 120, 420, 240), "SNAKE BITE! SELECT AWAKENED POWER:", box);
            PowerType[] starters = { PowerType.Lightning, PowerType.Fire, PowerType.Ice };
            for (int i = 0; i < starters.Length; i++)
            {
                PowerType p = starters[i];
                if (GUI.Button(new Rect(Screen.width / 2 - 130, Screen.height / 2 - 55 + (i * 52), 260, 42), $"{p} Power", btn))
                {
                    activePower = p;
                    if (!unlockedPowers.Contains(p)) unlockedPowers.Add(p);
                    if (currentUniverse == 0) currentUniverse = 1;
                    SaveWonBattleCheckpoint(transform.position, currentUniverse);
                    ApplyEnvironmentSkybox();
                    SyncNetworkState();
                    stage = GameStage.ActiveGameplay;
                    ShowBanner($"{p} awakened! Press F to fly, R to charge, U for universes.");
                }
            }
            return;
        }

        if (stage == GameStage.TalkingToAlien)
        {
            GUI.Box(new Rect(Screen.width / 2 - 260, Screen.height - 170, 520, 130), alienDialogue, box);
            if (GUI.Button(new Rect(Screen.width / 2 - 200, Screen.height - 80, 180, 35), "Befriend (+Ally)", btn))
            { BefriendCurrentAlien(); }
            if (GUI.Button(new Rect(Screen.width / 2 + 20, Screen.height - 80, 180, 35), "Leave", btn))
            { currentTalkingAlien = null; stage = GameStage.ActiveGameplay; }
            return;
        }

        if (showWeaponSelectMenu)
        {
            EnsureDefaultWeapon();
            float wBoxW = 460f;
            float wBoxH = Mathf.Max(220f, 120f + (ownedWeapons.Count * 42f));
            float wLeft = Screen.width / 2f - wBoxW / 2f;
            float wTop = Screen.height / 2f - wBoxH / 2f;

            GUI.Box(new Rect(wLeft, wTop, wBoxW, wBoxH), $"SELECT WEAPON (Equipped: {activeWeapon})", box);

            for (int i = 0; i < ownedWeapons.Count; i++)
            {
                string wpn = ownedWeapons[i];
                bool isEquipped = wpn == activeWeapon;
                string label = isEquipped ? $"[Equipped] {wpn}" : $"Equip {wpn}";
                if (GUI.Button(new Rect(wLeft + 30f, wTop + 44f + (i * 40f), wBoxW - 60f, 34f), label, btn))
                {
                    SelectWeapon(wpn);
                }
            }

            if (GUI.Button(new Rect(Screen.width / 2f - 80f, wTop + wBoxH - 46f, 160f, 34f), "Close (W)", btn))
            {
                showWeaponSelectMenu = false;
            }
            return;
        }

        if (showStatsMenu)
        {
            GUI.Box(new Rect(Screen.width / 2 - 240, Screen.height / 2 - 190, 480, 380), $"STAT POINTS (Available: {statPoints})", box);
            int y0 = Screen.height / 2 - 140;

            if (GUI.Button(new Rect(Screen.width / 2 - 200, y0, 400, 36), $"Speed: {speedStat} (+1.2 Walk Speed)", btn) && statPoints > 0)
            { speedStat++; statPoints--; }

            if (GUI.Button(new Rect(Screen.width / 2 - 200, y0 + 45, 400, 36), $"Durability: {durabilityStat} (+25 Max HP)", btn) && statPoints > 0)
            { durabilityStat++; statPoints--; RecalculateStats(true); }

            if (GUI.Button(new Rect(Screen.width / 2 - 200, y0 + 90, 400, 36), $"Strength: {strengthStat} (+8 Weapon DMG)", btn) && statPoints > 0)
            { strengthStat++; statPoints--; }

            if (GUI.Button(new Rect(Screen.width / 2 - 200, y0 + 135, 400, 36), $"Flight: {flightStat} (+2.5 Fly Speed)", btn) && statPoints > 0)
            { flightStat++; statPoints--; }

            if (GUI.Button(new Rect(Screen.width / 2 - 200, y0 + 180, 400, 36), $"Skill Focus: {focusStat} (+10 Skill DMG)", btn) && statPoints > 0)
            { focusStat++; statPoints--; }

            if (GUI.Button(new Rect(Screen.width / 2 - 80, y0 + 240, 160, 36), "Close (K)", btn))
                showStatsMenu = false;
            return;
        }

        if (showAttackBarMenu)
        {
            GUI.Box(new Rect(Screen.width / 2 - 330, Screen.height / 2 - 210, 660, 420),
                $"10-SLOT ATTACK BAR | Selected: {selectedAttackToAssign}", box);

            for (int i = 0; i < unlockedAttacks.Count; i++)
            {
                string atk = unlockedAttacks[i];
                if (GUI.Button(new Rect(Screen.width / 2 - 305, Screen.height / 2 - 165 + (i * 30), 280, 26), atk, btn))
                    selectedAttackToAssign = atk;
            }

            for (int s = 0; s < 10; s++)
            {
                int keyNum = (s + 1) % 10;
                if (GUI.Button(new Rect(Screen.width / 2 + 15, Screen.height / 2 - 165 + (s * 30), 300, 26),
                    $"Slot [{keyNum}]: {mainAttackBar[s]} (Assign)", btn))
                {
                    mainAttackBar[s] = selectedAttackToAssign;
                }
            }

            if (GUI.Button(new Rect(Screen.width / 2 - 80, Screen.height / 2 + 160, 160, 36), "Done (C)", btn))
                showAttackBarMenu = false;
            return;
        }

        if (showShopMenu)
        {
            GUI.Box(new Rect(Screen.width / 2 - 260, Screen.height / 2 - 200, 520, 400), $"SHOP (Money: ${money})", box);
            for (int i = 0; i < shopWeapons.Length; i++)
            {
                string w = shopWeapons[i]; int cost = weaponPrices[i];
                if (GUI.Button(new Rect(Screen.width / 2 - 230, Screen.height / 2 - 150 + (i * 45), 220, 38),
                    ownedWeapons.Contains(w) ? $"Equip {w}" : $"Buy {w} (${cost})", btn))
                {
                    if (ownedWeapons.Contains(w)) SelectWeapon(w);
                    else if (money >= cost) { money -= cost; ownedWeapons.Add(w); SelectWeapon(w); }
                }
            }
            for (int i = 0; i < shopInstruments.Length; i++)
            {
                string inst = shopInstruments[i]; int cost = instrumentPrices[i];
                if (GUI.Button(new Rect(Screen.width / 2 + 10, Screen.height / 2 - 150 + (i * 45), 220, 38),
                    ownedInstruments.Contains(inst) ? $"Play {inst}" : $"Buy {inst} (${cost})", btn))
                {
                    if (ownedInstruments.Contains(inst)) activeInstrument = inst;
                    else if (money >= cost) { money -= cost; ownedInstruments.Add(inst); activeInstrument = inst; }
                }
            }
            if (GUI.Button(new Rect(Screen.width / 2 - 80, Screen.height / 2 + 140, 160, 38), "Close (M)", btn))
                showShopMenu = false;
            return;
        }

        string creatorTag = creatorModeActive ? " [CREATOR: king66]" : "";
        string title = defeatedBosses >= MAX_UNIVERSES ? "KING OF THE UNIVERSE" : $"Lvl {level}";
        string voiceTag = voiceTalkEnabled ? "Voice:ON" : "Voice:OFF";
        string topHud = $"{DisplayActorName()} | {title}{creatorTag} (XP {xp}/{xpToNextLevel}) | ${money} | U#{currentUniverse}/{MAX_UNIVERSES} | Pts:{statPoints}(K) | {voiceTag}(V)\n" +
                        $"Mode:{playMode} | Hero:{heroGender} | Power:{activePower}(Tab) | Wpn:{activeWeapon}(W) | Inst:{activeInstrument} | Allies:{alienAllies}\n" +
                        "WASD Move | F Fly | Click Wpn | W Weapons | Hold R Charge | E Talk | Y Chat | V Voice | C Bar | M Shop | U Universe | T Guide | 'king66'";
        GUI.Box(new Rect(15, 15, 880, 76), topHud, box);
        DrawHealthBar(15, 96, 260, 24);

        if (GUI.Button(new Rect(Screen.width - 655, 15, 105, 32), "Weapons (W)", btn)) showWeaponSelectMenu = !showWeaponSelectMenu;
        if (GUI.Button(new Rect(Screen.width - 545, 15, 95, 32), voiceTalkEnabled ? "Voice ON" : "Voice OFF", btn)) ToggleVoiceTalk();
        if (GUI.Button(new Rect(Screen.width - 445, 15, 95, 32), "Guide (T)", btn)) showTutorialOverlay = !showTutorialOverlay;
        if (GUI.Button(new Rect(Screen.width - 345, 15, 100, 32), "Stats (K)", btn)) showStatsMenu = !showStatsMenu;
        if (GUI.Button(new Rect(Screen.width - 240, 15, 110, 32), "10-Bar (C)", btn)) showAttackBarMenu = !showAttackBarMenu;
        if (GUI.Button(new Rect(Screen.width - 125, 15, 110, 32), "Shop (M)", btn)) showShopMenu = !showShopMenu;

        DrawChatBox(box, btn);
        DrawFriendInviteBox(box, btn);
        DrawMobileControls(btn);

        string barLine = "";
        for (int i = 0; i < 10; i++)
        {
            int keyNum = (i + 1) % 10;
            barLine += $"[{keyNum}] {mainAttackBar[i]}   ";
        }
        GUI.Box(new Rect(15, Screen.height - 46, Screen.width - 30, 34), barLine, box);

        if (isCharging || chargePercent > 0f)
            GUI.Box(new Rect(Screen.width / 2 - 120, Screen.height - 135, 240, 32), $"Charging: {chargePercent:0}% (Release R)", box);

        if (bannerTimer > 0f)
            GUI.Box(new Rect(Screen.width / 2 - 280, Screen.height - 92, 560, 40), statusBanner, box);
    }
}