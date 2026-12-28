using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Сохранение и загрузка прогресса в JSON.
    /// Файл лежит в Application.persistentDataPath (на Android это внутренняя память приложения).
    /// Перед записью старый файл копируется в резервную копию — если запись оборвалась,
    /// прогресс не потеряется целиком.
    /// </summary>
    public static class SaveSystem
    {
        [Serializable]
        private class SaveData
        {
            public int version = 1;
            public int money;
            public float health;
            public int wantedLevel;
            public int trafficViolations;
            public bool warningUsed;
            public int ownedCarIndex;
            public float fuel;
            public float carHealth;
            // Старые сохранения не содержат этого поля — для них остаётся среднее качество.
            public int quality = (int)QualityPreset.Medium;
            // Старые сохранения не содержат и погоды — для них погода меняется сама.
            public int weather = (int)WeatherMode.Changing;
            // Старые сохранения не содержат звука — для них звук включён.
            public bool sound = true;
            // Старые сохранения не содержат радио — для них радио включено.
            public bool radio = true;
            public string[] completedMissions = Array.Empty<string>();
            public string[] citations = Array.Empty<string>();
            // Суммы и признак оплаты. В старых сохранениях их нет — штрафы
            // показываются как простые записи без суммы.
            public int[] citationFines = Array.Empty<int>();
            public bool[] citationPaid = Array.Empty<bool>();
            // Сколько всего уплачено за штрафы.
            public int finesPaid;
            public bool wasInVehicle;
            public float playerX, playerY, playerZ, playerYaw;
            public float carX, carY, carZ, carYaw;
            public int carIndexInWorld;
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, GameConfig.SaveFileName);
        public static string BackupPath => Path.Combine(Application.persistentDataPath, GameConfig.SaveBackupFileName);
        public static bool Exists => File.Exists(SavePath);

        /// <summary>Записывает состояние игрока и позицию в мире.</summary>
        public static bool Write(GameState state, Vector3 playerPosition, float playerYaw,
                                 Vector3 carPosition, float carYaw, int carIndexInWorld)
        {
            if (state == null) return false;

            var data = new SaveData
            {
                money = state.Money,
                health = state.Health,
                wantedLevel = state.WantedLevel,
                trafficViolations = state.TrafficViolations,
                warningUsed = state.WarningUsed,
                ownedCarIndex = state.OwnedCarIndex,
                fuel = state.Fuel,
                carHealth = state.CarHealth,
                quality = (int)state.Quality,
                weather = (int)state.Weather,
                sound = state.Sound,
                radio = state.Radio,
                completedMissions = new List<string>(state.CompletedMissions).ToArray(),
                citations = CitationReasons(state),
                citationFines = CitationFines(state),
                citationPaid = CitationPaid(state),
                finesPaid = state.FinesPaid,
                wasInVehicle = state.WasInVehicle,
                playerX = playerPosition.x,
                playerY = playerPosition.y,
                playerZ = playerPosition.z,
                playerYaw = playerYaw,
                carX = carPosition.x,
                carY = carPosition.y,
                carZ = carPosition.z,
                carYaw = carYaw,
                carIndexInWorld = carIndexInWorld
            };

            try
            {
                // Резервную копию заменяем только рабочим файлом:
                // иначе повреждённое сохранение затёрло бы хорошую копию.
                SaveSnapshot previousSnapshot;
                if (File.Exists(SavePath) &&
                    TryReadFile(SavePath, out previousSnapshot) &&
                    previousSnapshot != null)
                {
                    File.Copy(SavePath, BackupPath, true);
                }

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SavePath, json);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Не удалось сохранить прогресс: {e.Message}");
                return false;
            }
        }

        /// <summary>Читает сохранение. Если основной файл битый — пробует резервную копию.</summary>
        public static bool TryRead(out SaveSnapshot snapshot)
        {
            snapshot = null;

            if (TryReadFile(SavePath, out snapshot) && snapshot != null) return true;

            Debug.LogWarning("[LAST CITY] Основное сохранение недоступно или повреждено, пробуем резервную копию.");
            return TryReadFile(BackupPath, out snapshot) && snapshot != null;
        }

        private static bool TryReadFile(string path, out SaveSnapshot snapshot)
        {
            snapshot = null;
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return false;

                snapshot = new SaveSnapshot
                {
                    Money = data.money,
                    Health = data.health,
                    WantedLevel = data.wantedLevel,
                    TrafficViolations = data.trafficViolations,
                    WarningUsed = data.warningUsed,
                    OwnedCarIndex = data.ownedCarIndex,
                    Fuel = data.fuel,
                    CarHealth = data.carHealth,
                    Quality = (QualityPreset)Mathf.Clamp(data.quality, (int)QualityPreset.Low, (int)QualityPreset.High),
                    Weather = (WeatherMode)Mathf.Clamp(data.weather, (int)WeatherMode.Changing, (int)WeatherMode.Cloudy),
                    Sound = data.sound,
                    Radio = data.radio,
                    CompletedMissions = data.completedMissions ?? Array.Empty<string>(),
                    Citations = data.citations ?? Array.Empty<string>(),
                    CitationFines = data.citationFines ?? Array.Empty<int>(),
                    CitationPaid = data.citationPaid ?? Array.Empty<bool>(),
                    FinesPaid = data.finesPaid,
                    WasInVehicle = data.wasInVehicle,
                    PlayerPosition = new Vector3(data.playerX, data.playerY, data.playerZ),
                    PlayerYaw = data.playerYaw,
                    CarPosition = new Vector3(data.carX, data.carY, data.carZ),
                    CarYaw = data.carYaw,
                    CarIndexInWorld = data.carIndexInWorld
                };
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Ошибка чтения сохранения ({path}): {e.Message}");
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LAST CITY] Не удалось удалить сохранение: {e.Message}");
            }
        }
    }

    /// <summary>Прочитанное состояние сохранения.</summary>
    public class SaveSnapshot
    {
        public int Money;
        public float Health;
        public int WantedLevel;
        public int TrafficViolations;
        public bool WarningUsed;
        public int OwnedCarIndex;
        public float Fuel;
        public float CarHealth;
        public QualityPreset Quality = QualityPreset.Medium;
        public WeatherMode Weather = WeatherMode.Changing;
        public bool Sound = true;
        public bool Radio = true;
        public string[] CompletedMissions = Array.Empty<string>();
        public string[] Citations = Array.Empty<string>();
        public int[] CitationFines = Array.Empty<int>();
        public bool[] CitationPaid = Array.Empty<bool>();
        public int FinesPaid;
        public bool WasInVehicle;
        public Vector3 PlayerPosition;
        public float PlayerYaw;
        public Vector3 CarPosition;
        public float CarYaw;
        public int CarIndexInWorld;
    }
}
