using System.Windows;
using System.Windows.Media;

namespace Siamak.App.Rendering;

/// <summary>
/// Draws the cat scene scaled to fit the element. Only the painted pixels are hit-testable,
/// so clicks on the transparent parts of the window fall through to the apps underneath.
/// </summary>
internal sealed class CatView : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        var box = StaticCatPainter.ViewBox;
        var scale = Math.Min(ActualWidth / box.Width, ActualHeight / box.Height);
        if (scale <= 0 || double.IsNaN(scale)) return;

        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, -box.X * scale, -box.Y * scale));
        StaticCatPainter.Draw(dc);
        dc.Pop();
    }
}
