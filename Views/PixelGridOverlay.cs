using System.Windows;
using System.Windows.Media;

namespace ColorPicker.Views;

/// <summary>
/// <see cref="FrameworkElement"/> that handles drawing of a uniform grid to separate the pixels.
/// </summary>
public sealed class PixelGridOverlay : FrameworkElement
{
    #region Objects and variables

    private static readonly SolidColorBrush mGridLineBrush = CreateGridLineBrush();

    private int mGridSize;
    private int? mSelectedRow;
    private int? mSelectedColumn;
    private Brush mSelectedCellBrush = Brushes.LightGreen;

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets the number of rows and columns.
    /// </summary>
    public int GridSize
    {
        get => mGridSize;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            mGridSize = value;
            InvalidateVisual();
        }
    }

    #endregion

    #region Methods and functions

    /// <summary>
    /// Creates a frozen brush for drawing lines.
    /// </summary>
    /// <returns>A <see cref="SolidColorBrush"/></returns>
    private static SolidColorBrush CreateGridLineBrush()
    {
        var brush = new SolidColorBrush(Color.FromArgb(128, 128, 128, 128));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Draws a one-color-wide outline around the specified grid cell.
    /// </summary>
    /// <param name="drawingContext">The drawing context used to render the cell outline</param>
    /// <param name="row">The zero-based index of the cell's row</param>
    /// <param name="column">The zero-based index of the cell's column</param>
    /// <param name="brush">The brush used to draw the outline</param>
    /// <param name="widthInPixels">The rendered width of the grid in physical pixels</param>
    /// <param name="heightInPixels">The rendered height of the grid in physical pixels</param>
    /// <param name="dpiScaleX">The horizontal DPI scale used to convert physical pixels to device-independent units</param>
    /// <param name="dpiScaleY">The vertical DPI scale used to convert physical pixels to device-independent units</param>
    /// <param name="thicknessInPixels">The thickness of the outline, in pixels</param>
    private void DrawCellOutline(DrawingContext drawingContext, int row, int column, Brush brush, int widthInPixels, int heightInPixels, double dpiScaleX, double dpiScaleY, int thicknessInPixels = 1)
    {
        var left = GetLineStart(column, widthInPixels) / dpiScaleX;
        var right = (GetLineStart(column + 1, widthInPixels) + 1) / dpiScaleX;
        var top = GetLineStart(row, heightInPixels) / dpiScaleY;
        var bottom = (GetLineStart(row + 1, heightInPixels) + 1) / dpiScaleY;
        var borderWidth = Math.Min(thicknessInPixels / dpiScaleX, (right - left) / 2);
        var borderHeight = Math.Min(thicknessInPixels / dpiScaleY, (bottom - top) / 2);

        drawingContext.DrawRectangle(brush, null, new Rect(left, top, right - left, borderHeight));
        drawingContext.DrawRectangle(brush, null, new Rect(left, bottom - borderHeight, right - left, borderHeight));
        drawingContext.DrawRectangle(brush, null, new Rect(left, top, borderWidth, bottom - top));
        drawingContext.DrawRectangle(brush, null, new Rect(right - borderWidth, top, borderWidth, bottom - top));
    }

    /// <summary>
    /// Gets a green <see cref="SolidColorBrush"/> that contrasts most with the given <see cref="Color"/>
    /// </summary>
    /// <param name="color"></param>
    /// <returns></returns>
    private static SolidColorBrush GetContrastingGreen(Color color)
    {
        var amount = 1.0 - GetRelativeLuminance(color);
        var dark = Colors.DarkGreen;
        var light = Colors.GreenYellow;
        static byte Interpolate(byte start, byte end, double amount) => (byte)Math.Round(start + (end - start) * amount);

        var brush = new SolidColorBrush(Color.FromRgb(Interpolate(dark.R, light.R, amount), Interpolate(dark.G, light.G, amount), Interpolate(dark.B, light.B, amount)));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Calculates the device-color position of a grid boundary for the specified grid index.
    /// </summary>
    /// <param name="index">The zero-based grid boundary index, from 0 through <see cref="GridSize"/></param>
    /// <param name="pixelExtent">The rendered width or height of the grid in physical pixels</param>
    /// <returns>The zero-based physical-color position of the grid boundary.</returns>
    private int GetLineStart(int index, int pixelExtent)
    {
        if (index == 0)
        {
            return 0;
        }
        if (index == mGridSize)
        {
            return pixelExtent - 1;
        }

        var boundary = index * pixelExtent / (double)mGridSize;
        return Math.Clamp((int)Math.Round(boundary - 0.5, MidpointRounding.AwayFromZero), 0, pixelExtent - 1);
    }

    /// <summary>
    /// Gets the relative luminance of the given color as a value between 0 (dark) and 1.0 (light).
    /// </summary>
    /// <param name="color">The <see cref="Color"/></param>
    /// <returns>The relative luminance</returns>
    private static double GetRelativeLuminance(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) + 0.0722 * Linearize(color.B);
    }

    /// <summary>
    /// Marks the cell at the provided row and column as the selected cell and invalidates this <see cref="FrameworkElement"/>.
    /// </summary>
    /// <param name="row">The index of the row</param>
    /// <param name="column">The index of the column</param>
    /// <param name="color">The color of the selected pixel</param>
    internal void SetSelectedCell(int? row, int? column, Color? color)
    {
        mSelectedRow = row;
        mSelectedColumn = column;
        mSelectedCellBrush = color is Color selectedColor ? GetContrastingGreen(selectedColor) : Brushes.LightGreen;
        InvalidateVisual();
    }

    #endregion

    #region Overrides

    /// <summary>
    /// Renders this <see cref="FrameworkElement"/>.
    /// </summary>
    /// <param name="drawingContext">The current <see cref="DrawingContext"/></param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (mGridSize == 0 || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        var widthInPixels = (int)Math.Round(ActualWidth * dpi.DpiScaleX);
        var heightInPixels = (int)Math.Round(ActualHeight * dpi.DpiScaleY);
        if (widthInPixels == 0 || heightInPixels == 0)
        {
            return;
        }

        var pixelWidth = 1.0 / dpi.DpiScaleX;
        var pixelHeight = 1.0 / dpi.DpiScaleY;

        for (var i = 0; i <= mGridSize; i++)
        {
            var x = GetLineStart(i, widthInPixels) / dpi.DpiScaleX;
            drawingContext.DrawRectangle(mGridLineBrush, null, new Rect(x, 0, pixelWidth, ActualHeight));

            var y = GetLineStart(i, heightInPixels) / dpi.DpiScaleY;
            drawingContext.DrawRectangle(mGridLineBrush, null, new Rect(0, y, ActualWidth, pixelHeight));
        }

        var center = mGridSize / 2;
        DrawCellOutline(drawingContext, center, center, Brushes.Red, widthInPixels, heightInPixels, dpi.DpiScaleX, dpi.DpiScaleY, 2);

        if (mSelectedRow is int row && mSelectedColumn is int column && row >= 0 && row < mGridSize && column >= 0 && column < mGridSize)
        {
            DrawCellOutline(drawingContext, row, column, mSelectedCellBrush, widthInPixels, heightInPixels, dpi.DpiScaleX, dpi.DpiScaleY, 2);
        }
    }

    #endregion
}