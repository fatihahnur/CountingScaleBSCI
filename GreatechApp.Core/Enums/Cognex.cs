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
        NoBoxDetected,
        Abort,
    }

    public enum inspectiontype
    {
        TopVision,
        CodeReader,
    }
}
