using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingColor = System.Drawing.Color;
using DrawingGraphics = System.Drawing.Graphics;
using DrawingImage = System.Drawing.Image;
using DrawingPen = System.Drawing.Pen;
using DrawingRectangle = System.Drawing.Rectangle;
using DrawingSolidBrush = System.Drawing.SolidBrush;
using MediaColor = System.Windows.Media.Color;
using MediaBrush = System.Windows.Media.Brush;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaFontFamily = System.Windows.Media.FontFamily;
using MediaPoint = System.Windows.Point;
using WpfPath = System.Windows.Shapes.Path;

namespace NetPet
{
    public static class PetAvatarGenerator
    {
        public static string GenerateCustomPetAvatar(string sourceImagePath, string outputPngPath)
        {
            if (string.IsNullOrWhiteSpace(sourceImagePath) || !File.Exists(sourceImagePath))
            {
                throw new FileNotFoundException("找不到选择的图片文件", sourceImagePath);
            }

            using (DrawingImage srcImg = DrawingImage.FromFile(sourceImagePath))
            {
                return RenderAvatarFromImage(srcImg, outputPngPath);
            }
        }

        public static bool SelfTestGenerate(string tempPngPath)
        {
            try
            {
                using (var dummy = new DrawingBitmap(120, 90, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (DrawingGraphics g = DrawingGraphics.FromImage(dummy))
                {
                    g.Clear(DrawingColor.FromArgb(255, 255, 190, 130));
                    using (var b = new DrawingSolidBrush(DrawingColor.FromArgb(255, 60, 40, 30)))
                    {
                        g.FillEllipse(b, 30, 25, 16, 16);
                        g.FillEllipse(b, 74, 25, 16, 16);
                    }
                    RenderAvatarFromImage(dummy, tempPngPath);
                }

                if (!File.Exists(tempPngPath))
                {
                    return false;
                }
                using (DrawingImage check = DrawingImage.FromFile(tempPngPath))
                {
                    return check.Width == 256 && check.Height == 256;
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPngPath))
                    {
                        File.Delete(tempPngPath);
                    }
                }
                catch
                {
                }
            }
        }

