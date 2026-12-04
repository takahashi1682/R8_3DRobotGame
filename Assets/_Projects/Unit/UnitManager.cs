using System;
using System.Collections.Generic;
using _Projects.Unit.Battle;
using R3;
using UnityEngine;

namespace _Projects.Unit
{
    public interface IUnitManager
    {
        List<UnitLifetimeScope> UnitList { get; }
        Observable<UnitLifetimeScope> OnRegisteredUnit { get; }
        Observable<UnitLifetimeScope> OnRemovedUnit { get; }
        void RegisterUnit(UnitLifetimeScope unit);
        void RemoveUnit(UnitLifetimeScope unit);
        List<UnitLifetimeScope> GetTargetUnits(ArmyType current);
        UnitLifetimeScope FindClosestTargetUnit(ArmyType current, Vector3 currentPos, float maxDistance);
    }

    public class UnitManager : IDisposable, IUnitManager
    {
        private readonly Subject<UnitLifetimeScope> _onRegisteredUnitSubject = new();

        private readonly Subject<UnitLifetimeScope> _onRemovedUnitSubject = new();

        public void Dispose()
        {
            _onRegisteredUnitSubject?.Dispose();
            _onRemovedUnitSubject?.Dispose();
        }

        public List<UnitLifetimeScope> UnitList { get; } = new();
        public Observable<UnitLifetimeScope> OnRegisteredUnit => _onRegisteredUnitSubject;
        public Observable<UnitLifetimeScope> OnRemovedUnit => _onRemovedUnitSubject;

        public void RegisterUnit(UnitLifetimeScope unit)
        {
            UnitList.Add(unit);
            _onRegisteredUnitSubject.OnNext(unit);
        }

        public void RemoveUnit(UnitLifetimeScope unit)
        {
            UnitList.Remove(unit);
            _onRemovedUnitSubject.OnNext(unit);
        }

        /// <summary>
        ///     currentから見て敵対する陣営の、生きているUnit一覧を返す。
        /// </summary>
        public List<UnitLifetimeScope> GetTargetUnits(ArmyType current)
        {
            var units = new List<UnitLifetimeScope>();

            foreach (var unit in UnitList)
            {
                if (unit.Setting == null) continue;
                if (!unit.Setting.Army.IsTarget(current)) continue;
                if (unit.Health == null) continue;
                if (unit.Health.IsEmpty.CurrentValue) continue;

                units.Add(unit);
            }

            return units;
        }

        /// <summary>
        ///     currentから見て敵対する陣営のUnitのうち、maxDistance以内で最も近いものを返す。
        ///     該当がなければnull。
        /// </summary>
        public UnitLifetimeScope FindClosestTargetUnit(ArmyType current, Vector3 currentPos,
            float maxDistance)
        {
            var targetUnits = GetTargetUnits(current);

            UnitLifetimeScope closestEnemy = null;
            float closestDistance = maxDistance;

            foreach (var unit in targetUnits)
            {
                // targetUnitsはGetTargetUnitsで陣営・生存チェック済みなので、ここでは距離だけ見ればよい。
                float distance = Vector3.Distance(
                    currentPos,
                    unit.Setting.Pivot);
                if (distance <= closestDistance)
                {
                    closestDistance = distance;
                    closestEnemy = unit;
                }
            }

            return closestEnemy;
        }
    }
}