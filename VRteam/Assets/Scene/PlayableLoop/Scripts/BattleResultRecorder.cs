using System;
using UnityEngine;

[Serializable]
public sealed class BattleResultData
{
    public bool victory;
    public float elapsedSeconds;
    public int damageCount, skillsUsed, skillsHit;
    public int timePoints, damagePoints, accuracyPoints;
    public int TotalPoints => timePoints + damagePoints + accuracyPoints;
    public float Accuracy => skillsUsed > 0 ? (float)skillsHit / skillsUsed : 0f;
    public string Rank => !victory ? "RETRY" : TotalPoints >= 90 ? "S" : TotalPoints >= 75 ? "A" : TotalPoints >= 60 ? "B" : "C";
    public static BattleResultData Create(bool won, float seconds, int damage, int used, int hit, float fastTime=120f, float slowTime=300f)
    {
        var data = new BattleResultData { victory=won, elapsedSeconds=Mathf.Max(0,seconds), damageCount=Mathf.Max(0,damage), skillsUsed=Mathf.Max(0,used) };
        data.skillsHit=Mathf.Clamp(hit,0,data.skillsUsed);
        data.timePoints=Mathf.RoundToInt(30f*(1f-Mathf.InverseLerp(fastTime,Mathf.Max(fastTime+1,slowTime),data.elapsedSeconds)));
        data.damagePoints=Mathf.Max(0,30-data.damageCount*10);
        data.accuracyPoints=Mathf.RoundToInt(40f*data.Accuracy);
        return data;
    }
}

// Only attached to PlayableLoop/Battle. Original scenes do not collect results.
public sealed class BattleResultRecorder : MonoBehaviour
{
    [SerializeField] private VRSwingSkill skill;
    [SerializeField] private PunchCombat combat;
    [SerializeField] private PlayerHealth player;
    [SerializeField] private BattleFlow flow;
    [Header("Provisional time score thresholds (seconds)")]
    [SerializeField, Min(1)] private float fullTimeScoreSeconds=120f;
    [SerializeField, Min(2)] private float zeroTimeScoreSeconds=300f;
    private float startedAt, finishedAt;
    private int damageCount, skillsUsed, skillsHit;
    private bool finished, won, currentSkillHit, skillPending;
    private BattleResultData finalResult;
    public bool HasFinished => finished;
    public bool IsFinalized => finalResult != null;
    public BattleResultData Result => finalResult ?? CreateResult();
    private BattleResultData CreateResult() => BattleResultData.Create(won,(finished?finishedAt:Time.time)-startedAt,damageCount,skillsUsed,skillsHit,fullTimeScoreSeconds,zeroTimeScoreSeconds);
    private void Awake(){startedAt=Time.time;}
    private void OnEnable(){skill.SkillStarted+=OnSkill;combat.HitConfirmed+=OnHit;player.DamageReceived+=OnDamage;flow.Finished+=OnFinished;}
    private void OnDisable(){skill.SkillStarted-=OnSkill;combat.HitConfirmed-=OnHit;player.DamageReceived-=OnDamage;flow.Finished-=OnFinished;}
    private void OnSkill(){if(finished)return;skillsUsed++;skillPending=true;currentSkillHit=false;}
    private void OnHit(bool isSkill)
    {
        // The killing hit is confirmed after the target raises its defeat event.
        if(IsFinalized||!isSkill||!skillPending||currentSkillHit)return;
        currentSkillHit=true;skillsHit++;
    }
    private void OnDamage(){if(!finished)damageCount++;}
    private void LateUpdate()
    {
        // Finish the damage call first so the lethal skill's confirmation is included.
        // Result UI waits for this snapshot rather than reading mutable battle counters.
        if (finished && finalResult == null) finalResult = CreateResult();
    }
    private void OnFinished(bool victory){if(finished)return;won=victory;finished=true;finishedAt=Time.time;}
}
