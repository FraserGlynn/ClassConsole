using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Stores;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Sets the ticked fields to the same value on every classroom. Only the ticked fields are sent to Google.
    /// </summary>
    public class BulkEditDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public BulkEditFieldViewModel NameField { get; } = new(Strings.Field_Name);
        public BulkEditFieldViewModel SectionField { get; } = new(Strings.Field_Section);
        public BulkEditFieldViewModel RoomField { get; } = new(Strings.Field_Room);
        public BulkEditFieldViewModel HeadingField { get; } = new(Strings.Field_Heading);
        public BulkEditFieldViewModel DescriptionField { get; } = new(Strings.Field_Description, isMultiline: true);

        public IReadOnlyList<BulkEditFieldViewModel> Fields { get; }

        public string? ErrorMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public BulkEditDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classrooms)
        {
            _classroomsStore = classroomsStore;

            Title = Strings.BulkEditDialog_Title;
            Message = string.Format(Strings.BulkEditDialog_Message, DisplayText.Classrooms(classrooms.Count));
            ActionText = Strings.BulkEditDialog_Action;

            Fields = new List<BulkEditFieldViewModel> { NameField, SectionField, RoomField, HeadingField, DescriptionField };
            foreach (BulkEditFieldViewModel field in Fields)
            {
                field.Changed += Field_Changed;
            }
        }

        public override void Dispose()
        {
            foreach (BulkEditFieldViewModel field in Fields)
            {
                field.Changed -= Field_Changed;
            }

            base.Dispose();
        }

        protected override bool CanRun()
        {
            if (Fields.Any(field => field.IsIncluded) == false)
            {
                return false;
            }

            // Every classroom needs a name, so it can't be set to nothing
            return NameField.IsIncluded == false || string.IsNullOrWhiteSpace(NameField.Value) == false;
        }

        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            ClassroomChanges changes = new()
            {
                Name = NameField.GetChange(),
                Section = SectionField.GetChange(),
                Room = RoomField.GetChange(),
                Heading = HeadingField.GetChange(),
                Description = DescriptionField.GetChange()
            };

            await _classroomsStore.UpdateClassroomAsync(classroom, changes, cancellationToken);
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.BulkEditDialog_Result, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.BulkEditDialog_Failures, DisplayText.Classrooms(failedCount));

        private void Field_Changed(object? sender, EventArgs e)
        {
            if (NameField.IsIncluded && string.IsNullOrWhiteSpace(NameField.Value))
            {
                ErrorMessage = Strings.Edit_Error_NameRequired;
            }
            else
            {
                ErrorMessage = null;
            }

            RaiseCanRunChanged();
        }
    }
}
