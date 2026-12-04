using _Projects.Talk;
using _Projects.Unit;
using MyUtils.TalkUtils;
using MyUtils.VContainerExtensions;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace _Projects.Game
{
    /// <summary>
    ///     ゲーム全体のスコープ。親はVContainerSettingsに設定したRootLifetimeScope。
    ///     ユニットごとのスコープ(UnitLifetimeScope)はこのスコープを親にする。
    /// </summary>
    public class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private TalkManager _talkManager;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_camera);
            builder.RegisterComponent(_talkManager);

            builder.RegisterEntryPoint<UnitManager>();
            builder.RegisterEntryPoint<UpdateScheduler>();

            // シーン上のゲーム全体のコンポーネント。登録と同時に[Inject]も行われる
            builder.RegisterComponentInHierarchy<GameJudge>();
            builder.RegisterComponentInHierarchy<GameViewer>();
            builder.RegisterComponentInHierarchy<CinemachineManualUpdater>();
            builder.RegisterComponentInHierarchy<GameTalk>();
        }
    }
}