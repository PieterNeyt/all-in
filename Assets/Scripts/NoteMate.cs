using System;
using System.Collections.Generic;
using UnityEngine;

// Playing alone: the body of the computer has papers as well, and does them where you can see it. Now and then it shows you one.
public class NoteMate
{
    const float Starts = 3.5f, Beat = 0.42f, TugBeat = 1.3f, JumpBeat = 1.5f, EatBeat = 1.6f, Stands = 9f, DuckEvery = 4f, DuckLasts = 1.6f, ShowsAfter = 7f, Shows = 0.25f;
    const int MostJumps = 4;

    // Stays where it is.
    static readonly List<Vector3> Nowhere = new List<Vector3>();

    readonly NetStage stage;
    readonly DinnerTable table;
    NoteSlip slip;
    int body = -1, times;
    float age, untilNext;
    bool isShowing;
    Vector3 ahead;

    public NoteMate(NetStage stage, DinnerTable table) => (this.stage, this.table) = (stage, table);

    // True: it holds its paper out to you.
    public bool Step(NoteState state, float delta)
    {
        int other = 1 - Array.IndexOf(stage.Bodies, stage.Me);
        NoteSlip open = stage.Partner.enabled ? state.Piles[other].Open : null;
        if (open != slip || other != body) Begin(open, other);
        if (slip == null) return false;
        age += delta;
        if (isShowing && age > ShowsAfter) return true;
        if (age > Starts) Act(delta);
        return false;
    }

    // Its paper is over, or you became this one.
    void Begin(NoteSlip open, int other)
    {
        if (stage.Partner.Errand == Nowhere) stage.Partner.Errand = null;
        stage.Partner.Ducks = false;
        (slip, body, age, untilNext, times) = (open, other, 0f, 0f, 0);
        isShowing = open != null && open.Of.Place == NotePlace.Castle && UnityEngine.Random.value < Shows;
        ahead = Vector3.ProjectOnPlane(stage.Bodies[1 - other].Eye.position - stage.Bodies[other].Eye.position, Vector3.up).normalized;
    }

    void Act(float delta)
    {
        Player me = stage.Bodies[body];
        Vector3 eye = me.Eye.position, you = stage.Me.Eye.position;
        untilNext -= delta;
        switch (slip.Note.Does)
        {
            case NoteDeed.Tug:
                if (IsTime(TugBeat)) stage.Chain.Tug(me);
                break;
            case NoteDeed.Jump:
                stage.Partner.Glance(you);
                if (times < MostJumps && IsTime(JumpBeat)) me.Jump();
                break;
            case NoteDeed.Crouch:
                stage.Partner.Ducks = age % DuckEvery < DuckLasts;
                stage.Partner.Glance(you);
                break;
            case NoteDeed.Stand:
                // Beside you, at the wall, and not for ever.
                stage.Partner.Errand = age < Starts + Stands ? Nowhere : null;
                stage.Partner.Glance(eye + Quaternion.Euler(0f, 100f, 0f) * ahead * 3f);
                break;
            case NoteDeed.Stare:
                stage.Partner.Glance(you);
                break;
            case NoteDeed.LookUp:
                stage.Partner.Glance(eye + ahead + Vector3.up * 3f);
                break;
            case NoteDeed.Nod:
                IsTime(Beat);
                stage.Partner.Glance(eye + ahead * 3f + Vector3.up * (times % 2 == 0 ? 2f : -2f));
                break;
            case NoteDeed.Shake:
                IsTime(Beat);
                stage.Partner.Glance(eye + Quaternion.Euler(0f, times % 2 == 0 ? 45f : -45f, 0f) * ahead * 3f);
                break;
            case NoteDeed.Eat:
                if (IsTime(EatBeat)) table.DoAs(body, new DinnerAsk { Wish = DinnerWish.Eat });
                break;
            case NoteDeed.LookAtHost:
                stage.Partner.Glance(stage.Story.State.HostAt + Vector3.up * 1.4f);
                break;
        }
    }

    bool IsTime(float beat)
    {
        if (untilNext > 0f) return false;
        (untilNext, times) = (beat, times + 1);
        return true;
    }
}
