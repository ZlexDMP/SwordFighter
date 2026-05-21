using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

/// <summary>
/// 敵キャラクターを一定時間、指定方向に移動させるBehaviorノード
/// EnemyAI.MoveRelativeを介して動作する
/// </summary>
[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Fighting Movement",
    story: "[Agent] moves in [Direction] at [Speed] for [Duration] seconds",
    category: "Action/Enemy",
    id: "88fc286ae7c41b1cc909f1c9a95839c9")]
public partial class FightingMovementAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Vector3> Direction;
    [SerializeReference] public BlackboardVariable<float> Speed;
    [SerializeReference] public BlackboardVariable<float> Duration;

    private float _timer;
    private EnemyAI _enemyAI;

    protected override Status OnStart()
    {
        if (Agent.Value == null) return Status.Failure;

        // コンポーネントを最初に一度だけ取得してキャッシュする（最適化）
        _enemyAI = Agent.Value.GetComponent<EnemyAI>();
        if (_enemyAI == null) return Status.Failure;

        _timer = 0f;
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        // キャッシュ済みのコンポーネントを使用して移動を実行
        Vector3 normalizedDir = Direction.Value.normalized;
        _enemyAI.MoveRelative(normalizedDir, Speed.Value);

        // タイマー更新
        _timer += Time.deltaTime;

        // 指定時間に達したら成功を返す
        if (_timer >= Duration.Value)
        {
            return Status.Success;
        }

        return Status.Running;
    }
}