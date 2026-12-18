#nullable enable
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Draws the graph controls on an 18-point grid. Icon buttons use localized tooltips without a text overlay.
/// </summary>
internal static class StatGraphIcons
{
    internal static void Draw(MeshGenerationContext context)
    {
        VisualElement button = context.visualElement;
        Vector2 origin = button.localBound.size * 0.5f - new Vector2(9, 9);
        Painter2D pen = context.painter2D;
        pen.strokeColor = button.ClassListContains("selected") ? Color.white : new Color32(208, 208, 208, 255);
        pen.fillColor = pen.strokeColor;
        pen.lineWidth = 1.5f;
        pen.lineCap = LineCap.Round;
        pen.lineJoin = LineJoin.Round;
        switch (button.name)
        {
            case "list":
                Box(1.5f, 2.5f, 15, 13);
                Line(6.5f, 3, 6.5f, 15);
                if (button.ClassListContains("selected"))
                {
                    Box(3, 4, 2, 10, true);
                }
                break;
            case "nodes":
                Box(1.5f, 6.5f, 5, 5);
                Box(11.5f, 1.5f, 5, 5);
                Box(11.5f, 11.5f, 5, 5);
                Line(6.5f, 9, 9, 9);
                Line(9, 4, 9, 14);
                Line(9, 4, 11, 4);
                Line(9, 14, 11, 14);
                break;
            case "analysis":
                Line(2, 2, 2, 16);
                Line(2, 16, 16, 16);
                Line(5, 12, 9, 7);
                Line(9, 7, 12, 9);
                Line(12, 9, 16, 3);
                break;
            case "original":
                pen.BeginPath();
                pen.MoveTo(origin + new Vector2(1, 9));
                pen.BezierCurveTo(origin + new Vector2(6, 1.5f), origin + new Vector2(12, 1.5f), origin + new Vector2(17, 9));
                pen.BezierCurveTo(origin + new Vector2(12, 16.5f), origin + new Vector2(6, 16.5f), origin + new Vector2(1, 9));
                pen.Stroke();
                pen.BeginPath();
                pen.Arc(origin + new Vector2(9, 9), 2.5f, 0, 360);
                pen.Stroke();
                break;
            case "simulation":
                Line(6, 2, 12, 2);
                Line(7, 2, 7, 7);
                Line(11, 2, 11, 7);
                Line(7, 7, 2, 16);
                Line(11, 7, 16, 16);
                Line(2, 16, 16, 16);
                Line(5, 11, 13, 11);
                break;
            case "reset":
                Line(6, 2, 2, 6);
                Line(2, 6, 6, 10);
                Line(2, 6, 11, 6);
                pen.BeginPath();
                pen.Arc(origin + new Vector2(11, 11), 5, -90, 90);
                pen.Stroke();
                Line(11, 16, 6, 16);
                break;
            case "fit":
                for (int i = 0; i < 4; i++)
                {
                    int x = i % 2 == 0 ? 2 : 16;
                    int y = i < 2 ? 2 : 16;
                    Line(x, y, x == 2 ? 7 : 11, y);
                    Line(x, y, x, y == 2 ? 7 : 11);
                }
                break;
            case "reload":
                pen.BeginPath();
                pen.Arc(origin + new Vector2(9, 9), 6.3f, 18, 342);
                pen.Stroke();
                Line(15, 2, 15, 7);
                Line(15, 7, 10, 7);
                break;
            case "order":
                for (int i = 0; i < 3; i++)
                {
                    float y = 4 + i * 5;
                    Line(2, y, 9 - i * 2, y);
                }
                Line(13, 2, 13, 15);
                Line(10, 12, 13, 15);
                Line(16, 12, 13, 15);
                break;
            case "direction":
                if (button.ClassListContains("vertical"))
                {
                    Line(3, 2, 15, 2);
                    Line(3, 16, 15, 16);
                    Line(9, 5, 9, 13);
                    Line(6, 10, 9, 13);
                    Line(12, 10, 9, 13);
                }
                else
                {
                    Line(2, 3, 2, 15);
                    Line(16, 3, 16, 15);
                    Line(5, 9, 13, 9);
                    Line(10, 6, 13, 9);
                    Line(10, 12, 13, 9);
                }
                break;
            case "arrange":
                Box(2, 2, 5, 5);
                Box(11, 2, 5, 5);
                Box(2, 11, 5, 5);
                Box(11, 11, 5, 5);
                break;
            case "open-group":
                Box(3, 3, 9, 9);
                Line(6, 15, 15, 15);
                Line(15, 6, 15, 15);
                break;
        }

        void Line(float x1, float y1, float x2, float y2)
        {
            pen.BeginPath();
            pen.MoveTo(origin + new Vector2(x1, y1));
            pen.LineTo(origin + new Vector2(x2, y2));
            pen.Stroke();
        }

        void Box(float x, float y, float width, float height, bool solid = false)
        {
            pen.BeginPath();
            pen.MoveTo(origin + new Vector2(x, y));
            pen.LineTo(origin + new Vector2(x + width, y));
            pen.LineTo(origin + new Vector2(x + width, y + height));
            pen.LineTo(origin + new Vector2(x, y + height));
            pen.ClosePath();
            if (solid)
            {
                pen.Fill();
            }
            else
            {
                pen.Stroke();
            }
        }
    }
}
