using Serilog;
using System;
using System.Threading.Tasks;

namespace ClassConsole.Commands
{
    /// <summary>
    /// A command that runs asynchronous work. It can't be run again until the current run has finished.
    /// </summary>
    /// <remarks>
    /// View models should handle the errors they expect themselves. Anything that still gets this far is
    /// logged rather than rethrown, because rethrowing from here would close the app.
    /// </remarks>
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
                _logger.Error(ex, "Unhandled error running a command");
            }
            finally
            {
                IsRunning = false;
            }
        }
    }
}
