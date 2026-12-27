using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Стилизованный персонаж игрока: голова, торс, руки, ноги.
    /// Анимация простая — ноги и руки качаются в такт шагу.
    /// </summary>
    public class PlayerAvatar : MonoBehaviour
    {
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _body;
        private Renderer[] _renderers;
        private Renderer _headRenderer;
        private Renderer _hairRenderer;
        private float _phase;
        private bool _visible = true;
        private bool _headHidden;

        public void Build(Color shirt, Color pants, Color skin)
        {
            Material shirtMaterial = MaterialLibrary.Solid(shirt, 0.1f);
            Material pantsMaterial = MaterialLibrary.Solid(pants, 0.1f);
            Material skinMaterial = MaterialLibrary.Solid(skin, 0.15f);

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            // Торс.
            GameObject torso = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.62f, 0.72f, 0.34f)), shirtMaterial, "Torso", _body);
            torso.transform.localPosition = new Vector3(0f, 1.16f, 0f);

            // Голова.
            GameObject head = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.36f, 0.38f, 0.34f)), skinMaterial, "Head", _body);
            head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            _headRenderer = head.GetComponent<Renderer>();

            // Волосы.
            Material hairMaterial = MaterialLibrary.Solid(new Color(0.16f, 0.12f, 0.10f), 0.1f);
            GameObject hair = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.38f, 0.14f, 0.36f)), hairMaterial, "Hair", _body);
            hair.transform.localPosition = new Vector3(0f, 1.93f, 0f);
            _hairRenderer = hair.GetComponent<Renderer>();

            // Ноги.
            _leftLeg = BuildLimb("LeftLeg", new Vector3(-0.16f, 0.80f, 0f), new Vector3(0.22f, 0.80f, 0.24f), pantsMaterial, _body);
            _rightLeg = BuildLimb("RightLeg", new Vector3(0.16f, 0.80f, 0f), new Vector3(0.22f, 0.80f, 0.24f), pantsMaterial, _body);

            // Руки.
            _leftArm = BuildLimb("LeftArm", new Vector3(-0.42f, 1.38f, 0f), new Vector3(0.18f, 0.68f, 0.20f), shirtMaterial, _body);
            _rightArm = BuildLimb("RightArm", new Vector3(0.42f, 1.38f, 0f), new Vector3(0.18f, 0.68f, 0.20f), shirtMaterial, _body);

            _renderers = GetComponentsInChildren<Renderer>(true);
        }

        private static Transform BuildLimb(string name, Vector3 position, Vector3 size, Material material, Transform parent)
        {
            GameObject limb = ProcGeometry.Create(ProcGeometry.Box(size), material, name, parent);
            limb.transform.localPosition = position;
            return limb.transform;
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_renderers == null) return;
            foreach (Renderer renderer in _renderers)
            {
                if (renderer != null) renderer.enabled = visible;
            }
            ApplyHeadVisibility();
        }

        /// <summary>Прячет или показывает только голову — нужно для камеры от первого лица.</summary>
        public void SetHeadVisible(bool visible)
        {
            _headHidden = !visible;
            ApplyHeadVisibility();
        }

        private void ApplyHeadVisibility()
        {
            bool show = _visible && !_headHidden;
            if (_headRenderer != null) _headRenderer.enabled = show;
            if (_hairRenderer != null) _hairRenderer.enabled = show;
        }

        /// <summary>Качает ноги и руки в такт движению.</summary>
        public void Animate(float speed, float deltaTime)
        {
            if (_leftLeg == null || speed <= 0.15f)
            {
                if (_leftLeg != null)
                {
                    _leftLeg.localRotation = Quaternion.Lerp(_leftLeg.localRotation, Quaternion.identity, deltaTime * 8f);
                    _rightLeg.localRotation = Quaternion.Lerp(_rightLeg.localRotation, Quaternion.identity, deltaTime * 8f);
                    _leftArm.localRotation = Quaternion.Lerp(_leftArm.localRotation, Quaternion.identity, deltaTime * 8f);
                    _rightArm.localRotation = Quaternion.Lerp(_rightArm.localRotation, Quaternion.identity, deltaTime * 8f);
                }
                return;
            }

            _phase += deltaTime * Mathf.Clamp(speed * 1.6f, 2f, 14f);
            float swing = Mathf.Sin(_phase) * Mathf.Clamp(speed * 0.09f, 0.1f, 0.75f);

            _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            _leftArm.localRotation = Quaternion.Euler(-swing * 0.75f, 0f, 0f);
            _rightArm.localRotation = Quaternion.Euler(swing * 0.75f, 0f, 0f);
        }
    }
}
