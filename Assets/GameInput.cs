using UnityEngine;

// Pelin ainoa toiminto: välilyönti, hiiren vasen nappi tai kosketus mihin tahansa kohtaan ruutua.
// Unity tulkitsee ensimmäisen kosketuksen hiiren vasemmaksi napiksi.
public static class GameInput
{
    private static bool pointerStarted = false;

    // Alue, jonka painaminen ei ole pelitoiminto (taukonappi)
    public static RectTransform IgnoredArea { get; set; }

    // Painettiinko toiminto juuri nyt
    public static bool ActionDown()
    {
        pointerStarted = Input.GetMouseButtonDown(0) && !IsOverIgnoredArea();
        return pointerStarted || Input.GetKeyDown(KeyCode.Space);
    }

    // Onko viimeksi aloitettu painallus yhä pohjassa
    public static bool ActionHeld()
    {
        return Input.GetKey(KeyCode.Space) || (pointerStarted && Input.GetMouseButton(0));
    }

    private static bool IsOverIgnoredArea()
    {
        return IgnoredArea != null
            && IgnoredArea.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint(IgnoredArea, Input.mousePosition, null);
    }
}
