using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Точка обслуживания, с которой игрок может взаимодействовать:
    /// автосалон, заправка, больница, маркет, полиция.
    /// </summary>
    public class ServicePointBehaviour : Interactable
    {
        public ServicePoint Service;
        public EconomyService Economy;
        public HudController Hud;

        public override string Prompt
        {
            get
            {
                if (Service == null) return string.Empty;
                switch (Service.Type)
                {
                    case ServicePointType.CarShop: return "Автосалон — купить машину";
                    case ServicePointType.FuelStation: return "Заправить машину";
                    case ServicePointType.Hospital: return "Больница — вылечиться ($120)";
                    case ServicePointType.Market: return "Маркет — купить еду ($40)";
                    default: return "Полиция — проверить штрафы";
                }
            }
        }

        public override float Priority => 4f;

        public override void Interact(PlayerInteractor interactor)
        {
            if (Service == null || Economy == null) return;

            string message;
            switch (Service.Type)
            {
                case ServicePointType.CarShop:
                    if (Hud != null) Hud.OpenShop();
                    break;

                case ServicePointType.FuelStation:
                    Economy.Refuel(out message);
                    GameEvents.RaiseMessage(message);
                    break;

                case ServicePointType.Hospital:
                    Economy.Heal(out message);
                    GameEvents.RaiseMessage(message);
                    break;

                case ServicePointType.Market:
                    if (Economy.State != null && Economy.State.TrySpend(40))
                    {
                        Economy.State.Heal(25f);
                        GameEvents.RaiseMessage("Купили еду. +25 здоровья. −$40");
                    }
                    else
                    {
                        GameEvents.RaiseMessage("Не хватает денег.");
                    }
                    break;

                default:
                    ShowTrafficRecord();
                    break;
            }
        }

        private void ShowTrafficRecord()
        {
            if (Economy.State == null) return;

            if (Economy.State.CitationLog.Count == 0)
            {
                GameEvents.RaiseMessage("У вас нет штрафов.");
                return;
            }

            string last = Economy.State.CitationLog[Economy.State.CitationLog.Count - 1];
            GameEvents.RaiseMessage("Последний штраф: " + last);
        }
    }
}
