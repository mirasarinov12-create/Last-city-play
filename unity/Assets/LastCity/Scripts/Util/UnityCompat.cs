using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Небольшие обёртки над API Unity, которые менялись между версиями.
    /// Нужны, чтобы проект одинаково открывался в Unity 6.x и в более старых редакторах.
    /// </summary>
    public static class UnityCompat
    {
        /// <summary>Линейная скорость тела (в Unity 6 переименовано из velocity).</summary>
        public static Vector3 GetLinearVelocity(Rigidbody body)
        {
            if (body == null) return Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            return body.linearVelocity;
#else
            return body.velocity;
#endif
        }

        public static void SetLinearVelocity(Rigidbody body, Vector3 velocity)
        {
            if (body == null) return;
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = velocity;
#else
            body.velocity = velocity;
#endif
        }

        /// <summary>Все объекты типа T на сцене (без устаревших API).</summary>
        public static T[] FindAll<T>() where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        /// <summary>Первый найденный объект типа T.</summary>
        public static T FindFirst<T>() where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            T[] all = Object.FindObjectsOfType<T>();
            return all != null && all.Length > 0 ? all[0] : null;
#endif
        }
    }
}
