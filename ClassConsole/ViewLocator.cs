using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ClassConsole.ViewModels;
using System;
using System.Diagnostics.CodeAnalysis;

namespace ClassConsole
{
    /// <summary>
    /// XViewModel shows XView.
    /// </summary>
    [RequiresUnreferencedCode(
        "Finding views by name uses reflection, which trimming could remove.",
        Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
    public class ViewLocator : IDataTemplate
    {
        public Control? Build(object? param)
        {
            if (param == null)
            {
                return null;
            }

            // If there's no view for the view model itself, its base class's view is used.
            // e.g. ArchiveClassroomsDialogViewModel shows ClassroomActionDialogView.
            Type? viewModelType = param.GetType();
            while (viewModelType != null && viewModelType != typeof(BaseViewModel))
            {
                string viewName = viewModelType.FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
                Type? viewType = Type.GetType(viewName);

                if (viewType != null)
                {
                    return (Control)Activator.CreateInstance(viewType)!;
                }

                viewModelType = viewModelType.BaseType;
            }

            return new TextBlock { Text = "View not found for " + param.GetType().FullName };
        }

        public bool Match(object? data)
        {
            return data is BaseViewModel;
        }
    }
}
