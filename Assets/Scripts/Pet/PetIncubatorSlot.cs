using System;
using UnityEngine;

namespace RPG.Pet
{
    [Serializable]
    public class PetIncubatorSlot
    {
        [SerializeField] private PetEggData currentEggData;
        [SerializeField] private long endTimeTicks; // Ticks khi hoàn thành (DateTime.UtcNow.Ticks)

        public bool IsOccupied => currentEggData != null;
        public PetEggData CurrentEggData => currentEggData;
        public long EndTimeTicks => endTimeTicks;

        public void PlaceEgg(PetEggData egg)
        {
            if (egg == null) return;
            currentEggData = egg;
            long durationTicks = (long)(egg.IncubationTimeSeconds * TimeSpan.TicksPerSecond);
            endTimeTicks = DateTime.UtcNow.Ticks + durationTicks;
        }

        public void LoadState(PetEggData egg, long endTicks)
        {
            currentEggData = egg;
            endTimeTicks = endTicks;
        }

        public float GetRemainingSeconds()
        {
            if (!IsOccupied) return 0f;
            long remainingTicks = endTimeTicks - DateTime.UtcNow.Ticks;
            if (remainingTicks <= 0) return 0f;
            return (float)remainingTicks / TimeSpan.TicksPerSecond;
        }

        public bool IsReadyToHatch()
        {
            if (!IsOccupied) return false;
            return DateTime.UtcNow.Ticks >= endTimeTicks;
        }

        public PetData Hatch()
        {
            if (!IsOccupied) return null;

            PetData hatchedPet = currentEggData.RollPet();
            Clear();
            return hatchedPet;
        }

        public void Clear()
        {
            currentEggData = null;
            endTimeTicks = 0;
        }
    }
}
