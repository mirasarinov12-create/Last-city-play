using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Светофор на перекрёстке. Управляет тем, какая ось сейчас «зелёная».
    /// Трафик спрашивает у него разрешение ехать.
    /// </summary>
    public class TrafficLightGroup : MonoBehaviour
    {
        public const float GreenDuration = 11f;
        public const float AmberDuration = 2.4f;

        /// <summary>Индексы осей (в CityLayout.RoadAxes), которые пересекает этот перекрёсток.</summary>
        public int AxisIndexA;
        public int AxisIndexB;

        private static readonly Color RedOn = new Color(1f, 0.12f, 0.10f);
        private static readonly Color AmberOn = new Color(1f, 0.66f, 0.10f);
        private static readonly Color GreenOn = new Color(0.18f, 0.95f, 0.45f);
        private static readonly Color LampOff = new Color(0.08f, 0.09f, 0.10f);

        private float _timer;
        private int _phase; // 0 — зелёный по A, 1 — жёлтый по A, 2 — зелёный по B, 3 — жёлтый по B

        private Material _redMaterial;
        private Material _amberMaterial;
        private Material _greenMaterial;

        /// <summary>Индекс оси, по которой сейчас можно ехать.</summary>
        public int GreenAxis => _phase < 2 ? AxisIndexA : AxisIndexB;

        public bool IsGreenFor(int axisIndex) => axisIndex == GreenAxis && _phase % 2 == 0;

        /// <summary>Можно ли проезжать по заданной оси (зелёный или ещё не красный).</summary>
        public bool AllowsMovement(int axisIndex)
        {
            if (axisIndex == AxisIndexA) return _phase == 0 || _phase == 1;
            return _phase == 2 || _phase == 3;
        }

        public void Setup(int axisA, int axisB, Material redMat, Material amberMat, Material greenMat)
        {
            AxisIndexA = axisA;
            AxisIndexB = axisB;
            _redMaterial = redMat;
            _amberMaterial = amberMat;
            _greenMaterial = greenMat;
            _timer = GreenDuration;
            ApplyPhase();
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            switch (_phase)
            {
                case 0: _phase = 1; _timer = AmberDuration; break;
                case 1: _phase = 2; _timer = GreenDuration; break;
                case 2: _phase = 3; _timer = AmberDuration; break;
                default: _phase = 0; _timer = GreenDuration; break;
            }
            ApplyPhase();
        }

        private void ApplyPhase()
        {
            PaintLamp(_redMaterial, _phase == 2 || _phase == 3, RedOn);
            PaintLamp(_amberMaterial, _phase == 1 || _phase == 3, AmberOn);
            PaintLamp(_greenMaterial, _phase == 0 || _phase == 2, GreenOn);
        }

        private static void PaintLamp(Material material, bool on, Color onColor)
        {
            if (material == null) return;
            Color target = on ? onColor : LampOff;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", target);
            if (material.HasProperty("_Color")) material.SetColor("_Color", target);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", on ? onColor * 2.2f : Color.black);
        }
    }
}
