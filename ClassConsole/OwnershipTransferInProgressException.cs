using ClassConsole.Resources;
using System;

namespace ClassConsole
{
    /// <summary>
    /// Google finishes an ownership transfer in the background (moving the class's Drive folder), and won't let the
    /// previous owner be removed until it's done. Trying again a little later usually works.
    /// </summary>
    public class OwnershipTransferInProgressException : ClassConsoleException
    {
        public OwnershipTransferInProgressException() : base(Strings.MemberError_OwnershipTransferInProgress)
        {
        }

        public OwnershipTransferInProgressException(Exception innerException) : base(Strings.MemberError_OwnershipTransferInProgress, innerException)
        {
        }
    }
}
