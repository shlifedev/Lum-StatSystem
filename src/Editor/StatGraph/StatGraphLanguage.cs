#nullable enable
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

internal enum EStatGraphLanguage
{
    English,
    Korean,
    Japanese,
    SimplifiedChinese,
    TraditionalChinese
}

/// <summary>
/// Persists the user's Stat Graph UI language in the Unity preferences folder.
/// </summary>
[FilePath("LumeraStatGraphPreferences.asset", FilePathAttribute.Location.PreferencesFolder)]
internal sealed class StatGraphPreferences : ScriptableSingleton<StatGraphPreferences>
{
    [SerializeField]
    private string _languageCode = "en";

    [NonSerialized]
    private StatGraphText? _text;

    [NonSerialized]
    private EStatGraphLanguage _cachedLanguage;

    internal EStatGraphLanguage Language
    {
        get => ParseCode(_languageCode);
        set
        {
            string code = ToCode(value);
            if (_languageCode == code)
            {
                return;
            }

            _languageCode = code;
            _text = null;
            try
            {
                Save(true);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Could not save Stat Graph language preference. {error.Message}");
            }
        }
    }

    internal StatGraphText Text
    {
        get
        {
            EStatGraphLanguage language = Language;
            if (_text == null || _cachedLanguage != language)
            {
                _cachedLanguage = language;
                _text = StatGraphText.Create(language);
            }

            return _text;
        }
    }

    private static EStatGraphLanguage ParseCode(string? code) => code switch
    {
        "ko" => EStatGraphLanguage.Korean,
        "ja" => EStatGraphLanguage.Japanese,
        "zh-Hans" => EStatGraphLanguage.SimplifiedChinese,
        "zh-Hant" => EStatGraphLanguage.TraditionalChinese,
        _ => EStatGraphLanguage.English
    };

    private static string ToCode(EStatGraphLanguage language) => language switch
    {
        EStatGraphLanguage.Korean => "ko",
        EStatGraphLanguage.Japanese => "ja",
        EStatGraphLanguage.SimplifiedChinese => "zh-Hans",
        EStatGraphLanguage.TraditionalChinese => "zh-Hant",
        _ => "en"
    };
}

/// <summary>
/// Draws a crisp vector flag icon and dropdown indicator without relying on emoji glyphs.
/// </summary>
internal sealed class StatGraphFlagIcon : VisualElement
{
    private EStatGraphLanguage _language = EStatGraphLanguage.English;

    internal StatGraphFlagIcon()
    {
        pickingMode = PickingMode.Ignore;
        AddToClassList("flag-icon");
        generateVisualContent += Draw;
    }

    internal void SetLanguage(EStatGraphLanguage language)
    {
        if (_language == language)
        {
            return;
        }

        _language = language;
        MarkDirtyRepaint();
    }

    private void Draw(MeshGenerationContext context)
    {
        float width = contentRect.width;
        float height = contentRect.height;
        if (width <= 1f || height <= 1f)
        {
            return;
        }

        Painter2D pen = context.painter2D;
        const float flagWidth = 18f;
        const float flagHeight = 12f;
        float x = 4f;
        float y = Mathf.Round((height - flagHeight) * 0.5f);

        switch (_language)
        {
            case EStatGraphLanguage.Korean:
                DrawKorea(pen, x, y, flagWidth, flagHeight);
                break;
            case EStatGraphLanguage.Japanese:
                DrawJapan(pen, x, y, flagWidth, flagHeight);
                break;
            case EStatGraphLanguage.SimplifiedChinese:
                DrawSimplifiedChinese(pen, x, y, flagWidth, flagHeight);
                break;
            case EStatGraphLanguage.TraditionalChinese:
                DrawTraditionalChinese(pen, x, y, flagWidth, flagHeight);
                break;
            default:
                DrawUnitedKingdom(pen, x, y, flagWidth, flagHeight);
                break;
        }

        // Frame the flag so light backgrounds stay distinct on the neutral toolbar button.
        pen.strokeColor = new Color32(20, 20, 20, 170);
        pen.lineWidth = 1f;
        pen.BeginPath();
        pen.MoveTo(new Vector2(x, y));
        pen.LineTo(new Vector2(x + flagWidth, y));
        pen.LineTo(new Vector2(x + flagWidth, y + flagHeight));
        pen.LineTo(new Vector2(x, y + flagHeight));
        pen.ClosePath();
        pen.Stroke();

        // Draw a compact downward chevron to indicate the language menu.
        float cy = height * 0.5f;
        pen.fillColor = new Color32(196, 196, 196, 255);
        pen.BeginPath();
        pen.MoveTo(new Vector2(x + flagWidth + 3.5f, cy - 1.5f));
        pen.LineTo(new Vector2(x + flagWidth + 8.5f, cy - 1.5f));
        pen.LineTo(new Vector2(x + flagWidth + 6.0f, cy + 2.0f));
        pen.ClosePath();
        pen.Fill();
    }

