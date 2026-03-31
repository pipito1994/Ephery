using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace AR.TattooPreview
{
    /// <summary>
    /// Escucha los eventos de cámara del AR Foundation para extraer la estimación
    ///  física de luz del entorno (lúmenes, temperatura y color).
    /// Pasa estos parámetros de forma global al Shader Graph del tatuaje para que 
    /// reaccione apagándose en cuartos oscuros o destellando al sol.
    /// </summary>
    [RequireComponent(typeof(ARCameraManager))]
    public class ARLightEstimator : MonoBehaviour
    {
        private ARCameraManager cameraManager;

        // IDs pre-cacheados de las variables globales del Shader
        private readonly int brightnessID = Shader.PropertyToID("_GlobalLightingMultiplier");
        private readonly int lightColorID = Shader.PropertyToID("_GlobalLightingColor");

        private void Awake()
        {
            cameraManager = GetComponent<ARCameraManager>();
            
            // Forzamos al ARCameraManager a solicitar estos datos a los sensores de Android/iOS
            cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor;
        }

        private void OnEnable()
        {
            cameraManager.frameReceived += OnCameraFrameReceived;
        }

        private void OnDisable()
        {
            cameraManager.frameReceived -= OnCameraFrameReceived;
        }

        private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
        {
            // 1. Estimación de Brillo (Luminosidad)
            if (args.lightEstimation.averageBrightness.HasValue)
            {
                // Multiplicador base suele rondar en 1.0. Si es un cuarto oscuro, bajará.
                Shader.SetGlobalFloat(brightnessID, args.lightEstimation.averageBrightness.Value);
            }

            // 2. Estimación de Temperatura (Color de la fuente de luz principal ej. Bombilla amarilla vs Led azul)
            if (args.lightEstimation.colorCorrection.HasValue)
            {
                Shader.SetGlobalColor(lightColorID, args.lightEstimation.colorCorrection.Value);
            }
            // Fallback si el móvil no soporta color correction pero sí main light color (ARCore direccional)
            else if (args.lightEstimation.mainLightColor.HasValue)
            {
                Shader.SetGlobalColor(lightColorID, args.lightEstimation.mainLightColor.Value);
            }
        }
    }
}
