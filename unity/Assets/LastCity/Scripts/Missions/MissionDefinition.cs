using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Описание задания: где начать, куда идти/ехать и сколько за это платят.
    /// </summary>
    public class MissionDefinition
    {
        public string Name;
        public string Description;
        public int Payment;
        public bool RequiresVehicle;
        public float TimeLimit;
        public Color MarkerColor = new Color(0.25f, 0.7f, 1f);
        public Vector3 StartPoint;
        public Vector3[] Waypoints = new Vector3[0];

        /// <summary>
        /// Показывать все цели сразу, а не по одной.
        /// В браузерной версии так работали «Поиск предметов» и «Курьер»:
        /// все точки видны, и игрок обходит их в любом порядке.
        /// </summary>
        public bool ShowAllTargets;

        /// <summary>Подсказка для каждого шага (если заданы).</summary>
        public string[] StepDescriptions = new string[0];

        /// <summary>Копия описания, чтобы не менять оригинал из каталога.</summary>
        public MissionDefinition Clone()
        {
            return new MissionDefinition
            {
                Name = Name,
                Description = Description,
                Payment = Payment,
                RequiresVehicle = RequiresVehicle,
                TimeLimit = TimeLimit,
                MarkerColor = MarkerColor,
                StartPoint = StartPoint,
                Waypoints = (Vector3[])Waypoints.Clone(),
                ShowAllTargets = ShowAllTargets,
                StepDescriptions = (string[])StepDescriptions.Clone()
            };
        }
    }
}
