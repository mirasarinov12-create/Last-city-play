using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Запись о нарушении: причина, сумма штрафа и оплачен ли он.
    /// В браузерной вернице так же выглядит список штрафов.
    /// </summary>
    public class TrafficCitation
    {
        public string Reason = "Нарушение правил";
        public int Fine;
        public bool Paid;
        public int Hour;
    }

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

        /// <summary>Нарушения: причина, штраф и оплата.</summary>
        public readonly List<TrafficCitation> Citations = new List<TrafficCitation>();

        /// <summary>Сколько денег уплачено за все штрафы.</summary>
        public int FinesPaid;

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

        /// <summary>
        /// Записывает нарушение. Список хранит последние восемь записей —
        /// столько же, сколько в браузерной версии.
        /// </summary>
        public TrafficCitation AddCitation(string reason, int fine = 0, bool paid = false)
        {
            var citation = new TrafficCitation
            {
                Reason = reason,
                Fine = Mathf.Max(0, fine),
                Paid = paid,
                Hour = 12
            };

            Citations.Add(citation);
            if (Citations.Count > 8) Citations.RemoveAt(0);
            return citation;
        }

        /// <summary>Краткая строка о последнем нарушении.</summary>
        public string LastCitationText()
        {
            if (Citations.Count == 0) return string.Empty;
            TrafficCitation last = Citations[Citations.Count - 1];
            return last.Fine > 0
                ? $"{last.Reason} · ${last.Fine} · {(last.Paid ? "оплачено" : "не оплачено")}"
                : $"{last.Reason} · предупреждение";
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
            Citations.Clear();
            FinesPaid = 0;
            WasInVehicle = false;

            GameEvents.RaiseMoneyChanged(Money);
            GameEvents.RaiseHealthChanged(Health);
            GameEvents.RaiseWantedChanged(0);
            GameEvents.RaiseMissionChanged(null);
        }
    }
}
