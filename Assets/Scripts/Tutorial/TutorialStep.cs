namespace RPG.Tutorial
{
    /// <summary>
    /// Các bước hướng dẫn đầu game bám sát Map 1 (MainHome), Guild Hall, Nhà Thợ Rèn, Profile Player, Bãi Quái, NPC Chuyển Map và Map 2.
    /// </summary>
    public enum TutorialStep
    {
        IntroOpenMinimap     = 0, // Vào làng: mở Dialog kêu bấm mở to Minimap xem vị trí Guild Hall
        GoToGuildHall        = 1, // Dẫn đường tới cửa Guild Hall (Trigger_Guild_Out)
        AcceptFirstQuest     = 2, // Vào Interior_GuildHall: sát Hội Trưởng bấm nút Đánh nhận Quest (+ 500 Vàng)
        GoToBlacksmith       = 3, // Ra làng -> đi tới Nhà Thợ Rèn (Trigger_Blacksmith_Out)
        VisitBlacksmithShop  = 4, // Vào Interior_Blacksmith: sát Thợ Rèn bấm nút Đánh mở Shop & mặc bằng Túi Đồ
        ExplorePlayerProfile = 5, // Mở Profile Player (Avatar góc trên-trái) giới thiệu chỉnh chỉ số, Pet, ấp trứng, Skill Tree
        GoToMonsterZone      = 6, // Ra làng -> tới NPC Người Lính bấm nút Đánh dịch chuyển ra Bãi Quái & hạ 1 quái
        ExplainTeleportNPCs  = 7, // Tới NPC Mây rinh giải thích tác dụng NPC Chuyển Map & NPC Dịch chuyển
        Completed            = 8  // Hoàn tất hướng dẫn tân thủ
    }
}
