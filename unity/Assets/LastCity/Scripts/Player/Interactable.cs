using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Всё, с чем игрок может взаимодействовать: машина, прохожий, точка обслуживания,
    /// столб с заданием. Игрок подходит и нажимает «E».
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>Подсказка, которая появляется в интерфейсе рядом с объектом.</summary>
        public abstract string Prompt { get; }

        /// <summary>Что происходит при нажатии «E».</summary>
        public abstract void Interact(PlayerInteractor interactor);

        /// <summary>Насколько «важно» этот объект, если рядом несколько (больше — важнее).</summary>
        public virtual float Priority => 0f;

        /// <summary>Радиус, в котором объект считается доступным.</summary>
        public virtual float Radius => GameConfig.InteractRange;
    }
}
