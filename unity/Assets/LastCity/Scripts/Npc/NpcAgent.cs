using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Прохожий: ходит по тротуарам, иногда останавливается, разговаривает с соседями.
    /// Путь строится по сетке улиц — без NavMesh, поэтому работает сразу после запуска.
    /// </summary>
    public class NpcAgent : Interactable
    {
        public NpcProfile Profile;

        /// <summary>Куда сейчас идёт (может отличаться от направления взгляда).</summary>
        private bool _familyAlongX = true;
        private int _axisIndex;
        private int _side = 1;
        private float _along;
        private int _travelDir = 1;
        private float _pauseTimer;

        /// <summary>Через сколько секунд прохожий может снова остановиться.</summary>
        private float _nextPauseIn;

        private Transform _body;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Transform _leftArm;
        private Transform _rightArm;
        private float _phase;
        private float _lookTimer;

        /// <summary>Сколько ещё длится реакция на сигнал.</summary>
        private float _reactTimer;

        /// <summary>Куда прохожий отходит (или куда смотрит).</summary>
        private Vector3 _reactDirection;

        /// <summary>Реакция — посмотреть, а не отойти.</summary>
        private bool _reactLook;

        /// <summary>Остановка, на которой стоит прохожий-пассажир.</summary>
        private BusStop _stop;

        /// <summary>Сколько ещё едет в автобусе (пока положительное — человека не видно).</summary>
        private float _busTimer;

        /// <summary>Идёт ли прохожие к подъехавшему автобусу.</summary>
        private bool _boarding;

        /// <summary>Куда идти к автобусу.</summary>
        private Vector3 _doorTarget;

        /// <summary>Место у остановки, куда пассажир возвращается после поездки.</summary>
        private Vector3 _homePosition;

        /// <summary>Ждёт ли прохожий автобус (ещё не сел).</summary>
        public bool IsWaitingForBus => Profile != null && Profile.Role == NpcRole.Commuter && _busTimer <= 0f;

        /// <summary>Едет ли прохожие в автобусе прямо сейчас.</summary>
        public bool IsOnBus => _busTimer > 0f;

        /// <summary>Остановка, на которой стоит пассажир.</summary>
        public BusStop Stop => _stop;

        public override string Prompt => "Поговорить с " + (Profile != null ? Profile.Name : "прохожим");

        public override float Priority => 1f;

        public override void Interact(PlayerInteractor interactor)
        {
            GameEvents.RaiseMessage(Line(Profile != null ? Profile.Name : "Прохожий"));
        }

        /// <summary>Короткая фраза, которую говорит прохожий.</summary>
        public string Line(string name)
        {
            string[] lines =
            {
                $"{name}: Добрый день! Город сегодня оживлённый.",
                $"{name}: В автосалоне на углу новые машины привезли.",
                $"{name}: На заправке очередь была — лучше ездить полным баком.",
                $"{name}: Полиция остановила машину у перекрёстка. Осторожней с speed.",
                $"{name}: В парке сегодня много людей.",
                $"{name}: Нужно забрать посылку в промзоне, поможешь?"
            };
            int index = Mathf.Abs(name.GetHashCode()) % lines.Length;
            return lines[index];
        }

        /// <summary>
        /// Реакция на сигнал рядом с машиной: кто-то отходит в сторону,
        /// кто-то просто поворачивается и смотрит.
        /// </summary>
        public void ReactToHorn(Vector3 hornPosition, Vector3 hornDirection)
        {
            Vector3 delta = transform.position - hornPosition;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance > GameConfig.HornReactionRadius || distance < 0.01f) return;

            Vector3 forward = hornDirection;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();

            float ahead = Vector3.Dot(delta, forward);
            float side = Vector3.Dot(delta, new Vector3(forward.z, 0f, -forward.x));
            bool isGroup = Profile != null && Profile.Role == NpcRole.Group;

            bool shouldDodge = distance < GameConfig.HornDodgeDistance ||
                               (ahead > 0f && ahead < 13f && Mathf.Abs(side) < 3.4f);

            if (shouldDodge && !isGroup)
            {
                // Отходят в сторону от машины.
                float sign = side >= 0f ? 1f : -1f;
                _reactDirection = new Vector3(forward.z * sign, 0f, -forward.x * sign);
                _reactLook = false;
                _reactTimer = GameConfig.HornDodgeDuration;
                _pauseTimer = 0f;
                return;
            }

            // Стоящие в группе только смотрят — иначе группа рассыпалась бы.
            _reactDirection = -delta.normalized;
            _reactLook = true;
            _reactTimer = GameConfig.HornLookDuration;
        }

        /// <summary>
        /// Ставит прохожего на остановку: он стоит и ждёт автобус.
        /// </summary>
        public void InitializeCommuter(NpcProfile profile, BusStop stop, Vector3 position, float yaw)
        {
            Profile = profile;
            _stop = stop;
            _homePosition = position;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            BuildVisual();
        }

        /// <summary>Автобус подъехал: пассажир идёт к двери.</summary>
        public void NotifyBusArrived(Vector3 doorPosition)
        {
            if (!IsWaitingForBus) return;

            _boarding = true;
            _doorTarget = doorPosition;
        }

        /// <summary>Пассажир сел в автобус: на время поездки его не видно.</summary>
        public void BoardBus(float rideSeconds)
        {
            if (!IsWaitingForBus) return;

            _boarding = false;
            _busTimer = rideSeconds;
            HideBody(true);
        }

        /// <summary>Создаёт прохожего и ставит его на тротуар.</summary>
        public void Initialize(NpcProfile profile, int seed)
        {
            Profile = profile;
            var random = new System.Random(seed);

            _axisIndex = random.Next(CityLayout.RoadAxes.Length);
            _side = random.Next(2) == 0 ? -1 : 1;
            _travelDir = random.Next(2) == 0 ? -1 : 1;
            _familyAlongX = random.Next(2) == 0;

            _along = CityLayout.RoadAxes[random.Next(CityLayout.RoadAxes.Length)];
            _nextPauseIn = 4f + (float)random.NextDouble() * 9f;
            transform.position = ComputePosition();
            transform.rotation = Quaternion.Euler(0f, FacingYaw(), 0f);

            BuildVisual();
        }

        /// <summary>Прячет или показывает тело прохожего (пассажир в автобусе не виден).</summary>
        private void HideBody(bool hidden)
        {
            if (_body == null) return;
            _body.gameObject.SetActive(!hidden);
        }

        private void BuildVisual()
        {
            if (Profile == null) return;

            Material shirt = MaterialLibrary.Solid(Profile.Shirt, 0.1f);
            Material pants = MaterialLibrary.Solid(Profile.Pants, 0.1f);
            Material skin = MaterialLibrary.Solid(Profile.Skin, 0.15f);

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            GameObject torso = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.54f, 0.66f, 0.30f)), shirt, "Torso", _body);
            torso.transform.localPosition = new Vector3(0f, 1.10f, 0f);

            GameObject head = ProcGeometry.Create(ProcGeometry.Box(new Vector3(0.32f, 0.34f, 0.30f)), skin, "Head", _body);
            head.transform.localPosition = new Vector3(0f, 1.60f, 0f);

            _leftLeg = Limb("LeftLeg", new Vector3(-0.14f, 0.76f, 0f), new Vector3(0.19f, 0.76f, 0.21f), pants);
            _rightLeg = Limb("RightLeg", new Vector3(0.14f, 0.76f, 0f), new Vector3(0.19f, 0.76f, 0.21f), pants);
            _leftArm = Limb("LeftArm", new Vector3(-0.37f, 1.32f, 0f), new Vector3(0.16f, 0.64f, 0.18f), shirt);
            _rightArm = Limb("RightArm", new Vector3(0.37f, 1.32f, 0f), new Vector3(0.16f, 0.64f, 0.18f), shirt);
        }

        private Transform Limb(string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject limb = ProcGeometry.Create(ProcGeometry.Box(size), material, name, _body);
            limb.transform.localPosition = position;
            return limb.transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lookTimer -= dt;

            // Реакция на сигнал: прохожие отходят в сторону или поворачиваются к машине.
            if (_reactTimer > 0f)
            {
                _reactTimer -= dt;
                if (_reactLook)
                {
                    float yaw = Mathf.Atan2(_reactDirection.x, _reactDirection.z) * Mathf.Rad2Deg;
                    Quaternion target = Quaternion.Euler(0f, yaw, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-8f * dt));
                    Animate(0f, dt);
                }
                else
                {
                    transform.position += _reactDirection * GameConfig.HornDodgeSpeed * dt;
                    Animate(GameConfig.HornDodgeSpeed, dt);
                }
                return;
            }

            if (Profile != null && Profile.Role == NpcRole.Commuter)
            {
                UpdateCommuter(dt);
                return;
            }

            if (Profile != null && Profile.Role == NpcRole.Group)
            {
                // Стоящие в группе слегка поворачиваются и жестикулируют.
                if (_lookTimer <= 0f)
                {
                    _lookTimer = 2.5f + UnityEngine.Random.value * 4f;
                    transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(-60f, 60f), 0f);
                }
                Animate(0f, dt);
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
                Animate(0f, dt);
                return;
            }

            float speed = 1.35f * (Profile != null ? Profile.Pace : 1f);
            float step = speed * dt * _travelDir;

            _along += step;

            bool atEnd = _along > CityLayout.RoadAxes[CityLayout.RoadAxes.Length - 1] ||
                         _along < CityLayout.RoadAxes[0];
            if (atEnd)
            {
                Turn();
            }
            else
            {
                // Пауза отсчитывается в секундах, а не «по кадру»:
                // так поведение прохожих одинаково при любом FPS.
                _nextPauseIn -= dt;
                if (_nextPauseIn <= 0f)
                {
                    _nextPauseIn = 5f + UnityEngine.Random.value * 9f;
                    _pauseTimer = 1.2f + UnityEngine.Random.value * 2.8f;
                }
            }

            transform.position = ComputePosition();

            Quaternion target = Quaternion.Euler(0f, FacingYaw(), 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-10f * dt));

            Animate(speed, dt);
        }

        /// <summary>Поведение пассажира: стоит у остановки, идёт к автобусу, едет в нём.</summary>
        private void UpdateCommuter(float dt)
        {
            if (_busTimer > 0f)
            {
                // Едет в автобусе: человека не видно, но он вернётся на остановку.
                _busTimer -= dt;
                if (_busTimer <= 0f)
                {
                    _busTimer = 0f;
                    HideBody(false);
                    transform.position = _homePosition;
                }
                return;
            }

            if (_boarding)
            {
                Vector3 delta = _doorTarget - transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;

                if (distance > 0.4f)
                {
                    float step = Mathf.Min(distance, GameConfig.PlayerWalkSpeed * 0.55f * dt);
                    transform.position += delta / distance * step;

                    float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    Quaternion target = Quaternion.Euler(0f, yaw, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-8f * dt));
                    Animate(1.6f, dt);
                }
                else
                {
                    Animate(0f, dt);
                }
                return;
            }

            // Стоит на остановке и ждёт.
            transform.position = _homePosition;
            Animate(0f, dt);
        }

        private void Turn()
        {
            // Разворачиваемся на ближайшую поперечную улицу.
            int outerIndex = _along > 0f ? CityLayout.RoadAxes.Length - 1 : 0;
            int oldAxis = _axisIndex;
            int oldSide = _side;
            bool oldFamily = _familyAlongX;

            // Меняем направление движения на перпендикулярное.
            _familyAlongX = !oldFamily;
            _axisIndex = outerIndex;

            // Новая координата «вдоль» — это прежняя поперечная координата тротуара.
            _along = CityLayout.RoadAxes[oldAxis] + oldSide * SidewalkOffset();

            _travelDir = UnityEngine.Random.value < 0.5f ? -1 : 1;
        }

        private static float SidewalkOffset() => GameConfig.RoadHalfWidth + GameConfig.SidewalkWidth * 0.5f;

        private Vector3 ComputePosition()
        {
            float offset = SidewalkOffset();
            if (_familyAlongX)
            {
                return new Vector3(_along, 0.18f, CityLayout.RoadAxes[_axisIndex] + _side * offset);
            }
            return new Vector3(CityLayout.RoadAxes[_axisIndex] + _side * offset, 0.18f, _along);
        }

        private float FacingYaw()
        {
            if (_familyAlongX) return _travelDir > 0 ? 90f : -90f;
            return _travelDir > 0 ? 0f : 180f;
        }

        private void Animate(float speed, float dt)
        {
            if (_leftLeg == null) return;
            if (speed <= 0.05f)
            {
                _leftLeg.localRotation = Quaternion.Lerp(_leftLeg.localRotation, Quaternion.identity, dt * 6f);
                _rightLeg.localRotation = Quaternion.Lerp(_rightLeg.localRotation, Quaternion.identity, dt * 6f);
                _leftArm.localRotation = Quaternion.Lerp(_leftArm.localRotation, Quaternion.identity, dt * 6f);
                _rightArm.localRotation = Quaternion.Lerp(_rightArm.localRotation, Quaternion.identity, dt * 6f);
                return;
            }

            _phase += dt * Mathf.Clamp(speed * 3.2f, 2f, 12f);
            float swing = Mathf.Sin(_phase) * 0.55f;
            _leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            _leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
            _rightArm.localRotation = Quaternion.Euler(swing * 0.7f, 0f, 0f);
        }
    }
}
