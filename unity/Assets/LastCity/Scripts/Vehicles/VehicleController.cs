using UnityEngine;

namespace LastCity
{
    /// <summary>
    /// Аркадное управление машиной: газ, тормоз, руль, занос.
    /// Физика упрощённая — так одинаково работает на телефоне и на компьютере.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : Interactable
    {
        private VehicleDefinition _definition;

        /// <summary>Описание машины. При смене пересчитывается место водителя.</summary>
        public VehicleDefinition Definition
        {
            get { return _definition; }
            set
            {
                _definition = value;
                UpdateDriverSeat();
            }
        }

        public bool IsPolice;
        public bool IsBus;

        /// <summary>Управляет ли машиной игрок прямо сейчас.</summary>
        public bool IsPlayerControlled { get; private set; }

        /// <summary>Управляет ли машиной трафик (НПС). Угнанная машина перестаёт быть трафиковой.</summary>
        public bool IsAiDriven { get; set; }

        /// <summary>
        /// Можно ли сесть в машину. Автобус едет по своему маршруту — в него не садятся.
        /// </summary>
        public bool CanBeEntered = true;

        /// <summary>Можно ли сесть в машину (угонять чужие можно).</summary>
        public bool Enterable => CanBeEntered;

        public float Health = GameConfig.CarHealthMax;
        public float Fuel = GameConfig.FuelTankCapacity;

        /// <summary>Скорость в м/с со знаком (минус — задний ход).</summary>
        public float CurrentSpeed { get; private set; }

        /// <summary>Скорость в км/ч для спидометра.</summary>
        public float SpeedKmh => Mathf.Abs(CurrentSpeed) * 3.6f;

        public Rigidbody Body { get; private set; }

        /// <summary>Место водителя внутри салона — оттуда смотрит камера от первого лица.</summary>
        public Vector3 DriverSeatOffset { get; private set; }

        private Transform[] _wheels;
        private VehicleDamage _damage;
        private float _throttle;
        private float _steer;
        private bool _handbrake;
        private bool _hasFuel = true;
        private float _hornCooldown;

        public override string Prompt => IsPlayerControlled ? "Выйти из машины" : "Сесть в машину";

        public override float Priority => 2f;

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();

            _damage = gameObject.AddComponent<VehicleDamage>();
            _damage.Initialize(this);
            Body.mass = 1200f;
            Body.drag = 0f;
            Body.angularDrag = 6f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.constraints = RigidbodyConstraints.None;

            UpdateDriverSeat();
        }

        private void UpdateDriverSeat()
        {
            float width = Definition != null ? Definition.Width : 1.85f;
            float length = Definition != null ? Definition.Length : 4.5f;
            float wheelRadius = Definition != null ? Definition.WheelRadius : 0.36f;

            DriverSeatOffset = new Vector3(-width * 0.2f, wheelRadius + 1.02f, length * 0.06f);
        }

        private void Start()
        {
            CollectWheels();
        }

        /// <summary>
        /// Собирает колёса машины. Нужно после ремонта, когда оторванные
        /// колёса ставятся на место.
        /// </summary>
        public void CollectWheels()
        {
            _wheels = GetComponentsInChildren<Transform>(true);
        }

        /// <summary>Модель повреждений машины (детали кузова, осколки).</summary>
        public VehicleDamage Damage => _damage;

        /// <summary>Включает управление игроком.</summary>
        public void SetPlayerControl(bool value)
        {
            IsPlayerControlled = value;
            if (value)
            {
                IsAiDriven = false;
                _throttle = 0f;
                _steer = 0f;
            }
            else if (AudioSystem.Instance != null)
            {
                // Игрок вышел — двигатель замолкает.
                AudioSystem.Instance.SetEngine(0f, 0f);
            }
        }

        /// <summary>Задаёт команды трафика (или другого ИИ).</summary>
        public void SetAiInput(float throttle, float steer, bool handbrake)
        {
            if (IsPlayerControlled) return;
            _throttle = Mathf.Clamp(throttle, -1f, 1f);
            _steer = Mathf.Clamp(steer, -1f, 1f);
            _handbrake = handbrake;
        }

