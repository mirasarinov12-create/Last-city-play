using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Повреждения машины: детали кузова получают удары, темнеют и отрываются
    /// при сильных попаданиях. Когда машина разбита, она разлетается на части
    /// и требует ремонта.
    ///
    /// Правила перенесены из браузерной версии: у каждой детали свой счётчик
    /// ударов, на третьем ударе деталь отрывается, а разница ударов слева и
    /// справа тянет машину в сторону.
    /// </summary>
    public class VehicleDamage : MonoBehaviour
    {
        /// <summary>Какая деталь кузова.</summary>
        public enum PanelId
        {
            Front,
            Rear,
            Left,
            Right
        }

        /// <summary>Одна деталь кузова.</summary>
        public class Panel
        {
            public PanelId Id;
            public Transform Transform;
            public Renderer Renderer;
            public Material Paint;
            public int Hits;
            public bool Detached;
            public Vector3 HomePosition;
            public Quaternion HomeRotation;
        }

        /// <summary>Колесо: помнит, где стояло, чтобы его можно было вернуть.</summary>
        private class Wheel
        {
            public Transform Transform;
            public Vector3 HomePosition;
        }

        private readonly List<Panel> _panels = new List<Panel>();
        private readonly List<Wheel> _wheels = new List<Wheel>();
        private VehicleController _vehicle;

        /// <summary>Машина разбита: её нельзя вести до ремонта.</summary>
        public bool IsWrecked { get; private set; }

        /// <summary>
        /// Тянет ли машину в сторону: разница ударов слева и справа.
        /// </summary>
        public float SteeringFault
        {
            get
            {
                int left = Hits(PanelId.Left);
                int right = Hits(PanelId.Right);
                return (left - right) * GameConfig.DamageSteeringFault;
            }
        }

        /// <summary>Сколько ударов получила деталь.</summary>
        public int Hits(PanelId id)
        {
            foreach (Panel panel in _panels)
            {
                if (panel.Id == id) return panel.Hits;
            }
            return 0;
        }

        /// <summary>Связывает модель повреждений с машиной.</summary>
        public void Initialize(VehicleController vehicle)
        {
            _vehicle = vehicle;

            _panels.Clear();
            _panels.Add(FindPanel(PanelId.Front, "PanelFront"));
            _panels.Add(FindPanel(PanelId.Rear, "PanelRear"));
            _panels.Add(FindPanel(PanelId.Left, "PanelLeft"));
            _panels.Add(FindPanel(PanelId.Right, "PanelRight"));

            _wheels.Clear();
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child.name != "Wheel") continue;
                _wheels.Add(new Wheel { Transform = child, HomePosition = child.localPosition });
            }
        }

        private Panel FindPanel(PanelId id, string objectName)
        {
            Transform found = transform.Find(objectName);
            if (found == null) return null;

            var renderer = found.GetComponent<Renderer>();
            var panel = new Panel
            {
                Id = id,
                Transform = found,
                Renderer = renderer,
                Paint = renderer != null ? renderer.sharedMaterial : null,
                HomePosition = found.localPosition,
                HomeRotation = found.localRotation
            };

            return panel;
        }

        /// <summary>
        /// Машина получила удар. Возвращает true, если удар был достаточно сильным.
        /// </summary>
        public bool ApplyImpact(Vector3 point, Vector3 normal, float impact)
        {
            if (IsWrecked) return false;

            if (DebrisSystem.Instance != null)
            {
                DebrisSystem.Instance.SpawnSparks(point, GameConfig.DamageSparkCount);
            }

            if (impact < GameConfig.DamagePanelImpact) return false;

            Panel panel = PanelFor(normal);
            if (panel == null) return false;

            panel.Hits = Mathf.Min(GameConfig.DamagePanelMaxHits, panel.Hits + 1);
            ApplyScar(panel);

            if (panel.Hits >= GameConfig.DamagePanelMaxHits && !panel.Detached)
            {
                Detach(panel, false);
                GameEvents.RaiseMessage("От удара оторвалась деталь кузова!");
            }

            return true;
        }

        /// <summary>По направлению удара определяем, какая деталь пострадала.</summary>
        private Panel PanelFor(Vector3 normal)
        {
            Vector3 local = transform.InverseTransformDirection(normal);
            local.y = 0f;
            if (local.sqrMagnitude < 0.0001f) return null;

            if (Mathf.Abs(local.x) > Mathf.Abs(local.z))
            {
                return PanelById(local.x < 0f ? PanelId.Left : PanelId.Right);
            }

            return PanelById(local.z > 0f ? PanelId.Front : PanelId.Rear);
        }

        private Panel PanelById(PanelId id)
        {
            foreach (Panel panel in _panels)
            {
                if (panel.Id == id) return panel;
            }
            return null;
        }

        /// <summary>Деталь темнеет и немного прогибается — след от удара.</summary>
        private static void ApplyScar(Panel panel)
        {
            if (panel.Renderer == null) return;

            panel.Renderer.sharedMaterial = MaterialLibrary.Solid(GameConfig.DamageScarColor, 0.9f);

            float dent = panel.Hits * GameConfig.DamageDentAngle;
            panel.Transform.localRotation = panel.HomeRotation * Quaternion.Euler(dent, 0f, dent * 0.6f);
        }

        /// <summary>Деталь отрывается и улетает.</summary>
        private void Detach(Panel panel, bool violent)
        {
            if (panel == null || panel.Detached) return;

            panel.Detached = true;

            if (panel.Renderer != null && panel.Paint != null) panel.Renderer.sharedMaterial = panel.Paint;

            Transform part = panel.Transform;
            part.SetParent(null, true);

            Vector3 away = part.position - transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            away.Normalize();

            Vector3 velocity = away * UnityEngine.Random.Range(violent ? 8f : 4f, violent ? 13f : 7f);
            velocity += new Vector3(
                UnityEngine.Random.Range(-1.4f, 1.4f),
                UnityEngine.Random.Range(violent ? 5f : 2f, violent ? 8f : 4f),
                UnityEngine.Random.Range(-1.4f, 1.4f));

            Vector3 spin = new Vector3(
                UnityEngine.Random.Range(-8f, 8f),
                UnityEngine.Random.Range(-8f, 8f),
                UnityEngine.Random.Range(-8f, 8f));

            if (DebrisSystem.Instance != null)
            {
                DebrisSystem.Instance.SpawnDebris(part.gameObject, velocity, spin, GameConfig.DebrisLifetime);
            }
        }

        /// <summary>
        /// Машина разбита: отрываются все детали и колёса, машина горит.
        /// </summary>
        public void Wreck()
        {
            if (IsWrecked) return;
            IsWrecked = true;

            foreach (Panel panel in _panels)
            {
                panel.Hits = GameConfig.DamagePanelMaxHits;
                Detach(panel, true);
            }

            foreach (Wheel wheel in _wheels)
            {
                if (wheel.Transform == null) continue;

                Transform part = wheel.Transform;
                part.SetParent(null, true);

                Vector3 velocity = new Vector3(
                    UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(5f, 9f), UnityEngine.Random.Range(-1f, 1f)).normalized
                    * UnityEngine.Random.Range(6f, 10f);
                velocity.y = UnityEngine.Random.Range(5f, 9f);

                Vector3 spin = new Vector3(
                    UnityEngine.Random.Range(-10f, 10f),
                    UnityEngine.Random.Range(-10f, 10f),
                    UnityEngine.Random.Range(-10f, 10f));

                if (DebrisSystem.Instance != null)
                {
                    DebrisSystem.Instance.SpawnDebris(part.gameObject, velocity, spin, GameConfig.DebrisLifetime);
                }
            }

            if (DebrisSystem.Instance != null)
            {
                DebrisSystem.Instance.SpawnExplosion(transform.position + Vector3.up * 1.1f);
            }

            // Игрок выскакивает из разбитой машины.
            PlayerInteractor interactor = UnityCompat.FindFirst<PlayerInteractor>();
            if (interactor != null && interactor.CurrentVehicle == _vehicle)
            {
                interactor.ExitVehicle();
            }

            GameEvents.RaiseMessage("Машина уничтожена! Нужен ремонт.");
        }

        /// <summary>
        /// Ремонт: детали возвращаются на место, следы от ударов исчезают.
        /// </summary>
        public void Restore()
        {
            IsWrecked = false;

            foreach (Panel panel in _panels)
            {
                panel.Hits = 0;
                panel.Detached = false;

                if (panel.Transform == null) continue;

                panel.Transform.SetParent(transform, false);
                panel.Transform.localPosition = panel.HomePosition;
                panel.Transform.localRotation = panel.HomeRotation;

                if (panel.Renderer != null && panel.Paint != null) panel.Renderer.sharedMaterial = panel.Paint;
            }

            // Колёса, которые улетели и уже исчезли, ставим заново.
            foreach (Wheel wheel in _wheels)
            {
                if (wheel.Transform == null)
                {
                    VehicleFactory.CreateWheel(transform, wheel.HomePosition, _vehicle != null && _vehicle.Definition != null ? _vehicle.Definition.WheelRadius : 0.36f);
                    continue;
                }

                wheel.Transform.SetParent(transform, false);
                wheel.Transform.localPosition = wheel.HomePosition;
            }

            if (_vehicle != null) _vehicle.CollectWheels();
        }
    }
}
