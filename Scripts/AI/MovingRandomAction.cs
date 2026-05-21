using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

/// <summary>
/// AIの移動方向をランダム（左または右）に決定し、ブラックボード変数を更新するノード
/// </summary>
[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Moving Random",
    story: "Set [MoveRand] to a random direction (Left/Right)",
    category: "Action/Enemy",
    id: "be84f6840499f851a418c5a2df39b496")]
public partial class MovingRandomAction : Action
{
    [SerializeReference] public BlackboardVariable<Vector3> MoveRand;

    protected override Status OnStart()
    {
        // 0.0 ~ 1.0 のランダムな値を取得
        float rand = UnityEngine.Random.value;

        // 50%の確率で右、残りの50%で左を設定
        if (rand < 0.5f)
        {
            MoveRand.Value = Vector3.right;
        }
        else
        {
            MoveRand.Value = Vector3.left;
        }

        // 決定後すぐに終了するためSuccessを返す
        return Status.Success;
    }
}