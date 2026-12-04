using _Projects.Unit.Player;
using MyUtils.Parameter;
using MyUtils.Parameter.Basic;
using R3;
using UnityEngine;
using VContainer;

namespace _Projects.Unit
{
    public enum EUnitState
    {
        Move,
        Look,
        LockOn,
        Fire,
        Boost,
        Grounded,
        EnergyEmpty,
        Dead
    }

    /// <summary>CanXxxプロパティに対応するフラグ。EUnitStateと同じビットフラグ機構で管理する。</summary>
    public enum ECanFlags
    {
        Move,
        Look,
        LockOn,
        Fire,
        Boost,
        Fly
    }

    public class UnitStatus : MonoBehaviour
    {
        [SerializeField] private FlagsParameter<EUnitState> _stateFlags = new();
        [SerializeField] private FlagsParameter<ECanFlags> _canFlags = new();

        private ILookActionObservable _look;
        [Inject] private IMoveActionObservable _move;
        [Inject] private GroundDetection _ground;
        [Inject] private IBoostActionObservable _boost;
        [Inject] private ILockOnActionObservable _lockOn;
        [Inject] private IFireActionObservable _fire;
        [Inject] private Health _health;
        [Inject] private Energy _energy;

        [Inject] private UnitLifetimeScope _unitLifetimeScope;
        [Inject] private IObjectResolver _resolver;

        // 「ゲーム進行中で生きているか(Running)」もここで判定し、アクションの可否をUnitStatusに一本化する。
        // Updateでの再計算を待たずに即座に反映させるため、Runningは毎回直接読む。
        public bool CanMove => IsRunning && _canFlags.HasFlag(ECanFlags.Move);
        public bool CanLook => IsRunning && _canFlags.HasFlag(ECanFlags.Look);
        public bool CanLockOn => IsRunning && _canFlags.HasFlag(ECanFlags.LockOn);
        public bool CanFire => IsRunning && _canFlags.HasFlag(ECanFlags.Fire);
        public bool CanBoost => IsRunning && _canFlags.HasFlag(ECanFlags.Boost);
        public bool CanFly => IsRunning && _canFlags.HasFlag(ECanFlags.Fly);

        private bool IsRunning => _unitLifetimeScope.Running.CurrentValue;

        protected virtual void Start()
        {
            // Lookを持つユニット(Player)だけ監視する
            if (_resolver.TryResolve(out _look))
            {
                _look.IsAction.Subscribe(x => _stateFlags.SetFlag(EUnitState.Look, x)).AddTo(this);
            }

            _move.IsAction.Subscribe(x => _stateFlags.SetFlag(EUnitState.Move, x)).AddTo(this);
            _ground.IsHit.Subscribe(x => _stateFlags.SetFlag(EUnitState.Grounded, x)).AddTo(this);
            _boost.IsAction.Subscribe(x => _stateFlags.SetFlag(EUnitState.Boost, x)).AddTo(this);
            _lockOn.IsAction.Subscribe(x => _stateFlags.SetFlag(EUnitState.LockOn, x)).AddTo(this);
            _fire.IsAction.Subscribe(x => _stateFlags.SetFlag(EUnitState.Fire, x)).AddTo(this);
            _health.IsEmpty.Subscribe(x => _stateFlags.SetFlag(EUnitState.Dead, x)).AddTo(this);
            _energy.IsEmpty.Subscribe(x => _stateFlags.SetFlag(EUnitState.EnergyEmpty, x)).AddTo(this);
        }

        private void Update()
        {
            // Moveできる条件
            bool canMove = true;
            canMove &= !HasFlag(EUnitState.Dead);
            _canFlags.SetFlag(ECanFlags.Move, canMove);

            // Lookできる条件
            bool canLook = true;
            canLook &= !HasFlag(EUnitState.Dead);
            canLook &= !HasFlag(EUnitState.LockOn);
            _canFlags.SetFlag(ECanFlags.Look, canLook);

            // Boostできる条件
            bool canBoost = true;
            canBoost &= HasFlag(EUnitState.Move);
            canBoost &= !HasFlag(EUnitState.Boost);
            canBoost &= !HasFlag(EUnitState.Dead);
            canBoost &= _energy.CurrentValue > _boost.BoostEnergy;
            _canFlags.SetFlag(ECanFlags.Boost, canBoost);

            // Fireできる条件
            bool canFire = true;
            canFire &= !HasFlag(EUnitState.Dead);
            _canFlags.SetFlag(ECanFlags.Fire, canFire);

            // Flyできる条件
            bool canFly = true;
            canFly &= !HasFlag(EUnitState.EnergyEmpty);
            canFly &= !HasFlag(EUnitState.Dead);
            _canFlags.SetFlag(ECanFlags.Fly, canFly);

            // LockOnできる条件
            bool canLockOn = true;
            canLockOn &= !HasFlag(EUnitState.Dead);
            _canFlags.SetFlag(ECanFlags.LockOn, canLockOn);
        }

        public bool HasFlag(EUnitState flag) => _stateFlags.HasFlag(flag);
    }
}