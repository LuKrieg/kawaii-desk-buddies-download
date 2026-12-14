using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace KawaiiCompanion
{
    public class BoxWindow : Window
    {
        private class BoxVisualElement : FrameworkElement
        {
            private readonly BoxWindow _owner;

            public BoxVisualElement(BoxWindow owner)
            {
                _owner = owner;
                Width = 84;
                Height = 84;
                Cursor = Cursors.Hand;
            }

            protected override void OnRender(DrawingContext dc)
            {
                KawaiiArt.DrawKawaiiBox(
                    dc,
                    ActualWidth * 0.5,
                    ActualHeight * 0.54,
                    _owner._lidOpenProgress,
                    _owner._isHovered,
                    _owner._effects.IsBlowingBubbles);
            }
        }

        private class SnackIconElement : FrameworkElement
        {
            private readonly SnackType _snack;

            public SnackIconElement(SnackType snack)
            {
                _snack = snack;
                Width = 28;
                Height = 28;
                IsHitTestVisible = false;
            }

            protected override void OnRender(DrawingContext dc)
            {
                KawaiiArt.DrawSnack(dc, _snack, ActualWidth * 0.5, ActualHeight * 0.54, 0.78, 1.0);
            }
        }

        private class MiniBubbleIconElement : FrameworkElement
        {
            public MiniBubbleIconElement()
            {
                Width = 24;
                Height = 24;
                IsHitTestVisible = false;
            }

            protected override void OnRender(DrawingContext dc)
            {
                KawaiiArt.DrawSoapBubble(dc, BubbleShape.Circle, 8, 13, 6.2, 0, 1.0, KawaiiArt.BubblePalette[1], 0.95);
                KawaiiArt.DrawSoapBubble(dc, BubbleShape.Star, 17, 8, 5.2, 12, 1.0, KawaiiArt.BubblePalette[4], 0.95);
                KawaiiArt.DrawSoapBubble(dc, BubbleShape.Heart, 16, 17, 4.6, -10, 1.0, KawaiiArt.BubblePalette[0], 0.95);
            }
        }

        private class MiniHeartIconElement : FrameworkElement
        {
            public MiniHeartIconElement()
            {
                Width = 22;
                Height = 22;
                IsHitTestVisible = false;
            }

            protected override void OnRender(DrawingContext dc)
            {
                KawaiiArt.DrawHeart(dc, 11, 11, 8.2, -6, KawaiiArt.PinkDeep, 1.0, true);
            }
        }

        private class MiniSparkleIconElement : FrameworkElement
        {
            public MiniSparkleIconElement()
            {
                Width = 22;
                Height = 22;
                IsHitTestVisible = false;
            }

            protected override void OnRender(DrawingContext dc)
            {
                KawaiiArt.DrawSparkle(dc, 10, 11, 8.5, 0, KawaiiArt.LavenderAccent, 1.0);
                KawaiiArt.DrawSparkle(dc, 18, 6, 4.2, 15, KawaiiArt.GoldSoft, 1.0);
            }
        }

        private readonly CompanionConfig _config;
        private readonly BuddyTracker _tracker;
        private readonly EffectsWindow _effects;

        private readonly BoxVisualElement _boxVisual;
        private readonly Popup _menuPopup;
        private readonly DispatcherTimer _trackTimer;
        private readonly DispatcherTimer _animTimer;

        private TextBlock _statusBadgeText;
        private Border _statusBadgeBorder;
        private TextBlock _treatsText;
        private Button _bubbleButton;
        private TextBlock _bubbleButtonText;
        private TextBlock _sideButtonText;
        private StackPanel _snackPickerPanel;
        private bool _snackPickerExpanded;

        private BuddyWindowInfo _lastBuddy = new BuddyWindowInfo { Found = false };
        private bool _isHovered;
        private double _lidOpenProgress;
        private bool _isDragging;
        private bool _dragMoved;
        private Point _dragStartScreen;
        private double _dragStartOffsetX;
        private double _dragStartOffsetY;
        private double _dragStartFreeX;
        private double _dragStartFreeY;

        public BoxWindow(CompanionConfig config, BuddyTracker tracker, EffectsWindow effects)
        {
            _config = config;
            _tracker = tracker;
            _effects = effects;

            Title = "Kawaii Desk Buddies - Cajita";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = 84;
            Height = 84;

            // Default initial standalone position (bottom-right area) if buddy not yet running
            if (_config.FreeX < 0 || _config.FreeY < 0)
            {
                _config.FreeX = SystemParameters.WorkArea.Right - 220;
                _config.FreeY = SystemParameters.WorkArea.Bottom - 140;
            }
            Left = _config.FreeX;
            Top = _config.FreeY;

            Grid root = new Grid();
            _boxVisual = new BoxVisualElement(this);
            _boxVisual.ToolTip = "Cajita Kawaii · Clic para abrir menú · Arrastra para ajustar posición";
            root.Children.Add(_boxVisual);

            _menuPopup = BuildMenuPopup();
            _menuPopup.PlacementTarget = _boxVisual;
            root.Children.Add(_menuPopup);

            Content = root;

            _boxVisual.MouseEnter += delegate
            {
                _isHovered = true;
                _boxVisual.InvalidateVisual();
            };
            _boxVisual.MouseLeave += delegate
            {
                _isHovered = false;
                _boxVisual.InvalidateVisual();
            };
            _boxVisual.MouseLeftButtonDown += OnBoxMouseDown;
            _boxVisual.MouseMove += OnBoxMouseMove;
            _boxVisual.MouseLeftButtonUp += OnBoxMouseUp;
            _boxVisual.MouseRightButtonUp += delegate
            {
                ToggleMenu();
            };

            _effects.BubbleStateChanged += delegate
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    RefreshDynamicLabels();
                    _boxVisual.InvalidateVisual();
                }));
            };

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                Win32Interop.MakeToolWindow(hwnd);
            };

            // Track KawaiiDeskBuddies.exe smoothly (~30 Hz)
            _trackTimer = new DispatcherTimer();
            _trackTimer.Interval = TimeSpan.FromMilliseconds(33);
            _trackTimer.Tick += OnTrackTick;
            _trackTimer.Start();

            // Smooth lid animation (~60 Hz only when changing)
            _animTimer = new DispatcherTimer();
            _animTimer.Interval = TimeSpan.FromMilliseconds(16);
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        private Popup BuildMenuPopup()
        {
            Popup popup = new Popup();
            popup.AllowsTransparency = true;
            popup.StaysOpen = false;
            popup.Placement = PlacementMode.Top;
            popup.VerticalOffset = -4;
            popup.PopupAnimation = PopupAnimation.Fade;

            Border card = new Border();
            card.Width = 248;
            card.Margin = new Thickness(10);
            card.Padding = new Thickness(12);
            card.CornerRadius = new CornerRadius(18);
            card.Background = new SolidColorBrush(Color.FromArgb(250, 252, 248, 255));
            card.BorderBrush = new SolidColorBrush(Color.FromRgb(196, 168, 245));
            card.BorderThickness = new Thickness(2);
            card.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(92, 62, 138),
                BlurRadius = 16,
                ShadowDepth = 3,
                Opacity = 0.24
            };

            StackPanel main = new StackPanel();

            // Header Row: Title + Treats counter
            DockPanel header = new DockPanel();
            header.Margin = new Thickness(2, 0, 2, 6);

            TextBlock title = new TextBlock();
            title.Text = "Cajita Kawaii";
            title.FontFamily = new FontFamily("Segoe UI");
            title.FontSize = 14;
            title.FontWeight = FontWeights.Bold;
            title.Foreground = new SolidColorBrush(KawaiiArt.TextDark);
            DockPanel.SetDock(title, Dock.Left);
            header.Children.Add(title);

            _treatsText = new TextBlock();
            _treatsText.FontFamily = new FontFamily("Segoe UI");
            _treatsText.FontSize = 12;
            _treatsText.FontWeight = FontWeights.SemiBold;
            _treatsText.Foreground = new SolidColorBrush(KawaiiArt.PinkDeep);
            _treatsText.HorizontalAlignment = HorizontalAlignment.Right;
            _treatsText.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(_treatsText, Dock.Right);
            header.Children.Add(_treatsText);

            main.Children.Add(header);

            // Connection status pill
            _statusBadgeBorder = new Border();
            _statusBadgeBorder.CornerRadius = new CornerRadius(10);
            _statusBadgeBorder.Padding = new Thickness(8, 3, 8, 3);
            _statusBadgeBorder.Margin = new Thickness(0, 0, 0, 10);
            _statusBadgeBorder.HorizontalAlignment = HorizontalAlignment.Left;

            _statusBadgeText = new TextBlock();
            _statusBadgeText.FontFamily = new FontFamily("Segoe UI");
            _statusBadgeText.FontSize = 11;
            _statusBadgeText.FontWeight = FontWeights.SemiBold;
            _statusBadgeBorder.Child = _statusBadgeText;
            main.Children.Add(_statusBadgeBorder);

            // Action 1: Personalizar personaje
            Button customizeBtn = CreateActionButton(
                new MiniSparkleIconElement(),
                "Personalizar personaje",
                "Abre el menú de ajustes del buddy",
                Color.FromRgb(239, 230, 255),
                Color.FromRgb(186, 154, 247));
            customizeBtn.Click += delegate
            {
                _menuPopup.IsOpen = false;
                OpenBuddyCustomization();
            };
            main.Children.Add(customizeBtn);

            // Action 2: Dar de comer (toggles cute snack tray)
            Button feedBtn = CreateActionButton(
                new MiniHeartIconElement(),
                "Dar de comer",
                "Elige un premio para hacerlo feliz",
                Color.FromRgb(255, 232, 242),
                Color.FromRgb(255, 168, 206));
            feedBtn.Margin = new Thickness(0, 7, 0, 0);
            feedBtn.Click += delegate
            {
                _snackPickerExpanded = !_snackPickerExpanded;
                _snackPickerPanel.Visibility = _snackPickerExpanded ? Visibility.Visible : Visibility.Collapsed;
            };
            main.Children.Add(feedBtn);

            // Expandable Snack Picker Tray
            _snackPickerPanel = BuildSnackPickerPanel();
            _snackPickerPanel.Visibility = Visibility.Collapsed;
            main.Children.Add(_snackPickerPanel);

            // Action 3: Burbujero mágico
            _bubbleButton = CreateActionButton(
                new MiniBubbleIconElement(),
                "Dar burbujero mágico",
                "Llena la pantalla de burbujas",
                Color.FromRgb(228, 246, 255),
                Color.FromRgb(138, 206, 252),
                out _bubbleButtonText);
            _bubbleButton.Margin = new Thickness(0, 7, 0, 0);
            _bubbleButton.Click += delegate
            {
                _menuPopup.IsOpen = false;
                TriggerBubbleBlower();
            };
            main.Children.Add(_bubbleButton);

            // Divider
            Border sep = new Border();
            sep.Height = 1;
            sep.Background = new SolidColorBrush(Color.FromRgb(234, 224, 248));
            sep.Margin = new Thickness(2, 10, 2, 8);
            main.Children.Add(sep);

            // Footer utility row: Switch side + Reset position
            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button sideBtn = CreateSmallPillButton("", out _sideButtonText);
            sideBtn.Click += delegate
            {
                SwitchDockSide();
            };
            Grid.SetColumn(sideBtn, 0);
            footer.Children.Add(sideBtn);

            TextBlock resetUnused;
            Button resetBtn = CreateSmallPillButton("↺ Centrar", out resetUnused);
            resetBtn.ToolTip = "Restablecer posición junto al personaje";
            resetBtn.Click += delegate
            {
                ResetPosition();
            };
            Grid.SetColumn(resetBtn, 2);
            footer.Children.Add(resetBtn);

            main.Children.Add(footer);

            TextBlock dragTip = new TextBlock();
            dragTip.Text = "Tip: arrastra la cajita para ajustar su lugar";
            dragTip.FontFamily = new FontFamily("Segoe UI");
            dragTip.FontSize = 10.2;
            dragTip.Foreground = new SolidColorBrush(Color.FromRgb(136, 114, 166));
            dragTip.HorizontalAlignment = HorizontalAlignment.Center;
            dragTip.Margin = new Thickness(0, 6, 0, 0);
            main.Children.Add(dragTip);

            card.Child = main;
            popup.Child = card;

            RefreshDynamicLabels();
            return popup;
        }

        private StackPanel BuildSnackPickerPanel()
        {
            StackPanel container = new StackPanel();
            container.Margin = new Thickness(0, 6, 0, 2);

            Border box = new Border();
            box.Background = new SolidColorBrush(Color.FromRgb(255, 246, 250));
            box.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 198, 222));
            box.BorderThickness = new Thickness(1.4);
            box.CornerRadius = new CornerRadius(12);
            box.Padding = new Thickness(6);

            UniformGrid grid = new UniformGrid();
            grid.Columns = 5;

            SnackType[] snacks = new SnackType[]
            {
                SnackType.Strawberry,
                SnackType.Shortcake,
                SnackType.Dango,
                SnackType.Cookie,
                SnackType.Cupcake
            };

            for (int i = 0; i < snacks.Length; i++)
            {
                SnackType current = snacks[i];
                Button sb = new Button();
                sb.Cursor = Cursors.Hand;
                sb.Margin = new Thickness(2);
                sb.Padding = new Thickness(2, 4, 2, 4);
                sb.ToolTip = "Dar " + KawaiiArt.GetSnackLabel(current);
                sb.Style = CreateRoundedButtonStyle(
                    Color.FromRgb(255, 255, 255),
                    Color.FromRgb(255, 224, 238),
                    Color.FromRgb(255, 184, 214),
                    10);

                StackPanel sp = new StackPanel();
                sp.HorizontalAlignment = HorizontalAlignment.Center;
                sp.Children.Add(new SnackIconElement(current));

                TextBlock lbl = new TextBlock();
                lbl.Text = KawaiiArt.GetSnackLabel(current);
                lbl.FontSize = 8.8;
                lbl.FontFamily = new FontFamily("Segoe UI");
                lbl.FontWeight = FontWeights.SemiBold;
                lbl.Foreground = new SolidColorBrush(KawaiiArt.TextDark);
                lbl.HorizontalAlignment = HorizontalAlignment.Center;
                sp.Children.Add(lbl);

                sb.Content = sp;
                sb.Click += delegate
                {
                    _menuPopup.IsOpen = false;
                    _snackPickerExpanded = false;
                    _snackPickerPanel.Visibility = Visibility.Collapsed;
                    FeedBuddy(current);
                };
                grid.Children.Add(sb);
            }

            box.Child = grid;
            container.Children.Add(box);
            return container;
        }

        private Button CreateActionButton(FrameworkElement icon, string titleText, string subtitleText, Color bg, Color border)
        {
            TextBlock unused;
            return CreateActionButton(icon, titleText, subtitleText, bg, border, out unused);
        }

        private Button CreateActionButton(FrameworkElement icon, string titleText, string subtitleText, Color bg, Color border, out TextBlock titleOut)
        {
            Color hoverBg = Color.FromRgb(
                (byte)Math.Max(0, bg.R - 10),
                (byte)Math.Max(0, bg.G - 10),
                (byte)Math.Max(0, bg.B - 6));

            Button btn = new Button();
            btn.Cursor = Cursors.Hand;
            btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            btn.Padding = new Thickness(10, 8, 10, 8);
            btn.Style = CreateRoundedButtonStyle(bg, hoverBg, border, 12);

            DockPanel dp = new DockPanel();
            icon.Margin = new Thickness(0, 0, 9, 0);
            icon.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(icon, Dock.Left);
            dp.Children.Add(icon);

            StackPanel texts = new StackPanel();
            texts.VerticalAlignment = VerticalAlignment.Center;

            TextBlock t1 = new TextBlock();
            t1.Text = titleText;
            t1.FontFamily = new FontFamily("Segoe UI");
            t1.FontSize = 12.6;
            t1.FontWeight = FontWeights.Bold;
            t1.Foreground = new SolidColorBrush(KawaiiArt.TextDark);
            texts.Children.Add(t1);
            titleOut = t1;

            TextBlock t2 = new TextBlock();
            t2.Text = subtitleText;
            t2.FontFamily = new FontFamily("Segoe UI");
            t2.FontSize = 10.3;
            t2.Foreground = new SolidColorBrush(Color.FromRgb(118, 94, 148));
            texts.Children.Add(t2);

            dp.Children.Add(texts);
            btn.Content = dp;
            return btn;
        }

        private Button CreateSmallPillButton(string label, out TextBlock textOut)
        {
            Button btn = new Button();
            btn.Cursor = Cursors.Hand;
            btn.Padding = new Thickness(8, 5, 8, 5);
            btn.Style = CreateRoundedButtonStyle(
                Color.FromRgb(245, 240, 255),
                Color.FromRgb(233, 222, 255),
                Color.FromRgb(210, 192, 245),
                10);

            TextBlock tb = new TextBlock();
            tb.Text = label;
            tb.FontFamily = new FontFamily("Segoe UI");
            tb.FontSize = 10.8;
            tb.FontWeight = FontWeights.SemiBold;
            tb.Foreground = new SolidColorBrush(KawaiiArt.TextDark);
            tb.HorizontalAlignment = HorizontalAlignment.Center;

            btn.Content = tb;
            textOut = tb;
            return btn;
        }

        private Style CreateRoundedButtonStyle(Color normalBg, Color hoverBg, Color borderColor, double radius)
        {
            Style style = new Style(typeof(Button));
            ControlTemplate template = new ControlTemplate(typeof(Button));

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.BackgroundProperty, new SolidColorBrush(normalBg));
            border.SetValue(Border.BorderBrushProperty, new SolidColorBrush(borderColor));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);

            template.VisualTree = border;

            Trigger hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(hoverBg), "bd"));
            template.Triggers.Add(hoverTrigger);

            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            return style;
        }

        public void ToggleMenu()
        {
            RefreshDynamicLabels();
            _menuPopup.IsOpen = !_menuPopup.IsOpen;
            if (!_menuPopup.IsOpen)
            {
                _snackPickerExpanded = false;
                _snackPickerPanel.Visibility = Visibility.Collapsed;
            }
        }

        public void OpenBuddyCustomization()
        {
            RefreshBuddyNow();
            if (_lastBuddy.Found)
            {
                Win32Interop.TriggerBuddyDoubleClick(_lastBuddy.Handle, _lastBuddy.PhysicalRect);
            }
            else
            {
                _effects.ShowToastAt(
                    new Point(Left + Width * 0.5, Top - 6),
                    "Abre KawaiiDeskBuddies.exe para personalizar ✨");
            }
        }

        public void FeedBuddy(SnackType snack)
        {
            RefreshBuddyNow();
            _config.TreatsGiven++;
            _config.Save();
            RefreshDynamicLabels();

            Point boxCenter = new Point(Left + Width * 0.5, Top + Height * 0.45);
            Rect targetRect = GetEffectiveBuddyRect();
            _effects.StartFeeding(snack, boxCenter, targetRect);
        }

        public void TriggerBubbleBlower()
        {
            RefreshBuddyNow();
            Rect targetRect = GetEffectiveBuddyRect();
            _effects.ToggleBubbleBlower(targetRect, _config.BubbleDurationSeconds);
            RefreshDynamicLabels();
        }

        public void SwitchDockSide()
        {
            _config.Side = (_config.Side == DockSide.CharacterRight)
                ? DockSide.CharacterLeft
                : DockSide.CharacterRight;
            _config.Save();
            RefreshDynamicLabels();
            SnapToBuddy();
        }

        public void ResetPosition()
        {
            _config.Side = DockSide.CharacterRight;
            _config.OffsetX = 14.0;
            _config.OffsetY = -8.0;
            _config.Save();
            RefreshDynamicLabels();
            SnapToBuddy();
        }

        private Rect GetEffectiveBuddyRect()
        {
            if (_lastBuddy.Found)
            {
                return _lastBuddy.DipRect;
            }

            // Standalone fallback area right beside the cajita so feeding & bubbles still look great!
            double buddyW = 220;
            double buddyH = 190;
            double bx = (_config.Side == DockSide.CharacterRight) ? (Left + Width - 10) : (Left - buddyW + 10);
            double by = Top - buddyH + Height + 10;
            return new Rect(bx, by, buddyW, buddyH);
        }

        private void RefreshDynamicLabels()
        {
            if (_treatsText != null)
            {
                _treatsText.Text = "♥ " + _config.TreatsGiven.ToString();
            }

            if (_statusBadgeText != null && _statusBadgeBorder != null)
            {
                if (_lastBuddy.Found)
                {
                    _statusBadgeText.Text = "● Conectado a tu Buddy";
                    _statusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(42, 130, 88));
                    _statusBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(226, 250, 236));
                }
                else
                {
                    _statusBadgeText.Text = "○ Modo libre (esperando Buddy)";
                    _statusBadgeText.Foreground = new SolidColorBrush(Color.FromRgb(126, 92, 170));
                    _statusBadgeBorder.Background = new SolidColorBrush(Color.FromRgb(240, 232, 255));
                }
            }

            if (_bubbleButtonText != null)
            {
                _bubbleButtonText.Text = _effects.IsBlowingBubbles
                    ? "Detener burbujero"
                    : "Dar burbujero mágico";
            }

            if (_sideButtonText != null)
            {
                _sideButtonText.Text = (_config.Side == DockSide.CharacterRight)
                    ? "⇄ Lado: Der. personaje"
                    : "⇄ Lado: Izq. personaje";
            }
        }

        private void GetDpiScale(out double scaleX, out double scaleY)
        {
            scaleX = 1.0;
            scaleY = 1.0;
            PresentationSource src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                Matrix m = src.CompositionTarget.TransformToDevice;
                scaleX = m.M11;
                scaleY = m.M22;
            }
        }

        private void RefreshBuddyNow()
        {
            double sx, sy;
            GetDpiScale(out sx, out sy);
            _lastBuddy = _tracker.FindBuddy(sx, sy);
        }

        private void OnTrackTick(object sender, EventArgs e)
        {
            bool prevFound = _lastBuddy.Found;
            RefreshBuddyNow();

            if (_lastBuddy.Found != prevFound)
            {
                RefreshDynamicLabels();
            }

            if (!_isDragging && _lastBuddy.Found)
            {
                SnapToBuddy();
            }

            _effects.UpdateBuddyAnchor(GetEffectiveBuddyRect());
        }

        private void SnapToBuddy()
        {
            if (!_lastBuddy.Found) return;

            Rect b = _lastBuddy.DipRect;
            double targetLeft;
            if (_config.Side == DockSide.CharacterRight)
            {
                // Opposite side of the mouse (viewer's left = character's right!)
                targetLeft = b.Left - Width + _config.OffsetX;
            }
            else
            {
                // Viewer's right = character's left
                targetLeft = b.Right - _config.OffsetX;
            }

            // Sit right at the buddy's desk level
            double targetTop = b.Bottom - Height + _config.OffsetY;

            // Clamp lightly inside virtual desktop so the box is never lost off-screen
            double minX = SystemParameters.VirtualScreenLeft + 4;
            double maxX = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - Width - 4;
            double minY = SystemParameters.VirtualScreenTop + 4;
            double maxY = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - Height - 4;

            targetLeft = Math.Max(minX, Math.Min(maxX, targetLeft));
            targetTop = Math.Max(minY, Math.Min(maxY, targetTop));

            if (Math.Abs(Left - targetLeft) > 0.5) Left = targetLeft;
            if (Math.Abs(Top - targetTop) > 0.5) Top = targetTop;
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double target = (_menuPopup.IsOpen || _isHovered) ? 1.0 : 0.0;
            if (Math.Abs(_lidOpenProgress - target) > 0.008)
            {
                _lidOpenProgress += (target - _lidOpenProgress) * 0.22;
                _boxVisual.InvalidateVisual();
            }
            else if (_lidOpenProgress != target)
            {
                _lidOpenProgress = target;
                _boxVisual.InvalidateVisual();
            }
        }

        private void OnBoxMouseDown(object sender, MouseButtonEventArgs e)
        {
            _isDragging = true;
            _dragMoved = false;
            _dragStartScreen = PointToScreen(e.GetPosition(this));
            _dragStartOffsetX = _config.OffsetX;
            _dragStartOffsetY = _config.OffsetY;
            _dragStartFreeX = Left;
            _dragStartFreeY = Top;
            _boxVisual.CaptureMouse();
            e.Handled = true;
        }

        private void OnBoxMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            Point currentScreen = PointToScreen(e.GetPosition(this));
            double sx, sy;
            GetDpiScale(out sx, out sy);
            double dx = (currentScreen.X - _dragStartScreen.X) / sx;
            double dy = (currentScreen.Y - _dragStartScreen.Y) / sy;

            if (!_dragMoved && (Math.Abs(dx) > 5.0 || Math.Abs(dy) > 5.0))
            {
                _dragMoved = true;
                _menuPopup.IsOpen = false;
            }

            if (_dragMoved)
            {
                if (_lastBuddy.Found)
                {
                    if (_config.Side == DockSide.CharacterRight)
                        _config.OffsetX = Math.Max(-140, Math.Min(140, _dragStartOffsetX + dx));
                    else
                        _config.OffsetX = Math.Max(-140, Math.Min(140, _dragStartOffsetX - dx));

                    _config.OffsetY = Math.Max(-140, Math.Min(140, _dragStartOffsetY + dy));
                    SnapToBuddy();
                }
                else
                {
                    Left = _dragStartFreeX + dx;
                    Top = _dragStartFreeY + dy;
                    _config.FreeX = Left;
                    _config.FreeY = Top;
                }
            }
        }

        private void OnBoxMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _boxVisual.ReleaseMouseCapture();

            if (_dragMoved)
            {
                _config.Save();
            }
            else
            {
                ToggleMenu();
            }
            e.Handled = true;
        }
    }
}
