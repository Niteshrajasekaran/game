using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Versioned local save data for the offline campaign.
/// Uses PlayerPrefs for a portable prototype save; production releases should
/// move this payload to a platform/cloud save provider and add migration tests.
/// </summary>
public static class MultiverseSaveSystem
{
    private const string SaveKey = "multiverse.save.v1";
    private const int CurrentVersion = 1;

    [Serializable]
    private sealed class SaveData
    {
        public int version = CurrentVersion;
        public int level, xp, xpToNextLevel, statPoints, currentHP, maxHP, money, currentUniverse;
        public int defeatedBosses, alienAllies, activePower, lastWonBattleUniverse;
        public int speedStat, durabilityStat, strengthStat, flightStat, focusStat;
        public bool hasWonBattleCheckpoint, creatorModeActive;
        public float checkpointX, checkpointY, checkpointZ;
        public string activeWeapon, activeInstrument;
        public List<int> unlockedPowers = new List<int>();
        public List<string> ownedWeapons = new List<string>();
        public List<string> ownedInstruments = new List<string>();
        public List<string> unlockedAttacks = new List<string>();
        public string[] attackBar = new string[10];
    }

    public static void Save(MultiverseAllInOneGame game)
    {
        if (game == null) return;

        SaveData data = new SaveData
        {
            level = game.level,
            xp = game.xp,
            xpToNextLevel = game.xpToNextLevel,
            statPoints = game.statPoints,
            currentHP = game.currentHP,
            maxHP = game.maxHP,
            money = game.money,
            currentUniverse = game.currentUniverse,
            defeatedBosses = game.defeatedBosses,
            alienAllies = game.alienAllies,
            activePower = (int)game.activePower,
            lastWonBattleUniverse = game.lastWonBattleUniverse,
            speedStat = game.speedStat,
            durabilityStat = game.durabilityStat,
            strengthStat = game.strengthStat,
            flightStat = game.flightStat,
            focusStat = game.focusStat,
            hasWonBattleCheckpoint = game.hasWonBattleCheckpoint,
            creatorModeActive = game.creatorModeActive,
            checkpointX = game.lastWonBattlePosition.x,
            checkpointY = game.lastWonBattlePosition.y,
            checkpointZ = game.lastWonBattlePosition.z,
            activeWeapon = game.activeWeapon,
            activeInstrument = game.activeInstrument,
            ownedWeapons = new List<string>(game.ownedWeapons),
            ownedInstruments = new List<string>(game.ownedInstruments),
            unlockedAttacks = new List<string>(game.unlockedAttacks),
            attackBar = (string[])game.mainAttackBar.Clone()
        };

        foreach (MultiverseAllInOneGame.PowerType power in game.unlockedPowers)
            data.unlockedPowers.Add((int)power);

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static bool Load(MultiverseAllInOneGame game)
    {
        if (game == null || !PlayerPrefs.HasKey(SaveKey)) return false;

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            if (data == null || data.version != CurrentVersion) return false;

            game.level = Mathf.Max(1, data.level);
            game.xp = Mathf.Max(0, data.xp);
            game.xpToNextLevel = Mathf.Max(100, data.xpToNextLevel);
            game.statPoints = Mathf.Max(0, data.statPoints);
            game.maxHP = Mathf.Max(1, data.maxHP);
            game.currentHP = Mathf.Clamp(data.currentHP, 1, game.maxHP);
            game.money = Mathf.Max(0, data.money);
            game.currentUniverse = Mathf.Clamp(data.currentUniverse, 0, MultiverseAllInOneGame.MAX_UNIVERSES);
            game.defeatedBosses = Mathf.Max(0, data.defeatedBosses);
            game.alienAllies = Mathf.Max(0, data.alienAllies);
            game.activePower = (MultiverseAllInOneGame.PowerType)Mathf.Clamp(
                data.activePower, 0, Enum.GetValues(typeof(MultiverseAllInOneGame.PowerType)).Length - 1);
            game.lastWonBattleUniverse = Mathf.Clamp(data.lastWonBattleUniverse, 0, MultiverseAllInOneGame.MAX_UNIVERSES);
            game.speedStat = Mathf.Max(1, data.speedStat);
            game.durabilityStat = Mathf.Max(1, data.durabilityStat);
            game.strengthStat = Mathf.Max(1, data.strengthStat);
            game.flightStat = Mathf.Max(1, data.flightStat);
            game.focusStat = Mathf.Max(1, data.focusStat);
            game.hasWonBattleCheckpoint = data.hasWonBattleCheckpoint;
            game.creatorModeActive = data.creatorModeActive;
            game.lastWonBattlePosition = new Vector3(data.checkpointX, data.checkpointY, data.checkpointZ);
            if (!string.IsNullOrEmpty(data.activeWeapon)) game.activeWeapon = data.activeWeapon;
            if (!string.IsNullOrEmpty(data.activeInstrument)) game.activeInstrument = data.activeInstrument;

            game.unlockedPowers.Clear();
            if (data.unlockedPowers != null)
            foreach (int power in data.unlockedPowers)
            {
                if (power >= 0 && power < Enum.GetValues(typeof(MultiverseAllInOneGame.PowerType)).Length)
                    game.unlockedPowers.Add((MultiverseAllInOneGame.PowerType)power);
            }
            if (game.unlockedPowers.Count == 0)
                game.unlockedPowers.Add(game.activePower);

            ReplaceList(game.ownedWeapons, data.ownedWeapons);
            ReplaceList(game.ownedInstruments, data.ownedInstruments);
            ReplaceList(game.unlockedAttacks, data.unlockedAttacks);
            if (data.attackBar != null && data.attackBar.Length == game.mainAttackBar.Length)
                Array.Copy(data.attackBar, game.mainAttackBar, game.mainAttackBar.Length);

            if (!game.ownedWeapons.Contains("Plasma Blade"))
                game.ownedWeapons.Insert(0, "Plasma Blade");
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Multiverse save could not be loaded: " + exception.Message);
            return false;
        }
    }

    public static void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    private static void ReplaceList(List<string> destination, List<string> source)
    {
        destination.Clear();
        if (source != null) destination.AddRange(source);
    }
}