        private static string RenderAvatarFromImage(DrawingImage srcImg, string outputPngPath)
        {
            const int canvasSize = 256;
            int side = Math.Min(srcImg.Width, srcImg.Height);
            int srcX = Math.Max(0, (srcImg.Width - side) / 2);
            int srcY = Math.Max(0, (srcImg.Height - side) / 2);

            using (var square = new DrawingBitmap(canvasSize, canvasSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (DrawingGraphics sg = DrawingGraphics.FromImage(square))
                {
                    sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    sg.Clear(DrawingColor.Transparent);
                    sg.DrawImage(
                        srcImg,
                        new DrawingRectangle(0, 0, canvasSize, canvasSize),
                        new DrawingRectangle(srcX, srcY, side, side),
                        GraphicsUnit.Pixel);
                }

                bool hasAlphaCutout = DetectTransparentBorder(square);

                using (var finalBmp = new DrawingBitmap(canvasSize, canvasSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                using (DrawingGraphics fg = DrawingGraphics.FromImage(finalBmp))
                {
                    fg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    fg.SmoothingMode = SmoothingMode.AntiAlias;
                    fg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    fg.Clear(DrawingColor.Transparent);

                    using (var shadowBrush = new DrawingSolidBrush(DrawingColor.FromArgb(46, 0, 0, 0)))
                    {
                        fg.FillEllipse(shadowBrush, 32, 224, 192, 22);
                    }

                    // Slight warm & vibrance color matrix for cute Q-sticker look
                    var cm = new ColorMatrix(new float[][]
                    {
                        new float[] { 1.07f, 0f,    0f,    0f, 0f },
                        new float[] { 0f,    1.04f, 0f,    0f, 0f },
                        new float[] { 0f,    0f,    1.00f, 0f, 0f },
                        new float[] { 0f,    0f,    0f,    1f, 0f },
                        new float[] { 0.02f, 0.015f, 0.01f, 0f, 1f }
                    });

                    using (var imgAttr = new ImageAttributes())
                    {
                        imgAttr.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                        if (hasAlphaCutout)
                        {
                            fg.DrawImage(
                                square,
                                new DrawingRectangle(20, 16, 216, 216),
                                0, 0, canvasSize, canvasSize,
                                GraphicsUnit.Pixel,
                                imgAttr);
                        }
                        else
                        {
                            var circleRect = new DrawingRectangle(24, 18, 208, 208);

                            using (var outerGlow = new DrawingSolidBrush(DrawingColor.FromArgb(235, 255, 255, 255)))
                            {
                                fg.FillEllipse(outerGlow, 18, 12, 220, 220);
                            }

                            using (var clipPath = new GraphicsPath())
                            {
                                clipPath.AddEllipse(circleRect);
                                fg.SetClip(clipPath);
                                fg.DrawImage(
                                    square,
                                    circleRect,
                                    0, 0, canvasSize, canvasSize,
                                    GraphicsUnit.Pixel,
                                    imgAttr);

                                // Soft top glossy highlight arc
                                using (var glossBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                                    new DrawingRectangle(24, 18, 208, 95),
                                    DrawingColor.FromArgb(62, 255, 255, 255),
                                    DrawingColor.FromArgb(0, 255, 255, 255),
                                    LinearGradientMode.Vertical))
                                {
                                    fg.FillEllipse(glossBrush, 38, 20, 180, 90);
                                }
                                fg.ResetClip();
                            }

                            using (var rimPen = new DrawingPen(DrawingColor.FromArgb(220, 255, 240, 245), 3.5f))
                            {
                                fg.DrawEllipse(rimPen, circleRect);
                            }
                        }

                        // Cute tiny collar ribbon bow at bottom center
                        using (var bowBrush = new DrawingSolidBrush(DrawingColor.FromArgb(245, 255, 107, 138)))
                        using (var bowCenter = new DrawingSolidBrush(DrawingColor.FromArgb(255, 255, 215, 110)))
                        {
                            var leftWing = new System.Drawing.Point[]
                            {
                                new System.Drawing.Point(128, 222),
                                new System.Drawing.Point(108, 212),
                                new System.Drawing.Point(108, 232)
                            };
                            var rightWing = new System.Drawing.Point[]
                            {
                                new System.Drawing.Point(128, 222),
                                new System.Drawing.Point(148, 212),
                                new System.Drawing.Point(148, 232)
                            };
                            fg.FillPolygon(bowBrush, leftWing);
                            fg.FillPolygon(bowBrush, rightWing);
                            fg.FillEllipse(bowCenter, 122, 216, 12, 12);
                        }
                    }

                    string dir = System.IO.Path.GetDirectoryName(outputPngPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    finalBmp.Save(outputPngPath, ImageFormat.Png);
                }
            }

            return outputPngPath;
        }

        private static bool DetectTransparentBorder(DrawingBitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            int[][] pts = new int[][]
            {
                new int[] { 4, 4 }, new int[] { w / 2, 4 }, new int[] { w - 5, 4 },
                new int[] { 4, h / 2 }, new int[] { w - 5, h / 2 },
                new int[] { 4, h - 5 }, new int[] { w / 2, h - 5 }, new int[] { w - 5, h - 5 }
            };
            int transparentCount = 0;
            for (int i = 0; i < pts.Length; i++)
            {
                DrawingColor c = bmp.GetPixel(pts[i][0], pts[i][1]);
                if (c.A < 200)
                {
                    transparentCount++;
                }
            }
            return transparentCount >= 3;
        }
    }

    public class PetView
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct WIN32_POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out WIN32_POINT lpPoint);

        private class HeartParticle
        {
            public TextBlock Element;
            public TranslateTransform Translate;
            public ScaleTransform Scale;
            public bool Active;
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Age;
            public double Life;
        }

        public FrameworkElement RootElement { get; private set; }
        public Action OnSwitchToCardRequested { get; set; }
        public Action OnDragRequested { get; set; }

        private Window _hostWindow;
        private readonly DispatcherTimer _animTimer;

        private Border _bubbleBorder;
        private TextBlock _bubbleText;
        private Canvas _particleCanvas;
        private Grid _petHitArea;
        private Canvas _vectorStage;
        private Grid _spriteContainer;
        private System.Windows.Controls.Image _spriteImage;
        private Ellipse _alarmHaloEllipse;
        private Grid _customPhotoContainer;
        private System.Windows.Controls.Image _customPhotoImage;
        private Ellipse _customBlushLeft;
        private Ellipse _customBlushRight;
        private Border _backToCardBtn;
        private BitmapImage _normalSprite;
        private BitmapImage _happySprite;
        private bool _usingSprite;

        private Border _statusPillBorder;
        private SolidColorBrush _statusPillBg;
        private SolidColorBrush _statusPillFg;
        private SolidColorBrush _statusPillDotBrush;
        private TextBlock _statusPillText;

        // Body transforms
        private ScaleTransform _bodyScale;
        private RotateTransform _bodyRotate;
        private TranslateTransform _bodyTranslate;

        // Vector character elements
        private Canvas _earsBackCanvas;
        private Ellipse _bodyBase;
        private Ellipse _bellyPatch;
        private Ellipse _headBase;
        private Canvas _markingsCanvas;
        private Ellipse _blushLeft;
        private Ellipse _blushRight;
        private Canvas _openEyesGroup;
        private Canvas _happyEyesGroup;
        private Canvas _alarmEyesGroup;
        private TranslateTransform _leftPupilTranslate;
        private TranslateTransform _rightPupilTranslate;
        private WpfPath _mouthPath;
        private Ellipse _noseShape;

        private string _currentPreset = "cat";
        private string _customImagePath = string.Empty;
        private bool _isAlertState;

        // Interactive physics state
        private bool _isHovering;
        private bool _pendingDrag;
        private MediaPoint _dragStartScreen;
        private MediaPoint _lastStrokePos;
        private bool _hasLastStrokePos;
        private double _strokeAccum;
        private DateTime _pettingActiveUntilUtc = DateTime.MinValue;
        private DateTime _bubbleUntilUtc = DateTime.MinValue;
        private DateTime _lastHeartSpawnUtc = DateTime.MinValue;
        private double _clickBounceEnergy;
        private double _curEyeX;
        private double _curEyeY;
        private double _curTilt;
        private double _curLeanX;
        private double _curLeanY;
        private double _curScaleX = 1.0;
        private double _curScaleY = 1.0;
        private int _bubbleIndex;
        private readonly Random _rng = new Random();
        private readonly HeartParticle[] _hearts = new HeartParticle[6];

        private static readonly string[] PettingPhrases = new string[]
        {
            "好舒服~ ♥",
            "呼噜呼噜~",
            "蹭蹭你 ♥",
            "最喜欢你啦!",
            "再摸摸头~",
            "守护账号中 ✓"
        };

        private static readonly string[] ClickPhrases = new string[]
        {
            "喵~ 在这里!",
            "状态一切正常 ♥",
            "贴贴~ ✦",
            "防封护航中!"
        };

        public PetView()
        {
            BuildUi();
            _animTimer = new DispatcherTimer(DispatcherPriority.Render);
            _animTimer.Interval = TimeSpan.FromMilliseconds(50);
            _animTimer.Tick += OnAnimationTick;
            SetPreset("cat", string.Empty);
        }

        private void BuildUi()
        {
            var root = new Grid
            {
                Width = 178,
                Height = 204,
                Background = MediaBrushes.Transparent,
                Visibility = Visibility.Collapsed
            };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(138) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            root.PreviewMouseLeftButtonDown += OnPetRootPreviewMouseLeftButtonDown;

            // Row 0: Speech bubble
            _bubbleBorder = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(MediaColor.FromArgb(220, 18, 25, 39)),
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(120, 255, 255, 255)),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(9, 3, 9, 3),
                Opacity = 0.0,
                IsHitTestVisible = false
            };
            _bubbleText = new TextBlock
            {
                Text = "好舒服~ ♥",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = MediaBrushes.White
            };
            _bubbleBorder.Child = _bubbleText;
            Grid.SetRow(_bubbleBorder, 0);
            root.Children.Add(_bubbleBorder);

            // Row 1: Pet Stage
            _petHitArea = new Grid
            {
                Width = 148,
                Height = 136,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Background = MediaBrushes.Transparent,
                Cursor = Cursors.Hand
            };

            _petHitArea.MouseEnter += OnPetMouseEnter;
            _petHitArea.MouseLeave += OnPetMouseLeave;
            _petHitArea.MouseMove += OnPetMouseMove;
            _petHitArea.MouseLeftButtonDown += OnPetMouseLeftButtonDown;
            _petHitArea.MouseLeftButtonUp += OnPetMouseLeftButtonUp;

