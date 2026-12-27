using System.Collections.Generic;
using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Остановка автобуса: навес на тротуаре и люди, которые его ждут.
    /// Условия посадки перенесены из браузерной версии: автобус стоит
    /// несколько секунд, пассажиры идут к нему и садятся.
    /// </summary>
    public class BusStop
    {
        /// <summary>Индекс улицы, вдоль которой стоит остановка.</summary>
        public int RoadIndex;

        /// <summary>Улица идёт вдоль оси X (иначе вдоль Z).</summary>
        public bool AlongX;

        /// <summary>Позиция вдоль улицы.</summary>
        public float Along;

        /// <summary>Сторона улицы: +1 или -1. Совпадает со стороной полосы автобуса.</summary>
        public int Side;

        /// <summary>Центр навеса.</summary>
        public Vector3 Position;

        /// <summary>Люди, которые ждут автобус.</summary>
        public List<NpcAgent> Waiting { get; } = new List<NpcAgent>();

        /// <summary>Ждёт ли кто-нибудь. Считаются только те, кто ещё не в автобусе.</summary>
        public bool HasWaiting
        {
            get
            {
                for (int i = 0; i < Waiting.Count; i++)
                {
                    NpcAgent agent = Waiting[i];
                    if (agent != null && agent.IsWaitingForBus) return true;
                }
                return false;
            }
        }

        /// <summary>Автобус подъехал: пассажиры идут к двери.</summary>
        public void NotifyBusArrived(Vector3 doorPosition)
        {
            for (int i = 0; i < Waiting.Count; i++)
            {
                NpcAgent agent = Waiting[i];
                if (agent != null && agent.IsWaitingForBus) agent.NotifyBusArrived(doorPosition);
            }
        }

        /// <summary>Автобус уезжает: все, кто ждал, садятся и едут дальше.</summary>
        public void BoardAll(float rideSeconds)
        {
            for (int i = 0; i < Waiting.Count; i++)
            {
                NpcAgent agent = Waiting[i];
                if (agent != null && agent.IsWaitingForBus) agent.BoardBus(rideSeconds);
            }
        }
    }
}
