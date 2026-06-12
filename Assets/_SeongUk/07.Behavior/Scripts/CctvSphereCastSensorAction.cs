using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "CCTV Sphere Cast Sensor", story: "[Self] CCTV Sensor [Target]", category: "Action/AI", id: "c1653af330c9c5131c0354685acf8fc2")]
public partial class CctvSphereCastSensorAction : Action
{
    // Player tag 자동 탐색에 사용할 상수입니다.
    private const string PlayerTag = "Player";

    [Header("Required")]
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    [Header("Sensor Output")]
    [SerializeReference] public BlackboardVariable<bool> CanSeeTarget;
    [SerializeReference] public BlackboardVariable<float> DetectRadius;
    [SerializeReference] public BlackboardVariable<Vector3> LastKnownPosition;
    [SerializeReference] public BlackboardVariable<bool> HasLastKnownPosition;

    protected override Status OnUpdate()
    {
        TryBindTargetByTag();

        if (Self?.Value == null || Target?.Value == null)
        {
            return Status.Success;
        }

        CCTVBehaviorBridge bridge = Self.Value.GetComponent<CCTVBehaviorBridge>();
        CCTVConfig config = bridge != null ? bridge.Config : null;


        return Status.Success;
    }


    private void TryBindTargetByTag()
    {
        if (Target == null || Target.Value != null)
        {
            return;
        }

        try
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(PlayerTag);

            if (playerObject != null)
            {
                Target.Value = playerObject;
            }
        }
        catch (UnityException)
        {
            // Player 태그가 없는 프로젝트 상태에서도 BehaviorGraph 실행이 끊기지 않게 방어합니다.
        }
    }
}

