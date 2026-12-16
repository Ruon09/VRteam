using UnityEngine;

// Presentation only. Damage and movement remain on the enemy prefab.
[RequireComponent(typeof(Animator))]
public sealed class EnemyBotVisual : MonoBehaviour
{
    [Tooltip("Match Attack Windup Duration on the enemy.")]
    [SerializeField, Min(0f)] float windupSeconds = 1f;

    static readonly string[] Punches = { "LeftJab", "RightStraight", "LeftUppercut", "RightUppercut" };
    // Time to maximum reach in the shared player clips.
    static readonly float[] ContactSeconds = { .32f, .4f, .56f, .56f };

    EnemyStateMachine enemy;
    MeshRenderer cue;
    SkinnedMeshRenderer[] meshes;
    Animator body;
    EnemyBotMotion motion;
    MaterialPropertyBlock colors;
    EnemyActionState previous;
    int nextPunch;
    float playAt;

    void Awake()
    {
        enemy = GetComponentInParent<EnemyStateMachine>();
        cue = enemy.GetComponent<MeshRenderer>();
        body = GetComponent<Animator>();
        meshes = GetComponentsInChildren<SkinnedMeshRenderer>();
        colors = new MaterialPropertyBlock();
        motion = new EnemyBotMotion(body, enemy);
    }

    void OnEnable()
    {
        motion.Reset();
        previous = (EnemyActionState)(-1);
        playAt = float.PositiveInfinity;
    }

    void LateUpdate()
    {
        motion.Animate();
        var state = enemy.CurrentState;
        if (state != previous)
        {
            previous = state;
            bool attacking = state == EnemyActionState.Attack;
            bool stunned = state == EnemyActionState.Stunned;
            if (attacking || stunned)
                cue.GetPropertyBlock(colors);
            foreach (var mesh in meshes)
                mesh.SetPropertyBlock(attacking || stunned ? colors : null);

            playAt = float.PositiveInfinity;
            if (attacking && enemy.CurrentAttackType == EnemyAttackType.Melee)
                playAt = Time.time + windupSeconds - ContactSeconds[nextPunch];
            if (stunned)
                body.CrossFadeInFixedTime("Base Layer.Idle", .08f);
        }

        if (Time.time < playAt) return;
        body.CrossFadeInFixedTime("Base Layer." + Punches[nextPunch], .05f, 0, 0f);
        nextPunch = (nextPunch + 1) % Punches.Length;
        playAt = float.PositiveInfinity;
    }
}
