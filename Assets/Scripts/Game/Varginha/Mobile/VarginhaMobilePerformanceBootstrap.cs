using UnityEngine;

namespace Game.Varginha
{
    /// <summary>
    /// Configura framerate, passo fixo de física e gestão de tela para execução fluida em Android/iOS.
    /// Em dispositivos mobile, vSyncCount é ignorado pelo compositor e o Unity limita a 30 FPS
    /// se Application.targetFrameRate não for definido explicitamente.
    /// </summary>
    public static class VarginhaMobilePerformanceBootstrap
    {
        public const int DefaultMobileFrameRate = 60;
        public const float DefaultMobileFixedDeltaTime = 1f / 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
#if UNITY_ANDROID || UNITY_IOS
            ApplyMobileDefaults();
#endif
        }

        public static void ApplyMobileDefaults()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = DefaultMobileFrameRate;
            Time.fixedDeltaTime = DefaultMobileFixedDeltaTime;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public static void SetTargetFrameRate(int fps)
        {
            int clamped = Mathf.Clamp(fps, 30, 120);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = clamped;
        }
    }
}
