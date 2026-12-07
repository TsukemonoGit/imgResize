using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ImgEditor.Controls;

/// <summary>
/// 中央固定のトリミング枠と、その背後でパン / ズームする画像を描画する。
/// 位置は画像内の正規化座標で保持するため、ウィンドウサイズや比率変更後も再計算できる。
/// </summary>
public sealed class CropEditor : FrameworkElement
{
    private const double FrameMarginRatio = 0.10;
    private const double MaxZoom = 10d;
    private const double ZoomStep = 1.1d;

    // 四隅ドラッグで比率を変えるときの下限・上限。
    // 極端な比率になると枠が線状になり操作できなくなるため、実用範囲に収める。
    private const double MinFrameHalfSize = 8d;
    private const double MinAspectRatio = 0.1d;
    private const double MaxAspectRatio = 10d;
    private const double HandleHitSize = 16d;

    private enum ResizeHandle
    {
        None,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
    }

    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(ImageSource),
        typeof(CropEditor),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualPropertyChanged));

    public static readonly DependencyProperty AspectRatioProperty = DependencyProperty.Register(
        nameof(AspectRatio),
        typeof(double),
        typeof(CropEditor),
        new FrameworkPropertyMetadata(16d / 9d, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualPropertyChanged));

    private double _zoom = 1d;
    private double _centerX = 0.5d;
    private double _centerY = 0.5d;
    private bool _dragging;
    private Point _lastMousePosition;
    private bool _suppressViewChanged;

    private ResizeHandle _resizeHandle;
    private Point _resizeStartPosition;
    private double _resizeStartHalfWidth;
    private double _resizeStartHalfHeight;

    public CropEditor()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = Cursors.Hand;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    /// <summary>画像の位置・ズームがユーザー操作で変化したときに発生する。</summary>
    public event EventHandler? ViewChanged;

    /// <summary>四隅ドラッグ中に比率（幅 / 高さ）が変化したときに発生する。</summary>
    public event EventHandler<double>? RatioChanged;

    /// <summary>四隅ドラッグが終了したときに発生する。設定の保存など、確定処理に使う。</summary>
    public event EventHandler? RatioChangeCompleted;

    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public double AspectRatio
    {
        get => (double)GetValue(AspectRatioProperty);
        set => SetValue(AspectRatioProperty, value);
    }

    public string FrameLabel { get; set; } = string.Empty;

    /// <summary>
    /// カスタム比率を選択しているときだけ true にする。
    /// プリセット比率では四隅ドラッグを無効にし、比率の意図しない変更を防ぐ。
    /// </summary>
    public bool IsRatioAdjustable { get; set; }

    public double Zoom => _zoom;

    public double CenterX => _centerX;

    public double CenterY => _centerY;

    public void SetViewState(double zoom, double centerX, double centerY)
    {
        _suppressViewChanged = true;
        try
        {
            _zoom = Math.Clamp(zoom, 1d, MaxZoom);
            _centerX = centerX;
            _centerY = centerY;
            ClampCenter();
            InvalidateVisual();
        }
        finally
        {
            _suppressViewChanged = false;
        }
    }

    public void ResetView()
    {
        _zoom = 1d;
        _centerX = 0.5d;
        _centerY = 0.5d;
        ClampCenter();
        InvalidateVisual();
        RaiseViewChanged();
    }

    public void ZoomIn() => ZoomAt(FrameCenter(), ZoomStep);

    public void ZoomOut() => ZoomAt(FrameCenter(), 1d / ZoomStep);

    /// <summary>枠内の切り抜き範囲を画像内の正規化座標（0〜1）で返す。</summary>
    public Rect GetCropRectNormalized()
    {
        if (Source is null)
        {
            return new Rect(0, 0, 1, 1);
        }

        var frame = GetFrameRect();
        var image = GetImageRect(frame);
        if (image.Width <= 0 || image.Height <= 0)
        {
            return new Rect(0, 0, 1, 1);
        }

        var x = (frame.X - image.X) / image.Width;
        var y = (frame.Y - image.Y) / image.Height;
        var width = frame.Width / image.Width;
        var height = frame.Height / image.Height;

        width = Math.Clamp(width, 0d, 1d);
        height = Math.Clamp(height, 0d, 1d);
        x = Math.Clamp(x, 0d, 1d - width);
        y = Math.Clamp(y, 0d, 1d - height);
        return new Rect(x, y, width, height);
    }

    public Int32Rect GetCropRectPixels(int imageWidth, int imageHeight)
    {
        var normalized = GetCropRectNormalized();
        var x = Math.Clamp(Round(normalized.X * imageWidth), 0, Math.Max(0, imageWidth - 1));
        var y = Math.Clamp(Round(normalized.Y * imageHeight), 0, Math.Max(0, imageHeight - 1));
        var width = Math.Max(1, Round(normalized.Width * imageWidth));
        var height = Math.Max(1, Round(normalized.Height * imageHeight));
        width = Math.Min(width, imageWidth - x);
        height = Math.Min(height, imageHeight - y);
        return new Int32Rect(x, y, width, height);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        drawingContext.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x3C, 0x40, 0x43)), null, bounds);

        if (Source is null || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var frame = GetFrameRect();
        var image = GetImageRect(frame);
        if (frame.Width <= 0 || frame.Height <= 0)
        {
            return;
        }

        drawingContext.DrawImage(Source, image);

        // 枠外を半透明の黒で覆う。
        var maskBrush = new SolidColorBrush(Color.FromArgb(140, 0, 0, 0));
        maskBrush.Freeze();
        drawingContext.DrawRectangle(maskBrush, null, new Rect(0, 0, ActualWidth, frame.Top));
        drawingContext.DrawRectangle(maskBrush, null, new Rect(0, frame.Bottom, ActualWidth, Math.Max(0, ActualHeight - frame.Bottom)));
        drawingContext.DrawRectangle(maskBrush, null, new Rect(0, frame.Top, frame.Left, frame.Height));
        drawingContext.DrawRectangle(maskBrush, null, new Rect(frame.Right, frame.Top, Math.Max(0, ActualWidth - frame.Right), frame.Height));

        // 3分割ガイド。
        var guidePen = new Pen(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 1);
        guidePen.Freeze();
        drawingContext.DrawLine(guidePen, new Point(frame.Left + frame.Width / 3, frame.Top), new Point(frame.Left + frame.Width / 3, frame.Bottom));
        drawingContext.DrawLine(guidePen, new Point(frame.Left + frame.Width * 2 / 3, frame.Top), new Point(frame.Left + frame.Width * 2 / 3, frame.Bottom));
        drawingContext.DrawLine(guidePen, new Point(frame.Left, frame.Top + frame.Height / 3), new Point(frame.Right, frame.Top + frame.Height / 3));
        drawingContext.DrawLine(guidePen, new Point(frame.Left, frame.Top + frame.Height * 2 / 3), new Point(frame.Right, frame.Top + frame.Height * 2 / 3));

        var frameBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x5C, 0x5C));
        frameBrush.Freeze();
        var framePen = new Pen(frameBrush, 2);
        framePen.Freeze();
        drawingContext.DrawRectangle(null, framePen, frame);

        // 四隅のハンドル。
        var handleFill = Brushes.White;
        var handlePen = new Pen(frameBrush, 1);
        handlePen.Freeze();
        const double handleSize = 8;
        foreach (var point in new[]
                 {
                     new Point(frame.Left, frame.Top),
                     new Point(frame.Right, frame.Top),
                     new Point(frame.Left, frame.Bottom),
                     new Point(frame.Right, frame.Bottom),
                 })
        {
            drawingContext.DrawRectangle(
                handleFill,
                handlePen,
                new Rect(point.X - handleSize / 2, point.Y - handleSize / 2, handleSize, handleSize));
        }

        DrawFrameLabel(drawingContext, frame);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!IsEnabled)
        {
            return;
        }

        Focus();

        if (e.ClickCount == 2)
        {
            CancelResize();
            ResetView();
            e.Handled = true;
            return;
        }

        var position = e.GetPosition(this);
        var handle = HitTestHandle(position);
        if (handle != ResizeHandle.None)
        {
            StartResize(handle, position);
            e.Handled = true;
            return;
        }

        _dragging = true;
        _lastMousePosition = position;
        CaptureMouse();
        Cursor = Cursors.SizeAll;
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_resizeHandle != ResizeHandle.None && IsMouseCaptured)
        {
            UpdateResize(e.GetPosition(this));
            e.Handled = true;
            return;
        }

        if (_dragging && IsMouseCaptured)
        {
            var position = e.GetPosition(this);
            var delta = position - _lastMousePosition;
            _lastMousePosition = position;
            PanByScreen(delta.X, delta.Y);
            e.Handled = true;
            return;
        }

        UpdateCursor(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        if (_resizeHandle != ResizeHandle.None)
        {
            // 先にハンドルを解除し、ReleaseMouseCapture 経由の OnLostMouseCapture で
            // RatioChangeCompleted が二重に発生しないようにする。
            _resizeHandle = ResizeHandle.None;
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }

            Cursor = Cursors.Hand;
            RatioChangeCompleted?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
            return;
        }

        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        ReleaseMouseCapture();
        Cursor = Cursors.Hand;
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        if (_resizeHandle != ResizeHandle.None)
        {
            _resizeHandle = ResizeHandle.None;
            Cursor = Cursors.Hand;
            RatioChangeCompleted?.Invoke(this, EventArgs.Empty);
        }

        _dragging = false;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!IsEnabled)
        {
            return;
        }

        var factor = Math.Pow(ZoomStep, e.Delta / 120d);
        ZoomAt(e.GetPosition(this), factor);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!IsEnabled || Source is null)
        {
            return;
        }

        var step = (e.KeyboardDevice.Modifiers & ModifierKeys.Shift) != 0 ? 10d : 1d;

        switch (e.Key)
        {
            case Key.Left:
                PanByScreen(-step, 0);
                e.Handled = true;
                break;
            case Key.Right:
                PanByScreen(step, 0);
                e.Handled = true;
                break;
            case Key.Up:
                PanByScreen(0, -step);
                e.Handled = true;
                break;
            case Key.Down:
                PanByScreen(0, step);
                e.Handled = true;
                break;
            case Key.Add:
            case Key.OemPlus:
                ZoomAt(FrameCenter(), ZoomStep);
                e.Handled = true;
                break;
            case Key.Subtract:
            case Key.OemMinus:
                ZoomAt(FrameCenter(), 1d / ZoomStep);
                e.Handled = true;
                break;
        }
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((CropEditor)d).InvalidateVisual();
    }

    private void StartResize(ResizeHandle handle, Point position)
    {
        var frame = GetFrameRect();
        _resizeHandle = handle;
        _resizeStartPosition = position;
        _resizeStartHalfWidth = Math.Max(MinFrameHalfSize, frame.Width / 2d);
        _resizeStartHalfHeight = Math.Max(MinFrameHalfSize, frame.Height / 2d);
        _dragging = false;

        if (!CaptureMouse())
        {
            // マウスキャプチャに失敗した場合はドラッグを開始しない。
            _resizeHandle = ResizeHandle.None;
            Cursor = Cursors.Hand;
            return;
        }

        Cursor = GetResizeCursor(handle);
    }

    private void UpdateResize(Point position)
    {
        var delta = position - _resizeStartPosition;

        // 掴んだ角から外向きの移動量を正とする。左右・上下で符号が反転する。
        var widthDelta = _resizeHandle is ResizeHandle.TopLeft or ResizeHandle.BottomLeft
            ? -delta.X
            : delta.X;
        var heightDelta = _resizeHandle is ResizeHandle.TopLeft or ResizeHandle.TopRight
            ? -delta.Y
            : delta.Y;

        var halfWidth = Math.Max(MinFrameHalfSize, _resizeStartHalfWidth + widthDelta);
        var halfHeight = Math.Max(MinFrameHalfSize, _resizeStartHalfHeight + heightDelta);
        var ratio = Math.Clamp(halfWidth / halfHeight, MinAspectRatio, MaxAspectRatio);

        if (!double.IsFinite(ratio) || Math.Abs(ratio - AspectRatio) < 1e-6)
        {
            return;
        }

        // 枠サイズは比率から自動計算されるため、ここでは比率だけを更新する。
        AspectRatio = ratio;
        RatioChanged?.Invoke(this, ratio);
    }

    private void CancelResize()
    {
        if (_resizeHandle == ResizeHandle.None)
        {
            return;
        }

        _resizeHandle = ResizeHandle.None;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        Cursor = Cursors.Hand;
    }

    private ResizeHandle HitTestHandle(Point position)
    {
        if (!IsRatioAdjustable || Source is null)
        {
            return ResizeHandle.None;
        }

        var frame = GetFrameRect();
        if (frame.IsEmpty)
        {
            return ResizeHandle.None;
        }

        var half = HandleHitSize / 2d;
        if (IsNear(position, frame.Left, frame.Top, half))
        {
            return ResizeHandle.TopLeft;
        }

        if (IsNear(position, frame.Right, frame.Top, half))
        {
            return ResizeHandle.TopRight;
        }

        if (IsNear(position, frame.Left, frame.Bottom, half))
        {
            return ResizeHandle.BottomLeft;
        }

        if (IsNear(position, frame.Right, frame.Bottom, half))
        {
            return ResizeHandle.BottomRight;
        }

        return ResizeHandle.None;
    }

    private void UpdateCursor(Point position)
    {
        Cursor = GetResizeCursor(HitTestHandle(position));
    }

    private static Cursor GetResizeCursor(ResizeHandle handle)
    {
        return handle switch
        {
            ResizeHandle.TopLeft or ResizeHandle.BottomRight => Cursors.SizeNWSE,
            ResizeHandle.TopRight or ResizeHandle.BottomLeft => Cursors.SizeNESW,
            _ => Cursors.Hand,
        };
    }

    private static bool IsNear(Point position, double x, double y, double half)
    {
        return Math.Abs(position.X - x) <= half && Math.Abs(position.Y - y) <= half;
    }

    private Rect GetFrameRect()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return Rect.Empty;
        }

        var ratio = AspectRatio;
        if (!double.IsFinite(ratio) || ratio <= 0)
        {
            ratio = 1d;
        }

        var maxWidth = ActualWidth * (1d - FrameMarginRatio * 2);
        var maxHeight = ActualHeight * (1d - FrameMarginRatio * 2);
        var width = maxWidth;
        var height = width / ratio;
        if (height > maxHeight)
        {
            height = maxHeight;
            width = height * ratio;
        }

        width = Math.Max(1d, width);
        height = Math.Max(1d, height);
        return new Rect((ActualWidth - width) / 2, (ActualHeight - height) / 2, width, height);
    }

    private Rect GetImageRect(Rect frame)
    {
        if (Source is null)
        {
            return Rect.Empty;
        }

        var imageWidth = Source.Width;
        var imageHeight = Source.Height;
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            return Rect.Empty;
        }

        var scale = GetScale(frame);
        return new Rect(
            frame.X + frame.Width / 2 - _centerX * imageWidth * scale,
            frame.Y + frame.Height / 2 - _centerY * imageHeight * scale,
            imageWidth * scale,
            imageHeight * scale);
    }

    private double GetScale(Rect frame)
    {
        if (Source is null || Source.Width <= 0 || Source.Height <= 0)
        {
            return 1d;
        }

        var coverScale = Math.Max(frame.Width / Source.Width, frame.Height / Source.Height);
        return coverScale * _zoom;
    }

    private void ClampCenter()
    {
        if (Source is null || Source.Width <= 0 || Source.Height <= 0)
        {
            _centerX = Math.Clamp(_centerX, 0d, 1d);
            _centerY = Math.Clamp(_centerY, 0d, 1d);
            return;
        }

        _zoom = Math.Clamp(_zoom, 1d, MaxZoom);

        var frame = GetFrameRect();
        if (frame.IsEmpty)
        {
            return;
        }

        var scale = GetScale(frame);
        var halfWidth = frame.Width / (2d * scale * Source.Width);
        var halfHeight = frame.Height / (2d * scale * Source.Height);

        _centerX = halfWidth >= 0.5d ? 0.5d : Math.Clamp(_centerX, halfWidth, 1d - halfWidth);
        _centerY = halfHeight >= 0.5d ? 0.5d : Math.Clamp(_centerY, halfHeight, 1d - halfHeight);
    }

    private void PanByScreen(double deltaX, double deltaY)
    {
        if (Source is null || Source.Width <= 0 || Source.Height <= 0)
        {
            return;
        }

        var frame = GetFrameRect();
        var scale = GetScale(frame);
        _centerX -= deltaX / (Source.Width * scale);
        _centerY -= deltaY / (Source.Height * scale);
        ClampCenter();
        InvalidateVisual();
        RaiseViewChanged();
    }

    private void ZoomAt(Point anchor, double factor)
    {
        if (Source is null || Source.Width <= 0 || Source.Height <= 0)
        {
            return;
        }

        var newZoom = Math.Clamp(_zoom * factor, 1d, MaxZoom);
        if (Math.Abs(newZoom - _zoom) < 1e-6)
        {
            return;
        }

        var frame = GetFrameRect();
        var image = GetImageRect(frame);
        if (image.Width <= 0 || image.Height <= 0)
        {
            return;
        }

        var anchorX = Math.Clamp((anchor.X - image.X) / image.Width, 0d, 1d);
        var anchorY = Math.Clamp((anchor.Y - image.Y) / image.Height, 0d, 1d);

        _zoom = newZoom;
        var newScale = GetScale(frame);
        var frameCenter = FrameCenter();
        _centerX = anchorX - (anchor.X - frameCenter.X) / (Source.Width * newScale);
        _centerY = anchorY - (anchor.Y - frameCenter.Y) / (Source.Height * newScale);
        ClampCenter();
        InvalidateVisual();
        RaiseViewChanged();
    }

    private Point FrameCenter()
    {
        var frame = GetFrameRect();
        return frame.IsEmpty ? new Point(ActualWidth / 2, ActualHeight / 2) : new Point(frame.X + frame.Width / 2, frame.Y + frame.Height / 2);
    }

    private void RaiseViewChanged()
    {
        if (!_suppressViewChanged)
        {
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void DrawFrameLabel(DrawingContext drawingContext, Rect frame)
    {
        if (string.IsNullOrWhiteSpace(FrameLabel))
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var text = new FormattedText(
            FrameLabel,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI"),
            10,
            Brushes.White,
            dpi);

        var background = new SolidColorBrush(Color.FromArgb(180, 0x20, 0x21, 0x24));
        background.Freeze();
        var labelRect = new Rect(
            frame.Right - text.Width - 18,
            frame.Bottom - text.Height - 14,
            text.Width + 10,
            text.Height + 6);
        drawingContext.DrawRoundedRectangle(background, null, labelRect, 2, 2);
        drawingContext.DrawText(text, new Point(labelRect.X + 5, labelRect.Y + 3));
    }

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
