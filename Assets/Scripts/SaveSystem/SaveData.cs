using System.Collections.Generic;

/// <summary>
/// Plain data container. All fields here will be written to / read from the save file.
/// Add new fields here when you need to persist more data.
/// </summary>
[System.Serializable]
public class SaveData
{
    // ---- PlayerLevel ----
    public int level      = 1;
    public int currentExp = 0;

    // ---- PlayerWallet ----
    public int gold = 0;

    // ---- PlayerStats (runtime values only, max values are recalculated from level) ----
    public int currentHP   = 0;
    public int currentMana = 0;

    // ---- World position ----
    public float playerPosX = 0f;
    public float playerPosY = 0f;
    public string lastMapID = "MainMap";

    // ---- Inventory ----
    // Parallel lists: inventoryItemIDs[i] pairs with inventoryItemAmounts[i].
    public List<string> inventoryItemIDs     = new List<string>();
    public List<int>    inventoryItemAmounts = new List<int>();

    // ---- Equipment (trang bị đang mặc) ----
    // Parallel lists: equipmentSlotNames[i] pairs with equipmentItemIDs[i].
    // equipmentSlotNames stores the EquipmentSlot enum name (e.g. "Weapon", "Armor").
    public List<string> equipmentSlotNames = new List<string>();
    public List<string> equipmentItemIDs   = new List<string>();

    // ---- Quest System ----
    // Luu trang thai tung quest: state, progress, claimed time.
    public List<QuestSaveEntry> questSaves = new List<QuestSaveEntry>();
    public List<int> unlockedMapIDs = new List<int>();

    // ---- Class Advancement (Chuyển Dạng / Thức Tỉnh) ----
    // Lưu trạng thái Player đã Chuyển Dạng sang Class cao hơn chưa.
    public bool isTransformedClass = false;

    // ---- Pet System ----
    public int activePetType = 0;
    public List<int> ownedPetTypes = new List<int>();

    // ---- Pet Egg & Incubator System ----
    public List<string> eggInventoryAssetNames = new List<string>();
    public List<long> incubatorEndTicks = new List<long>();
    public List<string> incubatorEggAssetNames = new List<string>();

    // ---- Skill Tree System ----
    public string skillTreeJson = "";

    // ---- Onboarding / Tutorial System ----
    public int  tutorialStepIndex   = 0;
    public bool tutorialCompleted   = false;
    public bool tutorialSkipped     = false;
    public bool tutorialStarterGift = false;
    public bool tutorialMap2Shown   = false;
}