    private static void DrawUnitedKingdom(Painter2D pen, float x, float y, float w, float h)
    {
        FillRect(pen, x, y, w, h, new Color32(1, 33, 105, 255));

        Color32 white = new(248, 248, 248, 255);
        Color32 red = new(200, 16, 46, 255);

        FillDiagonals(pen, x, y, w, h, 2.3f, 1.55f, white);
        FillDiagonals(pen, x, y, w, h, 1.0f, 0.68f, red);

        FillRect(pen, x, y + h * 0.5f - 1.9f, w, 3.8f, white);
        FillRect(pen, x + w * 0.5f - 1.9f, y, 3.8f, h, white);
        FillRect(pen, x, y + h * 0.5f - 1.1f, w, 2.2f, red);
        FillRect(pen, x + w * 0.5f - 1.1f, y, 2.2f, h, red);
    }

    private static void DrawKorea(Painter2D pen, float x, float y, float w, float h)
    {
        FillRect(pen, x, y, w, h, new Color32(250, 250, 250, 255));

        Vector2 center = new(x + w * 0.5f, y + h * 0.5f);
        float radius = 3.1f;
        float tilt = Mathf.Atan2(2f, 3f);
        Vector2 axis = new(Mathf.Cos(tilt), Mathf.Sin(tilt));

        Color32 red = new(205, 46, 58, 255);
        Color32 blue = new(0, 71, 160, 255);

        FillCircle(pen, center, radius, blue, 24);
        FillArcSector(pen, center, radius, tilt - Mathf.PI, tilt, red, 16);
        FillCircle(pen, center - axis * (radius * 0.5f), radius * 0.5f, red, 14);
        FillCircle(pen, center + axis * (radius * 0.5f), radius * 0.5f, blue, 14);

        // Draw stylized corner trigrams aligned perpendicular to the flag diagonals.
        Color32 black = new(24, 24, 24, 255);
        DrawTrigram(pen, center + new Vector2(-5.4f, -3.5f), new Vector2(1f, 0.72f).normalized, black);
        DrawTrigram(pen, center + new Vector2(5.4f, -3.5f), new Vector2(-1f, 0.72f).normalized, black);
        DrawTrigram(pen, center + new Vector2(-5.4f, 3.5f), new Vector2(1f, -0.72f).normalized, black);
        DrawTrigram(pen, center + new Vector2(5.4f, 3.5f), new Vector2(-1f, -0.72f).normalized, black);
    }

    private static void DrawJapan(Painter2D pen, float x, float y, float w, float h)
    {
        FillRect(pen, x, y, w, h, new Color32(250, 250, 250, 255));
        FillCircle(pen, new Vector2(x + w * 0.5f, y + h * 0.5f), h * 0.30f, new Color32(188, 0, 45, 255), 24);
    }

    private static void DrawSimplifiedChinese(Painter2D pen, float x, float y, float w, float h)
    {
        FillRect(pen, x, y, w, h, new Color32(222, 41, 16, 255));

        Color32 gold = new(255, 222, 0, 255);
        FillStar(pen, new Vector2(x + 3.8f, y + 3.5f), 2.15f, 0.85f, 5, -Mathf.PI * 0.5f, gold);
        FillCircle(pen, new Vector2(x + 7.2f, y + 1.7f), 0.65f, gold, 8);
        FillCircle(pen, new Vector2(x + 8.3f, y + 3.0f), 0.65f, gold, 8);
        FillCircle(pen, new Vector2(x + 8.3f, y + 4.7f), 0.65f, gold, 8);
        FillCircle(pen, new Vector2(x + 7.2f, y + 6.0f), 0.65f, gold, 8);
    }

