using System.Collections;
using UnityEngine;

namespace AR.TattooPreview
{
    /// <summary>
    /// Manejador de cámara que congela el cuadro de Realidad Aumentada sin botones
    /// estorbosos en la pantalla, lo renderiza como imagen JPG, y lo despacha
    /// a la carpeta nativa de "Fotos" del celular del usuario (iOS/Android).
    /// </summary>
    public class ARPhotoCapture : MonoBehaviour
    {
        [Header("Interfaz a ocultar (Opcional)")]
        [Tooltip("Arrastra aquí tu Objeto de Botones UI. Se apagarán fracciones de segundo durante el flash.")]
        public GameObject uiCanvas;

        /// <summary>
        /// Acopla este método principal al evento OnClick() del botón "Tomar Nueva Foto".
        /// </summary>
        public void TakeARPhotoCommand()
        {
            // Lanzamos la rutina en un hilo paralelo guiado por la tarjeta de video (GPU/Render pipeline)
            StartCoroutine(CaptureAndSaveSnapshot());
        }

        private IEnumerator CaptureAndSaveSnapshot()
        {
            // 1. Ocultar la Interfaz antes de fotografiar para que el tatuaje se vea 100% inmersivo
            if (uiCanvas != null) uiCanvas.SetActive(false);

            // 2. Regla de oro de Unity para fotos de pantalla: "Esperar a que se pinte el último cabello/pixel"
            yield return new WaitForEndOfFrame();

            // 3. Alojar un lienzo temporal de memoria en RAM con la resolución exacta de la pantalla del usuario (1080p, 4K, etc.)
            Texture2D screenTexture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            
            // 4. Copiar los pixeles visibles al lienzo temporal
            screenTexture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            screenTexture.Apply();

            // 5. Devolver (prender) los botones de la interfaz
            if (uiCanvas != null) uiCanvas.SetActive(true);

            // 6. Preparar el Carrete (Guarda directo llamando C++ o Java bajo el Plugin NativeGallery)
            string albumName = "EpheryAR_Tatuajes";
            string filename = "TattooPreview_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";

            // Pasamos nuestra macrofotografía a la API de escritura asíncrona (IO)
            NativeGallery.Permission permission = NativeGallery.SaveImageToGallery(screenTexture, albumName, filename, (success, path) =>
            {
                // CRÍTICO: Prevenir Memory Leaks (fugas de memoria) que crashean los iPhones viejos.
                // Una foto descomprimida en un iPhone 15 o Galaxy puede pesar más de 30MB en memoria RAM de video (VRAM)
                Destroy(screenTexture);

                if (success)
                {
                    Debug.Log("[ARPhotoCapture] 📸 ¡Foto guardada exitosamente en el carrete nativo!: " + path);
                }
                else
                {
                    Debug.LogError("[ARPhotoCapture] ❌ Hubo un error de permisos guardando la foto. Checa tu celular.");
                }
            });
        }
    }
}
