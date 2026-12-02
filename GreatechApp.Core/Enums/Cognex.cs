using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GreatechApp.Core.Enums
{
    public enum resultstatus
    {
        PendingResult,
        OK,
        NG,
        StartLot,
        EndLot,
        NoBoxDetected,
        Abort,
        RetryResult,
        InvalidFormat,
        ImageException,
        TriggerVision,
        ConnectCodeReader,
        TriggerCodeReader,
        FailTriggerVision,

        VisConnectionLocked,
        VisExistingConnection, 
        VisInvalidLogon,
        VisNetworkException,
        VisOtherException,
    }

    public enum inspectiontype
    {
        TopVision,
        CodeReader,
    }
}
