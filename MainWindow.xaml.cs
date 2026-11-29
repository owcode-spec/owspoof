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
    /// Упрощённое окно OWCODE — минималистичный интерфейс по типу Mason.
    /// owcodespoof всегда активен. Кастомная тёмная рамка окна. Живой анимированный фон.
    /// </summary>
    public partial class MainWindow : Window
    {
        private string _activeKey = null;

        public MainWindow()
        {
            InitializeComponent();
            // Кнопка запуска недоступна без введённого ключа
            BtnRun.IsEnabled = _activeKey != null;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Живой анимированный фон (запускаем после отрисовки окна)
            GenerateStars();
        }

        // === Управление окном (кастомная рамка) ===

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // === Живой фон: мягкие частицы с цветом и свечением ===

        private void GenerateStars()
        {
            try
            {
                var random = new Random();
                int starCount = 65; // мягко, не переполняет

                var accentColors = new[]
                {
                    Color.FromRgb(139, 92, 246),   // фиолетовый акцент
                    Color.FromRgb(168, 139, 250),   // светло-фиолетовый
                    Color.FromRgb(236, 72, 153),   // розовый акцент
                    Color.FromRgb(59, 130, 246),   // синий акцент
                    Colors.White
                };

                for (int i = 0; i < starCount; i++)
                {
                    double size = random.Next(1, 4);
                    var star = new Ellipse
                    {
                        Width = size,
                        Height = size,
                        Fill = new SolidColorBrush(accentColors[random.Next(accentColors.Length)]),
                        Opacity = random.NextDouble() * 0.25 + 0.03
                    };

                    // мягкое свечение у частиц
                    star.Effect = new BlurEffect { Radius = size * 1.5, RenderingBias = RenderingBias.Quality };

                    Canvas.SetLeft(star, random.Next(0, (int)ActualWidth));
                    Canvas.SetTop(star, random.Next(0, (int)ActualHeight));

                    AnimateStar(star, random);

                    StarCanvas.Children.Add(star);
                }
            }
            catch
            {
                // Если не удалось сгенерировать частицы — просто продолжаем без них
            }
        }

        // Плавное движение одной частицы с пульсацией
        private void AnimateStar(Ellipse star, Random random)
        {
            double fromX = Canvas.GetLeft(star);
            double fromY = Canvas.GetTop(star);
            double maxX = Math.Max(1, ActualWidth);
            double maxY = Math.Max(1, ActualHeight);

            double toX = Math.Clamp(fromX + (random.NextDouble() * 80 - 40), 0, maxX);
            double toY = Math.Clamp(fromY + (random.NextDouble() * 80 - 40), 0, maxY);

            var storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

            var animX = new DoubleAnimation(fromX, toX, new Duration(TimeSpan.FromSeconds(random.Next(12, 24))))
            {
                AutoReverse = true,
                EasingFunction = new CircleEase { EasingMode = EasingMode.EaseInOut }
            };
            var animY = new DoubleAnimation(fromY, toY, new Duration(TimeSpan.FromSeconds(random.Next(12, 24))))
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

        // === Ключ ===

        // Вызывается из KeyWindow после успешной активации
        public void UpdateKeyInfo(string key)
        {
            _activeKey = key;
            KeyInfoText.Text = "Ваш ключ: " + key;
            ExpireInfoText.Text = "Истекает через: 360 дней (после активации)";
            LastUpdateText.Text = "Последнее обновление: сейчас";
            BtnRun.IsEnabled = true;
        }

        private void BtnAddKey_Click(object sender, RoutedEventArgs e)
        {
            // Открываем отдельное окно активации ключа
            var keyWindow = new KeyWindow(this);
            keyWindow.Show();
        }

        private void OwcodeWatermark_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://t.me/owcode",
                    UseShellExecute = true
                });
            }
            catch
            {
                // Если не удалось открыть браузер — просто игнорируем
            }
        }

        // Клик по продукту в сайдбаре — обновить инфу о ключе и подготовить запуск
        private void BtnProduct_Click(object sender, RoutedEventArgs e)
        {
            if (_activeKey == null)
            {
                KeyInfoText.Text = "Активируйте ключ перед запуском.";
                KeyInfoText.Foreground = Brushes.OrangeRed;
                return;
            }

            KeyInfoText.Text = "Ваш ключ: " + _activeKey;
            ExpireInfoText.Text = "Истекает через: 360 дней (после активации)";
            LastUpdateText.Text = "Последнее обновление: сейчас";
            KeyInfoText.Foreground = (Brush)FindResource("AccentBrush");
        }

        // === Запуск ===

        private async void BtnRun_Click(object sender, RoutedEventArgs e)
        {
            // Блокируем кнопку, чтобы не нажали дважды
            BtnRun.IsEnabled = false;
            BtnRun.Content = "Выполняется...";

            bool success = false;

            try
            {
                // Проверяем, что запущено от админа (для реестра)
                if (!IsRunAsAdmin())
                {
                    Log("Ошибка: Запустите программу от имени Администратора!", Brushes.Red);
                    return;
                }

                Log("Начинаю спуфинг...", Brushes.Yellow);

                // Вызовы методов из SpooferLogic.cs
                SpooferLogic.SpoofDisk();
                SpooferLogic.SpoofGuid();
                SpooferLogic.SpoofMac();
                SpooferLogic.SpoofGPU();
                SpooferLogic.SpoofPcName();
                SpooferLogic.SpoofInstallationId();
                SpooferLogic.SpoofEfi();
                SpooferLogic.SpoofSmBios();
                SpooferLogic.SpoofProductId();
                SpooferLogic.SpoofDisplay();
                SpooferLogic.SpoofMachineId();
                SpooferLogic.SpoofMachineGuid();

                Log("Спуфинг успешно завершен! Перезагрузите ПК.", Brushes.LimeGreen);
                success = true;
            }
            catch (Exception ex)
            {
                Log($"ОШИБКА: {ex.Message}", Brushes.Red);
            }
            finally
            {
                if (!success)
                {
                    // При ошибке или отмене возвращаем кнопку обратно
                    BtnRun.IsEnabled = true;
                    BtnRun.Content = "▶  Запустить";
                }
                else
                {
                    // После успешного спуффинга кнопка становится серой, без текста и недоступной до перезапуска программы
                    BtnRun.Content = "";
                    BtnRun.Background = Brushes.Gray;
                    BtnRun.IsEnabled = false;
                }
            }
        }

        private void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SpooferLogic.RestoreAll();
                Log("Все значения восстановлены из бэкапа backup.json.", Brushes.LimeGreen);
            }
            catch (Exception ex)
            {
                Log($"Ошибка восстановления: {ex.Message}", Brushes.Red);
            }
        }

        // Вспомогательный метод для проверки прав администратора
        private bool IsRunAsAdmin()
        {
            var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }

        // === Логирование ===
        
        private void Log(string message, Brush color = null)
        {
            if (LogTextBox == null) return; // Проверка на существование элемента

            // Поскольку в XAML используется TextBlock, используем свойство Text
            LogTextBox.Text += $"[{DateTime.Now:HH:mm:ss}] {message}\n";
            
            // Прокрутка вниз
            if (LogTextBox.Parent is ScrollViewer sv)
            {
                sv.ScrollToEnd();
            }
        }
    }
}