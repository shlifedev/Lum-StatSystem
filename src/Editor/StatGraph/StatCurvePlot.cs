#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Draws unit samples or signed first differences on shared axes.
/// </summary>
internal sealed class StatCurvePlot
{
    private static readonly Color CURRENT = new Color32(129, 228, 191, 255);
    private static readonly Color ORIGINAL = new Color32(202, 202, 202, 255);
    private static readonly Color GRID = new Color32(66, 66, 66, 255);
    private readonly VisualElement _root;
    private readonly Action<int> _pick;
    private readonly Label[] _x = new Label[11];
    private readonly Label[] _y = new Label[7];
    private readonly Label _marker;
    private double[] _values = [];
    private double[]? _original;
    private int _start;
    private int _index;
    private bool _gain;
    private double _min;
    private double _max;
    private double _tick;
    private float _left;
    private float _right;
    private float _bottom;
    private int Steps => _values.Length - 1;
    private float Spacing => (_right - _left) / Steps;

    internal StatCurvePlot(VisualElement root, Action<int> pick)
    {
        _root = root;
        _pick = pick;
        for (int i = 0; i < _x.Length; i++)
        {
            _x[i] = AddLabel();
        }
        for (int i = 0; i < _y.Length; i++)
        {
            _y[i] = AddLabel();
        }
        _marker = AddLabel();
        _marker.AddToClassList("marker");
        root.generateVisualContent += Draw;
        root.RegisterCallback<GeometryChangedEvent>(_ => Layout());
        root.RegisterCallback<PointerDownEvent>(evt =>
        {
            if (evt.button == 0)
            {
                root.CapturePointer(evt.pointerId);
                Pick(evt.localPosition.x);
            }
        });
        root.RegisterCallback<PointerMoveEvent>(evt =>
        {
            if (root.HasPointerCapture(evt.pointerId))
            {
                Pick(evt.localPosition.x);
            }
        });
        root.RegisterCallback<PointerUpEvent>(evt => root.ReleasePointer(evt.pointerId));
    }

    private Label AddLabel()
    {
        var label = new Label { pickingMode = PickingMode.Ignore };
        _root.Add(label);
        return label;
    }

    internal double Value(double[] series, int index) =>
        _gain ? series[index] - series[index - 1] : series[index];

