using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AR.TattooPreview
{
    public class MultipleTattooPlacement : MonoBehaviour
    {
        [Header("Referencias")]
        public GameObject decalProjectorPrefab;
        public WhiteToAlphaProcessor alphaProcessor;
        public Text tattooCountText;

        [Header("Configuración")]
        public int maxTattoos = 5;
        public bool showCountUI = true;

        private List<GameObject> activeTattoos = new List<GameObject>();
        private ARRaycastManager arRaycastManager;
        private Texture2D currentTexture;
        private Color currentColor = Color.white;
        private Material sharedDecalMaterial;

        private readonly int baseMapPropertyID = Shader.PropertyToID("_BaseMap");
        private readonly int tintColorPropertyID = Shader.PropertyToID("_TintColor");

        public IReadOnlyList<GameObject> ActiveTattoos => activeTattoos;
        public int TattooCount => activeTattoos.Count;
        public bool CanPlaceMore => activeTattoos.Count < maxTattoos;

        private void Awake()
        {
            arRaycastManager = GetComponent<ARRaycastManager>();
            if (decalProjectorPrefab != null)
            {
                sharedDecalMaterial = decalProjectorPrefab.GetComponent<UnityEngine.Rendering.Universal.DecalProjector>()?.material;
            }
        }

        private void Start()
        {
            if (TattooDataManager.SelectedTattooTexture != null)
            {
                SetCurrentTattoo(TattooDataManager.SelectedTattooTexture, TattooDataManager.SelectedTattooColor);
            }

            TattooDataManager.OnDataChanged += OnDataManagerChanged;
            UpdateCountUI();
        }

        private void OnDestroy()
        {
            TattooDataManager.OnDataChanged -= OnDataManagerChanged;
        }

        private void OnDataManagerChanged()
        {
            if (TattooDataManager.SelectedTattooTexture != null)
            {
                SetCurrentTattoo(TattooDataManager.SelectedTattooTexture, TattooDataManager.SelectedTattooColor);
            }
        }

        public void SetCurrentTattoo(Texture2D texture, Color color)
        {
            currentTexture = texture;
            currentColor = color;
        }

        public GameObject PlaceTattoo(Vector3 position, Quaternion rotation)
        {
            if (!CanPlaceMore || currentTexture == null)
            {
                Debug.LogWarning("[MultipleTattooPlacement] No se puede colocar más tatuajes o no hay textura.");
                return null;
            }

            Texture2D processedTexture = alphaProcessor != null
                ? alphaProcessor.ProcessTexture(currentTexture)
                : currentTexture;

            GameObject tattoo = Instantiate(decalProjectorPrefab, position, rotation);
            tattoo.transform.Rotate(90f, 0f, 0f);

            DecalProjector decal = tattoo.GetComponent<DecalProjector>();
            if (decal != null)
            {
                Material mat = new Material(decal.material);
                mat.SetTexture(baseMapPropertyID, processedTexture);
                mat.SetColor(tintColorPropertyID, currentColor);
                decal.material = mat;
            }

            activeTattoos.Add(tattoo);
            UpdateCountUI();

            Debug.Log($"[MultipleTattooPlacement] Tatuaje colocado. Total: {activeTattoos.Count}/{maxTattoos}");
            return tattoo;
        }

        public bool RemoveTattoo(GameObject tattoo)
        {
            if (tattoo == null || !activeTattoos.Contains(tattoo))
                return false;

            activeTattoos.Remove(tattoo);

            DecalProjector decal = tattoo.GetComponent<DecalProjector>();
            if (decal != null && decal.material != null)
            {
                Destroy(decal.material);
            }

            Destroy(tattoo);
            UpdateCountUI();

            Debug.Log($"[MultipleTattooPlacement] Tatuaje eliminado. Total: {activeTattoos.Count}/{maxTattoos}");
            return true;
        }

        public bool RemoveLastTattoo()
        {
            if (activeTattoos.Count == 0) return false;
            return RemoveTattoo(activeTattoos.Last());
        }

        public void ClearAllTattoos()
        {
            foreach (GameObject tattoo in activeTattoos)
            {
                if (tattoo == null) continue;

                DecalProjector decal = tattoo.GetComponent<DecalProjector>();
                if (decal != null && decal.material != null)
                {
                    Destroy(decal.material);
                }
                Destroy(tattoo);
            }

            activeTattoos.Clear();
            UpdateCountUI();
            Debug.Log("[MultipleTattooPlacement] Todos los tatuajes eliminados.");
        }

        public GameObject GetTattooAtIndex(int index)
        {
            if (index < 0 || index >= activeTattoos.Count) return null;
            return activeTattoos[index];
        }

        public void UpdateTattooColor(Color newColor)
        {
            currentColor = newColor;
            foreach (GameObject tattoo in activeTattoos)
            {
                DecalProjector decal = tattoo?.GetComponent<DecalProjector>();
                if (decal?.material != null)
                {
                    decal.material.SetColor(tintColorPropertyID, newColor);
                }
            }
        }

        private void UpdateCountUI()
        {
            if (tattooCountText != null)
            {
                tattooCountText.text = $"{activeTattoos.Count}/{maxTattoos}";
                tattooCountText.gameObject.SetActive(showCountUI);
            }
        }

        public bool RaycastToTattoo(Vector2 screenPosition, out GameObject hitTattoo)
        {
            hitTattoo = null;
            Ray ray = Camera.main.ScreenPointToRay(screenPosition);

            float closestDistance = float.MaxValue;
            foreach (GameObject tattoo in activeTattoos)
            {
                if (tattoo == null) continue;

                Collider col = tattoo.GetComponent<Collider>();
                if (col == null) continue;

                if (col.Raycast(ray, out RaycastHit hit, closestDistance))
                {
                    closestDistance = hit.distance;
                    hitTattoo = tattoo;
                }
            }

            return hitTattoo != null;
        }
    }
}
