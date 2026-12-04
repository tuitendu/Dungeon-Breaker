using UnityEngine;

namespace RPG.Pet
{
    [CreateAssetMenu(fileName = "SO_Pet_", menuName = "Dungeon Breaker/Pet Data")]
    public class PetData : ScriptableObject
    {
        [Header("Pet Information")]
        [SerializeField] private PetType petType;
        [SerializeField] private string petName;
        [TextArea]
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject prefab;

        [Header("Stat Multipliers (Percentage)")]
        [Range(-100f, 200f)] [SerializeField] private float hpPercent;
        [Range(-100f, 200f)] [SerializeField] private float mpPercent;
        [Range(-100f, 200f)] [SerializeField] private float atkPercent;
        [Range(-100f, 200f)] [SerializeField] private float defPercent;
        [Range(-100f, 200f)] [SerializeField] private float mdefPercent;
        [Range(-100f, 200f)] [SerializeField] private float speedPercent;
        [Range(-100f, 200f)] [SerializeField] private float critRatePercent;

        [Header("Special Effects")]
        [Range(0f, 200f)] [SerializeField] private float statusEffectVulnerabilityPercent;

        public PetType PetType => petType;
        public string PetName => petName;
        public string Description => description;
        public Sprite Icon => icon;
        public GameObject Prefab => prefab;

        public float HpPercent => hpPercent;
        public float MpPercent => mpPercent;
        public float AtkPercent => atkPercent;
        public float DefPercent => defPercent;
        public float MdefPercent => mdefPercent;
        public float SpeedPercent => speedPercent;
        public float CritRatePercent => critRatePercent;
        public float StatusEffectVulnerabilityPercent => statusEffectVulnerabilityPercent;
    }
}
