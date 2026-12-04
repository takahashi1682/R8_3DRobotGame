using MyUtils.Parameter.Basic;
using UnityEngine;
using VContainer;

namespace _Projects.Unit.Battle
{
    /// <summary>
    ///     ダメージを受け取るクラス
    /// </summary>
    public class DamageHandler : MonoBehaviour,
        IDamageable
    {
        [Inject] public IObjectResolver Owner { get; private set; }

        public bool TakeDamage(IDamageSource source)
        {
            var sourceArmy = source.Owner.Resolve<UnitSetting>().Army;
            var targetArmy = Owner.Resolve<UnitSetting>().Army;
            if (!sourceArmy.CanHit(targetArmy))
            {
                return false;
            }

            var health = Owner.Resolve<Health>();

            if (health.IsEmpty.CurrentValue)
            {
                return false;
            }

            health.Sub(source.Damage);
            return true;
        }
    }
}