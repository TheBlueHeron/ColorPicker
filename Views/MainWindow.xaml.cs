using System.Drawing;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ColorPicker.Models;
using static ColorPicker.NativeMethods;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Size = System.Drawing.Size;

namespace ColorPicker.Views;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    #region Objects and variables

    private const int GRIDSIZE = 32;

    private readonly PixelCell[,] mCells = new PixelCell[GRIDSIZE, GRIDSIZE];
    private bool mIsFrozen;
    private PixelCell? mSelectedCell;
    private DispatcherTimer mTimer = null!;

    #endregion

    #region Construction

    /// <summary>
    /// Creates a new <see cref="MainWindow"/> and hooks into the mouse.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        mHookId = SetHook();
        InitializeGrid();
        StartSampling();
    }

    #endregion

    #region Private methods and functions

    /// <summary>
    /// Returns a screen capture of <see cref="GRIDSIZE"> pixels around the mouse's current location.
    /// </summary>
    /// <param name="x">The horizontal position</param>
    /// <param name="y">The vertical position</param>
    /// <param name="size">The size of the sample</param>
    /// <returns>A <see cref="Bitmap"/></returns>
    private static Bitmap CaptureArea(int x, int y, int size)
    {
        var bmp = new Bitmap(size, size);

        using (var g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(x, y, 0, 0, new Size(size, size));
        }
        return bmp;
    }

    /// <summary>
    /// Initializes the grid that will hold the sampled pixels.
    /// </summary>
    private void InitializeGrid()
    {
        for (var r = 0; r < GRIDSIZE; r++)
        {
            for (var c = 0; c < GRIDSIZE; c++)
            {
                var isCenter = r == 16 && c == 16;
                var cell = new PixelCell(r, c)
                {
                    BorderBrush = isCenter ? Brushes.Red : Brushes.Gray,
                    BorderThickness = isCenter ? new Thickness(0.8) : new Thickness(0.2)
                };

                cell.MouseRightButtonDown += Cell_Selected;

                mCells[r, c] = cell;
                PixelGrid.Children.Add(cell);
            }
        }
    }

    /// <summary>
    /// Starts sampling every 30 ms.
    /// </summary>
    private void StartSampling()
    {
        mTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(30)
        };
        mTimer.Tick += (_, __) => UpdateGrid();
        mTimer.Start();
    }

    /// <summary>
    /// Freezes and uynfreezes the captured sample when the user clicks the right mouse button.
    /// </summary>
    public void ToggleFreeze()
    {
        mIsFrozen = !mIsFrozen;
    }

    /// <summary>
    /// Updates the grid cells with the colors of the sampled pixels.
    /// </summary>
    private void UpdateGrid()
    {
        if (mIsFrozen)
        {
            return;
        }
        WipeSelection();
        GetCursorPos(out var p);

        var half = GRIDSIZE / 2;
        var size = GRIDSIZE;

        using var bmp = CaptureArea(p.X - half, p.Y - half, size);
        for (var r = 0; r < GRIDSIZE; r++)
        {
            for (var c = 0; c < GRIDSIZE; c++)
            {
                var px = bmp.GetPixel(c, r);
                var wpfColor = Color.FromRgb(px.R, px.G, px.B);
                var cell = mCells[r, c];

                cell.Background = new SolidColorBrush(wpfColor);
                cell.Color = wpfColor;
            }
        }
    }

    /// <summary>
    /// Restores the selected cell, if any and sets it to null.
    /// </summary>
    private void WipeSelection()
    {
        if (mSelectedCell != null) // wipe selection
        {
            var isCenter = mSelectedCell.Row == 16 && mSelectedCell.Col == 16;

            mSelectedCell.BorderBrush = isCenter ? Brushes.Red : Brushes.Gray;
            mSelectedCell.BorderThickness = isCenter ? new Thickness(0.8) : new Thickness(0.2);
            mSelectedCell = null;
        }
    }

    #endregion

    #region Events

    /// <summary>
    /// Updates the R, G, B and Hex values with the values of the selected mSelectedCell.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void Cell_Selected(object sender, MouseButtonEventArgs e)
    {
        if (!mIsFrozen)
        {
            return;
        }
        WipeSelection();
        mSelectedCell = (PixelCell)sender;

        mSelectedCell.BorderBrush = Brushes.Green;
        mSelectedCell.BorderThickness = new Thickness(1.0);
        RBox.Text = mSelectedCell.Color.R.ToString(null, null);
        GBox.Text = mSelectedCell.Color.G.ToString(null, null);
        BBox.Text = mSelectedCell.Color.B.ToString(null, null);
        HBox.Text = $"#{mSelectedCell.Color.R:X2}{mSelectedCell.Color.G:X2}{mSelectedCell.Color.B:X2}";
    }

    /// <summary>
    /// Disposes the <see cref="MainViewModel"/> and all cryptors when the window closes.
    /// </summary>
    protected override void OnClosed(EventArgs e)
    {
        UnhookWindowsHookEx(mHookId);
        base.OnClosed(e);
    }

    /// <summary>
    /// Applies the Desktop Window Manager theme based on the current system theme and excludes this window from capture.
    /// </summary>
    /// <param name="e">The <see cref="EventArgs"/></param>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        NativeMethods.ApplyTheme(this, App.IsSystemDark());
        NativeMethods.SetWindowIncludeInCapture(this, false);
    }

    #endregion
}