    internal void SetSeries(int start, double[] values, double[]? original, bool gain)
    {
        _start = start;
        _values = values;
        _original = original;
        _gain = gain;
        _min = _max = gain ? 0 : values[0];
        Include(values);
        if (original != null)
        {
            Include(original);
        }
        double range = _max - _min;
        if (range <= 0)
        {
            range = Math.Max(1, Math.Abs(_min) * 0.01);
        }
        double unit = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(double.Epsilon, range / 5))));
        _tick = unit * (range <= 5 * unit ? 1 : range <= 10 * unit ? 2 : range <= 25 * unit ? 5 : 10);
        _min = Math.Floor(_min / _tick) * _tick;
        _max = Math.Max(_min + _tick, Math.Ceiling(_max / _tick) * _tick);
        Layout();
    }

    private void Include(double[] series)
    {
        for (int i = 1; i < series.Length; i++)
        {
            double value = Value(series, i);
            _min = Math.Min(_min, value);
            _max = Math.Max(_max, value);
        }
        if (!_gain)
        {
            _min = Math.Min(_min, series[0]);
            _max = Math.Max(_max, series[0]);
        }
    }

    private float X(int index) => _left + index * Spacing;
    private float Y(double value) => _bottom - (float)((value - _min) / (_max - _min) * (_bottom - 14));

    private void Pick(float x)
    {
        if (Steps > 0 && Spacing > 0)
        {
            _pick(Math.Clamp(Mathf.RoundToInt((x - _left) / Spacing), _gain ? 1 : 0, Steps));
        }
    }

    internal void Select(int index)
    {
        _index = index;
        Layout();
    }

    private void Layout()
    {
        if (Steps < 1 || _root.contentRect.width < 150 || _root.contentRect.height < 60)
        {
            return;
        }
        _left = Math.Max(43, 15 + 7 * Math.Max(_min.ToString("G6").Length, _max.ToString("G6").Length));
        float width = Math.Max(32, 10 + 7 * Math.Max(_start.ToString().Length, (_start + Steps).ToString().Length));
        _right = _root.contentRect.width - width / 2 - 12;
        _bottom = _root.contentRect.height - 29;
        int divisions = Math.Clamp((int)((_right - _left) / (width + 14)), 1, Math.Min(10, Steps));
        for (int i = 0; i < _x.Length; i++)
        {
            int step = (int)Math.Round((double)i * Steps / divisions);
            bool visible = i <= divisions && Math.Abs(step - _index) * Spacing > width;
            Place(_x[i], visible, _start + step, X(step), _bottom + 14, width);
        }
        for (int i = 0; i < _y.Length; i++)
        {
            double value = _min + i * _tick;
            Place(_y[i], value <= _max, value, _left / 2, Y(value), _left);
        }
        Place(_marker, true, _start + _index, X(_index), _bottom + 14, width);
        _root.MarkDirtyRepaint();
    }

    private static void Place(Label label, bool visible, double value, float x, float y, float width)
    {
        label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (!visible)
        {
            return;
        }
        label.text = value.ToString("G6");
        label.style.left = x - width / 2;
        label.style.top = y - 8;
        label.style.width = width;
    }

    private void Draw(MeshGenerationContext context)
    {
        if (Steps < 1 || _bottom < 30 || _right <= _left)
        {
            return;
        }
        Painter2D pen = context.painter2D;
        pen.lineCap = LineCap.Butt;
        for (int i = 0; i < _y.Length && _min + i * _tick <= _max; i++)
        {
            double value = _min + i * _tick;
            Line(_left, Y(value), _right, Y(value), value == 0 ? Color.gray : GRID, 1);
        }
        Line(X(_index), 7, X(_index), _bottom + 2, Color.gray, 1);
        if (_gain)
        {
            float width = Mathf.Clamp(Spacing * 0.4f, 0.6f, 10);
            for (int i = 1; i <= Steps; i++)
            {
                float x = X(i);
                if (_original != null)
                {
                    Line(x - width / 2, Y(0), x - width / 2, Y(Value(_original, i)), ORIGINAL, width);
                    x += width / 2;
                }
                Line(x, Y(0), x, Y(Value(_values, i)), CURRENT, width);
            }
            return;
        }
        pen.lineWidth = 2.5f;
        pen.strokeColor = CURRENT;
        pen.BeginPath();
        pen.MoveTo(new Vector2(_left, Y(_values[0])));
        for (int i = 1; i <= Steps; i++)
        {
            pen.LineTo(new Vector2(X(i), Y(_values[i - 1])));
            if (_values[i] != _values[i - 1])
            {
                pen.LineTo(new Vector2(X(i), Y(_values[i])));
            }
        }
        pen.Stroke();
        if (_original != null)
        {
            for (int i = 1; i <= Steps; i++)
            {
                float y = Y(_original[i - 1]);
                for (float x = X(i - 1); x < X(i); x += 8)
                {
                    Line(x, y, Math.Min(x + Math.Min(5, Spacing * 0.65f), X(i)), y, ORIGINAL, 1.5f);
                }
                Line(X(i), y, X(i), Y(_original[i]), ORIGINAL, 1.5f);
            }
            Dot(_original, ORIGINAL);
        }
        Dot(_values, CURRENT);

        void Dot(double[] series, Color color)
        {
            pen.BeginPath();
            pen.fillColor = color;
            pen.Arc(new Vector2(X(_index), Y(series[_index])), 4, Angle.Degrees(0), Angle.Degrees(360));
            pen.Fill();
        }

        void Line(float x, float y, float endX, float endY, Color color, float thickness)
        {
            if (x == endX && y == endY)
            {
                return;
            }
            pen.strokeColor = color;
            pen.lineWidth = thickness;
            pen.BeginPath();
            pen.MoveTo(new Vector2(x, y));
            pen.LineTo(new Vector2(endX, endY));
            pen.Stroke();
        }
    }
}
