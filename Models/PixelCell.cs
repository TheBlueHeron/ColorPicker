using System.Windows.Media;
using System.Windows.Controls;

namespace ColorPicker.Models;

/// <summary>
/// Represents a sampled pixel.
/// </summary>
/// <param name="row">The row index</param>
/// <param name="col">The column index</param>
public class PixelCell(int row, int col) : Border
{
    /// <summary>
    /// Gets or sets the color of the sampled pixel.
    /// </summary>
    public Color Color { get; set; }

    /// <summary>
    /// Gets the row index
    /// </summary>
    public int Row => row;

    /// <summary>
    /// Gets the column index
    /// </summary>
    public int Col => col;
}