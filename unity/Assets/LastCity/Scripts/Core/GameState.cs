using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Состояние игрока: деньги, здоровье, розыск, купленные машины, выполненные задания.
    /// Хранится в памяти и записывается в файл через <see cref="SaveSystem"/>.
    /// </summary>
    public class GameState
    {
        public int Money = GameConfig.StartingMoney;
        public float Health = 100f;
        public int WantedLevel;
        public float WantedTimer;
        public int TrafficViolations;
        public bool WarningUsed;
        public int OwnedCarIndex = -1;
        public float Fuel = 40f;
        public float CarHealth = GameConfig.CarHealthMax;

        /// <summary>Уровень графики, выбранный игроком.</summary>
        public QualityPreset Quality = QualityPreset.Medium;

        /// <summary>Режим погоды, выбранный игроком.</summary>
        public WeatherMode Weather = WeatherMode.Changing;

        /// <summary>Включён ли звук.</summary>
        public bool Sound = true;

        /// <summary>Включено ли радио в машине.</summary>
        public bool Radio = true;

        public readonly HashSet<string> CompletedMissions = new HashSet<string>();
        public readonly List<string> CitationLog = new List<string>();

        /// <summary>Когда игрок последний раз был в машине — нужно для восстановления.</summary>
        public bool WasInVehicle;

        public bool IsDead => Health <= 0.01f;

        public void AddMoney(int delta)
        {
            Money = Mathf.Max(0, Money + delta);
            GameEvents.RaiseMoneyChanged(Money);
        }

        public bool CanAfford(int cost) => Money >= cost;

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost)) return false;
            AddMoney(-cost);
            return true;
        }

        public void SetHealth(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, 100f);
            if (Mathf.Approximately(clamped, Health)) return;
            Health = clamped;
            GameEvents.RaiseHealthChanged(Health);
            if (Health <= 0.01f) GameEvents.RaisePlayerDied();
        }

        public void Heal(float amount) => SetHealth(Health + amount);

        public void SetWanted(int level)
        {
            level = Mathf.Clamp(level, 0, GameConfig.MaxWantedLevel);
            if (level == WantedLevel) return;
            WantedLevel = level;
            GameEvents.RaiseWantedChanged(WantedLevel);
        }

        public void AddCitation(string reason)
        {
            CitationLog.Add(reason);
            if (CitationLog.Count > 8) CitationLog.RemoveAt(0);
        }

        public void Reset()
        {
            Money = GameConfig.StartingMoney;
            Health = 100f;
            WantedLevel = 0;
            WantedTimer = 0f;
            TrafficViolations = 0;
            WarningUsed = false;
            OwnedCarIndex = -1;
            Fuel = 40f;
            CarHealth = GameConfig.CarHealthMax;
            Quality = QualityPreset.Medium;
            Weather = WeatherMode.Changing;
            Sound = true;
            Radio = true;
            CompletedMissions.Clear();
            CitationLog.Clear();
            WasInVehicle = false;

            GameEvents.RaiseMoneyChanged(Money);
            GameEvents.RaiseHealthChanged(Health);
            GameEvents.RaiseWantedChanged(0);
            GameEvents.RaiseMissionChanged(null);
        }
    }
}
