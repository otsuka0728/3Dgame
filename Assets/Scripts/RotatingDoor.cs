// 動く障害物「回転扉」：十字の扉。押すとくるっと回って通れる
// ・Rigidbody で、上下の回転（Y軸）だけできるようにしてある（その場から動かない）
// ・プレイヤーが押した力で回る。だれも押さなければ、すぐ止まる
// ・CPU 用：NavMesh には焼かない（通れる道として扱い、CPU も押して通る）

using Unity.AI.Navigation;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RotatingDoor : MonoBehaviour
{
    [Tooltip("扉の重さ（重いほど押しにくい）")]
    public float mass = 1.5f;
    [Tooltip("回りにくさ（大きいほどすぐ止まる）")]
    public float angularDamping = 4f;
    [Tooltip("いちばん速く回る速さ（1秒あたりのラジアン）")]
    public float maxSpin = 5f;

    void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.mass = mass;
        rb.angularDamping = angularDamping;
        rb.linearDamping = 10f;
        rb.maxAngularVelocity = maxSpin;
        rb.constraints = RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        rb.automaticCenterOfMass = false;
        rb.centerOfMass = Vector3.zero;
        rb.automaticInertiaTensor = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        NavMeshModifier mod = GetComponent<NavMeshModifier>();
        if (mod == null) mod = gameObject.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
    }
}
