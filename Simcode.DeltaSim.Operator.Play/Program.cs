using System.Diagnostics;

namespace Simcode.DeltaSim.Operator.Play
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var startInfo = new ProcessStartInfo(@"Ssz.Operator.Play.exe", args);
            Process.Start(startInfo);
        }
    }
}
