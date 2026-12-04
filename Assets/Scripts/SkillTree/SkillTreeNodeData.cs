using System.Collections.Generic;
using UnityEngine;

namespace RPG.SkillTree
{
    [CreateAssetMenu(fileName = "SO_SkillNode_", menuName = "Dungeon Breaker/Skill Tree Node")]
    public class SkillTreeNodeData : ScriptableObject
    {
        [Header("Identification")]
        public string nodeId;
        public string nodeName;
        [TextArea] public string description;
        public Sprite icon;
        public SkillTreeBranch branch;
        public int tier = 1;
        public int maxLevel = 5;

        [Header("Cost")]
        public int baseCostGold = 200;
        public bool isPassive = false;
        public int passiveCostGold = 5000;

        [Header("Prerequisites")]
        public List<SkillTreeNodeData> prerequisites = new List<SkillTreeNodeData>();

        [Header("Flat Stats Per Level")]
        public float flatHp;
        public float flatMp;
        public float flatAtk;
        public float flatMatk;
        public float flatDef;
        public float flatMdef;
        public float flatGold;
        public float flatExp;

        [Header("Percent Stats Per Level")]
        public float percentHp;        // Example: 0.03 = +3%
        public float percentMp;
        public float percentAtk;
        public float percentMatk;
        public float percentDef;
        public float percentMdef;
        public float percentGold;
        public float percentExp;

        [Header("Special Combat & Utility Per Level")]
        public float critRate;
        public float critDamage;               // +5% Crit Dmg per level
        public float knockbackChance;          // +10% Knockback per level
        public float hpRegen;                  // HP per 5 seconds
        public float commonDropRate;           // +3% drop rate per level
        public float rareDropRate;             // +2% rare drop rate per level
        public float doubleGoldChance;         // 0.05 = 5% chance to double gold
        public float damageReduction;          // 0.20 = 20% damage reduction
        public float lowHpDefBonus;            // 0.30 = +30% DEF when HP < 20%
        public float petBonusEffect;           // +5% pet bonus per level
        public float incubatorTimeReduction;   // 0.10 = -10% incubator time per level

        /// <summary>
        /// Tinh chi phi nang cap cho bac tiep theo dua tren cap do hien tai.
        /// </summary>
        public int GetUpgradeCost(int currentLevel)
        {
            if (isPassive) return passiveCostGold;
            int nextLevelIndex = currentLevel + 1;
            return baseCostGold * (tier * 2) * nextLevelIndex;
        }
    }
}
