using ClassConsole.Resources;

namespace ClassConsole.Models
{
    public static class ClassroomStateNames
    {
        public static string GetName(ClassroomState state)
        {
            switch (state)
            {
                case ClassroomState.Active:
                    return Strings.ClassroomState_Active;
                case ClassroomState.Archived:
                    return Strings.ClassroomState_Archived;
                case ClassroomState.Provisioned:
                    return Strings.ClassroomState_Provisioned;
                case ClassroomState.Declined:
                    return Strings.ClassroomState_Declined;
                case ClassroomState.Suspended:
                    return Strings.ClassroomState_Suspended;
                default:
                    return Strings.ClassroomState_Unknown;
            }
        }
    }
}
