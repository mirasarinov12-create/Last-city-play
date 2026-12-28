using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Радио в машине.
    ///
    /// В браузерной версии радио играло, только когда игрок сидит в машине:
    /// простая мелодия из треугольных волн, бас и барабан. Здесь музыка
    /// собирается кодом при запуске — так же, как остальные звуки, файлов
    /// в проекте нет.
    ///
    /// Мелодия перенесена как есть: восемь нот по кругу, корни
    /// 220/175/196/165 Гц, минорная гамма, бас через каждые четыре ноты
    /// и ударный через каждые две.
    /// </summary>
    public class RadioSystem : MonoBehaviour
    {
        /// <summary>Радио, которое сейчас работает в сцене.</summary>
        public static RadioSystem Instance { get; private set; }

        /// <summary>Включено ли радио (переключатель в меню).</summary>
        public bool RadioEnabled = true;

        /// <summary>Включён ли общий звук.</summary>
        public bool SoundEnabled = true;

        private AudioSource _source;
        private bool _inVehicle;

        // Корни мелодии — как в браузерной версии.
        private static readonly float[] Roots = { 220f, 175f, 196f, 165f };

        // Ступени минорной гаммы: 0, 3, 7, 10, 12, 15, 19, 22.
        private static readonly int[] Scale = { 0, 7, 12, 15, 19, 15, 12, 7 };

        private void Awake()
        {
            Instance = this;

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
            _source.clip = BuildRadio();
            _source.Play();

            GameEvents.VehicleStateChanged += OnVehicleStateChanged;
        }

        private void OnDestroy()
        {
            GameEvents.VehicleStateChanged -= OnVehicleStateChanged;
            if (Instance == this) Instance = null;
        }

        private void OnVehicleStateChanged(bool inVehicle)
        {
            _inVehicle = inVehicle;
        }

        private void Update()
        {
            if (_source == null) return;

            bool playing = SoundEnabled && RadioEnabled && _inVehicle;
            float target = playing ? 0.55f : 0f;

            // Плавно убираем звук, чтобы он не щёлкал при посадке и высадке.
            _source.volume = Mathf.MoveTowards(_source.volume, target, Time.deltaTime * 1.5f);
        }

        // ---------------------------------------------------------------- музыка

        /// <summary>
        /// Собирает музыку радио: восемь нот по кругу, четыре корня.
        /// Длина — 32 ноты, потом мелодия начинается заново.
        /// </summary>
        private static AudioClip BuildRadio()
        {
            const int rate = 44100;
            const float noteLength = 0.22f;
            int notes = Roots.Length * Scale.Length;
            int totalSamples = (int)(rate * noteLength * notes);

            var data = new float[totalSamples];

            for (int note = 0; note < notes; note++)
            {
                float root = Roots[(note / Scale.Length) % Roots.Length];
                int step = Scale[note % Scale.Length];
                float frequency = root * Mathf.Pow(2f, step / 12f);

                int start = (int)(note * noteLength * rate);

                // Мелодия: треугольная волна, как в браузерной версии.
                AddNote(data, start, (int)(0.30f * rate), frequency, 0.05f, true);

                // Бас — раз в четыре ноты.
                if (note % 4 == 0) AddNote(data, start, (int)(0.45f * rate), root * 0.5f, 0.12f, false);

                // Ударный — раз в две ноты.
                if (note % 2 == 0) AddKick(data, start);
            }

            // Склеиваем начало и конец, иначе цикл будет «щёлкать».
            int fade = totalSamples / 10;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                int end = totalSamples - fade + i;
                data[end] = Mathf.Lerp(data[end], data[i], k);
            }

            AudioClip clip = AudioClip.Create("RadioLoop", totalSamples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Добавляет ноту в массив.</summary>
        private static void AddNote(float[] data, int start, int length, float frequency, float volume, bool triangle)
        {
            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index >= data.Length) break;

                float phase = (float)i / 44100f * frequency * Mathf.PI * 2f;
                float envelope = Mathf.Exp(-4.5f * (float)i / length);

                float wave = triangle
                    ? 2f / Mathf.PI * Mathf.Asin(Mathf.Sin(phase))
                    : Mathf.Sin(phase);

                data[index] += wave * volume * envelope;
            }
        }

        /// <summary>Ударный: короткий низкий бульк.</summary>
        private static void AddKick(float[] data, int start)
        {
            int length = (int)(0.09f * 44100f);
            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                if (index >= data.Length) break;

                float t = (float)i / length;
                float frequency = 90f - 40f * t;
                float envelope = Mathf.Exp(-9f * t);

                data[index] += Mathf.Sin((float)i / 44100f * frequency * Mathf.PI * 2f) * 0.2f * envelope;
            }
        }
    }
}
