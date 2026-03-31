using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AR.TattooPreview
{
    public class ARPlaneIndicator : MonoBehaviour
    {
        [Header("Configuración Visual")]
        public Material indicatorMaterial;
        public Color validSurfaceColor = new Color(0.2f, 0.8f, 0.3f, 0.3f);
        public Color invalidSurfaceColor = new Color(0.8f, 0.2f, 0.2f, 0.3f);
        public float indicatorScale = 0.3f;

        [Header("Comportamiento")]
        public bool showOnDetection = true;
        public bool hideOnPlacement = true;
        public float fadeOutDuration = 0.3f;

        private GameObject indicatorObject;
        private MeshRenderer indicatorRenderer;
        private ARPlaneManager planeManager;
        private ARRaycastManager raycastManager;

        private List<ARPlane> trackedPlanes = new List<ARPlane>();
        private ARPlane currentTargetPlane;
        private bool isVisible = false;

        public bool IsVisible => isVisible;

        private void Awake()
        {
            planeManager = GetComponent<ARPlaneManager>();
            raycastManager = GetComponent<ARRaycastManager>();

            CreateIndicatorObject();
        }

        private void OnEnable()
        {
            if (planeManager != null)
            {
                planeManager.planesChanged += OnPlanesChanged;
            }
        }

        private void OnDisable()
        {
            if (planeManager != null)
            {
                planeManager.planesChanged -= OnPlanesChanged;
            }

            HideIndicator();
        }

        private void CreateIndicatorObject()
        {
            indicatorObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            indicatorObject.name = "ARPlaneIndicator";
            indicatorObject.transform.SetParent(transform);

            Object.Destroy(indicatorObject.GetComponent<Collider>());

            indicatorRenderer = indicatorObject.GetComponent<MeshRenderer>();
            if (indicatorMaterial != null)
            {
                indicatorRenderer.material = indicatorMaterial;
            }
            else
            {
                indicatorRenderer.material = new Material(Shader.Find("Standard"));
                indicatorRenderer.material.color = validSurfaceColor;
            }

            indicatorRenderer.material.color = validSurfaceColor;
            indicatorObject.SetActive(false);
        }

        private void OnPlanesChanged(ARPlanesChangedEventArgs args)
        {
            foreach (ARPlane plane in args.added)
            {
                if (!trackedPlanes.Contains(plane))
                {
                    trackedPlanes.Add(plane);
                }
            }

            foreach (ARPlane plane in args.removed)
            {
                trackedPlanes.Remove(plane);
                if (plane == currentTargetPlane)
                {
                    currentTargetPlane = null;
                }
            }
        }

        public void UpdateIndicatorPosition(Vector2 screenPosition)
        {
            if (!showOnDetection || indicatorObject == null) return;

            List<ARRaycastHit> hits = new List<ARRaycastHit>();
            if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
            {
                ARRaycastHit hit = hits[0];
                Pose pose = hit.pose;

                indicatorObject.transform.position = pose.position;
                indicatorObject.transform.rotation = pose.rotation * Quaternion.Euler(90f, 0f, 0f);
                indicatorObject.transform.localScale = Vector3.one * indicatorScale;

                currentTargetPlane = hit.trackable as ARPlane;
                UpdateIndicatorColor(true);
                ShowIndicator();
            }
            else if (raycastManager.Raycast(screenPosition, hits, TrackableType.FeaturePoint))
            {
                ARRaycastHit hit = hits[0];
                Pose pose = hit.pose;

                indicatorObject.transform.position = pose.position;
                indicatorObject.transform.rotation = pose.rotation * Quaternion.Euler(90f, 0f, 0f);
                indicatorObject.transform.localScale = Vector3.one * (indicatorScale * 0.5f);

                UpdateIndicatorColor(false);
                ShowIndicator();
            }
            else
            {
                HideIndicator();
            }
        }

        public Pose? GetPlacementPose(Vector2 screenPosition)
        {
            List<ARRaycastHit> hits = new List<ARRaycastHit>();
            if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon | TrackableType.FeaturePoint))
            {
                return hits[0].pose;
            }
            return null;
        }

        public ARPlane GetCurrentPlane()
        {
            return currentTargetPlane;
        }

        public void ShowIndicator()
        {
            if (indicatorObject != null && !isVisible)
            {
                indicatorObject.SetActive(true);
                isVisible = true;
            }
        }

        public void HideIndicator()
        {
            if (indicatorObject != null && isVisible)
            {
                indicatorObject.SetActive(false);
                isVisible = false;
            }
        }

        public void SetIndicatorActive(bool active)
        {
            if (active)
                ShowIndicator();
            else
                HideIndicator();
        }

        private void UpdateIndicatorColor(bool isValid)
        {
            if (indicatorRenderer?.material != null)
            {
                indicatorRenderer.material.color = isValid ? validSurfaceColor : invalidSurfaceColor;
            }
        }

        public void SetIndicatorScale(float scale)
        {
            indicatorScale = scale;
            if (indicatorObject != null && isVisible)
            {
                indicatorObject.transform.localScale = Vector3.one * scale;
            }
        }

        public void SetIndicatorColor(Color color)
        {
            validSurfaceColor = color;
            if (indicatorRenderer?.material != null && isVisible)
            {
                indicatorRenderer.material.color = color;
            }
        }

        private void OnDestroy()
        {
            if (indicatorObject != null)
            {
                if (indicatorRenderer?.material != null)
                {
                    Object.Destroy(indicatorRenderer.material);
                }
                Object.Destroy(indicatorObject);
            }
        }
    }
}
