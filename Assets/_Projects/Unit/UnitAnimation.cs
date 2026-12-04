using R3;
using R3.Triggers;
using UnityEngine;
using VContainer;

namespace _Projects.Unit
{
    public class UnitAnimation : MonoBehaviour
    {
        private const string BoostLayerName = "Boost";
        private static readonly int _groundHash = Animator.StringToHash("Ground");
        private static readonly int _moveXHash = Animator.StringToHash("MoveX");
        private static readonly int _moveZHash = Animator.StringToHash("MoveZ");
        private static readonly int _jumpOnHash = Animator.StringToHash("JumpOn");
        private static readonly int _jumpOffHash = Animator.StringToHash("JumpOff");
        [Header("References")]
        [SerializeField] private Animator _animator;
        [SerializeField] private Light _boostLight;

        [Header("Settings")]
        [SerializeField] private float _dampTime = 0.2f;
        [Tooltip("Boostレイヤーの重みを0→1(または1→0)に切り替えるのにかける秒数")]
        [SerializeField] private float _boostBlendTime = 0.15f;

        [Header("Light Settings")]
        [SerializeField] private float _tweenSpeed = 100f;
        [SerializeField] private float _defaultLightIntensity = 10f;
        [SerializeField] private float _boostLightIntensity = 200f;

        [Inject] private UnitMove _unitMove;
        [Inject] private GroundDetection _groundDetection;
        [Inject] private IBoostActionObservable _boost;

        private int _boostLayerIndex;

        private void Start()
        {
            // ブーストはAnimatorの「Boost」レイヤーの重み(0〜1)で、移動アニメーションに重ねて切り替える
            _boostLayerIndex = _animator.GetLayerIndex(BoostLayerName);

            _groundDetection.IsHit.Subscribe(isGround => _animator.SetTrigger(isGround ? _jumpOffHash : _jumpOnHash))
                .AddTo(this);

            this.UpdateAsObservable()
                .Subscribe(_ =>
                {
                    float deltaTime = Time.deltaTime;
                    bool isBoost = _boost.IsAction.CurrentValue;

                    UpdateBoostWeight(isBoost, deltaTime);
                    UpdateBoostLight(isBoost, deltaTime);
                    UpdateAnimatorParameters(_unitMove.MoveDirection, deltaTime);
                })
                .AddTo(this);
        }

        private void UpdateBoostWeight(bool isBoost, float deltaTime)
        {
            if (_boostLayerIndex < 0) return; // Boostレイヤーが無いAnimatorでは何もしない

            // 一定の速さで目標の重みに近づける(_boostBlendTime秒で0→1)。フレームレートに左右されない
            float currentWeight = _animator.GetLayerWeight(_boostLayerIndex);
            float targetWeight = isBoost ? 1f : 0f;
            float maxDelta = deltaTime / Mathf.Max(_boostBlendTime, 0.0001f);
            _animator.SetLayerWeight(_boostLayerIndex, Mathf.MoveTowards(currentWeight, targetWeight, maxDelta));
        }

        private void UpdateBoostLight(bool isBoost, float deltaTime)
        {
            float targetIntensity = isBoost ? _boostLightIntensity : _defaultLightIntensity;
            _boostLight.intensity = Mathf.Lerp(_boostLight.intensity, targetIntensity, deltaTime * _tweenSpeed);
        }

        private void UpdateAnimatorParameters(Vector3 moveDirection, float deltaTime)
        {
            _animator.SetBool(_groundHash, _groundDetection.IsHit.CurrentValue);
            _animator.SetFloat(_moveXHash, moveDirection.x, _dampTime, deltaTime);
            _animator.SetFloat(_moveZHash, moveDirection.z, _dampTime, deltaTime);
        }
    }
}