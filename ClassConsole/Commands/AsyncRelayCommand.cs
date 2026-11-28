using Serilog;
using System;
using System.Threading.Tasks;

namespace ClassConsole.Commands
{
    /// <summary>
    /// Can't be run again until the current run has finished.
    /// </summary>
    public class AsyncRelayCommand : Command
    {
        private static readonly ILogger _logger = Log.ForContext<AsyncRelayCommand>();

        private readonly Func<object?, Task> _action;
        private readonly Func<bool>? _canExecute;

        private bool _isRunning;
        public bool IsRunning
        {
            get
            {
                return _isRunning;
            }
            private set
            {
                _isRunning = value;
                RaiseCanExecuteChanged();
            }
        }

        public AsyncRelayCommand(Func<Task> action, Func<bool>? canExecute = null)
        {
            _action = parameter => action();
            _canExecute = canExecute;
        }

        public AsyncRelayCommand(Func<object?, Task> action, Func<bool>? canExecute = null)
        {
            _action = action;
            _canExecute = canExecute;
        }

        public override bool CanExecute(object? parameter)
        {
            if (IsRunning)
            {
                return false;
            }

            if (_canExecute == null)
            {
                return true;
            }

            return _canExecute();
        }

        public override async void Execute(object? parameter)
        {
            await ExecuteAsync(parameter);
        }

        public async Task ExecuteAsync(object? parameter = null)
        {
            IsRunning = true;
            try
            {
                await _action(parameter);
            }
            catch (Exception ex)
            {
                // Logged rather than rethrown, as rethrowing from here would close the app
                _logger.Error(ex, "Unhandled error running a command");
            }
            finally
            {
                IsRunning = false;
            }
        }
    }
}
