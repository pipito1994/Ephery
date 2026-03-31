using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.Rendering.Universal;

namespace AR.TattooPreview
{
    public class TattooPlacementController : MonoBehaviour
    {
        [Header("Referencias Core")]
        public WhiteToAlphaProcessor alphaProcessor;
        public GameObject decalProjectorPrefab;

        [Header("Componentes Opcionales")]
        public ARPlaneIndicator planeIndicator;
        public HapticFeedback hapticFeedback;
        public TattooUndoRedoManager undoRedoManager;
        public MultipleTattooPlacement multiplePlacement;

        [Header("Configuración Gestual")]
        public float pinchSpeed = 0.005f;
        public float minScale = 0.05f;
        public float maxScale = 1.5f;

        [Header("Configuración de Color")]
        public Color defaultTattooColor = Color.white;

        [Header("Estado Interno (Solo Lectura)")]
        [SerializeField] private Texture2D processedTattooTexture;
        public GameObject SpawnedTattoo => spawnedTattooDecal;

        private GameObject spawnedTattooDecal;
        private DecalProjector activeDecalProjector;
        private Material decalMaterialInstance;

        private ARRaycastManager arRaycastManager;
        private ARCameraManager cameraManager;
        private static List<ARRaycastHit> hits = new List<ARRaycastHit>();

        private readonly int baseMapPropertyID = Shader.PropertyToID("_BaseMap");
        private readonly int tintColorPropertyID = Shader.PropertyToID("_TintColor");

        private float previousTouchDistance;
        private float previousTouchAngle;
        private bool isInitialized = false;
        private bool hasSavedInitialState = false;

        private void Awake()
        {
            arRaycastManager = GetComponent<ARRaycastManager>();
            cameraManager = GetComponent<ARCameraManager>();
        }

        private void Start()
        {
            InitializeComponents();

            if (TattooDataManager.SelectedTattooTexture != null)
            {
                Debug.Log("Cargando diseño de tatuaje desde el TattooDataManager.");
                LoadNewTattooDesign(TattooDataManager.SelectedTattooTexture, TattooDataManager.SelectedTattooColor);
            }
            else
            {
                LoadNewTattooDesign(null, defaultTattooColor);
            }

            isInitialized = true;
        }

        private void InitializeComponents()
        {
            if (hapticFeedback == null)
            {
                hapticFeedback = FindObjectOfType<HapticFeedback>();
            }

            if (undoRedoManager == null)
            {
                undoRedoManager = FindObjectOfType<TattooUndoRedoManager>();
            }

            if (multiplePlacement == null)
            {
                multiplePlacement = FindObjectOfType<MultipleTattooPlacement>();
            }

            if (planeIndicator == null)
            {
                planeIndicator = FindObjectOfType<ARPlaneIndicator>();
            }
        }

        public void LoadNewTattooDesign(Texture2D rawDesign)
        {
            LoadNewTattooDesign(rawDesign, defaultTattooColor);
        }

        public void LoadNewTattooDesign(Texture2D rawDesign, Color tattooColor)
        {
            if (rawDesign == null)
            {
                Debug.LogWarning("[TattooPlacementController] Textura nula recibida.");
                processedTattooTexture = null;
                return;
            }

            if (alphaProcessor != null)
            {
                alphaProcessor.ProcessTextureAsync(rawDesign, (processedTex) =>
                {
                    processedTattooTexture = processedTex;
                    UpdateMaterialTexture();
                    Debug.Log("[TattooPlacementController] Textura procesada asícronamente.");
                });
            }
            else
            {
                processedTattooTexture = rawDesign;
                UpdateMaterialTexture();
            }

            TattooDataManager.SetSelectedTattoo(rawDesign, tattooColor);
            TattooDataManager.AddToRecent(rawDesign, tattooColor);
        }

        private void UpdateMaterialTexture()
        {
            if (decalMaterialInstance != null && processedTattooTexture != null)
            {
                decalMaterialInstance.SetTexture(baseMapPropertyID, processedTattooTexture);
            }
        }

        public void ChangeTattooColor(Color newColor)
        {
            if (decalMaterialInstance != null)
            {
                decalMaterialInstance.SetColor(tintColorPropertyID, newColor);
            }

            TattooDataManager.SelectedTattooColor = newColor;

            if (multiplePlacement != null)
            {
                multiplePlacement.UpdateTattooColor(newColor);
            }
        }

        private void Update()
        {
            if (!isInitialized || processedTattooTexture == null) return;
            if (Input.touchCount == 0) return;

            if (Input.touchCount == 1)
            {
                HandleSingleTouch(Input.GetTouch(0));
            }
            else if (Input.touchCount == 2 && spawnedTattooDecal != null)
            {
                HandleDoubleTouch(Input.GetTouch(0), Input.GetTouch(1));
            }
        }