            _bodyScale = new ScaleTransform(1.0, 1.0);
            _bodyRotate = new RotateTransform(0.0);
            _bodyTranslate = new TranslateTransform(0.0, 0.0);
            var bodyTransforms = new TransformGroup();
            bodyTransforms.Children.Add(_bodyScale);
            bodyTransforms.Children.Add(_bodyRotate);
            bodyTransforms.Children.Add(_bodyTranslate);

            var petBodyHost = new Grid
            {
                Width = 140,
                Height = 132,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new MediaPoint(0.5, 0.72),
                RenderTransform = bodyTransforms
            };

            // Vector Pet Stage (fallback when PNG sprites are missing)
            _vectorStage = new Canvas
            {
                Width = 140,
                Height = 132
            };
            BuildVectorStage(_vectorStage);
            petBodyHost.Children.Add(_vectorStage);

            // High-res Chibi Sprite Stage
            _spriteContainer = new Grid
            {
                Width = 136,
                Height = 132,
                Visibility = Visibility.Collapsed
            };
            _alarmHaloEllipse = new Ellipse
            {
                Width = 122,
                Height = 122,
                Fill = new SolidColorBrush(MediaColor.FromArgb(120, 239, 68, 68)),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _spriteImage = new System.Windows.Controls.Image
            {
                Width = 134,
                Height = 130,
                Stretch = Stretch.Uniform
            };
            RenderOptions.SetBitmapScalingMode(_spriteImage, BitmapScalingMode.HighQuality);
            _spriteContainer.Children.Add(_alarmHaloEllipse);
            _spriteContainer.Children.Add(_spriteImage);
            petBodyHost.Children.Add(_spriteContainer);

            // Custom Photo Stage
            _customPhotoContainer = new Grid
            {
                Width = 132,
                Height = 132,
                Visibility = Visibility.Collapsed
            };
            _customPhotoImage = new System.Windows.Controls.Image
            {
                Width = 128,
                Height = 128,
                Stretch = Stretch.Uniform
            };
            _customBlushLeft = new Ellipse
            {
                Width = 18,
                Height = 10,
                Fill = new SolidColorBrush(MediaColor.FromArgb(165, 255, 110, 145)),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(24, 16, 0, 0),
                Opacity = 0.0,
                IsHitTestVisible = false
            };
            _customBlushRight = new Ellipse
            {
                Width = 18,
                Height = 10,
                Fill = new SolidColorBrush(MediaColor.FromArgb(165, 255, 110, 145)),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 16, 24, 0),
                Opacity = 0.0,
                IsHitTestVisible = false
            };
            _customPhotoContainer.Children.Add(_customPhotoImage);
            _customPhotoContainer.Children.Add(_customBlushLeft);
            _customPhotoContainer.Children.Add(_customBlushRight);
            petBodyHost.Children.Add(_customPhotoContainer);

            _petHitArea.Children.Add(petBodyHost);

