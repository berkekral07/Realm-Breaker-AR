using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RealmBreaker
{
    /// <summary>
    /// AR zemin tarama ve portal yerleştirme.
    /// - XR Origin üzerindeki ARPlaneManager / ARRaycastManager / ARAnchorManager'ı kullanır.
    /// - Zemin hazır olduğunda OnGroundReady tetikler (UI ipucu + yerleştirme modu).
    /// - AR yoksa (masaüstü/editor) PlacePortalFallback yoluna bırakılır; bu bileşen sessiz devre dışı kalır.
    /// </summary>
    public sealed class ARPlacementManager : MonoBehaviour
    {
        [Header("AR Bileşenleri (boşsa sahneden otomatik bulunur)")]
        [SerializeField] Unity.XR.CoreUtils.XROrigin origin;
        [SerializeField] ARPlaneManager planeManager;
        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] ARAnchorManager anchorManager;

        [Header("Tarama")]
        [SerializeField] float minPlaneArea = 0.04f;
        [SerializeField] float minPlaneDimension = 0.25f;

        public UnityEvent OnGroundReady = new UnityEvent();
        public bool GroundReady { get; private set; }
        public GroundPlane CurrentGround { get; private set; }
        public Pose? PlacedPose { get; private set; }
        public ARAnchor PlacedAnchor { get; private set; }
        public bool IsScanning { get; private set; }

        readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();
        static readonly TrackableType RaycastMask =
            TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds | TrackableType.PlaneEstimated;

        GameManager _game;
        bool _initialized;

        public bool Initialize(GameManager game)
        {
            _game = game;
            ResolveComponents();
            if (origin == null || planeManager == null || raycastManager == null)
            {
                Debug.LogWarning("[AR] Gerekli AR bileşenleri bulunamadı; yerleştirme pasif.");
                return false;
            }
            _initialized = true;
            UnityEvent<ARTrackablesChangedEventArgs<ARPlane>> ev = planeManager.trackablesChanged;
            if (ev != null) ev.AddListener(OnPlanesChanged);
            return true;
        }

        void OnDestroy()
        {
            if (planeManager != null && planeManager.trackablesChanged != null)
                planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
            if (PlacedAnchor != null && anchorManager != null)
            {
                try { anchorManager.TryRemoveAnchor(PlacedAnchor); } catch { }
                PlacedAnchor = null;
            }
        }

        void ResolveComponents()
        {
            if (origin == null) origin = GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() ?? FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null)
            {
                if (planeManager == null) planeManager = origin.GetComponent<ARPlaneManager>();
                if (raycastManager == null) raycastManager = origin.GetComponent<ARRaycastManager>();
                if (anchorManager == null) anchorManager = origin.GetComponent<ARAnchorManager>();
            }
            if (planeManager == null) planeManager = FindFirstObjectByType<ARPlaneManager>();
            if (raycastManager == null) raycastManager = FindFirstObjectByType<ARRaycastManager>();
            if (anchorManager == null) anchorManager = FindFirstObjectByType<ARAnchorManager>();
        }

        public void SetScanning(bool on)
        {
            IsScanning = on;
            if (planeManager != null) planeManager.enabled = on;
        }

        public void SetPlacementMode(bool on)
        {
            IsScanning = on;
            if (planeManager != null) planeManager.enabled = true; // tarama sürerken de güncellenir
        }

        void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            if (args.added != null)
                foreach (var p in args.added) EvaluatePlane(p);
            if (args.updated != null)
                foreach (var p in args.updated) EvaluatePlane(p);
        }

        void EvaluatePlane(ARPlane plane)
        {
            if (plane == null) return;
            if (plane.alignment != PlaneAlignment.HorizontalUp) return;
            Vector2 size = plane.size;
            if (size.x < minPlaneDimension || size.y < minPlaneDimension) return;
            if (size.x * size.y < minPlaneArea) return;
            CurrentGround = new GroundPlane(plane.transform.position, plane.transform.up);
            if (!GroundReady)
            {
                GroundReady = true;
                OnGroundReady.Invoke();
                if (_game != null) _game.Events.RaiseToast("Zemin bulundu! Ekrana dokunarak portalı yerleştirin.");
                Debug.Log("[AR] Zemin hazır: " + plane.transform.position);
            }
        }

        /// <summary>Ekran noktasına ışın gönderip en yakın yatay düzleme oturtur. Başarıda anchor oluşturur.</summary>
        public bool TryPlaceAtScreenPoint(Vector2 screenPoint)
        {
            if (!_initialized || raycastManager == null) return false;
            _hits.Clear();
            if (!raycastManager.Raycast(screenPoint, _hits, RaycastMask)) return false;
            if (_hits.Count == 0) return false;

            var hit = _hits[0];
            var pose = hit.pose;
            // Yalnız yatay yukarı bakan düzlemi kabul et
            Vector3 up = pose.rotation * Vector3.up;
            if (Vector3.Dot(up, Vector3.up) < 0.8f) return false;

            PlacedPose = pose;
            CurrentGround = new GroundPlane(pose.position, up);

            if (anchorManager != null)
            {
                try
                {
                    var anchor = anchorManager.AttachAnchor(GetHitPlane(hit), pose);
                    if (anchor != null)
                    {
                        if (PlacedAnchor != null) anchorManager.TryRemoveAnchor(PlacedAnchor);
                        PlacedAnchor = anchor;
                    }
                }
                catch { /* anchor opsiyonel; poz yine de geçerli */ }
            }
            return true;
        }

        ARPlane GetHitPlane(ARRaycastHit hit)
        {
            if (hit.trackable is ARPlane p) return p;
            if (planeManager == null || hit.trackableId == TrackableId.invalidId) return null;
            return planeManager.trackables.TryGetTrackable(hit.trackableId, out var plane) ? plane : null;
        }

        /// <summary>Masaüstü/yedek yerleştirme için poz kaydeder (anchor AR'de katılım).</summary>
        public void SetPlacedPose(Pose pose)
        {
            PlacedPose = pose;
            CurrentGround = new GroundPlane(pose.position, pose.rotation * Vector3.up);
            GroundReady = true;
        }

        public void ClearPlacement()
        {
            PlacedPose = null;
            if (PlacedAnchor != null && anchorManager != null)
            {
                try { anchorManager.TryRemoveAnchor(PlacedAnchor); } catch { }
                PlacedAnchor = null;
            }
        }
    }
}
