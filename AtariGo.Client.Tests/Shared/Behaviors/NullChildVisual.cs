using System.Windows.Media;

namespace AtariGo.Client.Tests.Shared.Behaviors;

internal sealed class NullChildVisual : Visual
{
    private readonly Visual _child;

    public NullChildVisual(Visual child)
    {
        ArgumentNullException.ThrowIfNull(child);
        _child = child;
    }

    protected override int VisualChildrenCount => 2;

    protected override Visual GetVisualChild(int index)
    {
        if (index == 1)
        {
            return null!;
        }
        if (index != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        return _child;
    }
}
