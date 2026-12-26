using UnityEngine;

public class ExitBorder : MonoBehaviour
{
    public BallScript Ball;
    public TargetHit Target;

    void OnTriggerEnter2D(Collider2D collision)
    {
        // Kulmassa pallo voi osua kahteen reunaan yhtä aikaa.
        // Laukaus käsitellään silti vain kerran.
        if (!Ball.IsFlying)
        {
            return;
        }

        bool missed = !Target.HitTarget;

        Ball.ResetBall(); // Palauttaa pallon alkuperäiseen paikkaan
        Target.DeleteHealthIfNotHitTarget();
        Ball.PrepareNextBall(Target.IsWallUp);

        if (missed)
        {
            if (Ball.logic.HealthScore <= 0)
            {
                Ball.Effects.GameOver();
            }
            else
            {
                Ball.Effects.Miss();
            }
        }
    }
}
