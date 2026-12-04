using UnityEngine;

/// <summary>
/// Tự động mở khóa 60 FPS và giảm tải CPU/GPU khi chạy bản build điện thoại (APK/iOS).
/// Không gắn phụ thuộc vào Scene nào — tự khởi chạy trước khi load Scene đầu tiên.
/// </summary>
public static class MobilePerformanceBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyMobilePerformanceDefaults()
    {
        // Mở khóa giới hạn 30 FPS mặc định của Android
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        // Giữ màn hình không bị tắt giữa chừng khi dùng joystick trên điện thoại
        if (Application.isMobilePlatform)
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
        // Tránh spam Debug.Log/Warning gây nghẽn I/O & GC trên Android logcat; vẫn giữ LogError
        Debug.unityLogger.filterLogType = LogType.Error;
#endif
    }
}

