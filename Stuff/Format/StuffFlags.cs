using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stuff.Format
{
    [Flags]
    public enum StuffFlags
    {
        None = 0,
        AcceptAll = 1 << 0,
        Force = 1 << 1,
        Print = 1 << 2,
    }
}
