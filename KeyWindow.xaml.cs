using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Spoofer
{
    /// <summary>
    /// Окно активации ключа — отдельное окно, открывается по кнопке "Добавить ключ".
    /// После активации обновляет информацию о подписке на главном окне.
    /// </summary>
    public partial class KeyWindow : Window
    {
        // 3 рабочих ключа (заглушки — в реальном проекте проверка на сервере)
        private static readonly string[] ValidKeys =
        {
            "OWCODE-1111-2222-3333",
            "OWCODE-4444-5555-6666",
            "OWCODE-7777-8888-9999"
        };

        private readonly MainWindow _mainWindow;

        public KeyWindow(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            // Живой фон после отрисовки
            Loaded += (s, e) => GenerateStars();
        }

        // === Управление окном (кастомная рамка) ===

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void BtnCloseKey_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // === Живой фон для окна ключа ===

        private void GenerateStars()
        {
            try
            {
                var random = new Random();
                int starCount = 25;

                var accentColors = new[]
                {
                    Color.FromRgb(139, 92, 246),
                    Color.FromRgb(168, 139, 250),
                    Color.FromRgb(59, 130, 246),
                    Colors.White
                };

                for (int i = 0; i < starCount; i++)
                {
                    double size = random.Next(1, 3);
                    var star = new Ellipse
                    {
                        Width = size,
                        Height = size,
                        Fill = new SolidColorBrush(accentColors[random.Next(accentColors.Length)]),
                        Opacity = random.NextDouble() * 0.2 + 0.05
                    };
                    star.Effect = new BlurEffect { Radius = size * 1.5, RenderingBias = RenderingBias.Quality };

                    Canvas.SetLeft(star, random.Next(0, (int)ActualWidth));
                    Canvas.SetTop(star, random.Next(0, (int)ActualHeight));

                    AnimateStar(star, random);

                    KeyStarCanvas.Children.Add(star);
                }
            }
            catch { }
        }

        private void AnimateStar(Ellipse star, Random random)
        {
            double fromX = Canvas.GetLeft(star);
            double fromY = Canvas.GetTop(star);
            double maxX = Math.Max(1, ActualWidth);
            double maxY = Math.Max(1, ActualHeight);

            double toX = Math.Clamp(fromX + (random.NextDouble() * 60 - 30), 0, maxX);
            double toY = Math.Clamp(fromY + (random.NextDouble() * 60 - 30), 0, maxY);

            var storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

            var animX = new DoubleAnimation(fromX, toX, new Duration(TimeSpan.FromSeconds(random.Next(10, 20))))
            {
                AutoReverse = true,
                EasingFunction = new CircleEase { EasingMode = EasingMode.EaseInOut }
            };
            var animY = new DoubleAnimation(fromY, toY, new Duration(TimeSpan.FromSeconds(random.Next(10, 20))))
            {
                AutoReverse = true,
                EasingFunction = new CircleEase { EasingMode = EasingMode.EaseInOut }
            };
            var animOpacity = new DoubleAnimation
            {
                From = star.Opacity,
                To = Math.Clamp(star.Opacity + 0.15, 0, 0.6),
                Duration = TimeSpan.FromSeconds(random.Next(3, 7)),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            Storyboard.SetTarget(animX, star);
            Storyboard.SetTargetProperty(animX, new PropertyPath(Canvas.LeftProperty));
            Storyboard.SetTarget(animY, star);
            Storyboard.SetTargetProperty(animY, new PropertyPath(Canvas.TopProperty));
            Storyboard.SetTarget(animOpacity, star);
            Storyboard.SetTargetProperty(animOpacity, new PropertyPath(OpacityProperty));

            storyboard.Children.Add(animX);
            storyboard.Children.Add(animY);
            storyboard.Children.Add(animOpacity);
            storyboard.Begin();
        }

        private void BtnActivate_Click(object sender, RoutedEventArgs e)
        {
            string key = TxtActivationKey.Text?.Trim();
            if (string.IsNullOrEmpty(key))
            {
                StatusText.Text = "Введите ключ.";
                StatusText.Foreground = Brushes.OrangeRed;
                return;
            }

            bool valid = false;
            foreach (var k in ValidKeys)
            {
                if (k.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    valid = true;
                    break;
                }
            }

            if (valid)
            {
                // Обновляем информацию на главном окне
                _mainWindow.UpdateKeyInfo(key);

                // Закрываем окно активации
                Close();
            }
            else
            {
                StatusText.Text = "Неверный ключ.";
                StatusText.Foreground = Brushes.OrangeRed;
            }
        }
    }
}
