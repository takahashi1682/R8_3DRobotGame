# Unitのアクション制御 クラス図

`UnitActionController`を中心に、入力 → アクション実行 → 状態の流れが分かる範囲のクラスをまとめた図。
全体の設計は [ARCHITECTURE.md](ARCHITECTURE.md)、起動の流れは [FLOW_DIAGRAMS.md](FLOW_DIAGRAMS.md) を参照。

```mermaid
classDiagram
    direction LR

    %% ===== 入力側 =====
    class IUnitControllable {
        <<interface>>
        +Move : Observable~Vector2~
        +Look : Observable~Vector2~
        +Fire : Observable~bool~
        +Fly : Observable~bool~
        +Boost : Observable~bool~
        +LockOn : Observable~bool~
        +LookDeviceName : string
    }
    class AbstractUnitControllable {
        <<abstract>>
        #Awake()
    }
    IUnitControllable <|.. AbstractUnitControllable
    AbstractUnitControllable <|-- PlayerInputReader
    AbstractUnitControllable <|-- T16000InputReader
    AbstractUnitControllable <|-- AIControl

    %% ===== 配線役 =====
    class UnitActionController {
        #_control : IUnitControllable
        #_moveHandler : IMoveActionHandler
        #_fireHandler : IFireActionHandler
        #_unitScopeRoot : UnitScopeRoot
        #_playerStatus : UnitStatus
        #Start()
        -BindValueAction~T~(source, handler, canAct)
        #CancelAllActions()
    }
    class PlayerActionController {
        -_lookHandler : ILookActionHandler
        #Start()
        #CancelAllActions()
    }
    UnitActionController <|-- PlayerActionController

    %% ===== アクション共通 =====
    class IUnitActionHandler~T~ {
        <<interface>>
        +OnValueChanged(T value, CancellationToken ct) UniTask
        +CancelAction()
    }
    class IUnitActionObservable {
        <<interface>>
        +IsAction : ReadOnlyReactiveProperty~bool~
    }
    class AbstractUnitAction {
        <<abstract>>
        #_isAction : SerializableReactiveProperty~bool~
        +IsAction : ReadOnlyReactiveProperty~bool~
        #Awake()
    }
    IUnitActionObservable <|.. AbstractUnitAction

    class IMoveActionHandler { <<interface>> }
    class IMoveActionObservable { <<interface>> }
    class IFireActionHandler { <<interface>> }
    class IFireActionObservable { <<interface>> }
    class IBoostActionObservable {
        <<interface>>
        +BoostPower : float
        +BoostEnergy : int
    }
    IUnitActionHandler~T~ <|-- IMoveActionHandler : T = Vector2
    IUnitActionHandler~T~ <|-- IFireActionHandler : T = bool
    IUnitActionObservable <|-- IMoveActionObservable
    IUnitActionObservable <|-- IFireActionObservable
    IUnitActionObservable <|-- IBoostActionObservable

    %% ===== 各アクション =====
    class UnitMove {
        +MovePower : float
        +MoveDirection : Vector3
        +OnValueChanged(Vector2 value, CancellationToken ct) UniTask
        +CancelAction()
    }
    class UnitFire {
        +BulletPrefab : BulletController
        +FireRate : float
        #Setting : UnitSetting
        +OnValueChanged(bool value, CancellationToken ct) UniTask
        +CancelAction()
        #Fire()
    }
    class PlayerFire {
        +BestFireDistance : float
        #Start()
    }
    AbstractUnitAction <|-- UnitMove
    AbstractUnitAction <|-- UnitFire
    UnitFire <|-- PlayerFire
    IMoveActionHandler <|.. UnitMove
    IMoveActionObservable <|.. UnitMove
    IFireActionHandler <|.. UnitFire
    IFireActionObservable <|.. UnitFire

    %% ===== 状態 =====
    class UnitStatus {
        +HasFlag(EUnitState flag) bool
        +CanMove : bool
        +CanFire : bool
        +CanFly : bool
        +CanBoost : bool
        +CanLockOn : bool
        +CanLook : bool
        #Start()
    }

    %% ===== 依存関係 =====
    UnitActionController --> IUnitControllable : 入力を購読
    UnitActionController --> IMoveActionHandler : OnValueChanged
    UnitActionController --> IFireActionHandler : OnValueChanged
    UnitActionController --> UnitStatus : CanXxxで可否を判定
    UnitStatus --> IMoveActionObservable : IsActionを監視
    UnitStatus --> IFireActionObservable : IsActionを監視
    UnitStatus --> IBoostActionObservable : IsActionを監視
    UnitMove --> IBoostActionObservable : ブースト中の速度

    note for UnitActionController "Fly / Boost / LockOn も\nMove・Fireと同じ構造で配線される"
```

## 読み方

- **入力**: `PlayerInputReader`/`T16000InputReader`/`AIControl`のどれも`IUnitControllable`として登録されるので、
  `UnitActionController`は入力元を区別しない。
- **配線**: `UnitActionController`は入力を購読し、`UnitScopeRoot.Running`と`UnitStatus.CanXxx`が真の間だけ、
  各アクションの`OnValueChanged`に値を渡す(`BindValueAction`)。
- **アクション**: `UnitMove`/`UnitFire`は`AbstractUnitAction`を継承し、`OnRegister`で
  `Handler`(入力を受ける側)と`Observable`(状態を公開する側)の2つのインターフェースとして自分を登録する。
- **状態**: `UnitStatus`は各アクションの`IsAction`を監視してフラグを立て、毎フレーム`CanXxx`を計算し直す。
  `UnitStatus`がアクションの状態を読み、`UnitActionController`が`UnitStatus`を読む、という一方向の流れになっている。

図に入れなかった`UnitFly`/`UnitBoost`/`UnitLockOn`/`PlayerFreeLook`(Look)も、
それぞれ`IXxxActionHandler`/`IXxxActionObservable`のペアで同じ構造になっている。
