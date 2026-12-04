using System.Linq;
using _Projects.Game;
using _Projects.Unit.Player;
using MyUtils.Parameter.Basic;
using R3;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Projects.Unit
{
    /// <summary>
    ///     ユニット1体分のスコープ。親はGameLifetimeScope。
    ///     ユニット配下のコンポーネントの登録と[Inject]をここでまとめて行う。
    /// </summary>
    public class UnitLifetimeScope : LifetimeScope
    {
        [SerializeField] private SerializableReactiveProperty<bool> _running = new();

        [Header("References")]
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private GroundDetection _groundDetection;

        [field: SerializeField]
        public UnitSetting Setting { get; private set; }

        [field: SerializeField]
        public Health Health { get; private set; }

        [field: SerializeField]
        public Energy Energy { get; private set; }

        [Inject] private IUnitManager _unitManager;
        [Inject] private GameJudge _gameJudge;

        private bool _isInitialized;
        public ReadOnlyReactiveProperty<bool> Running => _running;

        protected override void Awake()
        {
            // 親スコープを指定してから構築する(GameLifetimeScopeが先に構築されるまで自動で待つ)
            if (parentReference.Type == null) parentReference = ParentReference.Create<GameLifetimeScope>();
            base.Awake();

            // 親を待っていた場合、VContainerが親の構築後にAwakeをもう一度呼ぶので、以下は1回だけ行う
            if (_isInitialized) return;
            _isInitialized = true;

            _running.AddTo(this);

            // 設定値を反映
            Health.SetMax(Setting.MaxHealth);
            Health.SetFull();
            Energy.SetMax(Setting.MaxEnergy);
            Energy.SetFull();
        }

        // 体力などの初期化は他のコンポーネントのStartから読まれるのでAwakeに残し、購読はStartで行う
        private void Start()
        {
            // 体力が0でなく、かつゲーム進行中のみアクション可能
            Health.IsEmpty.CombineLatest(_gameJudge.State,
                    (healthEmpty, gameState) => !healthEmpty && gameState == EGameState.Playing)
                .Subscribe(x => _running.Value = x)
                .AddTo(this);

            // 体力が0になったらUnitManagerから削除する
            Health.IsEmpty.Subscribe(x =>
            {
                if (x) _unitManager.RemoveUnit(this);
                else _unitManager.RegisterUnit(this);
            }).AddTo(this);
        }

        protected override void Configure(IContainerBuilder builder)
        {
            // ユニット共通の依存(UnitLifetimeScope自身はLifetimeScopeが自動で登録するので書かない)
            builder.RegisterInstance(gameObject); // GameObjectはコンポーネントではないのでRegisterInstance
            builder.RegisterInstance(Setting);
            builder.RegisterComponent(_rigidbody);
            builder.RegisterComponent(_audioSource);
            builder.RegisterComponent(_groundDetection);
            builder.RegisterComponent(Health);
            builder.RegisterComponent(Energy);

            // 操作(Player入力 / AIなど)。有効になっているものを1つだけ使う
            var control = GetComponentsInChildren<AbstractUnitControllable>(true).First(c => c.enabled);
            builder.RegisterComponent<IUnitControllable>(control);

            // 各アクション。UnderTransformで、このユニットの配下だけから探す
            builder.RegisterComponentInHierarchy<UnitMove>().UnderTransform(transform)
                .As<IMoveActionHandler, IMoveActionObservable>().AsSelf();
            builder.RegisterComponentInHierarchy<UnitFly>().UnderTransform(transform)
                .As<IFlyActionHandler, IFlyActionObservable>();
            builder.RegisterComponentInHierarchy<UnitBoost>().UnderTransform(transform)
                .As<IBoostActionHandler, IBoostActionObservable>();
            builder.RegisterComponentInHierarchy<UnitFire>().UnderTransform(transform)
                .As<IFireActionHandler, IFireActionObservable>();
            builder.RegisterComponentInHierarchy<UnitLockOn>().UnderTransform(transform)
                .As<ILockOnActionHandler, ILockOnActionObservable>();
            builder.RegisterComponentInHierarchy<UnitTracking>().UnderTransform(transform)
                .As<IUnitTrackingHandler, IUnitTrackingObservable>();
            builder.RegisterComponentInHierarchy<UnitStatus>().UnderTransform(transform);

            // Lookを持つのはPlayerだけ
            var look = GetComponentInChildren<PlayerFreeLook>(true);
            if (look != null)
            {
                builder.RegisterComponent(look).As<ILookActionHandler, ILookActionObservable>();
            }

            // 登録していないコンポーネント(UnitActionControllerなど)にも[Inject]を行う。
            // 配下以外(PlayerのHUDなど)はInspectorのAuto Inject Game Objectsに追加する
            builder.RegisterBuildCallback(container => container.InjectGameObject(gameObject));
        }
    }
}