        private void HandleSingleTouch(Touch touch)
        {
            if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved)
            {
                if (arRaycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon | TrackableType.FeaturePoint))
                {
                    Pose hitPose = hits[0].pose;

                    if (spawnedTattooDecal == null)
                    {
                        CreateTattooAtPosition(hitPose);
                    }
                    else
                    {
                        if (touch.phase == TouchPhase.Began)
                        {
                            SaveCurrentState();
                        }
                        MoveTattooToPosition(hitPose);
                    }

                    if (planeIndicator != null && spawnedTattooDecal != null)
                    {
                        planeIndicator.HideIndicator();
                    }
                }
            }
        }

        private void HandleDoubleTouch(Touch touchZero, Touch touchOne)
        {
            if (touchZero.phase == TouchPhase.Began || touchOne.phase == TouchPhase.Began)
            {
                previousTouchDistance = Vector2.Distance(touchZero.position, touchOne.position);
                Vector2 direction = touchZero.position - touchOne.position;
                previousTouchAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            }
            else if (touchZero.phase == TouchPhase.Moved || touchOne.phase == TouchPhase.Moved)
            {
                float currentDistance = Vector2.Distance(touchZero.position, touchOne.position);
                float distanceDelta = currentDistance - previousTouchDistance;

                Vector3 localScale = spawnedTattooDecal.transform.localScale;
                float newScale = Mathf.Clamp(localScale.x + (distanceDelta * pinchSpeed), minScale, maxScale);

                spawnedTattooDecal.transform.localScale = new Vector3(newScale, newScale, newScale);
                previousTouchDistance = currentDistance;

                Vector2 currentDirection = touchZero.position - touchOne.position;
                float currentAngle = Mathf.Atan2(currentDirection.y, currentDirection.x) * Mathf.Rad2Deg;
                float angleDelta = currentAngle - previousTouchAngle;

                spawnedTattooDecal.transform.Rotate(0f, 0f, angleDelta, Space.Self);
                previousTouchAngle = currentAngle;

                if (hapticFeedback != null)
                {
                    hapticFeedback.TriggerSelection();
                }
            }
        }

        private void CreateTattooAtPosition(Pose hitPose)
        {
            spawnedTattooDecal = Instantiate(decalProjectorPrefab, hitPose.position, hitPose.rotation);
            spawnedTattooDecal.transform.Rotate(90f, 0f, 0f);

            activeDecalProjector = spawnedTattooDecal.GetComponent<DecalProjector>();

            decalMaterialInstance = new Material(activeDecalProjector.material);
            activeDecalProjector.material = decalMaterialInstance;
            decalMaterialInstance.SetTexture(baseMapPropertyID, processedTattooTexture);
            decalMaterialInstance.SetColor(tintColorPropertyID, TattooDataManager.SelectedTattooColor);

            hasSavedInitialState = false;

            if (hapticFeedback != null)
            {
                hapticFeedback.TriggerPlacement();
            }

            if (multiplePlacement != null)
            {
                spawnedTattooDecal.name = $"Tattoo_{multiplePlacement.TattooCount + 1}";
            }

            Debug.Log("[TattooPlacementController] Tatuaje creado en posición.");
        }

        private void MoveTattooToPosition(Pose hitPose)
        {
            spawnedTattooDecal.transform.position = hitPose.position;
            spawnedTattooDecal.transform.rotation = hitPose.rotation * Quaternion.Euler(90f, 0f, 0f);
        }

        private void SaveCurrentState()
        {
            if (undoRedoManager != null && spawnedTattooDecal != null)
            {
                undoRedoManager.SaveState(spawnedTattooDecal);
            }
        }

        public void UndoLastAction()
        {
            if (undoRedoManager != null && spawnedTattooDecal != null)
            {
                if (undoRedoManager.Undo(spawnedTattooDecal))
                {
                    if (hapticFeedback != null)
                    {
                        hapticFeedback.Trigger(HapticType.Light);
                    }
                }
            }
        }

        public void RedoLastAction()
        {
            if (undoRedoManager != null && spawnedTattooDecal != null)
            {
                if (undoRedoManager.Redo(spawnedTattooDecal))
                {
                    if (hapticFeedback != null)
                    {
                        hapticFeedback.Trigger(HapticType.Light);
                    }
                }
            }
        }

        public void DeleteCurrentTattoo()
        {
            if (spawnedTattooDecal != null)
            {
                if (hapticFeedback != null)
                {
                    hapticFeedback.TriggerRemoval();
                }

                Destroy(spawnedTattooDecal);
                spawnedTattooDecal = null;
                activeDecalProjector = null;

                if (decalMaterialInstance != null)
                {
                    Destroy(decalMaterialInstance);
                    decalMaterialInstance = null;
                }

                if (undoRedoManager != null)
                {
                    undoRedoManager.ClearHistory();
                }

                if (planeIndicator != null)
                {
                    planeIndicator.ShowIndicator();
                }
            }
        }

        public void SetScale(float scale)
        {
            if (spawnedTattooDecal != null)
            {
                float clampedScale = Mathf.Clamp(scale, minScale, maxScale);
                spawnedTattooDecal.transform.localScale = new Vector3(clampedScale, clampedScale, clampedScale);
                SaveCurrentState();
            }
        }

        public float GetCurrentScale()
        {
            if (spawnedTattooDecal != null)
            {
                return spawnedTattooDecal.transform.localScale.x;
            }
            return 1f;
        }

        public bool CanUndo => undoRedoManager != null && undoRedoManager.CanUndo;
        public bool CanRedo => undoRedoManager != null && undoRedoManager.CanRedo;
    }
}
