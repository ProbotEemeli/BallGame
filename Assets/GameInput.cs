using System.Collections.Generic;
using UnityEngine;

// Pelin ainoa toiminto: välilyönti, hiiren vasen nappi tai kosketus mihin tahansa kohtaan ruutua.
// Unity tulkitsee ensimmäisen kosketuksen hiiren vasemmaksi napiksi.
public static class GameInput
{
    private static bool pointerStarted = false;

    // Alueet, joiden painaminen ei ole pelitoiminto (ruudun napit)
    private static readonly List<RectTransform> ignoredAreas = new List<RectTransform>();

    public static void IgnoreArea(RectTransform area)
    {
        // Edellisen pelin tuhotut napit pois listalta
        ignoredAreas.RemoveAll(old => old == null);
        ignoredAreas.Add(area);
    }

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
        foreach (RectTransform area in ignoredAreas)
        {
            if (area != null && area.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(area, Input.mousePosition, null))
            {
                return true;
            }
        }

        return false;
    }
}
