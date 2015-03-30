using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stuff.Processing
{
    public struct PackOptions
    {
        public string InputDirectory;
        public string OutputDirectory;
    }

    public class Packer
    {
        public static void Pack(PackOptions options)
        {
            new Packer(options).Pack();
        }

        readonly PackOptions _options;

        Packer(PackOptions options)
        {
            _options = options;
        }

        void Pack()
        {
            
        }
    }
}
