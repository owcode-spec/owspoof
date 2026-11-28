using System;
using System.Windows;
using System.Windows.Threading;

namespace Spoofer
{
    /// <summary>
    /// Точка входа приложения Spoofer с глобальной обработкой исключений.
    /// Предотвращает закрытие программы при необработанных ошибках.
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            // Глобальный обработчик необработанных исключений в потоке UI
            this.DispatcherUnhandledException += Application_DispatcherUnhandledException;

            // Глобальный обработчик необработанных исключений в других потоках
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            // Обработчик неobserved задач
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
        }

        private void Application_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            string message = $"Необработанное исключение в UI потоке:\n{e.Exception.Message}\n\n{e.Exception.StackTrace}";
            try
            {
                MessageBox.Show(message, "Ошибка приложения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch
            {
                // Если даже MessageBox не показывается — просто логируем
            }
            e.Handled = true; // Предотвращаем закрытие приложения
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            string message = ex != null
                ? $"Необработанное исключение в фоновом потоке:\n{ex.Message}\n\n{ex.StackTrace}"
                : $"Неизвестное исключение: {e.ExceptionObject}";
            try
            {
                MessageBox.Show(message, "Ошибка приложения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
        }

        private void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            string message = $"Неobserved исключение в задаче:\n{e.Exception.Message}\n\n{e.Exception.StackTrace}";
            try
            {
                MessageBox.Show(message, "Ошибка задачи", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch { }
            e.SetObserved(); // Предотвращаем выброс исключения на финализаторе
        }
    }
}
