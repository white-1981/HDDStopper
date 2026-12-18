using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace HDDStopper.Views.Converters;

// Кривая от порта на краю компьютера к центру карточки: values = индекс строки, число строк, высота строки; parameter = ширина зазора.
// Порты стоят вокруг середины списка с шагом PortSpacing
public class DiskLinkConverter : IMultiValueConverter
{
    private const double PortSpacing = 24;

    // true — вместо кривой вернуть кружок в точке старта (у компьютера)
    public bool StartDot { get; set; }

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 3 || values[0] is not int index || values[1] is not int count || values[2] is not double height || height <= 0)
            return Geometry.Empty;

        var width = System.Convert.ToDouble(parameter, CultureInfo.InvariantCulture);
        var end = height / 2;
        var start = end + ((count - 1) / 2.0 - index) * (height - PortSpacing);

        if (StartDot)
        {
            var dot = new EllipseGeometry(new Point(0, start), 4, 4);
            dot.Freeze();
            return dot;
        }

        var figure = new PathFigure { StartPoint = new Point(0, start) };
        figure.Segments.Add(new BezierSegment(new Point(width / 2, start), new Point(width / 2, end), new Point(width, end), true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