    private static void DrawTraditionalChinese(Painter2D pen, float x, float y, float w, float h)
    {
        FillRect(pen, x, y, w, h, new Color32(224, 26, 34, 255));

        Color32 blue = new(0, 0, 149, 255);
        Color32 white = new(250, 250, 250, 255);
        float cantonW = w * 0.5f;
        float cantonH = h * 0.5f;
        FillRect(pen, x, y, cantonW, cantonH, blue);

        Vector2 sun = new(x + cantonW * 0.5f, y + cantonH * 0.5f);
        FillStar(pen, sun, 2.35f, 1.3f, 12, -Mathf.PI * 0.5f, white);
        FillCircle(pen, sun, 1.35f, blue, 16);
        FillCircle(pen, sun, 1.0f, white, 16);
    }

    private static void DrawTrigram(Painter2D pen, Vector2 center, Vector2 radial, Color32 color)
    {
        Vector2 tangent = new(-radial.y, radial.x);
        pen.strokeColor = color;
        pen.lineWidth = 0.72f;
        for (int i = -1; i <= 1; i++)
        {
            Vector2 offset = radial * (i * 1.15f);
            pen.BeginPath();
            pen.MoveTo(center + offset - tangent * 1.55f);
            pen.LineTo(center + offset + tangent * 1.55f);
            pen.Stroke();
        }
    }

    private static void FillDiagonals(Painter2D pen, float x, float y, float w, float h, float dx, float dy, Color32 color)
    {
        pen.fillColor = color;
        pen.BeginPath();
        pen.MoveTo(new Vector2(x, y));
        pen.LineTo(new Vector2(x + dx, y));
        pen.LineTo(new Vector2(x + w, y + h - dy));
        pen.LineTo(new Vector2(x + w, y + h));
        pen.LineTo(new Vector2(x + w - dx, y + h));
        pen.LineTo(new Vector2(x, y + dy));
        pen.ClosePath();
        pen.Fill();

        pen.BeginPath();
        pen.MoveTo(new Vector2(x, y + h));
        pen.LineTo(new Vector2(x, y + h - dy));
        pen.LineTo(new Vector2(x + w - dx, y));
        pen.LineTo(new Vector2(x + w, y));
        pen.LineTo(new Vector2(x + w, y + dy));
        pen.LineTo(new Vector2(x + dx, y + h));
        pen.ClosePath();
        pen.Fill();
    }

    private static void FillRect(Painter2D pen, float x, float y, float w, float h, Color32 color)
    {
        pen.fillColor = color;
        pen.BeginPath();
        pen.MoveTo(new Vector2(x, y));
        pen.LineTo(new Vector2(x + w, y));
        pen.LineTo(new Vector2(x + w, y + h));
        pen.LineTo(new Vector2(x, y + h));
        pen.ClosePath();
        pen.Fill();
    }

    private static void FillCircle(Painter2D pen, Vector2 center, float radius, Color32 color, int segments)
    {
        pen.fillColor = color;
        pen.BeginPath();
        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            if (i == 0)
            {
                pen.MoveTo(point);
            }
            else
            {
                pen.LineTo(point);
            }
        }
        pen.ClosePath();
        pen.Fill();
    }

    private static void FillArcSector(Painter2D pen, Vector2 center, float radius, float startAngle, float endAngle, Color32 color, int segments)
    {
        pen.fillColor = color;
        pen.BeginPath();
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float angle = Mathf.Lerp(startAngle, endAngle, t);
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            if (i == 0)
            {
                pen.MoveTo(point);
            }
            else
            {
                pen.LineTo(point);
            }
        }
        pen.ClosePath();
        pen.Fill();
    }

    private static void FillStar(Painter2D pen, Vector2 center, float outerRadius, float innerRadius, int points, float startAngle, Color32 color)
    {
        pen.fillColor = color;
        pen.BeginPath();
        int total = points * 2;
        for (int i = 0; i < total; i++)
        {
            float radius = i % 2 == 0 ? outerRadius : innerRadius;
            float angle = startAngle + (i / (float)total) * Mathf.PI * 2f;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            if (i == 0)
            {
                pen.MoveTo(point);
            }
            else
            {
                pen.LineTo(point);
            }
        }
        pen.ClosePath();
        pen.Fill();
    }
}
