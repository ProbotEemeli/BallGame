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

    private static bool tracking = false; // Seurataanko kosketusta, joka voi olla napautus tai veto
    private static bool dragging = false;
    private static Vector3 trackStart;
    private static Vector3 trackLast;

    // Napautettiinko ruutua juuri nyt (ilman vetoa)
    public static bool Tapped { get; private set; }

    // Paljonko sormea tai hiirtä vedettiin sivusuunnassa, ruudun korkeuksina
    public static float DragX { get; private set; }

    // Erottaa napautuksen vedosta. Kutsutaan joka ruudulla, kun pallo odottaa laukaisua.
    public static void TrackPointer()
    {
        Tapped = false;
        DragX = 0f;

        if (Input.GetMouseButtonDown(0) && !IsOverIgnoredArea())
        {
            tracking = true;
            dragging = false;
            trackStart = Input.mousePosition;
            trackLast = trackStart;
        }

        if (!tracking)
        {
            return;
        }

        Vector3 pointer = Input.mousePosition;
        dragging = dragging || Vector2.Distance(pointer, trackStart) > Screen.height * 0.03f;
        if (dragging)
        {
            DragX = (pointer.x - trackLast.x) / Screen.height;
        }
        trackLast = pointer;

        if (!Input.GetMouseButton(0))
        {
            Tapped = !dragging;
            tracking = false;
        }
    }

    // Unohtaa kesken olevan kosketuksen, esimerkiksi kun valikko on auki
    public static void CancelPointer()
    {
        tracking = false;
        Tapped = false;
        DragX = 0f;
    }

    // Aloitetaanko tähtäys: välilyönti tai napautus
    public static bool StartPressed()
    {
        return Tapped || Input.GetKeyDown(KeyCode.Space);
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
