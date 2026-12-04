using System.IO;
using UnityEditor;
using UnityEngine;

public static class ClearSaveDataEditor
{
    [MenuItem("Tools/Save System/🗑️ Xóa toàn bộ dữ liệu Player (Reset All Data)", false, 1)]
    public static void ClearAllSaveData()
    {
        bool confirm = EditorUtility.DisplayDialog(
            "Xác nhận xóa dữ liệu Player",
            "Bạn có chắc chắn muốn xóa toàn bộ file save (.json) và PlayerPrefs (Level, Vàng, EXP, Túi đồ, Trang bị)?",
            "Xóa ngay",
            "Hủy"
        );

        if (!confirm) return;

        int deletedFilesCount = 0;

        // 1. Xóa tất cả các file JSON save slot trong persistentDataPath
        try
        {
            string saveDir = Application.persistentDataPath;
            if (Directory.Exists(saveDir))
            {
                string[] saveFiles = Directory.GetFiles(saveDir, "save_slot_*.json");
                foreach (string file in saveFiles)
                {
                    File.Delete(file);
                    deletedFilesCount++;
                    Debug.Log($"[ClearSaveData] Đã xóa file: {file}");
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ClearSaveData] Lỗi khi xóa file save: {ex.Message}");
        }

        // 2. Xóa PlayerPrefs (Vàng, Level, EXP...)
        PlayerPrefs.DeleteKey("PlayerGold");
        PlayerPrefs.DeleteKey("PlayerLevel");
        PlayerPrefs.DeleteKey("PlayerExp");
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        Debug.Log($"<color=green><b>[ClearSaveData] ĐÃ XÓA TOÀN BỘ DỮ LIỆU PLAYER THÀNH CÔNG!</b> (Đã xóa {deletedFilesCount} file save JSON và làm sạch PlayerPrefs)</color>");

        EditorUtility.DisplayDialog(
            "Thành công",
            $"Đã xóa thành công:\n- {deletedFilesCount} file save (.json)\n- Toàn bộ PlayerPrefs (Level, Vàng, EXP)\n\nKhi chạy lại game, dữ liệu sẽ hoàn toàn mới từ đầu!",
            "OK"
        );
    }

    [MenuItem("Tools/Save System/📂 Mở thư mục chứa Save (Open Save Folder)", false, 2)]
    public static void OpenSaveDirectory()
    {
        string path = Application.persistentDataPath;
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        EditorUtility.RevealInFinder(path);
    }
}