        /// <summary>Ставит машину в исходное положение (после перезагрузки).</summary>
        public void ResetTo(Vector3 position, float yawDegrees)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            if (Body != null)
            {
                UnityCompat.SetLinearVelocity(Body, Vector3.zero);
                Body.angularVelocity = Vector3.zero;
            }
            CurrentSpeed = 0f;
            Health = GameConfig.CarHealthMax;
            Fuel = GameConfig.FuelTankCapacity;
            _hasFuel = true;
        }

        /// <summary>Возвращает сохранённые топливо и состояние кузова (после загрузки сохранения).</summary>
        public void RestorePersistentState(float fuel, float health)
        {
            Fuel = Mathf.Clamp(fuel, 0f, GameConfig.FuelTankCapacity);
            Health = Mathf.Clamp(health, 0f, GameConfig.CarHealthMax);
            _hasFuel = Fuel > 0.01f;
        }

        private void FixedUpdate()
        {
            if (IsPlayerControlled)
            {
                ReadPlayerInput();
            }

            if (_damage != null && _damage.IsWrecked)
            {
                // Разбитая машина стоит на месте.
                _throttle = 0f;
                _steer = 0f;
                _handbrake = true;
            }

            ApplyPhysics(Time.fixedDeltaTime);
            UpdateWheels();
        }

        private void ReadPlayerInput()
        {
            Vector2 move = InputService.Move;
            _throttle = move.y;
            _steer = move.x;

            // Разбитая сторона тянет машину в сторону.
            if (_damage != null) _steer = Mathf.Clamp(_steer + _damage.SteeringFault, -1f, 1f);

            _handbrake = InputService.Brake;
        }

        /// <summary>
        /// Сигнал: прохожие рядом отходят в сторону или поворачиваются к машине.
        /// Проверяем в Update, а не в FixedUpdate: на быстром экране кадр
        /// короче физического шага и сигнал мог бы потеряться.
        /// </summary>
        private void Update()
        {
            if (!IsPlayerControlled) return;

            // Звук двигателя: тон и громкость зависят от скорости.
            if (AudioSystem.Instance != null)
            {
                float maxSpeed = Definition != null ? Definition.MaxSpeed : 28f;
                AudioSystem.Instance.SetEngine(CurrentSpeed, maxSpeed);
            }

            if (!InputService.Horn) return;

            _hornCooldown -= Time.deltaTime;
            if (_hornCooldown > 0f) return;

            _hornCooldown = GameConfig.HornCooldown;
            GameEvents.RaiseHorn(transform.position, transform.forward);
        }

        private void ApplyPhysics(float dt)
        {
            if (Body == null) return;

            Vector3 velocity = UnityCompat.GetLinearVelocity(Body);
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;

            float forwardSpeed = Vector3.Dot(velocity, forward);
            float lateralSpeed = Vector3.Dot(velocity, right);

            float accel = 0f;
            if (_throttle > 0.01f)
            {
                accel = _throttle * (Definition != null ? Definition.Acceleration : 8f);
                if (forwardSpeed < -0.5f) accel = -Mathf.Sign(forwardSpeed) * (Definition != null ? Definition.BrakeForce : 14f);
            }
            else if (_throttle < -0.01f)
            {
                if (forwardSpeed > 0.5f) accel = -Mathf.Sign(forwardSpeed) * (Definition != null ? Definition.BrakeForce : 14f);
                else accel = _throttle * (Definition != null ? Definition.Acceleration * 0.45f : 4f);
            }
            else
            {
                // Отпустили газ — машина медленно тормозит.
                accel = -Mathf.Sign(forwardSpeed) * Mathf.Min(Mathf.Abs(forwardSpeed), 6f);
            }

            if (!_hasFuel && _throttle > 0.01f) accel = 0f;

            forwardSpeed += accel * dt;

            if (_handbrake)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, 18f * dt);
                lateralSpeed *= Mathf.Clamp01(1f - 3.5f * dt);
            }

            float maxSpeed = Definition != null ? Definition.MaxSpeed : 28f;
            forwardSpeed = Mathf.Clamp(forwardSpeed, -maxSpeed * 0.35f, maxSpeed);

            // Сцепление: гасим боковое скольжение.
            float grip = Definition != null ? Definition.Grip : 0.8f;
            lateralSpeed *= Mathf.Clamp01(1f - grip * 7f * dt);

            // Поворот.
            float steerInput = _steer;
            if (Mathf.Abs(forwardSpeed) > 0.3f)
            {
                float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 7f);
                float turnRate = Definition != null ? Definition.TurnRate : 2.1f;
                float direction = forwardSpeed >= 0f ? 1f : -1f;
                float yawDelta = steerInput * turnRate * speedFactor * direction * dt * Mathf.Rad2Deg;

                Quaternion rotation = Body.rotation * Quaternion.Euler(0f, yawDelta, 0f);
                Body.MoveRotation(rotation);
            }

            Vector3 newVelocity = forward * forwardSpeed + right * lateralSpeed;
            newVelocity.y = velocity.y - 9.8f * dt * 0.25f;
            if (newVelocity.y < -12f) newVelocity.y = -12f;

            UnityCompat.SetLinearVelocity(Body, newVelocity);

            // Машина не крутится сама — только от ударов, и то недолго.
            Body.angularVelocity = Vector3.zero;

            CurrentSpeed = forwardSpeed;

            if (IsPlayerControlled && Mathf.Abs(forwardSpeed) > 0.5f)
            {
                Fuel = Mathf.Max(0f, Fuel - Mathf.Abs(forwardSpeed) * dt * 0.02f);
                if (Fuel <= 0.01f) _hasFuel = false;
            }
        }

        private void UpdateWheels()
        {
            if (_wheels == null) return;
            float rotation = CurrentSpeed * Time.fixedDeltaTime / 0.36f * Mathf.Rad2Deg;
            for (int i = 0; i < _wheels.Length; i++)
            {
                Transform wheel = _wheels[i];
                if (wheel == null || wheel.name != "Wheel") continue;
                if (wheel.parent != transform) continue; // колесо оторвано и улетело
                wheel.Rotate(Vector3.right, rotation, Space.Self);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact < 3f) return;

            Health = Mathf.Max(0f, Health - impact * 0.6f);

            // Небольшое отскок-торможение, чтобы машина не втыкалась в стены.
            Vector3 velocity = UnityCompat.GetLinearVelocity(Body);
            UnityCompat.SetLinearVelocity(Body, velocity * 0.55f);

            if (IsPlayerControlled)
            {
                GameEvents.RaiseMessage($"Удар! Урон кузова: {-Mathf.RoundToInt(impact * 0.6f)}");
            }

            if (AudioSystem.Instance != null)
            {
                Vector3 soundPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
                AudioSystem.Instance.PlayImpact(soundPoint, impact);
            }

            if (!TakesDamage || _damage == null) return;

            Vector3 point = transform.position + transform.forward * (Definition != null ? Definition.Length * 0.5f : 2f);
            Vector3 normal = transform.forward;

            if (collision.contactCount > 0)
            {
                ContactPoint contact = collision.GetContact(0);
                point = contact.point;
                normal = contact.normal;
            }

            _damage.ApplyImpact(point, normal, impact);

            if (Health <= 0.01f)
            {
                _damage.Wreck();
            }
        }

        /// <summary>
        /// Ремонт: машина снова целая, детали на месте.
        /// </summary>
        public void Restore()
        {
            Health = GameConfig.CarHealthMax;
            if (_damage != null) _damage.Restore();
        }

        public override void Interact(PlayerInteractor interactor)
        {
            interactor.EnterOrExitVehicle(this);
        }
    }
}
