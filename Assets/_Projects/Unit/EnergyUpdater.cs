using MyUtils.Parameter;
using R3;
using VContainer;

namespace _Projects.Unit
{
    public class EnergyUpdater : IntParameterUpdater
    {
        [Inject] private GroundDetection _groundDetection;

        private void Awake() => _groundDetection.IsHit
            .Subscribe(x => IsEnable = x)
            .AddTo(this);
    }
}