            // Hover mini button to return to Card mode
            var cardIcon = new WpfPath
            {
                Width = 10,
                Height = 8,
                Stretch = Stretch.Uniform,
                Stroke = MediaBrushes.White,
                StrokeThickness = 1.4,
                Data = Geometry.Parse("M1,1 L11,1 L11,9 L1,9 Z M1,4 L11,4")
            };
            _backToCardBtn = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(11),
                Background = new SolidColorBrush(MediaColor.FromArgb(165, 18, 25, 39)),
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(110, 255, 255, 255)),
                BorderThickness = new Thickness(0.8),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 4, 2, 0),
                Opacity = 0.0,
                Cursor = Cursors.Hand,
                ToolTip = "切回监控卡片",
                Child = cardIcon
            };
            _backToCardBtn.MouseLeftButtonDown += (s, e) => { e.Handled = true; };
            _backToCardBtn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (OnSwitchToCardRequested != null)
                {
                    OnSwitchToCardRequested();
                }
            };
            _petHitArea.Children.Add(_backToCardBtn);

            Grid.SetRow(_petHitArea, 1);
            root.Children.Add(_petHitArea);

            // Particle Canvas across Row 0 + Row 1
            _particleCanvas = new Canvas
            {
                IsHitTestVisible = false
            };
            for (int i = 0; i < _hearts.Length; i++)
            {
                var tr = new TranslateTransform();
                var sc = new ScaleTransform(1.0, 1.0);
                var tg = new TransformGroup();
                tg.Children.Add(sc);
                tg.Children.Add(tr);

                var tb = new TextBlock
                {
                    Text = (i % 2 == 0) ? "♥" : "✦",
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = (i % 2 == 0)
                        ? new SolidColorBrush(MediaColor.FromRgb(255, 105, 145))
                        : new SolidColorBrush(MediaColor.FromRgb(253, 224, 71)),
                    Visibility = Visibility.Collapsed,
                    RenderTransformOrigin = new MediaPoint(0.5, 0.5),
                    RenderTransform = tg
                };
                _particleCanvas.Children.Add(tb);
                _hearts[i] = new HeartParticle
                {
                    Element = tb,
                    Translate = tr,
                    Scale = sc,
                    Active = false
                };
            }
            Grid.SetRow(_particleCanvas, 0);
            Grid.SetRowSpan(_particleCanvas, 2);
            root.Children.Add(_particleCanvas);

            // Row 2: Collar Status Pill
            _statusPillBg = new SolidColorBrush(MediaColor.FromArgb(195, 15, 23, 42));
            _statusPillFg = new SolidColorBrush(MediaColor.FromRgb(226, 232, 240));
            _statusPillDotBrush = new SolidColorBrush(MediaColor.FromRgb(52, 211, 153));
            _statusPillBorder = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 3, 0, 0),
                CornerRadius = new CornerRadius(10),
                Background = _statusPillBg,
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(85, 255, 255, 255)),
                BorderThickness = new Thickness(0.9),
                Padding = new Thickness(9, 3, 9, 3),
                Cursor = Cursors.Hand,
                ToolTip = "点击切回完整监控卡片"
            };
            _statusPillBorder.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (OnSwitchToCardRequested != null)
                {
                    OnSwitchToCardRequested();
                }
            };

            var pillStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            pillStack.Children.Add(new Ellipse
            {
                Width = 6.5,
                Height = 6.5,
                Fill = _statusPillDotBrush,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            _statusPillText = new TextBlock
            {
                Text = "检测中...",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = _statusPillFg
            };
            pillStack.Children.Add(_statusPillText);
            _statusPillBorder.Child = pillStack;
            Grid.SetRow(_statusPillBorder, 2);
            root.Children.Add(_statusPillBorder);

            RootElement = root;
        }

        private void BuildVectorStage(Canvas stage)
        {
            // Ground shadow
            var shadow = new Ellipse
            {
                Width = 86,
                Height = 14,
                Fill = new SolidColorBrush(MediaColor.FromArgb(55, 0, 0, 0))
            };
            Canvas.SetLeft(shadow, 27);
            Canvas.SetTop(shadow, 114);
            stage.Children.Add(shadow);

            // Ears behind head
            _earsBackCanvas = new Canvas { Width = 140, Height = 132 };
            stage.Children.Add(_earsBackCanvas);

            // Chubby body
            _bodyBase = new Ellipse
            {
                Width = 72,
                Height = 52,
                Stroke = new SolidColorBrush(MediaColor.FromArgb(55, 15, 23, 42)),
                StrokeThickness = 1.2
            };
            Canvas.SetLeft(_bodyBase, 34);
            Canvas.SetTop(_bodyBase, 72);
            stage.Children.Add(_bodyBase);

            _bellyPatch = new Ellipse
            {
                Width = 44,
                Height = 32
            };
            Canvas.SetLeft(_bellyPatch, 48);
            Canvas.SetTop(_bellyPatch, 84);
            stage.Children.Add(_bellyPatch);

            // Chubby head
            _headBase = new Ellipse
            {
                Width = 92,
                Height = 76,
                Stroke = new SolidColorBrush(MediaColor.FromArgb(55, 15, 23, 42)),
                StrokeThickness = 1.2
            };
            Canvas.SetLeft(_headBase, 24);
            Canvas.SetTop(_headBase, 24);
            stage.Children.Add(_headBase);

            // Preset-specific markings (stripes, cheeks, patches, collar bell)
            _markingsCanvas = new Canvas { Width = 140, Height = 132 };
            stage.Children.Add(_markingsCanvas);

            // Rosy cheeks
            _blushLeft = new Ellipse
            {
                Width = 14,
                Height = 8,
                Fill = new SolidColorBrush(MediaColor.FromArgb(145, 255, 115, 148)),
                Opacity = 0.5
            };
            Canvas.SetLeft(_blushLeft, 33);
            Canvas.SetTop(_blushLeft, 66);

            _blushRight = new Ellipse
            {
                Width = 14,
                Height = 8,
                Fill = new SolidColorBrush(MediaColor.FromArgb(145, 255, 115, 148)),
                Opacity = 0.5
            };
            Canvas.SetLeft(_blushRight, 93);
            Canvas.SetTop(_blushRight, 66);

            stage.Children.Add(_blushLeft);
            stage.Children.Add(_blushRight);

            // Open eyes with tracking pupils
            _openEyesGroup = new Canvas { Width = 140, Height = 132 };
            _leftPupilTranslate = new TranslateTransform();
            _rightPupilTranslate = new TranslateTransform();

            _openEyesGroup.Children.Add(BuildEye(44, 52, _leftPupilTranslate));
            _openEyesGroup.Children.Add(BuildEye(80, 52, _rightPupilTranslate));
            stage.Children.Add(_openEyesGroup);

            // Happy squinted eyes (^ ^)
            _happyEyesGroup = new Canvas { Width = 140, Height = 132, Visibility = Visibility.Collapsed };
            var hLeft = new WpfPath
            {
                Stroke = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59)),
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M44,61 Q51,52 58,61")
            };
            var hRight = new WpfPath
            {
                Stroke = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59)),
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M82,61 Q89,52 96,61")
            };
            _happyEyesGroup.Children.Add(hLeft);
            _happyEyesGroup.Children.Add(hRight);
            stage.Children.Add(_happyEyesGroup);

            // Alarmed eyes (> <) for CN red alert
            _alarmEyesGroup = new Canvas { Width = 140, Height = 132, Visibility = Visibility.Collapsed };
            var aLeft = new WpfPath
            {
                Stroke = new SolidColorBrush(MediaColor.FromRgb(185, 28, 28)),
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M45,54 L56,59 L45,64")
            };
            var aRight = new WpfPath
            {
                Stroke = new SolidColorBrush(MediaColor.FromRgb(185, 28, 28)),
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M95,54 L84,59 L95,64")
            };
            _alarmEyesGroup.Children.Add(aLeft);
            _alarmEyesGroup.Children.Add(aRight);
            stage.Children.Add(_alarmEyesGroup);

            // Nose & cute mouth
            _noseShape = new Ellipse
            {
                Width = 8,
                Height = 6,
                Fill = new SolidColorBrush(MediaColor.FromRgb(255, 118, 148))
            };
            Canvas.SetLeft(_noseShape, 66);
            Canvas.SetTop(_noseShape, 65);
            stage.Children.Add(_noseShape);

            _mouthPath = new WpfPath
            {
                Stroke = new SolidColorBrush(MediaColor.FromRgb(51, 65, 85)),
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M62,73 Q66,77 70,73 Q74,77 78,73")
            };
            stage.Children.Add(_mouthPath);
        }

        private static UIElement BuildEye(double left, double top, TranslateTransform pupilTransform)
        {
            var eyeSocket = new Grid
            {
                Width = 16,
                Height = 18
            };
            Canvas.SetLeft(eyeSocket, left);
            Canvas.SetTop(eyeSocket, top);

            var sclera = new Ellipse
            {
                Width = 16,
                Height = 18,
                Fill = MediaBrushes.White,
                Stroke = new SolidColorBrush(MediaColor.FromArgb(40, 15, 23, 42)),
                StrokeThickness = 0.8
            };
            eyeSocket.Children.Add(sclera);

            var pupilGrid = new Grid
            {
                Width = 10,
                Height = 11,
                RenderTransform = pupilTransform
            };
            var iris = new Ellipse
            {
                Width = 10,
                Height = 11,
                Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59))
            };
            var sparkle = new Ellipse
            {
                Width = 3.6,
                Height = 3.6,
                Fill = MediaBrushes.White,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(2, 2, 0, 0)
            };
            pupilGrid.Children.Add(iris);
            pupilGrid.Children.Add(sparkle);
            eyeSocket.Children.Add(pupilGrid);

            return eyeSocket;
        }

        private static BitmapImage LoadFrozenBitmap(string filePath)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(filePath, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        public void SetPreset(string presetKey, string customImagePath)
        {
            _currentPreset = string.IsNullOrWhiteSpace(presetKey) ? "cat" : presetKey.Trim().ToLowerInvariant();
            if (_currentPreset == "shiba")
            {
                _currentPreset = "corgi";
            }
            _customImagePath = customImagePath ?? string.Empty;
            _usingSprite = false;
            _normalSprite = null;
            _happySprite = null;

            if (_currentPreset == "custom" && !string.IsNullOrWhiteSpace(_customImagePath) && File.Exists(_customImagePath))
            {
                try
                {
                    _customPhotoImage.Source = LoadFrozenBitmap(_customImagePath);
                    _vectorStage.Visibility = Visibility.Collapsed;
                    _spriteContainer.Visibility = Visibility.Collapsed;
                    _customPhotoContainer.Visibility = Visibility.Visible;
                    return;
                }
                catch
                {
                    _currentPreset = "cat";
                }
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string petsDir = System.IO.Path.Combine(baseDir, "pets");
            string assetsPetsDir = System.IO.Path.Combine(baseDir, "assets", "pets");
            string normalPath = System.IO.Path.Combine(petsDir, _currentPreset + ".png");
            string happyPath = System.IO.Path.Combine(petsDir, _currentPreset + "_happy.png");
            if (!File.Exists(normalPath))
            {
                normalPath = System.IO.Path.Combine(assetsPetsDir, _currentPreset + ".png");
                happyPath = System.IO.Path.Combine(assetsPetsDir, _currentPreset + "_happy.png");
            }

            if (File.Exists(normalPath))
            {
                try
                {
                    _normalSprite = LoadFrozenBitmap(normalPath);
                    _happySprite = File.Exists(happyPath) ? LoadFrozenBitmap(happyPath) : _normalSprite;
                    _spriteImage.Source = _normalSprite;
                    _usingSprite = true;
                    _customPhotoContainer.Visibility = Visibility.Collapsed;
                    _vectorStage.Visibility = Visibility.Collapsed;
                    _spriteContainer.Visibility = Visibility.Visible;
                    UpdateEyeState();
                    return;
                }
                catch
                {
                    _usingSprite = false;
                }
            }

            _spriteContainer.Visibility = Visibility.Collapsed;
            _customPhotoContainer.Visibility = Visibility.Collapsed;
            _vectorStage.Visibility = Visibility.Visible;
            ApplyVectorPreset(_currentPreset);
        }

        private void ApplyVectorPreset(string preset)
        {
            _earsBackCanvas.Children.Clear();
            _markingsCanvas.Children.Clear();

            var outlineBrush = new SolidColorBrush(MediaColor.FromArgb(65, 30, 41, 59));

            if (preset == "shiba")
            {
                // Shiba Inu
                _headBase.Fill = new SolidColorBrush(MediaColor.FromRgb(242, 168, 78));
                _bodyBase.Fill = new SolidColorBrush(MediaColor.FromRgb(235, 155, 65));
                _bellyPatch.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 245, 228));
                _noseShape.Fill = new SolidColorBrush(MediaColor.FromRgb(45, 45, 55));

                AddTriangleEar(26, 36, 34, 8, 52, 27, MediaColor.FromRgb(228, 138, 48), MediaColor.FromRgb(255, 214, 198));
                AddTriangleEar(114, 36, 106, 8, 88, 27, MediaColor.FromRgb(228, 138, 48), MediaColor.FromRgb(255, 214, 198));

                // Cream lower cheeks
                var creamMask = new Ellipse
                {
                    Width = 76,
                    Height = 36,
                    Fill = new SolidColorBrush(MediaColor.FromRgb(255, 245, 228))
                };
                Canvas.SetLeft(creamMask, 32);
                Canvas.SetTop(creamMask, 60);
                _markingsCanvas.Children.Add(creamMask);

                // Eyebrow dots (maro)
                var dotL = new Ellipse { Width = 7, Height = 5, Fill = new SolidColorBrush(MediaColor.FromRgb(255, 245, 228)) };
                Canvas.SetLeft(dotL, 48); Canvas.SetTop(dotL, 44);
                var dotR = new Ellipse { Width = 7, Height = 5, Fill = new SolidColorBrush(MediaColor.FromRgb(255, 245, 228)) };
                Canvas.SetLeft(dotR, 85); Canvas.SetTop(dotR, 44);
                _markingsCanvas.Children.Add(dotL);
                _markingsCanvas.Children.Add(dotR);
            }
            else if (preset == "bunny")
            {
                // Cute Bunny
                _headBase.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 247, 244));
                _bodyBase.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 240, 238));
                _bellyPatch.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 218, 228));
                _noseShape.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 118, 148));

                // Long bunny ears
                var earL = new Ellipse { Width = 22, Height = 52, Fill = new SolidColorBrush(MediaColor.FromRgb(255, 245, 242)), Stroke = outlineBrush, StrokeThickness = 1.1 };
                Canvas.SetLeft(earL, 38); Canvas.SetTop(earL, -10);
                var earInL = new Ellipse { Width = 11, Height = 36, Fill = new SolidColorBrush(MediaColor.FromRgb(255, 178, 200)) };
                Canvas.SetLeft(earInL, 43.5); Canvas.SetTop(earInL, -2);

                var earR = new Ellipse { Width = 22, Height = 52, Fill = new SolidColorBrush(MediaColor.FromRgb(255, 245, 242)), Stroke = outlineBrush, StrokeThickness = 1.1 };
                Canvas.SetLeft(earR, 80); Canvas.SetTop(earR, -10);
                var earInR = new Ellipse { Width = 11, Height = 36, Fill = new SolidColorBrush(MediaColor.FromRgb(255, 178, 200)) };
                Canvas.SetLeft(earInR, 85.5); Canvas.SetTop(earInR, -2);

                _earsBackCanvas.Children.Add(earL);
                _earsBackCanvas.Children.Add(earInL);
                _earsBackCanvas.Children.Add(earR);
                _earsBackCanvas.Children.Add(earInR);
            }
            else if (preset == "panda")
            {
                // Panda
                _headBase.Fill = new SolidColorBrush(MediaColor.FromRgb(248, 250, 252));
                _bodyBase.Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59));
                _bellyPatch.Fill = new SolidColorBrush(MediaColor.FromRgb(248, 250, 252));
                _noseShape.Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59));

                var earL = new Ellipse { Width = 24, Height = 24, Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59)) };
                Canvas.SetLeft(earL, 24); Canvas.SetTop(earL, 14);
                var earR = new Ellipse { Width = 24, Height = 24, Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59)) };
                Canvas.SetLeft(earR, 92); Canvas.SetTop(earR, 14);
                _earsBackCanvas.Children.Add(earL);
                _earsBackCanvas.Children.Add(earR);

                // Panda eye patches
                var patchL = new Ellipse { Width = 24, Height = 22, Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59)), RenderTransform = new RotateTransform(-15, 12, 11) };
                Canvas.SetLeft(patchL, 40); Canvas.SetTop(patchL, 49);
                var patchR = new Ellipse { Width = 24, Height = 22, Fill = new SolidColorBrush(MediaColor.FromRgb(30, 41, 59)), RenderTransform = new RotateTransform(15, 12, 11) };
                Canvas.SetLeft(patchR, 76); Canvas.SetTop(patchR, 49);
                _markingsCanvas.Children.Add(patchL);
                _markingsCanvas.Children.Add(patchR);
            }
            else
            {
                // Default: Orange Tabby Cat
                _headBase.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 198, 132));
                _bodyBase.Fill = new SolidColorBrush(MediaColor.FromRgb(250, 182, 108));
                _bellyPatch.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 242, 222));
                _noseShape.Fill = new SolidColorBrush(MediaColor.FromRgb(255, 118, 148));

                AddTriangleEar(26, 36, 33, 6, 52, 27, MediaColor.FromRgb(245, 165, 86), MediaColor.FromRgb(255, 165, 190));
                AddTriangleEar(114, 36, 107, 6, 88, 27, MediaColor.FromRgb(245, 165, 86), MediaColor.FromRgb(255, 165, 190));

                // Forehead tabby stripes
                var stripeBrush = new SolidColorBrush(MediaColor.FromRgb(215, 118, 52));
                var st1 = new WpfPath { Stroke = stripeBrush, StrokeThickness = 2.6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M70,27 L70,38") };
                var st2 = new WpfPath { Stroke = stripeBrush, StrokeThickness = 2.3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M61,29 L63,37") };
                var st3 = new WpfPath { Stroke = stripeBrush, StrokeThickness = 2.3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M79,29 L77,37") };
                _markingsCanvas.Children.Add(st1);
                _markingsCanvas.Children.Add(st2);
                _markingsCanvas.Children.Add(st3);

                // Whiskers
                var whiskBrush = new SolidColorBrush(MediaColor.FromArgb(145, 120, 65, 30));
                _markingsCanvas.Children.Add(new WpfPath { Stroke = whiskBrush, StrokeThickness = 1.2, Data = Geometry.Parse("M20,63 L34,66 M18,70 L34,70 M106,66 L120,63 M106,70 L122,70") });
            }

            // Little collar bell/gem on chest
            var bell = new Ellipse
            {
                Width = 9,
                Height = 9,
                Fill = new SolidColorBrush(MediaColor.FromRgb(250, 204, 21)),
                Stroke = new SolidColorBrush(MediaColor.FromArgb(120, 120, 53, 15)),
                StrokeThickness = 0.8
            };
            Canvas.SetLeft(bell, 65.5);
            Canvas.SetTop(bell, 88);
            _markingsCanvas.Children.Add(bell);
        }

        private void AddTriangleEar(double x1, double y1, double x2, double y2, double x3, double y3, MediaColor outerColor, MediaColor innerColor)
        {
            var outer = new Polygon
            {
                Fill = new SolidColorBrush(outerColor),
                Stroke = new SolidColorBrush(MediaColor.FromArgb(55, 15, 23, 42)),
                StrokeThickness = 1.1,
                StrokeLineJoin = PenLineJoin.Round,
                Points = new PointCollection
                {
                    new MediaPoint(x1, y1),
                    new MediaPoint(x2, y2),
                    new MediaPoint(x3, y3)
                }
            };

            double cx = (x1 + x2 + x3) / 3.0;
            double cy = (y1 + y2 + y3) / 3.0;
            var inner = new Polygon
            {
                Fill = new SolidColorBrush(innerColor),
                Points = new PointCollection
                {
                    new MediaPoint(cx + (x1 - cx) * 0.55, cy + (y1 - cy) * 0.55),
                    new MediaPoint(cx + (x2 - cx) * 0.62, cy + (y2 - cy) * 0.62),
                    new MediaPoint(cx + (x3 - cx) * 0.55, cy + (y3 - cy) * 0.55)
                }
            };

            _earsBackCanvas.Children.Add(outer);
            _earsBackCanvas.Children.Add(inner);
        }

        public void UpdateNetworkStatus(bool isAlert, bool isWarning, bool isError, string pillText, string fullTooltip)
        {
            _isAlertState = isAlert;
            _statusPillText.Text = string.IsNullOrEmpty(pillText) ? "监控中" : pillText;
            _statusPillBorder.ToolTip = string.IsNullOrEmpty(fullTooltip) ? "点击或双击切回完整监控卡片" : (fullTooltip + "\n(双击或点击胶囊切回卡片)");

            if (isAlert)
            {
                _statusPillBg.Color = MediaColor.FromArgb(225, 185, 28, 28);
                _statusPillFg.Color = MediaColor.FromRgb(255, 255, 255);
                _statusPillDotBrush.Color = MediaColor.FromRgb(255, 80, 80);
                ShowBubble("⚠ 触发地理围栏！快检查代理!", 2200);
            }
            else if (isError || isWarning)
            {
                _statusPillBg.Color = MediaColor.FromArgb(215, 120, 65, 15);
                _statusPillFg.Color = MediaColor.FromRgb(254, 240, 138);
                _statusPillDotBrush.Color = MediaColor.FromRgb(251, 191, 36);
            }
            else
            {
                _statusPillBg.Color = MediaColor.FromArgb(195, 15, 23, 42);
                _statusPillFg.Color = MediaColor.FromRgb(209, 250, 229);
                _statusPillDotBrush.Color = MediaColor.FromRgb(52, 211, 153);
            }

            UpdateEyeState();
        }

        public void StartLoop(Window hostWindow)
        {
            _hostWindow = hostWindow;
            if (!_animTimer.IsEnabled)
            {
                _animTimer.Start();
            }
        }

        public void StopLoop()
        {
            if (_animTimer.IsEnabled)
            {
                _animTimer.Stop();
            }
        }

        private void OnPetMouseEnter(object sender, MouseEventArgs e)
        {
            _isHovering = true;
            _hasLastStrokePos = false;
            _backToCardBtn.Opacity = 0.92;
            UpdateEyeState();
        }

        private void OnPetMouseLeave(object sender, MouseEventArgs e)
        {
            _isHovering = false;
            _hasLastStrokePos = false;
            _backToCardBtn.Opacity = 0.0;
            UpdateEyeState();
        }

        private void OnPetRootPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                _pendingDrag = false;
                e.Handled = true;
                if (OnSwitchToCardRequested != null)
                {
                    OnSwitchToCardRequested();
                }
            }
        }

        private void OnPetMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                _pendingDrag = false;
                if (OnSwitchToCardRequested != null)
                {
                    OnSwitchToCardRequested();
                }
                return;
            }
            _pendingDrag = true;
            _dragStartScreen = _petHitArea.PointToScreen(e.GetPosition(_petHitArea));
        }

        private void OnPetMouseMove(object sender, MouseEventArgs e)
        {
            if (_pendingDrag && e.LeftButton == MouseButtonState.Pressed)
            {
                MediaPoint cur = _petHitArea.PointToScreen(e.GetPosition(_petHitArea));
                if (Math.Abs(cur.X - _dragStartScreen.X) >= 5 || Math.Abs(cur.Y - _dragStartScreen.Y) >= 5)
                {
                    _pendingDrag = false;
                    _hasLastStrokePos = false;
                    if (OnDragRequested != null)
                    {
                        OnDragRequested();
                    }
                    return;
                }
            }

            // Stroke petting detection
            MediaPoint pos = e.GetPosition(_petHitArea);
            if (!_hasLastStrokePos)
            {
                _lastStrokePos = pos;
                _hasLastStrokePos = true;
                return;
            }

            double dx = pos.X - _lastStrokePos.X;
            double dy = pos.Y - _lastStrokePos.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            _lastStrokePos = pos;

            if (dist > 1.0 && dist < 80.0)
            {
                _strokeAccum += dist;
                if (_strokeAccum >= 16.0)
                {
                    _strokeAccum = 0.0;
                    bool wasPetting = DateTime.UtcNow < _pettingActiveUntilUtc;
                    _pettingActiveUntilUtc = DateTime.UtcNow.AddMilliseconds(1050);

                    DateTime now = DateTime.UtcNow;
                    if ((now - _lastHeartSpawnUtc).TotalMilliseconds >= 180)
                    {
                        _lastHeartSpawnUtc = now;
                        SpawnHeart(pos.X + 12, pos.Y + 24);
                    }
                    if (!wasPetting && !_isAlertState)
                    {
                        ShowBubble(PickPettingPhrase(), 1500);
                        _bubbleIndex++;
                    }
                    UpdateEyeState();
                }
            }
        }

        private string PickPettingPhrase()
        {
            if (_currentPreset == "capybara")
            {
                string[] lines = new string[] { "佛系稳如老狗~", "顶稳橘子中 🍊", "心静自然纯净 ✓", "小鸭也在陪你~" };
                return lines[_bubbleIndex % lines.Length];
            }
            if (_currentPreset == "hamster")
            {
                string[] lines = new string[] { "咔嚓咔嚓嗑瓜子~", "腮帮子塞满啦~", "再摸摸小圆脸 ♥", "守护账号中 ✓" };
                return lines[_bubbleIndex % lines.Length];
            }
            if (_currentPreset == "corgi")
            {
                string[] lines = new string[] { "汪汪~ 摇屁股~", "贴贴蹭蹭 ♥", "小柯基冲鸭!", "守护账号中 ✓" };
                return lines[_bubbleIndex % lines.Length];
            }
            if (_currentPreset == "bunny")
            {
                string[] lines = new string[] { "胡萝卜分你一半~", "竖起耳朵听你哒~", "软绵绵贴贴 ♥", "守护账号中 ✓" };
                return lines[_bubbleIndex % lines.Length];
            }
            if (_currentPreset == "panda")
            {
                string[] lines = new string[] { "啃口竹子压压惊~", "卖萌守护中 ✓", "圆滚滚蹭蹭 ♥", "最喜欢你啦!" };
                return lines[_bubbleIndex % lines.Length];
            }
            return PettingPhrases[_bubbleIndex % PettingPhrases.Length];
        }

        private void OnPetMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_pendingDrag)
            {
                return;
            }
            _pendingDrag = false;

            _clickBounceEnergy = 1.0;
            _pettingActiveUntilUtc = DateTime.UtcNow.AddMilliseconds(850);
            MediaPoint pos = e.GetPosition(_petHitArea);
            SpawnHeart(pos.X + 6, pos.Y + 20);
            SpawnHeart(pos.X + 20, pos.Y + 14);
            if (!_isAlertState)
            {
                ShowBubble(ClickPhrases[_bubbleIndex % ClickPhrases.Length], 1400);
                _bubbleIndex++;
            }
            UpdateEyeState();
        }

        private void ShowBubble(string text, int durationMs)
        {
            _bubbleText.Text = text;
            _bubbleBorder.Opacity = 1.0;
            _bubbleUntilUtc = DateTime.UtcNow.AddMilliseconds(durationMs);
        }

        private void SpawnHeart(double x, double y)
        {
            for (int i = 0; i < _hearts.Length; i++)
            {
                if (!_hearts[i].Active)
                {
                    HeartParticle p = _hearts[i];
                    p.Active = true;
                    p.X = x + _rng.Next(-10, 11);
                    p.Y = y;
                    p.Vx = (_rng.NextDouble() - 0.5) * 1.4;
                    p.Vy = -1.6 - _rng.NextDouble() * 0.9;
                    p.Age = 0.0;
                    p.Life = 0.85 + _rng.NextDouble() * 0.35;
                    p.Translate.X = p.X;
                    p.Translate.Y = p.Y;
                    p.Scale.ScaleX = 0.9;
                    p.Scale.ScaleY = 0.9;
                    p.Element.Opacity = 1.0;
                    p.Element.Visibility = Visibility.Visible;
                    break;
                }
            }
        }

        private void UpdateEyeState()
        {
            bool pettingNow = DateTime.UtcNow < _pettingActiveUntilUtc;

            if (_currentPreset == "custom")
            {
                double bOp = pettingNow ? 0.9 : (_isHovering ? 0.5 : 0.0);
                _customBlushLeft.Opacity = bOp;
                _customBlushRight.Opacity = bOp;
                return;
            }

            if (_usingSprite)
            {
                _alarmHaloEllipse.Visibility = _isAlertState ? Visibility.Visible : Visibility.Collapsed;
                BitmapImage target = (pettingNow && !_isAlertState && _happySprite != null) ? _happySprite : _normalSprite;
                if (target != null && !object.ReferenceEquals(_spriteImage.Source, target))
                {
                    _spriteImage.Source = target;
                }
                return;
            }

            if (_isAlertState)
            {
                _openEyesGroup.Visibility = Visibility.Collapsed;
                _happyEyesGroup.Visibility = Visibility.Collapsed;
                _alarmEyesGroup.Visibility = Visibility.Visible;
                _blushLeft.Opacity = 0.2;
                _blushRight.Opacity = 0.2;
            }
            else if (pettingNow)
            {
                _openEyesGroup.Visibility = Visibility.Collapsed;
                _alarmEyesGroup.Visibility = Visibility.Collapsed;
                _happyEyesGroup.Visibility = Visibility.Visible;
                _blushLeft.Opacity = 0.95;
                _blushRight.Opacity = 0.95;
            }
            else
            {
                _happyEyesGroup.Visibility = Visibility.Collapsed;
                _alarmEyesGroup.Visibility = Visibility.Collapsed;
                _openEyesGroup.Visibility = Visibility.Visible;
                double bOp = _isHovering ? 0.8 : 0.45;
                _blushLeft.Opacity = bOp;
                _blushRight.Opacity = bOp;
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            if (_hostWindow == null || RootElement.Visibility != Visibility.Visible)
            {
                return;
            }

            DateTime nowUtc = DateTime.UtcNow;
            bool pettingNow = nowUtc < _pettingActiveUntilUtc;

            // Update speech bubble fade
            if (_bubbleBorder.Opacity > 0.0 && nowUtc > _bubbleUntilUtc)
            {
                double nextOp = _bubbleBorder.Opacity - 0.14;
                _bubbleBorder.Opacity = nextOp <= 0.02 ? 0.0 : nextOp;
            }

            // Update floating hearts
            bool anyParticles = false;
            for (int i = 0; i < _hearts.Length; i++)
            {
                HeartParticle p = _hearts[i];
                if (!p.Active)
                {
                    continue;
                }
                anyParticles = true;
                p.Age += 0.05;
                if (p.Age >= p.Life)
                {
                    p.Active = false;
                    p.Element.Visibility = Visibility.Collapsed;
                    continue;
                }
                p.X += p.Vx;
                p.Y += p.Vy;
                double progress = p.Age / p.Life;
                p.Translate.X = p.X;
                p.Translate.Y = p.Y;
                double sc = 0.9 + progress * 0.35;
                p.Scale.ScaleX = sc;
                p.Scale.ScaleY = sc;
                p.Element.Opacity = Math.Max(0.0, 1.0 - progress * progress);
            }

            // Query cursor position relative to pet center
            double targetEyeX = 0.0;
            double targetEyeY = 0.0;
            double targetTilt = 0.0;
            double targetLeanX = 0.0;
            double targetLeanY = 0.0;
            bool cursorNearby = false;

            WIN32_POINT pt;
            if (GetCursorPos(out pt))
            {
                MediaPoint dipCursor = new MediaPoint(pt.X, pt.Y);
                PresentationSource src = PresentationSource.FromVisual(_hostWindow);
                if (src != null && src.CompositionTarget != null)
                {
                    dipCursor = src.CompositionTarget.TransformFromDevice.Transform(dipCursor);
                }

                double centerX = _hostWindow.Left + (_hostWindow.ActualWidth > 0 ? _hostWindow.ActualWidth * 0.5 : 89.0);
                double centerY = _hostWindow.Top + 102.0;

                double dx = dipCursor.X - centerX;
                double dy = dipCursor.Y - centerY;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                if (dist <= 280.0 && dist > 1.0)
                {
                    cursorNearby = true;
                    double nx = dx / dist;
                    double ny = dy / dist;
                    double strength = Math.Min(1.0, dist / 85.0);

                    targetEyeX = nx * 4.2 * strength;
                    targetEyeY = ny * 3.0 * strength;
                    targetTilt = nx * 6.5 * strength;
                    targetLeanX = nx * 3.5 * strength;
                    targetLeanY = ny * 2.2 * strength;
                }
            }

            double targetScaleX = _isHovering ? 1.04 : 1.0;
            double targetScaleY = _isHovering ? 1.03 : 1.0;

            if (pettingNow)
            {
                double phase = nowUtc.Ticks / 10000000.0 * 11.0;
                targetTilt += Math.Sin(phase) * 5.2;
                targetScaleX = 1.07 + Math.Sin(phase * 1.3) * 0.035;
                targetScaleY = 0.94 - Math.Sin(phase * 1.3) * 0.035;
            }
            else if (_clickBounceEnergy > 0.02)
            {
                targetScaleX += _clickBounceEnergy * 0.12;
                targetScaleY -= _clickBounceEnergy * 0.10;
                targetLeanY -= _clickBounceEnergy * 6.0;
                _clickBounceEnergy *= 0.72;
            }
            else
            {
                _clickBounceEnergy = 0.0;
            }

            // Early exit when completely settled and idle (0 visual writes!)
            bool settled = !cursorNearby && !pettingNow && !_isHovering && !anyParticles &&
                _bubbleBorder.Opacity <= 0.0 &&
                Math.Abs(_curEyeX) < 0.04 && Math.Abs(_curEyeY) < 0.04 &&
                Math.Abs(_curTilt) < 0.06 &&
                Math.Abs(_curLeanX) < 0.04 && Math.Abs(_curLeanY) < 0.04 &&
                Math.Abs(_curScaleX - 1.0) < 0.005 && Math.Abs(_curScaleY - 1.0) < 0.005;

            if (settled)
            {
                UpdateEyeState();
                return;
            }

            // Smooth interpolation
            const double lerp = 0.28;
            _curEyeX += (targetEyeX - _curEyeX) * lerp;
            _curEyeY += (targetEyeY - _curEyeY) * lerp;
            _curTilt += (targetTilt - _curTilt) * lerp;
            _curLeanX += (targetLeanX - _curLeanX) * lerp;
            _curLeanY += (targetLeanY - _curLeanY) * lerp;
            _curScaleX += (targetScaleX - _curScaleX) * lerp;
            _curScaleY += (targetScaleY - _curScaleY) * lerp;

            _bodyRotate.Angle = _curTilt;
            _bodyTranslate.X = _curLeanX;
            _bodyTranslate.Y = _curLeanY;
            _bodyScale.ScaleX = _curScaleX;
            _bodyScale.ScaleY = _curScaleY;

            if (_currentPreset != "custom" && !_usingSprite)
            {
                _leftPupilTranslate.X = _curEyeX;
                _leftPupilTranslate.Y = _curEyeY;
                _rightPupilTranslate.X = _curEyeX;
                _rightPupilTranslate.Y = _curEyeY;
            }

            UpdateEyeState();
        }
    }
}
