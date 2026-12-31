using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Crisp, anti-aliased interface icons drawn from simple shapes, so they stay sharp
    /// on any screen and need no image files.
    public static class Icons
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        const int S = 128;

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var s)) return s;
            Func<float, float, float> sdf = name switch
            {
                "pause" => (x, y) => Mathf.Min(Box(x, y, -0.22f, 0, 0.1f, 0.42f, 0.06f), Box(x, y, 0.22f, 0, 0.1f, 0.42f, 0.06f)),
                "play1" => (x, y) => Tri(x, y, 0.02f, 0.4f),
                "play2" => (x, y) => Mathf.Min(Tri(x, y, -0.22f, 0.34f), Tri(x, y, 0.24f, 0.34f)),
                "play3" => (x, y) => Mathf.Min(Tri(x, y, -0.42f, 0.27f), Mathf.Min(Tri(x, y, 0.0f, 0.27f), Tri(x, y, 0.42f, 0.27f))),
                "phone" => (x, y) => Mathf.Max(Box(x, y, 0, 0, 0.32f, 0.56f, 0.12f), -Box(x, y, 0, 0.04f, 0.24f, 0.4f, 0.03f)),
                "skills" => (x, y) => Mathf.Min(Box(x, y, -0.36f, -0.3f, 0.12f, 0.24f, 0.04f), Mathf.Min(Box(x, y, 0, -0.12f, 0.12f, 0.42f, 0.04f), Box(x, y, 0.36f, 0.06f, 0.12f, 0.6f, 0.04f))),
                "walk" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.56f)) - 0.07f, Circle(x, y, 0.12f, 0.12f, 0.24f)),
                "find" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.4f)) - 0.07f, Mathf.Min(Circle(x, y, 0, 0, 0.12f), Mathf.Min(Box(x, y, 0, 0.6f, 0.06f, 0.18f, 0.02f), Mathf.Min(Box(x, y, 0, -0.6f, 0.06f, 0.18f, 0.02f), Mathf.Min(Box(x, y, 0.6f, 0, 0.18f, 0.06f, 0.02f), Box(x, y, -0.6f, 0, 0.18f, 0.06f, 0.02f)))))),
                "eye" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(Mathf.Max(Circle(x, y, 0, -0.42f, 0.8f), Circle(x, y, 0, 0.42f, 0.8f))) - 0.055f, Mathf.Abs(x) - 0.76f), Circle(x, y, 0, 0, 0.19f)),
                "lungs" => (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Rot(x + 0.33f, y + 0.12f, -12, (a, b) => Box(a, b, 0, 0, 0.24f, 0.42f, 0.2f)), x + 0.12f), Mathf.Max(Rot(x - 0.33f, y + 0.12f, 12, (a, b) => Box(a, b, 0, 0, 0.24f, 0.42f, 0.2f)), 0.12f - x)), Box(x, y, 0, 0.42f, 0.055f, 0.34f, 0.03f)),
                "person" => (x, y) => Mathf.Min(Circle(x, y, 0, 0.46f, 0.21f), Mathf.Min(Box(x, y, 0, -0.06f, 0.24f, 0.26f, 0.1f), Mathf.Min(Box(x, y, -0.12f, -0.46f, 0.09f, 0.26f, 0.06f), Box(x, y, 0.12f, -0.46f, 0.09f, 0.26f, 0.06f)))),
                "close" => (x, y) => Mathf.Min(Rot(x, y, 45, (a, b) => Box(a, b, 0, 0, 0.08f, 0.5f, 0.04f)), Rot(x, y, -45, (a, b) => Box(a, b, 0, 0, 0.08f, 0.5f, 0.04f))),
                "run" => (x, y) => Mathf.Min(Chevron(x + 0.2f, y), Chevron(x - 0.22f, y)),
                "home" => (x, y) => Mathf.Min(Box(x, y, 0, -0.22f, 0.42f, 0.36f, 0.04f), Rot(x, y - 0.2f, 45, (a, b) => Box(a, b, 0, 0, 0.42f, 0.42f, 0.04f))),
                "mail" => (x, y) => Mathf.Max(Box(x, y, 0, 0, 0.6f, 0.42f, 0.06f), -Mathf.Min(Rot(x, y - 0.12f, 30, (a, b) => Box(a, b, -0.3f, 0, 0.36f, 0.035f, 0.01f)), Rot(x, y - 0.12f, -30, (a, b) => Box(a, b, 0.3f, 0, 0.36f, 0.035f, 0.01f)))),
                "heart" => (x, y) => Heart(x, y),
                "check" => (x, y) => Mathf.Min(Rot(x + 0.28f, y + 0.1f, 45, (a, b) => Box(a, b, 0, 0, 0.08f, 0.24f, 0.03f)), Rot(x - 0.17f, y - 0.05f, -40, (a, b) => Box(a, b, 0, 0, 0.08f, 0.48f, 0.03f))),
                "shirt" => (x, y) => Mathf.Min(Box(x, y, 0, -0.1f, 0.34f, 0.5f, 0.06f), Mathf.Min(Rot(x + 0.32f, y - 0.25f, -35, (a, b) => Box(a, b, 0, 0, 0.12f, 0.22f, 0.04f)), Rot(x - 0.32f, y - 0.25f, 35, (a, b) => Box(a, b, 0, 0, 0.12f, 0.22f, 0.04f)))),
                "fuel" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, -0.12f, -0.04f, 0.28f, 0.5f, 0.07f), -Box(x, y, -0.12f, 0.2f, 0.16f, 0.12f, 0.03f)), Mathf.Min(Box(x, y, 0.32f, -0.02f, 0.05f, 0.32f, 0.03f), Rot(x - 0.24f, y - 0.36f, -40, (a, b) => Box(a, b, 0, 0, 0.05f, 0.14f, 0.03f)))),
                "horn" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.4f, 0, 0.1f, 0.16f, 0.03f), Mathf.Max(Tri(-x, y, 0.05f, 0.42f), x - 0.18f)), Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, 0.0f, 0, 0.42f)) - 0.05f, 0.3f - x), Mathf.Max(Mathf.Abs(Circle(x, y, 0.0f, 0, 0.66f)) - 0.05f, 0.46f - x))),
                "lights" => (x, y) => Mathf.Min(Mathf.Max(Circle(x, y, -0.22f, 0, 0.4f), -(x + 0.22f)), Mathf.Min(Box(x, y, 0.5f, 0.28f, 0.16f, 0.05f, 0.03f), Mathf.Min(Box(x, y, 0.5f, 0, 0.16f, 0.05f, 0.03f), Box(x, y, 0.5f, -0.28f, 0.16f, 0.05f, 0.03f)))),
                "door" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, -0.2f, 0, 0.32f, 0.55f, 0.05f), -Box(x, y, -0.2f, 0, 0.21f, 0.44f, 0.02f)), Mathf.Min(Box(x, y, 0.22f, 0, 0.3f, 0.065f, 0.03f), Chevron((x - 0.46f) * 1.2f, y * 1.2f) / 1.2f)),
                "car" => CarShape,
                "leaf" => (x, y) => Mathf.Min(Rot(x, y, 45, (a, b) => Mathf.Max(Circle(a, b, -0.26f, 0, 0.52f), Circle(a, b, 0.26f, 0, 0.52f))), Rot(x + 0.3f, y + 0.36f, 45, (a, b) => Box(a, b, 0, 0, 0.05f, 0.2f, 0.02f))),
                "pin" => (x, y) => Mathf.Max(Mathf.Min(Circle(x, y, 0, 0.2f, 0.4f), Rot(x, y + 0.08f, 45, (a, b) => Box(a, b, 0, 0, 0.3f, 0.3f, 0.04f))), -Circle(x, y, 0, 0.2f, 0.15f)),
                "plane" => (x, y) => { float u = (x + y) * 0.7071f, v = (y - x) * 0.7071f; return Mathf.Min(Box(u, v, 0, 0, 0.09f, 0.64f, 0.09f), Mathf.Min(Box(u, v, 0, 0.04f, 0.62f, 0.08f, 0.05f), Box(u, v, 0, -0.52f, 0.26f, 0.06f, 0.03f))); },
                "map" => (x, y) => Mathf.Max(Box(x, y, 0, 0, 0.62f, 0.5f, 0.06f), -Mathf.Min(Box(x, y, -0.2f, 0, 0.025f, 0.6f, 0), Box(x, y, 0.2f, 0, 0.025f, 0.6f, 0))),
                "stash" => (x, y) => Mathf.Min(Box(x, y, 0, -0.14f, 0.5f, 0.3f, 0.14f), Mathf.Abs(Circle(x, y, 0, 0.18f, 0.22f)) - 0.055f),
                "cup" => (x, y) => Mathf.Min(Box(x, y, 0, -0.06f, 0.26f, 0.42f, 0.1f), Box(x, y, 0, 0.4f, 0.34f, 0.06f, 0.03f)),
                "up" => (x, y) => Rot(x, y, 90, (a, b) => Mathf.Min(Chevron(a + 0.2f, b), Chevron(a - 0.22f, b))),
                // Somebody aiming, crouching, behind a wall, diving, climbing over; and a magazine going round.
                "aim" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.5f)) - 0.05f, Mathf.Min(Mathf.Min(Seg(x, y, 0, 0.78f, 0, 0.28f, 0.05f), Seg(x, y, 0, -0.78f, 0, -0.28f, 0.05f)), Mathf.Min(Seg(x, y, 0.78f, 0, 0.28f, 0, 0.05f), Seg(x, y, -0.78f, 0, -0.28f, 0, 0.05f)))),
                "crouch" => (x, y) => Mathf.Min(Circle(x, y, 0.22f, 0.52f, 0.19f), Mathf.Min(Mathf.Min(Seg(x, y, 0.06f, 0.18f, -0.26f, -0.18f, 0.13f), Seg(x, y, -0.26f, -0.18f, 0.22f, -0.22f, 0.09f)), Mathf.Min(Mathf.Min(Seg(x, y, 0.22f, -0.22f, 0.14f, -0.66f, 0.08f), Seg(x, y, -0.26f, -0.22f, -0.42f, -0.66f, 0.08f)), Seg(x, y, 0.1f, 0.12f, 0.52f, 0.02f, 0.07f)))),
                "cover" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.5f, 0.4f, 0.17f, 0.17f, 0.03f), Mathf.Min(Box(x, y, -0.5f, 0, 0.17f, 0.17f, 0.03f), Box(x, y, -0.5f, -0.4f, 0.17f, 0.17f, 0.03f))), Mathf.Min(Circle(x, y, 0.02f, 0.44f, 0.18f), Mathf.Min(Mathf.Min(Seg(x, y, -0.06f, 0.1f, -0.06f, -0.2f, 0.13f), Seg(x, y, -0.06f, -0.2f, 0.36f, -0.24f, 0.09f)), Mathf.Min(Seg(x, y, 0.36f, -0.24f, 0.36f, -0.62f, 0.08f), Seg(x, y, 0, 0.06f, 0.5f, 0.14f, 0.07f))))),
                // Hands, and what's lying around.
                "fist" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Min(Box(x, y, -0.33f, 0.2f, 0.13f, 0.25f, 0.11f), Mathf.Min(Box(x, y, -0.06f, 0.26f, 0.13f, 0.27f, 0.11f), Mathf.Min(Box(x, y, 0.21f, 0.24f, 0.13f, 0.26f, 0.11f), Box(x, y, 0.46f, 0.16f, 0.11f, 0.22f, 0.1f)))), -1), Mathf.Min(Box(x, y, 0.06f, -0.27f, 0.46f, 0.2f, 0.12f), Box(x, y, 0.08f, -0.62f, 0.27f, 0.14f, 0.05f))),
                "shove" => (x, y) => Mathf.Min(Palm(x + 0.34f, y), Palm(-(x - 0.34f), y)),
                "grab" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.36f, 0.34f, 0.085f, 0.3f, 0.08f), Mathf.Min(Box(x, y, -0.12f, 0.42f, 0.085f, 0.32f, 0.08f), Mathf.Min(Box(x, y, 0.12f, 0.4f, 0.085f, 0.32f, 0.08f), Box(x, y, 0.35f, 0.3f, 0.08f, 0.28f, 0.08f)))), Mathf.Min(Box(x, y, 0, -0.18f, 0.44f, 0.32f, 0.16f), Mathf.Min(Seg(x, y, -0.4f, -0.16f, -0.66f, 0.1f, 0.09f), Box(x, y, 0, -0.62f, 0.26f, 0.12f, 0.03f)))),
                "bat" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Seg(a, b, 0.1f, 0, 0.62f, 0, 0.13f), Mathf.Min(Seg(a, b, -0.62f, 0, 0.1f, 0, 0.055f), Circle(a, b, -0.68f, 0, 0.09f)))),
                "cue" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Seg(a, b, -0.78f, 0, -0.1f, 0, 0.06f), Seg(a, b, 0, 0, 0.8f, 0, 0.03f))),
                "pipe" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Box(a, b, -0.08f, 0, 0.62f, 0.07f, 0.02f), Mathf.Min(Box(a, b, 0.6f, 0, 0.14f, 0.13f, 0.03f), Box(a, b, 0.62f, 0, 0.08f, 0.24f, 0.02f)))),
                "plank" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Max(Box(a, b, 0, 0, 0.74f, 0.15f, 0.01f), -Mathf.Min(Circle(a, b, 0.6f, 0.05f, 0.045f), Mathf.Min(Circle(a, b, 0.6f, -0.06f, 0.045f), Circle(a, b, -0.6f, 0, 0.045f))))),
                "crowbar" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Seg(a, b, -0.66f, 0, 0.42f, 0, 0.06f), Mathf.Max(Mathf.Abs(Circle(a, b, 0.42f, -0.16f, 0.16f)) - 0.06f, 0.42f - a))),
                "wrench" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Box(a, b, -0.16f, 0, 0.5f, 0.075f, 0.05f), Mathf.Max(Circle(a, b, 0.44f, 0, 0.27f), -Box(a, b, 0.6f, 0, 0.24f, 0.1f, 0.02f)))),
                "chair" => (x, y) => Mathf.Min(Seg(x, y, -0.34f, 0.66f, -0.34f, -0.66f, 0.06f), Mathf.Min(Box(x, y, 0.02f, -0.04f, 0.4f, 0.08f, 0.03f), Mathf.Min(Seg(x, y, 0.36f, -0.06f, 0.36f, -0.66f, 0.06f), Seg(x, y, -0.34f, 0.44f, -0.34f, 0.44f, 0.1f)))),
                // Pockets, tills and other people's houses.
                "wallet" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, -0.08f, 0.66f, 0.42f, 0.1f), -Box(x, y, 0.52f, -0.08f, 0.24f, 0.15f, 0.08f)), Mathf.Min(Circle(x, y, 0.46f, -0.08f, 0.07f), Box(x, y, -0.08f, 0.44f, 0.5f, 0.05f, 0.04f))),
                "watch" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Min(Box(x, y, 0, 0.58f, 0.2f, 0.22f, 0.05f), Box(x, y, 0, -0.58f, 0.2f, 0.22f, 0.05f)), -Circle(x, y, 0, 0, 0.46f)), Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.36f)) - 0.06f, Mathf.Min(Seg(x, y, 0, 0, 0, 0.2f, 0.045f), Seg(x, y, 0, 0, 0.14f, 0, 0.045f)))),
                "necklace" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, 0, 0.2f, 0.5f)) - 0.055f, y - 0.5f), Mathf.Min(Circle(x, y, 0, -0.5f, 0.19f), Circle(x, y, 0, -0.3f, 0.08f))),
                "gem" => (x, y) => Mathf.Max(Mathf.Max(Mathf.Abs(x) * 0.8f + (y < 0.18f ? -(y - 0.18f) * 0.62f : (y - 0.18f) * 0.9f) - 0.52f, y - 0.5f), -Mathf.Min(Seg(x, y, -0.6f, 0.17f, 0.6f, 0.17f, 0.025f), Mathf.Min(Seg(x, y, -0.2f, 0.17f, 0, -0.55f, 0.022f), Seg(x, y, 0.2f, 0.17f, 0, -0.55f, 0.022f)))),
                "laptop" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, 0.14f, 0.54f, 0.38f, 0.06f), -Box(x, y, 0, 0.14f, 0.44f, 0.28f, 0.03f)), Box(x, y, 0, -0.38f, 0.74f, 0.07f, 0.05f)),
                "tv" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, 0.08f, 0.74f, 0.46f, 0.06f), -Box(x, y, 0, 0.08f, 0.64f, 0.36f, 0.03f)), Mathf.Min(Seg(x, y, -0.3f, -0.4f, -0.42f, -0.62f, 0.05f), Seg(x, y, 0.3f, -0.4f, 0.42f, -0.62f, 0.05f))),
                "console" => (x, y) => Mathf.Max(Mathf.Min(Box(x, y, 0, 0.06f, 0.62f, 0.3f, 0.26f), Mathf.Min(Circle(x, y, -0.5f, -0.22f, 0.24f), Circle(x, y, 0.5f, -0.22f, 0.24f))), -Mathf.Min(Mathf.Min(Box(x, y, -0.34f, 0.08f, 0.15f, 0.045f, 0.01f), Box(x, y, -0.34f, 0.08f, 0.045f, 0.15f, 0.01f)), Mathf.Min(Circle(x, y, 0.28f, 0.0f, 0.065f), Circle(x, y, 0.42f, 0.15f, 0.065f)))),
                "silver" => (x, y) => Mathf.Min(Mathf.Min(Seg(x, y, -0.34f, -0.68f, -0.34f, 0.1f, 0.06f), Mathf.Max(Box(x, y, -0.34f, 0.38f, 0.19f, 0.3f, 0.08f), -Mathf.Min(Box(x, y, -0.41f, 0.54f, 0.035f, 0.24f, 0.01f), Box(x, y, -0.27f, 0.54f, 0.035f, 0.24f, 0.01f)))), Mathf.Min(Seg(x, y, 0.34f, -0.68f, 0.34f, 0.1f, 0.06f), Circle(x * 1.25f, y, 0.425f, 0.42f, 0.25f))),
                "painting" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, 0, 0.72f, 0.56f, 0.04f), -Box(x, y, 0, 0, 0.58f, 0.42f, 0.02f)), Mathf.Min(Circle(x, y, 0.28f, 0.17f, 0.1f), Mathf.Max(Mathf.Min(Mathf.Abs(x + 0.2f) + y * 1.05f - 0.08f, Mathf.Abs(x - 0.22f) + y * 1.2f + 0.12f) * 0.7f, Box(x, y, 0, 0, 0.52f, 0.36f, 0.01f)))),
                "drill" => (x, y) => Mathf.Min(Box(x, y, -0.12f, 0.3f, 0.42f, 0.18f, 0.08f), Mathf.Min(Box(x, y, 0.4f, 0.3f, 0.12f, 0.11f, 0.02f), Mathf.Min(Seg(x, y, 0.5f, 0.3f, 0.82f, 0.3f, 0.035f), Mathf.Min(Box(x, y, -0.26f, -0.12f, 0.13f, 0.3f, 0.05f), Box(x, y, -0.2f, -0.5f, 0.28f, 0.13f, 0.04f))))),
                "moneybag" => (x, y) => Mathf.Max(Mathf.Min(Circle(x, y, 0, -0.18f, 0.5f), Mathf.Min(Box(x, y, 0, 0.36f, 0.18f, 0.1f, 0.04f), Mathf.Max(Box(x, y, 0, 0.6f, 0.32f, 0.12f, 0.08f), Mathf.Abs(x) - 0.3f))), -Mathf.Min(Seg(x, y, 0, 0.1f, 0, -0.46f, 0.04f), Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, 0, -0.06f, 0.12f)) - 0.035f, Mathf.Min(-x, -y - 0.06f) > 0.02f ? 1 : -1), Mathf.Max(Mathf.Abs(Circle(x, y, 0, -0.3f, 0.12f)) - 0.035f, Mathf.Min(x, y + 0.3f) > 0.02f ? 1 : -1)))),
                "lockpick" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Min(Circle(x, y, -0.16f, 0.2f, 0.36f), Box(x, y, -0.16f, -0.3f, 0.2f, 0.34f, 0.05f)), -Mathf.Min(Circle(x, y, -0.16f, 0.22f, 0.13f), Box(x, y, -0.16f, -0.08f, 0.055f, 0.24f, 0.02f))), Mathf.Min(Seg(x, y, 0.34f, -0.55f, 0.6f, 0.45f, 0.05f), Seg(x, y, 0.6f, 0.45f, 0.44f, 0.6f, 0.05f))),
                "skull" => (x, y) => Mathf.Max(Mathf.Min(Circle(x, y, 0, 0.16f, 0.52f), Box(x, y, 0, -0.42f, 0.27f, 0.22f, 0.07f)), -Mathf.Min(Mathf.Min(Circle(x, y, -0.21f, 0.08f, 0.14f), Circle(x, y, 0.21f, 0.08f, 0.14f)), Mathf.Min(Box(x, y, 0, -0.17f, 0.035f, 0.07f, 0.02f), Mathf.Min(Box(x, y, -0.09f, -0.54f, 0.018f, 0.12f, 0), Box(x, y, 0.09f, -0.54f, 0.018f, 0.12f, 0))))),
                "boot" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.16f, 0.16f, 0.2f, 0.46f, 0.05f), Box(x, y, 0.1f, -0.28f, 0.46f, 0.17f, 0.13f)), Box(x, y, 0.06f, -0.53f, 0.5f, 0.05f, 0.02f)),
                "bone" => (x, y) => Rot(x, y, 35, (a, b) => Mathf.Min(Box(a, b, 0, 0, 0.36f, 0.1f, 0.03f), Mathf.Min(Mathf.Min(Circle(a, b, -0.44f, 0.12f, 0.16f), Circle(a, b, -0.44f, -0.12f, 0.16f)), Mathf.Min(Circle(a, b, 0.44f, 0.12f, 0.16f), Circle(a, b, 0.44f, -0.12f, 0.16f))))),
                "cutters" => (x, y) => Mathf.Min(Mathf.Min(Seg(x, y, -0.34f, -0.58f, 0.12f, 0.16f, 0.085f), Seg(x, y, 0.34f, -0.58f, -0.12f, 0.16f, 0.085f)), Mathf.Min(Circle(x, y, 0, 0.06f, 0.15f), Mathf.Min(Seg(x, y, -0.12f, 0.2f, -0.05f, 0.58f, 0.075f), Seg(x, y, 0.12f, 0.2f, 0.05f, 0.58f, 0.075f)))),
                "drawer" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, 0.16f, 0.54f, 0.42f, 0.05f), -Mathf.Min(Box(x, y, 0, 0.32f, 0.42f, 0.12f, 0.03f), Box(x, y, 0, 0.0f, 0.42f, 0.09f, 0.02f))), Mathf.Min(Box(x, y, 0, 0.32f, 0.12f, 0.035f, 0.02f), Mathf.Max(Box(x, y, 0, -0.38f, 0.62f, 0.2f, 0.04f), -Box(x, y, 0, -0.38f, 0.14f, 0.045f, 0.03f)))),
                "dial" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, 0, 0.62f, 0.62f, 0.09f), -Circle(x, y, 0, 0, 0.42f)), Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.26f)) - 0.06f, Mathf.Min(Seg(x, y, 0, -0.3f, 0, 0.3f, 0.04f), Seg(x, y, -0.3f, 0, 0.3f, 0, 0.04f)))),
                "sun" => (x, y) => { float d = Mathf.Min(Circle(x, y, 0, 0, 0.26f), 9); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, c = Mathf.Cos(a), s2 = Mathf.Sin(a); d = Mathf.Min(d, Seg(x, y, c * 0.42f, s2 * 0.42f, c * 0.6f, s2 * 0.6f, 0.06f)); } return d; },
                "moon" => (x, y) => Mathf.Max(Circle(x, y, -0.04f, 0, 0.54f), -Circle(x, y, 0.24f, 0.16f, 0.44f)),
                "dog" => (x, y) => Mathf.Max(Mathf.Min(Mathf.Min(Circle(x, y, 0, 0.04f, 0.38f), Box(x, y, 0, -0.26f, 0.21f, 0.26f, 0.15f)), Mathf.Min(Rot(x + 0.4f, y - 0.12f, -14, (a, b) => Box(a, b, 0, 0, 0.12f, 0.32f, 0.11f)), Rot(x - 0.4f, y - 0.12f, 14, (a, b) => Box(a, b, 0, 0, 0.12f, 0.32f, 0.11f)))), -Mathf.Min(Mathf.Min(Circle(x, y, -0.15f, 0.12f, 0.055f), Circle(x, y, 0.15f, 0.12f, 0.055f)), Box(x, y, 0, -0.2f, 0.1f, 0.065f, 0.05f))),
                "bell" => (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Circle(x, y, 0, 0.14f, 0.36f), -(y - 0.1f)), Box(x, y, 0, -0.1f, 0.36f, 0.24f, 0.04f)), Mathf.Min(Box(x, y, 0, -0.36f, 0.5f, 0.06f, 0.05f), Mathf.Min(Circle(x, y, 0, -0.52f, 0.11f), Circle(x, y, 0, 0.54f, 0.08f)))),
                "duffel" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, -0.16f, 0.64f, 0.32f, 0.18f), -Mathf.Min(Box(x, y, -0.32f, -0.16f, 0.025f, 0.33f, 0.01f), Box(x, y, 0.32f, -0.16f, 0.025f, 0.33f, 0.01f))), Mathf.Max(Mathf.Abs(Circle(x, y, 0, 0.12f, 0.36f)) - 0.05f, 0.14f - y)),
                "pickpocket" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(Box(x, y, 0, -0.3f, 0.5f, 0.42f, 0.16f)) - 0.055f, y - 0.02f), Mathf.Min(Seg(x, y, -0.5f, 0.02f, 0.5f, 0.02f, 0.05f), Rot(x, y, 0, (a, b) => Mathf.Min(Box(a, b, 0.02f, 0.5f, 0.2f, 0.3f, 0.08f), Mathf.Min(Seg(a, b, -0.08f, 0.2f, -0.08f, -0.32f, 0.06f), Seg(a, b, 0.1f, 0.2f, 0.1f, -0.32f, 0.06f)))))),
                // Sneaking up on people.
                "crew" => (x, y) => Mathf.Min(Mathf.Min(Circle(x, y, 0, 0.3f, 0.23f), Mathf.Max(Circle(x, y, 0, -0.5f, 0.46f), -(y + 0.52f))), Mathf.Max(Mathf.Min(Mathf.Min(Circle(x, y, -0.5f, 0.16f, 0.17f), Mathf.Max(Circle(x, y, -0.52f, -0.5f, 0.36f), -(y + 0.52f))), Mathf.Min(Circle(x, y, 0.5f, 0.16f, 0.17f), Mathf.Max(Circle(x, y, 0.52f, -0.5f, 0.36f), -(y + 0.52f)))), -Mathf.Min(Circle(x, y, 0, 0.3f, 0.3f), Circle(x, y, 0, -0.5f, 0.54f)))),
                "grenade" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Max(Rot(x, y, 0, (a, b) => Box(a, b, -0.06f, -0.2f, 0.38f, 0.44f, 0.3f)), -Mathf.Min(Mathf.Min(Box(x, y, -0.06f, -0.06f, 0.5f, 0.03f, 0), Box(x, y, -0.06f, -0.34f, 0.5f, 0.03f, 0)), Mathf.Min(Box(x, y, -0.19f, -0.2f, 0.03f, 0.5f, 0), Box(x, y, 0.07f, -0.2f, 0.03f, 0.5f, 0)))), -1), Mathf.Min(Mathf.Min(Box(x, y, -0.06f, 0.38f, 0.17f, 0.1f, 0.03f), Mathf.Min(Seg(x, y, -0.06f, 0.52f, 0.28f, 0.52f, 0.06f), Seg(x, y, 0.28f, 0.52f, 0.44f, 0.06f, 0.06f))), Mathf.Abs(Circle(x, y, -0.38f, 0.5f, 0.15f)) - 0.045f)),
                "molotov" => (x, y) => Rot(x, y, -22, (a, b) => Mathf.Min(Mathf.Min(Box(a, b, 0, -0.44f, 0.24f, 0.32f, 0.1f), Box(a, b, 0, 0, 0.09f, 0.2f, 0.03f)), Mathf.Max(Mathf.Max(Mathf.Max(Circle(a, b, -0.2f, 0.5f, 0.42f), Circle(a, b, 0.2f, 0.5f, 0.42f)), -Mathf.Max(Circle(a, b, -0.12f, 0.36f, 0.2f), Circle(a, b, 0.12f, 0.36f, 0.2f))), -1))),
                "falloff" => (x, y) => Mathf.Min(Chevron(-x + 0.2f, y), Chevron(-x - 0.22f, y)),
                "knife" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Mathf.Max(Box(a, b, 0.24f, 0.02f, 0.56f, 0.135f, 0.01f), Circle(a, b, 0.05f, 0.5f, 0.78f)), Mathf.Min(Box(a, b, -0.56f, 0, 0.23f, 0.105f, 0.07f), Box(a, b, -0.29f, 0, 0.04f, 0.2f, 0.03f)))),
                "slash" => (x, y) => Mathf.Min(Mathf.Max(Circle(x, y, -0.12f, -0.12f, 0.8f), -Circle(x, y, -0.3f, -0.3f, 0.78f)), Mathf.Max(Circle(x, y, -0.3f, -0.3f, 0.6f), -Circle(x, y, -0.42f, -0.42f, 0.62f))),
                "choke" => (x, y) => Mathf.Min(Circle(x, y, 0.08f, 0.44f, 0.22f), Mathf.Min(Mathf.Min(Seg(x, y, -0.62f, 0.02f, 0.3f, 0.02f, 0.115f), Seg(x, y, 0.3f, 0.02f, 0.42f, 0.24f, 0.09f)), Mathf.Max(Box(x, y, 0.08f, -0.5f, 0.32f, 0.34f, 0.12f), -Box(x, y, 0, -0.02f, 0.9f, 0.19f, 0.02f)))),
                "bottle" => (x, y) => Rot(x, y, -28, (a, b) => Mathf.Min(Box(a, b, 0, -0.22f, 0.2f, 0.4f, 0.09f), Mathf.Min(Box(a, b, 0, 0.36f, 0.075f, 0.26f, 0.03f), Mathf.Min(Box(a, b, 0, 0.62f, 0.1f, 0.05f, 0.02f), Rot(a, b - 0.17f, 45, (u, v) => Box(u, v, 0, 0, 0.12f, 0.12f, 0.03f)))))),
                "whistle" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, -0.36f, -0.08f, 0.2f)) - 0.08f, Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, -0.3f, -0.08f, 0.5f)) - 0.05f, 0.62f * Mathf.Abs(y + 0.08f) - (x + 0.3f) * 0.6f), Mathf.Max(Mathf.Abs(Circle(x, y, -0.3f, -0.08f, 0.76f)) - 0.05f, 0.62f * Mathf.Abs(y + 0.08f) - (x + 0.3f) * 0.6f))),
                "drag" => (x, y) => Mathf.Min(Mathf.Min(Circle(x, y, 0.46f, 0.56f, 0.16f), Mathf.Min(Seg(x, y, 0.4f, 0.3f, 0.52f, -0.12f, 0.1f), Mathf.Min(Seg(x, y, 0.52f, -0.12f, 0.36f, -0.62f, 0.075f), Seg(x, y, 0.52f, -0.12f, 0.7f, -0.62f, 0.075f)))), Mathf.Min(Seg(x, y, 0.38f, 0.26f, 0.06f, -0.2f, 0.055f), Mathf.Min(Circle(x, y, 0.06f, -0.34f, 0.13f), Mathf.Min(Seg(x, y, -0.08f, -0.42f, -0.4f, -0.56f, 0.1f), Seg(x, y, -0.4f, -0.56f, -0.78f, -0.6f, 0.07f))))),
                "drop" => (x, y) => Mathf.Min(Mathf.Min(Seg(x, y, 0, 0.62f, 0, -0.16f, 0.08f), Mathf.Min(Seg(x, y, 0, -0.16f, -0.28f, 0.12f, 0.08f), Seg(x, y, 0, -0.16f, 0.28f, 0.12f, 0.08f))), Seg(x, y, -0.52f, -0.52f, 0.52f, -0.52f, 0.08f)),
                "dumpster" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, -0.16f, 0.6f, 0.36f, 0.05f), -Mathf.Min(Box(x, y, -0.3f, -0.16f, 0.035f, 0.24f, 0.01f), Mathf.Min(Box(x, y, 0, -0.16f, 0.035f, 0.24f, 0.01f), Box(x, y, 0.3f, -0.16f, 0.035f, 0.24f, 0.01f)))), Mathf.Min(Rot(x, y - 0.42f, 9, (a, b) => Box(a, b, 0, 0, 0.66f, 0.07f, 0.03f)), Mathf.Min(Circle(x, y, -0.4f, -0.62f, 0.1f), Circle(x, y, 0.4f, -0.62f, 0.1f)))),
                "trunk" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Min(Box(x, y, 0, -0.2f, 0.7f, 0.19f, 0.08f), Mathf.Min(Box(x, y, 0.1f, 0.12f, 0.24f, 0.17f, 0.06f), Seg(x, y, 0.3f, 0.2f, 0.5f, -0.06f, 0.07f))), -Mathf.Min(Mathf.Min(Circle(x, y, -0.38f, -0.38f, 0.21f), Circle(x, y, 0.4f, -0.38f, 0.21f)), Box(x, y, 0.12f, 0.13f, 0.14f, 0.08f, 0.02f))), Mathf.Min(Mathf.Min(Circle(x, y, -0.38f, -0.38f, 0.14f), Circle(x, y, 0.4f, -0.38f, 0.14f)), Seg(x, y, -0.2f, 0.12f, -0.58f, 0.5f, 0.06f))),
                "noise" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.48f, 0, 0.13f, 0.17f, 0.03f), Mathf.Max(Tri(-x, y, 0.1f, 0.46f), x + 0.06f)), Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, -0.12f, 0, 0.42f)) - 0.05f, 0.2f - x), Mathf.Max(Mathf.Abs(Circle(x, y, -0.12f, 0, 0.7f)) - 0.05f, 0.36f - x))),
                "bloody" => (x, y) => Mathf.Max(Mathf.Min(Box(x, y, 0, -0.1f, 0.34f, 0.5f, 0.06f), Mathf.Min(Rot(x + 0.32f, y - 0.25f, -35, (a, b) => Box(a, b, 0, 0, 0.12f, 0.22f, 0.04f)), Rot(x - 0.32f, y - 0.25f, 35, (a, b) => Box(a, b, 0, 0, 0.12f, 0.22f, 0.04f)))), -Mathf.Min(Circle(x, y, 0.02f, -0.14f, 0.17f), Mathf.Min(Rot(x - 0.02f, y - 0.06f, 45, (a, b) => Box(a, b, 0, 0, 0.09f, 0.09f, 0.02f)), Circle(x, y, -0.18f, 0.14f, 0.06f)))),
                "roll" => (x, y) => Mathf.Min(Mathf.Min(Circle(x, y, 0.3f, 0.02f, 0.18f), Mathf.Max(Mathf.Abs(Circle(x, y, -0.02f, -0.1f, 0.36f)) - 0.1f, x - 0.18f)), Mathf.Min(Seg(x, y, -0.72f, 0.42f, -0.4f, 0.42f, 0.04f), Mathf.Min(Seg(x, y, -0.8f, 0.2f, -0.54f, 0.2f, 0.04f), Seg(x, y, -0.6f, -0.62f, 0.6f, -0.62f, 0.05f)))),
                "ladder" => (x, y) => Mathf.Min(Mathf.Min(Seg(x, y, -0.3f, -0.66f, -0.3f, 0.66f, 0.07f), Seg(x, y, 0.3f, -0.66f, 0.3f, 0.66f, 0.07f)), Mathf.Min(Mathf.Min(Seg(x, y, -0.3f, -0.42f, 0.3f, -0.42f, 0.055f), Seg(x, y, -0.3f, -0.14f, 0.3f, -0.14f, 0.055f)), Mathf.Min(Seg(x, y, -0.3f, 0.14f, 0.3f, 0.14f, 0.055f), Seg(x, y, -0.3f, 0.42f, 0.3f, 0.42f, 0.055f)))),
                "vault" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, 0, -0.44f, 0.2f, 0.26f, 0.04f), Circle(x, y, 0.4f, 0.5f, 0.17f)), Mathf.Min(Mathf.Min(Seg(x, y, 0.2f, 0.28f, -0.22f, 0.2f, 0.12f), Seg(x, y, -0.22f, 0.2f, -0.62f, 0.02f, 0.08f)), Mathf.Min(Seg(x, y, 0.2f, 0.24f, 0.08f, -0.14f, 0.07f), Seg(x, y, -0.2f, 0.18f, -0.5f, 0.38f, 0.08f)))),
                "reload" => (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, 0, 0, 0.58f)) - 0.055f, Mathf.Min(x, y)), Rot(x - 0.58f, y - 0.04f, 90, (a, b) => Tri(-a, b, 0, 0.2f))), Rot(x, y, -12, (a, b) => Box(a, b, 0, 0, 0.13f, 0.3f, 0.04f))),
                // A stopwatch with somebody's fall caught in it.
                "slowfall" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, -0.08f, 0.44f)) - 0.055f, Mathf.Min(Mathf.Min(Box(x, y, 0, 0.5f, 0.05f, 0.08f, 0.01f), Box(x, y, 0, 0.6f, 0.15f, 0.045f, 0.02f)), Mathf.Min(Circle(x, y, -0.2f, 0.08f, 0.085f), Mathf.Min(Seg(x, y, -0.12f, 0.0f, 0.08f, -0.16f, 0.075f), Mathf.Min(Seg(x, y, 0.08f, -0.16f, 0.26f, -0.1f, 0.05f), Seg(x, y, 0.06f, -0.17f, 0.2f, -0.3f, 0.05f)))))),
                "aimhelp" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, 0, -0.06f, 0.36f)) - 0.13f, y + 0.02f), Mathf.Min(Mathf.Min(Box(x, y, -0.36f, 0.12f, 0.13f, 0.16f, 0.01f), Box(x, y, 0.36f, 0.12f, 0.13f, 0.16f, 0.01f)), Mathf.Min(Box(x, y, -0.36f, 0.44f, 0.13f, 0.09f, 0.01f), Box(x, y, 0.36f, 0.44f, 0.13f, 0.09f, 0.01f)))),
                "crosshair" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.42f)) - 0.06f, Mathf.Min(Circle(x, y, 0, 0, 0.09f), Mathf.Min(Mathf.Min(Box(x, y, 0, 0.56f, 0.05f, 0.16f, 0.02f), Box(x, y, 0, -0.56f, 0.05f, 0.16f, 0.02f)), Mathf.Min(Box(x, y, 0.56f, 0, 0.16f, 0.05f, 0.02f), Box(x, y, -0.56f, 0, 0.16f, 0.05f, 0.02f))))),
                // The suit: a long missile, burning flares, and a walking machine.
                "lance" => (x, y) => Rot(x, y, 45, (a, b) => Mathf.Min(Mathf.Min(Seg(a, b, -0.42f, 0, 0.42f, 0, 0.13f), Seg(a, b, 0.42f, 0, 0.78f, 0, 0.05f)), Mathf.Min(Mathf.Min(Seg(a, b, -0.42f, 0, -0.66f, 0.27f, 0.055f), Seg(a, b, -0.42f, 0, -0.66f, -0.27f, 0.055f)), Seg(a, b, -0.68f, 0, -0.9f, 0, 0.04f)))),
                "hound" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.06f, 0.12f, 0.42f, 0.17f, 0.07f), Mathf.Min(Box(x, y, 0.56f, 0.34f, 0.2f, 0.12f, 0.05f), Mathf.Min(Seg(x, y, 0.3f, 0.2f, 0.5f, 0.3f, 0.08f), Seg(x, y, -0.1f, 0.42f, 0.34f, 0.56f, 0.05f)))), Mathf.Min(Mathf.Min(Seg(x, y, 0.28f, 0, 0.14f, -0.3f, 0.07f), Seg(x, y, 0.14f, -0.3f, 0.3f, -0.62f, 0.06f)), Mathf.Min(Seg(x, y, -0.4f, 0, -0.24f, -0.3f, 0.07f), Seg(x, y, -0.24f, -0.3f, -0.46f, -0.62f, 0.06f)))),
                "shield" => (x, y) => Mathf.Max(Box(x, y, 0, 0.04f, 0.44f, 0.56f, 0.12f), -(0.62f - Mathf.Abs(x) * 0.9f + y)) ,
                "tower" => (x, y) => Mathf.Max(Mathf.Min(Box(x, y, -0.32f, -0.18f, 0.16f, 0.42f, 0.03f), Mathf.Min(Box(x, y, 0.02f, 0.02f, 0.2f, 0.62f, 0.03f), Box(x, y, 0.36f, -0.26f, 0.14f, 0.34f, 0.03f))), -Mathf.Min(Box(x, y, 0.02f, 0.28f, 0.1f, 0.05f, 0), Mathf.Min(Box(x, y, 0.02f, 0.08f, 0.1f, 0.05f, 0), Box(x, y, 0.02f, -0.12f, 0.1f, 0.05f, 0)))),
                "prone" => (x, y) => Mathf.Min(Mathf.Min(Circle(x, y, -0.44f, 0.04f, 0.14f), Box(x, y, 0.04f, -0.02f, 0.32f, 0.1f, 0.06f)), Mathf.Min(Box(x, y, 0.2f, 0.17f, 0.42f, 0.035f, 0.01f), Box(x, y, 0, -0.24f, 0.62f, 0.035f, 0.01f))),
                "minus" => (x, y) => Box(x, y, 0, 0, 0.46f, 0.13f, 0.04f),
                "plus" => (x, y) => Mathf.Min(Box(x, y, 0, 0, 0.13f, 0.46f, 0.04f), Box(x, y, 0, 0, 0.46f, 0.13f, 0.04f)),
                "lock" => (x, y) => Mathf.Min(Box(x, y, 0, -0.2f, 0.36f, 0.28f, 0.07f), Mathf.Max(Mathf.Abs(Circle(x, y, 0, 0.12f, 0.24f)) - 0.06f, 0.05f - y)),
                "flag" => (x, y) => Mathf.Min(Box(x, y, -0.5f, 0, 0.05f, 0.62f, 0.03f), Mathf.Max(Box(x, y, 0.06f, 0.24f, 0.48f, 0.32f, 0.02f), Mathf.Repeat(Mathf.Floor((x + 0.42f) / 0.24f) + Mathf.Floor((y + 0.08f) / 0.213f), 2) < 0.5f ? -1 : 0.05f)),
                "redo" => (x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(Circle(x, y, 0, 0, 0.42f)) - 0.075f, Mathf.Min(x, y)), Rot(x - 0.42f, y - 0.02f, 90, (a, b) => Tri(-a, b, 0, 0.24f))),
                "tire" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.5f)) - 0.13f, Mathf.Min(Circle(x, y, 0, 0, 0.12f), Mathf.Max(Circle(x, y, 0, 0, 0.45f), Mathf.Min(Box(x, y, 0, 0, 0.035f, 0.5f, 0), Box(x, y, 0, 0, 0.5f, 0.035f, 0))))),
                // How much the car helps you: tracks that run straight, bend, and snake all over.
                "helpeasy" => (x, y) => Mathf.Min(Seg(x, y, -0.24f, -0.66f, -0.24f, 0.66f, 0.1f), Seg(x, y, 0.24f, -0.66f, 0.24f, 0.66f, 0.1f)),
                "handling" => (x, y) => Mathf.Max(Mathf.Min(Mathf.Abs(Circle(x, y, 0.6f, -0.6f, 0.52f)) - 0.09f, Mathf.Abs(Circle(x, y, 0.6f, -0.6f, 1.0f)) - 0.09f), Mathf.Max(x - 0.6f, -0.6f - y)),
                "helpreal" => (x, y) => { float s = 0.24f * Mathf.Sin(y * 5.2f); return Mathf.Max(Mathf.Min(Mathf.Abs(x - s + 0.24f), Mathf.Abs(x - s - 0.24f)) * 0.68f - 0.075f, Mathf.Abs(y) - 0.68f); },
                "shifter" => (x, y) => Mathf.Min(Mathf.Min(Mathf.Min(Seg(x, y, -0.46f, -0.5f, -0.46f, 0.5f, 0.08f), Seg(x, y, 0, -0.5f, 0, 0.5f, 0.08f)), Mathf.Min(Seg(x, y, 0.46f, -0.5f, 0.46f, 0.5f, 0.08f), Seg(x, y, -0.46f, 0, 0.46f, 0, 0.08f))), Circle(x, y, -0.46f, 0.5f, 0.2f)),
                "wheel" => (x, y) => Mathf.Min(Mathf.Abs(Circle(x, y, 0, 0, 0.62f)) - 0.09f, Mathf.Min(Circle(x, y, 0, 0, 0.2f), Mathf.Min(Box(x, y, 0, 0, 0.6f, 0.075f, 0.02f), Box(x, y, 0, -0.3f, 0.085f, 0.3f, 0.02f)))),
                "bolt" => (x, y) => Mathf.Min(Rot(x - 0.02f, y - 0.26f, -28, (a, b) => Box(a, b, 0, 0, 0.13f, 0.34f, 0.02f)), Rot(x + 0.02f, y + 0.26f, -28, (a, b) => Box(a, b, 0, 0, 0.13f, 0.34f, 0.02f))),
                "back" => (x, y) => Tri(-x, y, 0.02f, 0.4f),
                "blank" => (x, y) => 1,
                // Flying: a wing with its flap let down, a movie camera, a runway going away from you.
                "flaps" => (x, y) => Mathf.Min(Mathf.Max(Circle(x, y, -0.02f, -0.62f, 0.95f), -Mathf.Min(Circle(x, y, -0.02f, -0.98f, 1.12f), 0.24f - x)), Seg(x, y, 0.36f, 0.12f, 0.66f, -0.34f, 0.075f)),
                "camera" => (x, y) => Mathf.Min(Mathf.Abs(Box(x, y, -0.16f, 0, 0.42f, 0.32f, 0.1f)) - 0.05f, Mathf.Max(Mathf.Abs(Tri(-x, y, -0.5f, 0.24f)) - 0.05f, 0.3f - x)),
                "runway" => (x, y) => Mathf.Min(Mathf.Min(Seg(x, y, -0.62f, -0.6f, -0.24f, 0.6f, 0.07f), Seg(x, y, 0.62f, -0.6f, 0.24f, 0.6f, 0.07f)), Mathf.Min(Seg(x, y, 0, -0.56f, 0, -0.3f, 0.07f), Mathf.Min(Seg(x, y, 0, -0.04f, 0, 0.16f, 0.055f), Seg(x, y, 0, 0.38f, 0, 0.52f, 0.045f)))),
                "badge" => (x, y) => Star(x, y + 0.04f, 0.6f),
                "swap" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, 0, 0.2f, 0.42f, 0.06f, 0.03f), Tri(x, y - 0.2f, 0.42f, 0.22f)), Mathf.Min(Box(x, y, 0, -0.2f, 0.42f, 0.06f, 0.03f), Tri(-x, y + 0.2f, 0.42f, 0.22f))),
                "radio" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0.02f, -0.16f, 0.24f, 0.44f, 0.07f), -Mathf.Min(Box(x, y, 0.02f, 0.06f, 0.15f, 0.1f, 0.03f), Mathf.Min(Box(x, y, 0.02f, -0.2f, 0.15f, 0.025f, 0.02f), Box(x, y, 0.02f, -0.34f, 0.15f, 0.025f, 0.02f)))), Mathf.Min(Box(x, y, -0.14f, 0.44f, 0.045f, 0.26f, 0.04f), Mathf.Max(Mathf.Min(Mathf.Abs(Circle(x, y, -0.14f, 0.66f, 0.26f)) - 0.035f, Mathf.Abs(Circle(x, y, -0.14f, 0.66f, 0.44f)) - 0.035f), 0.5f - (x + 0.14f) - Mathf.Abs(y - 0.66f) * 0.6f - 0.4f))),
                "drone" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, 0, -0.02f, 0.17f, 0.13f, 0.06f), Mathf.Min(Rot(x, y, 38, (a, b) => Box(a, b, 0, 0, 0.6f, 0.045f, 0.03f)), Rot(x, y, -38, (a, b) => Box(a, b, 0, 0, 0.6f, 0.045f, 0.03f)))), Mathf.Min(Mathf.Min(Mathf.Abs(Circle(x, y, -0.5f, 0.4f, 0.2f)) - 0.04f, Mathf.Abs(Circle(x, y, 0.5f, 0.4f, 0.2f)) - 0.04f), Mathf.Min(Mathf.Abs(Circle(x, y, -0.5f, -0.4f, 0.2f)) - 0.04f, Mathf.Abs(Circle(x, y, 0.5f, -0.4f, 0.2f)) - 0.04f))),
                "smoke" => (x, y) => Mathf.Min(Mathf.Min(Circle(x, y, -0.3f, -0.16f, 0.27f), Circle(x, y, 0.06f, 0.1f, 0.34f)), Mathf.Min(Circle(x, y, 0.4f, -0.14f, 0.25f), Box(x, y, 0.04f, -0.28f, 0.44f, 0.14f, 0.12f))),
                "mortar" => (x, y) => Rot(x, y, -28, (a, b) => Mathf.Min(Mathf.Min(Mathf.Max(Circle(a, b * 0.62f, 0, -0.08f, 0.24f), b - 0.34f), Box(a, b, 0, 0.4f, 0.07f, 0.16f, 0.02f)), Mathf.Min(Box(a, b, -0.15f, 0.52f, 0.05f, 0.14f, 0.02f), Box(a, b, 0.15f, 0.52f, 0.05f, 0.14f, 0.02f)))),
                "heli" => (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Circle(x, y * 1.25f, 0.18f, -0.06f, 0.33f), -Box(x, y, 0.36f, 0.0f, 0.11f, 0.09f, 0.04f)), Box(x, y, -0.38f, 0.02f, 0.34f, 0.055f, 0.04f)), Mathf.Min(Mathf.Min(Box(x, y, -0.68f, 0.12f, 0.05f, 0.18f, 0.03f), Box(x, y, 0.16f, 0.42f, 0.62f, 0.04f, 0.03f)), Mathf.Min(Box(x, y, 0.16f, 0.32f, 0.04f, 0.12f, 0.02f), Box(x, y, 0.18f, -0.46f, 0.36f, 0.035f, 0.03f)))),
                "supply" => (x, y) => Mathf.Min(Mathf.Max(Circle(x, y, 0, 0.2f, 0.5f), 0.2f - y), Mathf.Min(Mathf.Min(Seg(x, y, -0.46f, 0.2f, -0.2f, -0.3f, 0.025f), Seg(x, y, 0.46f, 0.2f, 0.2f, -0.3f, 0.025f)), Mathf.Min(Seg(x, y, 0, 0.2f, 0, -0.3f, 0.025f), Box(x, y, 0, -0.46f, 0.25f, 0.18f, 0.03f)))),
                "goggles" => (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Circle(x, y, -0.28f, -0.08f, 0.27f), -Circle(x, y, -0.28f, -0.08f, 0.15f)), Mathf.Max(Circle(x, y, 0.28f, -0.08f, 0.27f), -Circle(x, y, 0.28f, -0.08f, 0.15f))), Mathf.Min(Box(x, y, 0, 0.06f, 0.12f, 0.06f, 0.03f), Mathf.Min(Box(x, y, 0, 0.34f, 0.06f, 0.24f, 0.03f), Box(x, y, 0, 0.5f, 0.3f, 0.07f, 0.05f)))),
                "plates" => (x, y) => Mathf.Max(Mathf.Min(Box(x, y, 0, -0.12f, 0.38f, 0.44f, 0.08f), Box(x, y, 0, 0.3f, 0.25f, 0.2f, 0.08f)), -Mathf.Min(Box(x, y, 0, 0.0f, 0.2f, 0.045f, 0.03f), Box(x, y, 0, -0.14f, 0.045f, 0.19f, 0.03f))),
                "charge" => (x, y) => Mathf.Min(Mathf.Min(Box(x, y, -0.3f, -0.12f, 0.1f, 0.42f, 0.05f), Box(x, y, 0, -0.12f, 0.1f, 0.42f, 0.05f)), Mathf.Min(Box(x, y, 0.3f, -0.12f, 0.1f, 0.42f, 0.05f), Mathf.Min(Box(x, y, 0, -0.12f, 0.46f, 0.055f, 0.03f), Mathf.Min(Seg(x, y, 0, 0.32f, 0.22f, 0.56f, 0.035f), Star((x - 0.32f) * 1.9f, (y - 0.62f) * 1.9f, 0.42f) / 1.9f)))),
                "window" => (x, y) => Mathf.Min(Mathf.Max(Box(x, y, 0, 0.1f, 0.48f, 0.5f, 0.04f), -Box(x, y, 0, 0.12f, 0.37f, 0.39f, 0.02f)), Mathf.Min(Box(x, y, 0, -0.44f, 0.58f, 0.06f, 0.03f), Mathf.Min(Box(x, y, -0.08f, 0.06f, 0.24f, 0.06f, 0.03f), Tri(x - 0.24f, y - 0.06f, 0, 0.19f)))),
                _ => (x, y) => Circle(x, y, 0, 0, 0.4f),
            };
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            float aa = 2.2f / S;
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = (i + 0.5f) / S * 2 - 1, y = (j + 0.5f) / S * 2 - 1;
                    float d = sdf(x, y);
                    px[j * S + i] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d / aa));
                }
            tex.SetPixels(px);
            tex.Apply(true);
            s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100);
            cache[name] = s;
            return s;
        }

        /// A thin ring for dials and frames, drawn large so it stays sharp.
        public static Sprite Ring(float thickness)
        {
            string key = "ring" + thickness;
            if (cache.TryGetValue(key, out var found)) return found;
            const int R = 256;
            var tex = new Texture2D(R, R, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[R * R];
            for (int j = 0; j < R; j++)
                for (int i = 0; i < R; i++)
                {
                    float x = (i + 0.5f) / R * 2 - 1, y = (j + 0.5f) / R * 2 - 1;
                    float d = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - (1 - thickness / 2 - 0.01f)) - thickness / 2;
                    px[j * R + i] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d / (2.2f / R)));
                }
            tex.SetPixels(px);
            tex.Apply(true);
            var s = Sprite.Create(tex, new Rect(0, 0, R, R), new Vector2(0.5f, 0.5f), 100);
            cache[key] = s;
            return s;
        }

        /// An open hand seen from the back, thumb on the right.
        static float Palm(float x, float y) => Mathf.Min(Mathf.Min(Box(x, y, -0.18f, 0.3f, 0.055f, 0.26f, 0.05f), Mathf.Min(Box(x, y, -0.05f, 0.38f, 0.055f, 0.28f, 0.05f), Mathf.Min(Box(x, y, 0.08f, 0.34f, 0.055f, 0.27f, 0.05f), Box(x, y, 0.2f, 0.24f, 0.05f, 0.22f, 0.05f)))), Mathf.Min(Box(x, y, 0.01f, -0.16f, 0.24f, 0.28f, 0.1f), Seg(x, y, -0.2f, -0.2f, -0.32f, 0.08f, 0.055f)));

        static float CarShape(float x, float y)
        {
            float body = Mathf.Min(Box(x, y, 0, -0.06f, 0.62f, 0.2f, 0.1f), Box(x, y, -0.06f, 0.2f, 0.34f, 0.18f, 0.12f));
            float wells = Mathf.Min(Circle(x, y, -0.34f, -0.28f, 0.17f), Circle(x, y, 0.34f, -0.28f, 0.17f));
            float wheels = Mathf.Min(Circle(x, y, -0.34f, -0.28f, 0.12f), Circle(x, y, 0.34f, -0.28f, 0.12f));
            return Mathf.Min(Mathf.Max(body, -wells), wheels);
        }

        /// A thick line with round ends.
        static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay, t = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(1e-6f, dx * dx + dy * dy));
            return Mathf.Sqrt((px - dx * t) * (px - dx * t) + (py - dy * t) * (py - dy * t)) - r;
        }

        static float Circle(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        static float Box(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float dx = Mathf.Abs(x - cx) - hw + r, dy = Mathf.Abs(y - cy) - hh + r;
            float outside = Mathf.Sqrt(Mathf.Max(dx, 0) * Mathf.Max(dx, 0) + Mathf.Max(dy, 0) * Mathf.Max(dy, 0));
            return outside + Mathf.Min(Mathf.Max(dx, dy), 0) - r;
        }

        static float Rot(float x, float y, float deg, Func<float, float, float> f)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return f(c * x + s * y, -s * x + c * y);
        }

        /// A right-pointing rounded triangle centered at cx.
        static float Tri(float x, float y, float cx, float size)
        {
            x -= cx;
            // Three half-planes of an equilateral triangle pointing right.
            float d1 = -x - size * 0.6f;
            float d2 = (x * 0.5f + Mathf.Abs(y) * 0.866f) - size * 0.6f;
            return Mathf.Max(d1, d2) - 0.02f;
        }

        static float Chevron(float x, float y) => Mathf.Min(Rot(x, y - 0.17f, 45, (a, b) => Box(a, b, 0, 0, 0.07f, 0.26f, 0.035f)), Rot(x, y + 0.17f, -45, (a, b) => Box(a, b, 0, 0, 0.07f, 0.26f, 0.035f)));

        /// A rounded five-point star, for the wanted badges.
        static float Star(float x, float y, float r)
        {
            float a = Mathf.Atan2(x, y), len = Mathf.Sqrt(x * x + y * y);
            float seg = Mathf.PI * 2 / 5;
            float t = Mathf.Abs(Mathf.Repeat(a + seg / 2, seg) - seg / 2) / (seg / 2);   // 0 at a point, 1 between points
            float edge = Mathf.Lerp(r, r * 0.45f, t);
            return len - edge + 0.02f;
        }

        static float Heart(float x, float y)
        {
            float l = Circle(x, y, -0.22f, 0.14f, 0.27f);
            float r = Circle(x, y, 0.22f, 0.14f, 0.27f);
            float t = Rot(x, y + 0.12f, 45, (a, b) => Box(a, b, 0, 0, 0.36f, 0.36f, 0.04f));
            return Mathf.Min(Mathf.Min(l, r), t);
        }
    }
}
