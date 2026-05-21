using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

/// <summary>
/// 0.0から1.0の間のランダムな浮動小数点を生成し、ブラックボード変数に格納するノード
/// Behavior Graph内での確率分岐に使用される
/// </summary>
[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Generate Random Float",
    story: "Set [Rand] to a random value (0.0 to 1.0)",
    category: "Action/Enemy",
    id: "16a0c7ec8423cfea98d07964bc91385c")]
public partial class RandomSelecter01Action : Action
{
    [SerializeReference] public BlackboardVariable<float> Rand;

    protected override Status OnStart()
    {
        // 0.0 (inclusive) から 1.0 (inclusive) の範囲で値を生成
        Rand.Value = UnityEngine.Random.value;

        // 値のセットが完了したら即座にSuccessを返し、次のノードへ遷移させる
        return Status.Success;
    }
}