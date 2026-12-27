using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Строит навес остановки: крыша, стойки, стекло, скамейка и знак.
    /// Готовых моделей нет — всё считается кодом, как и весь остальной город.
    /// </summary>
    public static class BusStopBuilder
    {
        private static readonly Color FrameColor = new Color(0.20f, 0.27f, 0.33f);
        private static readonly Color RoofColor = new Color(0.15f, 0.23f, 0.29f);
        private static readonly Color SeatColor = new Color(0.55f, 0.41f, 0.28f);
        private static readonly Color SignColor = new Color(0.16f, 0.42f, 0.62f);
        private static readonly Color GlassColor = new Color(0.61f, 0.85f, 0.94f);

        /// <summary>
        /// Создаёт навес остановки.
        /// Локальная ось X идёт вдоль улицы, локальная ось Z — в сторону дороги.
        /// </summary>
        public static GameObject Build(Transform parent, Vector3 position, bool alongX, int side)
        {
            var root = new GameObject("BusStop");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, FacingYaw(alongX, side), 0f);

            Material frame = MaterialLibrary.Solid(FrameColor, 0.45f, 0.45f);
            Material roof = MaterialLibrary.Solid(RoofColor, 0.55f, 0.45f);
            Material seat = MaterialLibrary.Solid(SeatColor, 0.78f, 0.12f);
            Material glass = MaterialLibrary.Transparent(GlassColor, 0.42f);
            Material sign = MaterialLibrary.Solid(SignColor, 0.5f, 0.2f);

            // Крыша.
            GameObject roofObject = ProcGeometry.Create(ProcGeometry.Box(new Vector3(5.2f, 0.24f, 2.7f)), roof, "Roof", root.transform);
            roofObject.transform.localPosition = new Vector3(0f, 2.75f, 0f);

            // Стойки.
            foreach (float x in new[] { -2.45f, 2.45f })
            {
                foreach (float z in new[] { -1.25f, 1.25f })
                {
                    GameObject post = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.16f, 2.7f, 0.16f)), frame, "Post", root.transform);
                    post.transform.localPosition = new Vector3(x, 1.35f, z);
                }
            }

            // Стекло: боковая панель и задняя стенка.
            GameObject sideGlass = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.07f, 2.15f, 2.35f)), glass, "GlassSide", root.transform);
            sideGlass.transform.localPosition = new Vector3(-2.45f, 1.45f, 0f);

            GameObject backGlass = ProcGeometry.Create(ProcGeometry.Box(new Vector3(2.35f, 2.15f, 0.07f)), glass, "GlassBack", root.transform);
            backGlass.transform.localPosition = new Vector3(0f, 1.45f, -1.25f);

            // Скамейка.
            GameObject seatObject = ProcGeometry.Create(ProcGeometry.Box(new Vector3(2.8f, 0.18f, 0.62f)), seat, "Seat", root.transform);
            seatObject.transform.localPosition = new Vector3(0.15f, 0.72f, -0.78f);

            GameObject backrest = ProcGeometry.Create(ProcGeometry.Box(new Vector3(2.8f, 0.12f, 0.12f)), frame, "Backrest", root.transform);
            backrest.transform.localPosition = new Vector3(0.15f, 0.94f, -1.02f);

            // Знак остановки.
            GameObject signPost = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.12f, 2.5f, 0.12f)), frame, "SignPost", root.transform);
            signPost.transform.localPosition = new Vector3(3.15f, 1.65f, -1.25f);

            GameObject signBoard = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.9f, 0.7f, 0.08f)), sign, "Sign", root.transform);
            signBoard.transform.localPosition = new Vector3(3.15f, 2.9f, -1.25f);

            return root;
        }

        /// <summary>
        /// Куда смотрит навес: локальная ось Z должна смотреть на дорогу.
        /// </summary>
        public static float FacingYaw(bool alongX, int side)
        {
            if (alongX) return side > 0 ? 180f : 0f;
            return side > 0 ? -90f : 90f;
        }
    }
}
