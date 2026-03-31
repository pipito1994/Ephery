using UnityEngine;

#if UNITY_IOS
using System.Runtime.InteropServices;
#endif

namespace AR.TattooPreview
{
    public enum HapticType
    {
        Light,
        Medium,
        Heavy,
        Success,
        Warning,
        Error,
        Selection
    }

    public class HapticFeedback : MonoBehaviour
    {
        public static HapticFeedback Instance { get; private set; }

        [Header("Configuración")]
        public bool enableHaptics = true;
        public bool enableAudioFeedback = false;

        private bool isInitialized = false;

#if UNITY_IOS
        [DllImport("__Internal")]
        private static extern void _TriggerHaptic(string type);
#endif

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            Initialize();
        }

        private void Initialize()
        {
            isInitialized = true;
            Debug.Log("[HapticFeedback] Inicializado en plataforma: " + Application.platform);
        }

        public void Trigger(HapticType type = HapticType.Medium)
        {
            if (!enableHaptics || !isInitialized) return;

            switch (Application.platform)
            {
                case RuntimePlatform.IPhonePlayer:
                    TriggeriOS(type);
                    break;

                case RuntimePlatform.Android:
                    TriggerAndroid(type);
                    break;

                default:
                    Debug.Log($"[HapticFeedback] Haptics no soportados en {Application.platform}");
                    break;
            }
        }

        public void TriggerPlacement()
        {
            Trigger(HapticType.Medium);
        }

        public void TriggerSelection()
        {
            Trigger(HapticType.Light);
        }

        public void TriggerRemoval()
        {
            Trigger(HapticType.Warning);
        }

        public void TriggerSuccess()
        {
            Trigger(HapticType.Success);
        }

        public void TriggerError()
        {
            Trigger(HapticType.Error);
        }

        private void TriggeriOS(HapticType type)
        {
#if UNITY_IOS && !UNITY_EDITOR
            string hapticType = type switch
            {
                HapticType.Light => "light",
                HapticType.Medium => "medium",
                HapticType.Heavy => "heavy",
                HapticType.Success => "success",
                HapticType.Warning => "warning",
                HapticType.Error => "error",
                HapticType.Selection => "selection",
                _ => "medium"
            };

            _TriggerHaptic(hapticType);
#else
            Debug.Log($"[HapticFeedback] Haptic iOS simulado: {type}");
#endif
        }

        private void TriggerAndroid(HapticType type)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaClass vibratorClass = new AndroidJavaClass("android.os.Vibrator");
                AndroidJavaObject vibrator = vibratorClass.CallStatic<AndroidJavaObject>("getDefault");

                if (vibrator == null) return;

                long[] pattern = type switch
                {
                    HapticType.Light => new long[] { 0, 20 },
                    HapticType.Medium => new long[] { 0, 40 },
                    HapticType.Heavy => new long[] { 0, 80 },
                    HapticType.Success => new long[] { 0, 30, 50, 30 },
                    HapticType.Warning => new long[] { 0, 50, 100, 50 },
                    HapticType.Error => new long[] { 0, 100, 50, 100, 50, 100 },
                    HapticType.Selection => new long[] { 0, 10 },
                    _ => new long[] { 0, 40 }
                };

                int[] amplitudes = type switch
                {
                    HapticType.Light => new int[] { 0, 80, 0, 0 },
                    HapticType.Medium => new int[] { 0, 150, 0, 0 },
                    HapticType.Heavy => new int[] { 0, 255, 0, 0 },
                    _ => new int[] { 0, 200, 0, 0 }
                };

                bool hasAmplitudeControl = vibrator.Call<bool>("hasAmplitudeControl");

                if (hasAmplitudeControl)
                {
                    vibrator.Call("vibrate", pattern, amplitudes, -1);
                }
                else
                {
                    vibrator.Call("vibrate", pattern, -1);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[HapticFeedback] Error vibrando en Android: {e.Message}");
            }
#else
            Debug.Log($"[HapticFeedback] Haptic Android simulado: {type}");
#endif
        }

        public void CancelHaptics()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaClass vibratorClass = new AndroidJavaClass("android.os.Vibrator");
                AndroidJavaObject vibrator = vibratorClass.CallStatic<AndroidJavaObject>("getDefault");
                vibrator?.Call("cancel");
            }
            catch { }
#endif
        }

        public void SetEnabled(bool enabled)
        {
            enableHaptics = enabled;
        }
    }
}
