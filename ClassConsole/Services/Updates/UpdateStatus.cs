namespace ClassConsole.Services.Updates
{
    public enum UpdateStatus
    {
        NotChecked,
        Checking,
        UpToDate,
        Available,
        Downloading,
        ReadyToRestart,
        Failed,

        // Updates can't be installed from inside the app, e.g. it isn't installed or IT manages it
        Unavailable
    }
}
