using System.Collections;
using UnityEngine;

namespace RealmBreaker
{
    /// <summary>
    /// Mor enerji portalı: açılma/kapanma animasyonu, parçacıklar ve spawn halkası.
    /// Portal hiçbir zaman zemine gömülmez; merkez GroundPlane üzerinde, dikey durur.
    /// </summary>
    public sealed class PortalController : MonoBehaviour
    {
        const float BaseRadius = 0.62f;
        const float HoverHeight = 0.08f;

        public GroundPlane Ground { get; private set; }
        public Vector3 GroundNormal => Ground.IsValid ? Ground.Normal : Vector3.up;
        public bool IsPlaced { get; private set; }
        public bool IsOpening { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsClosing { get; private set; }

        Transform _ringOuter;
        Transform _ringInner;
        Transform _swirl;
        Transform _core;
        ParticleSystem _sparks;
        ParticleSystem _embers;
        Light _glowLight;
        GameManager _game;
        float _openT;
        float _radius = BaseRadius;

        public void Initialize(GameManager game)
        {
            _game = game;
            BuildVisuals();
        }

        void BuildVisuals()
        {
            var mats = MaterialBank.Shared;
            _swirl = NewPart("Swirl", mats.Portal);
            _core = NewPart("Core", mats.PortalCore);
            _ringOuter = NewPart("RingOuter", mats.Portal);
            _ringInner = NewPart("RingInner", mats.Portal);
            _sparks = AddParticles("Sparks", mats.Purple, 28, 0.10f, 0.45f, 0.04f);
            _embers = AddParticles("Embers", mats.Magenta, 16, 0.06f, 0.3f, 0.03f);
            var lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            _glowLight = lightGo.AddComponent<Light>();
            _glowLight.type = LightType.Point;
            _glowLight.range = 2.2f;
            _glowLight.intensity = 0f;
            _glowLight.color = Palette.Purple;
            ApplyScale(0f);
        }

        Transform NewPart(string name, Material mat)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(transform, false);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name + "Mesh";
            go.transform.SetParent(pivot.transform, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return pivot.transform;
        }

        ParticleSystem AddParticles(string name, Material mat, int count, float size, float speed, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.9f;
            main.startSpeed = speed;
            main.startSize = size;
            main.gravityModifier = gravity;
            main.maxParticles = Mathf.Max(count, 1);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = count * 0.5f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        public void PlaceAt(GroundPlane ground)
        {
            Ground = ground.IsValid ? ground : new GroundPlane(transform.position, Vector3.up);
            IsPlaced = true;
            var n = Ground.Normal;
            // Dikey portal: merkez zeminden yarıçap kadar yukarıda, taban zemine değecek şekilde
            Vector3 center = Ground.Project(transform.position);
            center = Ground.Point + n * (BaseRadius + HoverHeight);
            center = Ground.Project(center);
            transform.rotation = Quaternion.LookRotation(Ground.Flat(transform.forward.sqrMagnitude > 0.01f ? transform.forward : Vector3.forward), n);
            if (transform.forward.sqrMagnitude < 0.01f)
                transform.rotation = Quaternion.identity;
            transform.position = center;
            ApplyScale(IsOpen || IsOpening ? _radius : 0f);
            if (_game != null) _game.Events.RaisePortalPlaced();
        }

        public void BeginOpen()
        {
            if (!IsPlaced) return;
            IsOpening = true;
            IsClosing = false;
            IsOpen = false;
            _openT = 0f;
            if (_sparks != null) _sparks.Play();
            if (_embers != null) _embers.Play();
            if (_game != null) _game.Events.RaisePortalOpening();
            AudioBank.Play("portal_open");
        }

        public void BeginClose()
        {
            if (!IsPlaced) return;
            IsClosing = true;
            IsOpening = false;
            IsOpen = false;
            _openT = 0f;
            if (_sparks != null) _sparks.Stop();
            if (_embers != null) _embers.Stop();
            if (_game != null) _game.Events.RaisePortalClosed();
            AudioBank.Play("portal_close");
        }

        public void CloseImmediately()
        {
            IsOpen = false; IsOpening = false; IsClosing = false; _radius = 0f;
            ApplyScale(0f);
            if (_sparks != null) _sparks.Stop();
            if (_embers != null) _embers.Stop();
        }

        void Update()
        {
            if (_game == null) return;
            float dur = Mathf.Max(0.05f, _game.config.portalOpenTime);
            if (IsOpening)
            {
                _openT += Time.deltaTime / dur;
                float t = Mathf.Clamp01(_openT);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _radius = BaseRadius * eased;
                ApplyScale(_radius);
                if (t >= 1f)
                {
                    IsOpening = false;
                    IsOpen = true;
                    _radius = BaseRadius;
                    if (_game != null) _game.OnPortalOpened();
                }
            }
            else if (IsClosing)
            {
                _openT += Time.deltaTime / (dur * 0.6f);
                float t = Mathf.Clamp01(_openT);
                _radius = BaseRadius * (1f - t);
                ApplyScale(_radius);
                if (t >= 1f)
                {
                    IsClosing = false;
                    _radius = 0f;
                }
            }
            else if (IsOpen)
            {
                // Hafif nabız
                float pulse = BaseRadius * (1f + Mathf.Sin(Time.time * 2.2f) * 0.03f);
                ApplyScale(pulse);
            }

            if (_swirl != null) _swirl.Rotate(0f, 0f, 55f * Time.deltaTime, Space.Self);
            if (_ringOuter != null) _ringOuter.Rotate(0f, 0f, -30f * Time.deltaTime, Space.Self);
            if (_ringInner != null) _ringInner.Rotate(0f, 0f, 40f * Time.deltaTime, Space.Self);
        }

        void ApplyScale(float radius)
        {
            float r = Mathf.Max(radius, 0.0001f);
            if (_swirl != null)
            {
                _swirl.localRotation = Quaternion.identity;
                _swirl.localPosition = Vector3.zero;
                _swirl.localScale = new Vector3(r * 2f, r * 2f, 0.02f);
            }
            if (_core != null)
            {
                _core.localRotation = Quaternion.identity;
                _core.localPosition = Vector3.zero;
                _core.localScale = new Vector3(r * 1.15f, r * 1.15f, 0.03f);
            }
            if (_ringOuter != null)
            {
                _ringOuter.localRotation = Quaternion.identity;
                _ringOuter.localPosition = Vector3.zero;
                _ringOuter.localScale = new Vector3(r * 2.18f, r * 2.18f, 0.05f);
            }
            if (_ringInner != null)
            {
                _ringInner.localRotation = Quaternion.identity;
                _ringInner.localPosition = Vector3.zero;
                _ringInner.localScale = new Vector3(r * 1.9f, r * 1.9f, 0.06f);
            }
            if (_glowLight != null) _glowLight.intensity = radius > 0.001f ? 1.8f : 0f;
            if (_sparks != null)
            {
                var s = _sparks.main; s.startSize = 0.03f + r * 0.08f;
            }
        }

        /// <summary>Portal halkası çevresinde, zemine oturan üretim noktası.</summary>
        public Vector3 GetSpawnPoint(MonsterType type)
        {
            var cfg = _game != null ? _game.config : null;
            float ring = cfg != null ? cfg.spawnRingRadius : 0.12f;
            float jitter = cfg != null ? cfg.spawnRingJitter : 0.25f;
            Vector3 center = Ground.IsValid ? Ground.Project(transform.position) : transform.position;
            Vector3 n = GroundNormal;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = (Ground.Flat(transform.right) * Mathf.Cos(angle) + Ground.Flat(transform.forward) * Mathf.Sin(angle));
            if (dir.sqrMagnitude < 0.01f) dir = Ground.Flat(Vector3.right);
            dir.Normalize();
            Vector3 pos = center + dir * (ring + Random.Range(-jitter, jitter) * 0.4f);
            pos = Ground.Project(pos);
            return pos;
        }

        public Vector3 GetCrystalPoint()
        {
            var cfg = _game != null ? _game.config : null;
            float rMin = cfg != null ? cfg.crystalSpawnRadiusMin : 0.35f;
            float rMax = cfg != null ? cfg.crystalSpawnRadiusMax : 0.9f;
            Vector3 center = Ground.IsValid ? Ground.Project(transform.position) : transform.position;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(rMin, rMax);
            Vector3 dir = Ground.Flat(transform.right) * Mathf.Cos(ang) + Ground.Flat(transform.forward) * Mathf.Sin(ang);
            if (dir.sqrMagnitude < 0.01f) dir = Ground.Normal;
            dir.Normalize();
            return Ground.Project(center + dir * dist);
        }
    }
}
