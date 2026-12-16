using UnityEngine;

// Apply offsets to the fresh Humanoid pose after Animator evaluation.
// Only the skeleton moves. The enemy root, collider and attack clock stay with the AI.
internal sealed class EnemyBotMotion
{
    const float CycleDistance = .60f;
    readonly EnemyStateMachine enemy;
    readonly Transform hips, spine, chest, neck, head, leftArm, rightArm;
    readonly Leg left, right;
    Vector3 lastPosition, travel;
    float previousHP, phase, weight, hitAge, strength, twist;

    public EnemyBotMotion(Animator animator, EnemyStateMachine owner)
    {
        enemy = owner;
        Transform Bone(HumanBodyBones id) => animator.GetBoneTransform(id);
        hips = Bone(HumanBodyBones.Hips);
        spine = Bone(HumanBodyBones.Spine);
        chest = Bone(HumanBodyBones.Chest);
        neck = Bone(HumanBodyBones.Neck);
        head = Bone(HumanBodyBones.Head);
        leftArm = Bone(HumanBodyBones.LeftUpperArm);
        rightArm = Bone(HumanBodyBones.RightUpperArm);
        left = new Leg(Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.LeftLowerLeg), Bone(HumanBodyBones.LeftFoot));
        right = new Leg(Bone(HumanBodyBones.RightUpperLeg), Bone(HumanBodyBones.RightLowerLeg), Bone(HumanBodyBones.RightFoot));
    }

    public void Reset()
    {
        lastPosition = enemy.transform.position;
        previousHP = enemy.CurrentHP;
        travel = Vector3.zero;
        phase = weight = strength = 0f;
        twist = 1f;
    }

    public void Animate()
    {
        Transform root = enemy.transform;
        Vector3 delta = Vector3.ProjectOnPlane(root.position - lastPosition, Vector3.up);
        lastPosition = root.position;
        float distance = delta.magnitude;
        bool moving = enemy.CurrentState == EnemyActionState.Move && distance > .00001f && distance < .5f;
        if (moving)
        {
            if (weight == 0f)
            {
                // Lead with the foot on the side of travel.
                phase = Vector3.Dot(left.Foot.position - right.Foot.position, delta) >= 0f ? .5f : 0f;
                travel = delta.normalized;
            }
            travel = Vector3.Lerp(travel, delta.normalized, 1f - Mathf.Exp(-22f * Time.deltaTime));
            phase = Mathf.Repeat(phase + distance / CycleDistance, 1f);
        }
        weight = Mathf.MoveTowards(weight, moving ? 1f : 0f, Time.deltaTime * 9f);
        if (weight > 0f)
        {
            Vector3 leftTarget = left.Foot.position + Step(phase);
            Vector3 rightTarget = right.Foot.position + Step(Mathf.Repeat(phase + .5f, 1f));
            float cycle = phase * 2f * Mathf.PI;
            float shift = Mathf.Sin(cycle);
            hips.position += weight * (-root.right * (.028f * shift)
                - Vector3.up * (.035f + .012f * Mathf.Cos(2f * cycle)));
            left.Place(leftTarget);
            right.Place(rightTarget);
            spine.Rotate(Vector3.up, 4f * weight * shift, Space.World);
        }

        float loss = previousHP - enemy.CurrentHP;
        previousHP = enemy.CurrentHP;
        if (loss > 0f)
        {
            hitAge = 0f;
            strength = Mathf.Lerp(.6f, 1.25f, Mathf.Clamp01(loss / 25f));
            twist = -twist;
        }
        if (strength <= 0f) return;
        hitAge += Time.deltaTime;
        // Quick impact, slower recovery. Head trails the chest slightly.
        float recoil = strength * Pulse(hitAge);
        float snap = strength * Pulse(hitAge - .025f);
        Vector3 axis = root.right;
        spine.Rotate(axis, -8f * recoil, Space.World);
        if (chest) chest.Rotate(axis, -7f * recoil, Space.World);
        spine.Rotate(Vector3.up, 6f * twist * recoil, Space.World);
        if (neck) neck.Rotate(axis, -4f * snap, Space.World);
        head.Rotate(axis, -6f * snap, Space.World);
        leftArm.Rotate(root.forward, -9f * recoil, Space.World);
        rightArm.Rotate(root.forward, 9f * recoil, Space.World);
        if (hitAge >= .425f) strength = 0f;
    }

    static float Pulse(float t) => Mathf.SmoothStep(0f, 1f, t / .075f)
        * Mathf.SmoothStep(1f, 0f, (t - .075f) / .325f);

    Vector3 Step(float p)
    {
        // Stance travels backwards at root speed. Swing lifts and returns the foot.
        float swing = Mathf.Max(0f, 2f * p - 1f);
        float along = .25f - p + Mathf.SmoothStep(0f, 1f, swing);
        float lift = Mathf.Sin(Mathf.PI * swing);
        return weight * (travel * (along * CycleDistance) + Vector3.up * (.071f * lift * lift));
    }

    sealed class Leg
    {
        readonly Transform thigh, shin;
        public readonly Transform Foot;
        public Leg(Transform upper, Transform lower, Transform ankle)
        {
            thigh = upper;
            shin = lower;
            Foot = ankle;
        }

        public void Place(Vector3 target)
        {
            Quaternion rotation = Foot.rotation;
            Vector3 upper = shin.position - thigh.position;
            Vector3 lower = Foot.position - shin.position;
            Vector3 direction = target - thigh.position;
            float a = upper.magnitude, b = lower.magnitude;
            float length = Mathf.Clamp(direction.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            direction.Normalize();
            // Keep the original knee bend plane, even when stepping sideways.
            Vector3 bend = Vector3.ProjectOnPlane(upper, upper + lower);
            bend = Vector3.ProjectOnPlane(bend, direction).normalized;
            float along = (a*a + length*length - b*b) / (2f * length);
            Vector3 knee = direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a*a - along*along));
            thigh.rotation = Quaternion.FromToRotation(upper, knee) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(Foot.position - shin.position, direction * length - knee) * shin.rotation;
            Foot.rotation = rotation;
        }
    }
}
