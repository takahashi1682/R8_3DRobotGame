using MyUtils.Detector;
using UnityEngine;
using VContainer;

namespace _Projects.Unit.Battle
{
    /// <summary>
    ///     弾の移動・寿命(プーリング再利用)を管理する。
    ///     当たり判定とダメージ適用は、同一GameObjectのDamageApplierに委譲する。
    /// </summary>
    [RequireComponent(typeof(DamageApplier))]
    public class BulletController : AbstractSweepDetector
    {
        [Header("References")]
        [SerializeField] private DamageApplier _damageApplier;
        [SerializeField] private TrailRenderer _trailRenderer;

        [Header("Settings")]
        public float LifeTime = 2f;
        public float Speed = 1200f;
        public float FireBlur = 1f;

        private float _lifeTimer;

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            transform.position += transform.forward * (Speed * Time.fixedDeltaTime);

            _lifeTimer += Time.fixedDeltaTime;
            if (_lifeTimer >= LifeTime)
            {
                gameObject.SetActive(false);
            }
        }

        public void Initialize(IObjectResolver resolver, Vector3 position, Quaternion rotation)
        {
            _damageApplier.Build(resolver);
            ResetBullet(position, rotation);
        }

        public void ResetBullet(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            transform.rotation = rotation;

            // 現在の向きを基準に、円形の範囲でランダムにずらす
            var blur = Random.insideUnitCircle * FireBlur;
            transform.rotation *= Quaternion.Euler(blur.x, blur.y, 0);

            _lifeTimer = 0;

            _trailRenderer.Clear();
            gameObject.SetActive(true);
        }

        protected override void OnHit(Collider hitCollider) => _damageApplier.TryApplyDamage(hitCollider);
    }
}