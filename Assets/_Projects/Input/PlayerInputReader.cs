using System;
using _Projects.Unit;
using MyUtils;
using MyUtils.VContainerExtensions;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace _Projects.Input
{
    /// <summary>
    ///     入力の読み取りを行うクラス。
    ///     Input Systemの自動更新はタイミングが不定なので手動更新(ProcessEventsManually)に切り替え、
    ///     Inputフェーズの先頭でこちらから更新することで、毎フレーム一番最初に入力を確定させる。
    /// </summary>
    public class PlayerInputReader : AbstractUnitControllable,
        InputSystem_Actions.IPlayerActions
    {
        [SerializeField] [ReadOnly] private SerializableReactiveProperty<string> _lookDeviceName = new();

        private InputSystem_Actions _actions;
        private InputSettings.UpdateMode _previousUpdateMode;
        private IDisposable _inputUpdate;

        [Inject] private IUpdateObservable _updateObservable;
        public override string LookDeviceName => _lookDeviceName.Value;

        protected override void Awake()
        {
            base.Awake();
            _lookDeviceName.AddTo(this);
        }

        private void OnEnable()
        {
            _actions ??= new InputSystem_Actions();
            _actions.Player.AddCallbacks(this);
            _actions.Enable();

            // 現在のUpdateModeを記録する
            _previousUpdateMode = InputSystem.settings.updateMode;
            
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            _inputUpdate = _updateObservable.OnUpdate(EUpdatePhase.Input)
                .Subscribe(_ => InputSystem.Update());
        }

        private void OnDisable()
        {
            // 手動更新をやめ、更新モードを有効にする前の状態に戻す
            _inputUpdate?.Dispose();
            InputSystem.settings.updateMode = _previousUpdateMode;

            _actions.Disable();
            _actions.Player.RemoveCallbacks(this);
        }

        private void OnDestroy() => _actions?.Dispose();

        public void OnMove(InputAction.CallbackContext context) => _move.Value = context.ReadValue<Vector2>();

        public void OnLook(InputAction.CallbackContext context)
        {
            _look.Value = context.ReadValue<Vector2>();
            _lookDeviceName.Value = context.control?.device?.displayName ?? string.Empty;
        }

        public void OnFire(InputAction.CallbackContext context) => _fire.Value = context.ReadValueAsButton();
        public void OnFly(InputAction.CallbackContext context) => _fly.Value = context.ReadValueAsButton();
        public void OnBoost(InputAction.CallbackContext context) => _boost.Value = context.ReadValueAsButton();
        public void OnLockOn(InputAction.CallbackContext context) => _lockOn.Value = context.ReadValueAsButton();
    }
}