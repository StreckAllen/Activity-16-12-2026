using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem.XR;
using Unity.XR.CoreUtils;

namespace MarkerARDemo
{
    /// <summary>One content instance per tracked image. Editor preview never pretends to track a camera.</summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class MarkerARController : MonoBehaviour
    {
        public ARTrackedImageManager imageManager;
        public ARSession session;
        public Camera arCamera;
        public GameObject contentPrefab;
        public Text statusLabel;
        public Text detailsLabel;
        public GameObject detailsPanel;
        public GameObject previewMarker;
        public bool editorPreview = true;
        public string markerName = "PC3D_ATLAS";
        public float rotationStep = 25f;
        public float minScale = .5f;
        public float maxScale = 1.6f;

        readonly Dictionary<TrackableId, GameObject> instances = new();
        readonly Dictionary<TrackableId, ARTrackedImage> images = new();
        GameObject preview;
        float yaw;
        float scale = 1f;
        bool showDetails;
        bool previewMode;
        bool wasTracking;

        public float CurrentScale => scale;
        public float CurrentYaw => yaw;
        public bool IsPreview => previewMode;
        public int VisibleCount
        {
            get
            {
                if (previewMode) return preview != null && preview.activeSelf ? 1 : 0;
                int n = 0;
                foreach (var item in instances.Values) if (item != null && item.activeSelf) n++;
                return n;
            }
        }

        void Awake()
        {
#if UNITY_EDITOR
            previewMode = editorPreview;
#endif
            if (previewMarker != null) previewMarker.SetActive(previewMode);
            if (detailsPanel != null) detailsPanel.SetActive(false);
            if (!previewMode) return;

            if (session != null) session.enabled = false;
            if (imageManager != null) imageManager.enabled = false;
            if (arCamera != null)
            {
                var driver = arCamera.GetComponent<TrackedPoseDriver>();
                if (driver != null) driver.enabled = false;
                var manager = arCamera.GetComponent<ARCameraManager>();
                if (manager != null) manager.enabled = false;
                var background = arCamera.GetComponent<ARCameraBackground>();
                if (background != null) background.enabled = false;
                var origin = arCamera.GetComponentInParent<XROrigin>();
                if (origin != null) origin.enabled = false;
                arCamera.transform.position = new Vector3(.28f, .26f, -.42f);
                arCamera.transform.LookAt(new Vector3(0f, .065f, 0f));
                arCamera.clearFlags = CameraClearFlags.SolidColor;
                arCamera.backgroundColor = new Color(.025f, .045f, .075f);
                // Hide the XR Simulation room from this explicit, non-tracking preview.
                arCamera.cullingMask = 1 << 30;
            }
            if (contentPrefab != null)
            {
                preview = Instantiate(contentPrefab, Vector3.zero, Quaternion.identity);
                preview.name = "PC3D Editor Preview";
                foreach (var child in preview.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
                ApplyTransform(preview.transform);
            }
            if (previewMarker != null)
                foreach (var child in previewMarker.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
        }

        void OnEnable()
        {
            if (!previewMode && imageManager != null)
                imageManager.trackablesChanged.AddListener(OnImagesChanged);
        }

        void OnDisable()
        {
            if (imageManager != null) imageManager.trackablesChanged.RemoveListener(OnImagesChanged);
            foreach (var instance in instances.Values) if (instance != null) Destroy(instance);
            instances.Clear();
            images.Clear();
            wasTracking = false;
        }

        void Update()
        {
            // Also poll visibility: some providers change trackingState without removing a trackable.
            if (!previewMode)
                foreach (var pair in images)
                    if (pair.Value != null && instances.TryGetValue(pair.Key, out var instance) && instance != null)
                        instance.SetActive(pair.Value.trackingState == TrackingState.Tracking);

            bool tracking = VisibleCount > 0;
            if (!wasTracking && tracking && !previewMode) PlaySound();
            wasTracking = tracking;
            if (statusLabel == null) return;
            if (previewMode)
                statusLabel.text = "VISTA DE PRUEBA EN EDITOR\nLa detección real se prueba en un móvil compatible.";
            else if (ARSession.state == ARSessionState.Unsupported)
                statusLabel.text = "Este dispositivo no admite esta sesión de AR.";
            else if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
                statusLabel.text = "Autoriza la cámara en los ajustes del dispositivo para continuar.";
            else if (tracking)
                statusLabel.text = "MARCADOR DETECTADO\nMueve el teléfono alrededor del modelo.";
            else
                statusLabel.text = "BUSCANDO EL MARCADOR\nEnfoca PC3D_Marker completo, con buena luz y sin reflejos.";
        }

        void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
        {
            foreach (var image in args.added) UpdateImage(image);
            foreach (var image in args.updated) UpdateImage(image);
            foreach (var pair in args.removed)
            {
                if (instances.TryGetValue(pair.Key, out var instance) && instance != null) Destroy(instance);
                instances.Remove(pair.Key);
                images.Remove(pair.Key);
            }
        }

        void UpdateImage(ARTrackedImage image)
        {
            if (image == null || image.referenceImage.name != markerName || contentPrefab == null) return;
            images[image.trackableId] = image;
            if (!instances.TryGetValue(image.trackableId, out var instance) || instance == null)
            {
                // Content belongs under the tracked image, not in ARTrackedImageManager.trackedImagePrefab.
                instance = Instantiate(contentPrefab, image.transform, false);
                instance.name = "PC3D on " + image.referenceImage.name;
                instances[image.trackableId] = instance;
                ApplyTransform(instance.transform);
            }
            instance.SetActive(image.trackingState == TrackingState.Tracking);
        }

        void ApplyTransform(Transform target)
        {
            target.localPosition = Vector3.zero;
            target.localRotation = Quaternion.Euler(0f, yaw, 0f);
            target.localScale = Vector3.one * scale;
        }

        void ApplyAll()
        {
            if (preview != null) ApplyTransform(preview.transform);
            foreach (var value in instances.Values) if (value != null) ApplyTransform(value.transform);
        }

        public void RotateLeft() { yaw -= rotationStep; ApplyAll(); }
        public void RotateRight() { yaw += rotationStep; ApplyAll(); }
        public void Grow() { scale = Mathf.Clamp(scale + .1f, minScale, maxScale); ApplyAll(); }
        public void Shrink() { scale = Mathf.Clamp(scale - .1f, minScale, maxScale); ApplyAll(); }
        public void ResetModel() { yaw = 0f; scale = 1f; ApplyAll(); }
        public void ToggleDetails()
        {
            showDetails = !showDetails;
            if (detailsPanel != null) detailsPanel.SetActive(showDetails);
        }

        public void PlaySound()
        {
            if (preview != null) preview.GetComponentInChildren<AudioSource>()?.Play();
            foreach (var value in instances.Values)
                if (value != null && value.activeSelf) value.GetComponentInChildren<AudioSource>()?.Play();
        }

        void OnDestroy() { if (preview != null) Destroy(preview); }
    }
}
