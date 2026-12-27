using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The GPS's highway sign: driving to a waypoint, when the route ahead leaves the highway on an
    /// exit (or a ramp to another highway), a green sign like the ones over the lanes drops in under
    /// the guide pill: "EXIT 7 · SANDLINE DUNES · 800 m", with an arrow slanting off to the right.
    public partial class Life
    {
        RectTransform exitSign;
        Text exitText;
        float exitClock;
        string exitShown;
        readonly List<Town.WayHit> exitHits = new List<Town.WayHit>();

        /// Where each numbered exit goes, for the sign.
        static readonly Dictionary<string, string> ExitGoes = new Dictionary<string, string>
        {
            { "Exit 7", "SANDLINE DUNES" }, { "Exit 15", "LOOP 1  ·  MAPLE CITY EAST" }, { "Exit 18", "SILVER BAY" },
            { "Exit 72", "CARGO RD  ·  AIRPORT NORTH" }, { "Exit 75", "PALM FREEWAY  ·  PALM SHORES" }, { "Exit 80", "SEASIDE DR  ·  COAST HWY" },
            { "Exit 84", "EASTGATE BLVD  ·  SILVER BAY NORTH" }, { "Exit 74", "US 287  ·  PINE LAKE  ·  WILLOW CREEK" },
        };

        /// The first exit or ramp on the route ahead within 2.5 km: what the sign says, and how far it is.
        string RouteExit(out float far)
        {
            far = 0;
            if (routeRaw.Count < 2) return null;
            var me = Flat(MePos);
            float run = (routeRaw[0] - me).magnitude;
            string on = null;
            foreach (var h in Town.WaysAt(me.x, me.z, 0.5f, exitHits)) if (Mathf.Abs(h.H - MePos.y) < 2) on = h.W.Name;
            for (int i = 0; i + 1 < routeRaw.Count && run < 2500; i++)
            {
                var a = routeRaw[i]; var b = routeRaw[i + 1];
                float len = (b - a).magnitude;
                var m = (a + b) / 2;
                foreach (var h in Town.WaysAt(m.x, m.z, 0, exitHits))
                {
                    if (Mathf.Abs(h.Lat) > 0.8f || h.W.Name == on) continue;
                    string n = h.W.Name, text = null;
                    if (n == "I-410 to I-10 West") text = "EXIT 76  ·  I-10 WEST  ·  PINECREST";
                    else if (n.StartsWith("Exit ")) text = n.ToUpper() + (ExitGoes.TryGetValue(n, out var g) ? "  ·  " + g : "");
                    else if (n.Contains(" to ")) text = n.Substring(n.IndexOf(" to ") + 4).ToUpper();
                    if (text == null) continue;
                    far = run + len / 2;
                    return text;
                }
                run += len;
            }
            return null;
        }

        /// Everything at the top center while you drive, one under the other: the rear camera or your stars, where you are,
        /// then the highway sign. Whichever is up pushes the rest down, so none of them ever covers another.
        void StackTop()
        {
            if (!InCar) { Hud.UnderTop(objChip != null && objChip.gameObject.activeSelf ? 252 : 0); return; }
            float y = 18; bool rear = rearCard != null && rearCard.gameObject.activeInHierarchy;
            void Next(RectTransform r) { if (r == null || !r.gameObject.activeInHierarchy) return; var to = new Vector2(0, -y); if ((r.anchoredPosition - to).sqrMagnitude > 0.01f) r.anchoredPosition = to; y += r.rect.height + 10; }
            if (rear) Next(rearCard);
            Next(statusCard); Dash.PlaceAway(rear); Next(Dash.PlacePill); Next(exitSign); Hud.UnderTop(y);
        }

        void ExitSignTick()
        {
            StackTop();
            exitClock -= Time.unscaledDeltaTime;
            if (exitClock > 0) return;
            exitClock = 0.4f;
            float far = 0;
            string text = waypoint != null && InCar && !OffMap ? RouteExit(out far) : null;
            if (text == null) { if (exitSign != null && exitSign.gameObject.activeSelf) exitSign.gameObject.SetActive(false); exitShown = null; return; }
            ShowExitSign(text, far);
        }

        void ShowExitSign(string text, float far)
        {
            if (exitSign == null)
            {
                // A small highway sign: green board, white border, white letters and a slanted arrow.
                var border = Ui.Panel("Exit sign", Hud.Root, Color.white);
                exitSign = border.rectTransform;
                Ui.Place(exitSign, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(520, 74));
                border.raycastTarget = false;
                var board = Ui.Panel("Board", exitSign, Shapes.Hex("#1F6B45"));
                board.raycastTarget = false;
                Ui.Stretch(board.rectTransform, 4, 4, 4, 4);
                exitText = Ui.Label("Text", board.transform, "", 22, Color.white, true, TextAnchor.MiddleLeft);
                exitText.font = Ui.BoardFont;
                Ui.Stretch(exitText.rectTransform, 16, 64, 2, 2);
                exitText.horizontalOverflow = HorizontalWrapMode.Wrap;
                exitText.resizeTextForBestFit = true; exitText.resizeTextMinSize = 14; exitText.resizeTextMaxSize = 22;
                var arrow = new GameObject("Arrow", typeof(RectTransform)).AddComponent<Image>();
                arrow.transform.SetParent(board.transform, false);
                arrow.sprite = Icons.Get("play1"); arrow.raycastTarget = false;
                Ui.Place(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(36, 36));
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);   // up and off to the right
            }
            string d = far >= 1000 ? (far / 1000f).ToString("0.0") + " km" : (Mathf.Round(far / 50) * 50).ToString("0") + " m";
            exitText.text = text + "\n" + d;
            if (!exitSign.gameObject.activeSelf || exitShown != text) { exitSign.gameObject.SetActive(true); exitSign.localScale = Vector3.one * 0.85f; }
            exitShown = text;
            exitSign.localScale = Vector3.Lerp(exitSign.localScale, Vector3.one, 0.5f);
        }
    }
}
