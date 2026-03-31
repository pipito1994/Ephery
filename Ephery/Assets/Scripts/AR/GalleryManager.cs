using UnityEngine;
using UnityEngine.Events;

namespace AR.TattooPreview
{
    public class GalleryManager : MonoBehaviour
    {
        [Header("Eventos")]
        [Tooltip("Se dispara cuando una imagen se carga exitosamente de la galería.")]
        public UnityEvent OnImageLoaded;

        public void OpenGalleryAndLoadTattoo()
        {
            // NativeGallery moderno maneja la petición de permisos automáticamente al llamar a GetImageFromGallery
            NativeGallery.Permission permission = NativeGallery.GetImageFromGallery((path) =>
            {
                if (path != null)
                {
                    // Cargamos la textura. Es importante que sea leíble (tercer parámetro 'false') para el procesador de alpha.
                    Texture2D texture = NativeGallery.LoadImageAtPath(path, -1, false, false);
                    
                    if (texture == null)
                    {
                        Debug.LogError("[GalleryManager] La imagen estaba corrupta o no existe en: " + path);
                        return;
                    }
                    
                    // Guardamos la textura en nuestro gestor de datos estático para que persista entre escenas
                    TattooDataManager.SelectedTattooTexture = texture;
                    Debug.Log("[GalleryManager] Textura cargada en TattooDataManager. Disparando evento OnImageLoaded.");
                    OnImageLoaded?.Invoke();
                }
            }, "Selecciona el diseño del tatuaje", "image/*");

            if (permission == NativeGallery.Permission.Denied)
            {
                Debug.LogWarning("[GalleryManager] El usuario denegó el permiso permanentemente.");
            }
        }
    }
}
