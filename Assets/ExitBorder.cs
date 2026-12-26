using UnityEngine;

// Päättää laukauksen, kun pallo putoaa maahan tai lentää ohi kentän.
// Kattoa ei ole: korkealta pallo putoaa takaisin.
public class ExitBorder : MonoBehaviour
{
    public BallScript Ball;
    public TargetHit Target;

    private const float BottomY = -28.9f;    // Pallo on jo ruohikon takana
    private const float LeftX = -53f;
    private const float RightMargin = 45f;   // Matka maalista kentän oikeaan reunaan

    void Start()
    {
        // Scenen vanhat reunat olivat yhden ruudun kokoiselle kentälle
        foreach (Collider2D border in GetComponents<Collider2D>())
        {
            border.enabled = false;
        }
    }

    void FixedUpdate()
    {
        if (!Ball.IsFlying)
        {
            return;
        }

        Vector2 position = Ball.transform.position;
        if (position.y < BottomY || position.x < LeftX
            || position.x > Target.transform.position.x + RightMargin)
        {
            EndShot();
        }
    }

    private void EndShot()
    {
        bool missed = !Target.HitTarget;

        Ball.ResetBall(); // Palauttaa pallon alkuperäiseen paikkaan
        Target.DeleteHealthIfNotHitTarget();
        Ball.PrepareNextBall(Target.IsWallUp, !missed);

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
