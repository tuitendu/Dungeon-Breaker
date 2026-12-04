namespace RPG.SkillTree
{
    public enum UpgradeResult
    {
        Success = 0,
        NotEnoughGold = 1,
        LockedByPrerequisite = 2,
        MaxLevelReached = 3,
        InvalidNode = 4
    }
}
