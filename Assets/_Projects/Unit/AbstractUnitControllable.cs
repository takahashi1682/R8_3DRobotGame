using MyUtils;
using R3;
using UnityEngine;

namespace _Projects.Unit
{
    /// <summary>
    ///     IUnitControllableの宣言・公開を共通化する基底クラス。
    ///     PlayerInputReader(実入力)・T16000InputReader・AIControl(AI生成)で同じ宣言が重複していたため抽出した。
    ///     LookDeviceNameは実装ごとに意味が異なる(実デバイス名 or 固定値)ため、派生クラス側で実装する。
    /// </summary>
    public abstract class AbstractUnitControllable : MonoBehaviour, IUnitControllable
    {
        [SerializeField] [ReadOnly] protected SerializableReactiveProperty<Vector2> _move = new();
        [SerializeField] [ReadOnly] protected SerializableReactiveProperty<Vector2> _look = new();
        [SerializeField] [ReadOnly] protected SerializableReactiveProperty<bool> _fire = new();
        [SerializeField] [ReadOnly] protected SerializableReactiveProperty<bool> _fly = new();
        [SerializeField] [ReadOnly] protected SerializableReactiveProperty<bool> _boost = new();
        [SerializeField] [ReadOnly] protected SerializableReactiveProperty<bool> _lockOn = new();

        protected virtual void Awake()
        {
            _move.AddTo(this);
            _look.AddTo(this);
            _fire.AddTo(this);
            _fly.AddTo(this);
            _boost.AddTo(this);
            _lockOn.AddTo(this);
        }

        public Observable<Vector2> Move => _move;
        public Observable<Vector2> Look => _look;
        public abstract string LookDeviceName { get; }
        public Observable<bool> Fire => _fire;
        public Observable<bool> Fly => _fly;
        public Observable<bool> Boost => _boost;
        public Observable<bool> LockOn => _lockOn;
    }
}