using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Simcode.Utils.SolutionChanger
{
    class Program
    {
        static void Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
           
            var directoryInfo = new DirectoryInfo(@"C:\Dev\USOGlobal\UniSim_FieldView_Source\Field View\Honeywell.WpfHmi.Runtime.ABB_800xA");

            string f = @"RuntimeControls";
            string r = @"Controls";

            Renamer.ProcessDirectory(directoryInfo, f, r, null, null);


            //Renamer.ProcessDirectory(directoryInfo, f, r, new Regex(f), null);
            //Renamer.ProcessDirectory(directoryInfo, @"", @"", null, RemoveComments);

            //var directoryInfo = new DirectoryInfo(@"C:\Dev\PazCheck Old\pazwebapp\app");
            //var res = CountLines(directoryInfo);
            //Console.WriteLine("Files: " + res.FilesCount);
            //Console.WriteLine("Lines: " + res.LinesCount);
        }

        private static Info CountLines(DirectoryInfo directoryInfo)
        {
            var info = new Info();
            foreach (var fi in directoryInfo.GetFiles("*.js", SearchOption.AllDirectories))
            {
                CountLines(fi, info);
            }
            foreach (var fi in directoryInfo.GetFiles("*.cpp", SearchOption.AllDirectories))
            {
                CountLines(fi, info);
            }
            foreach (var fi in directoryInfo.GetFiles("*.h", SearchOption.AllDirectories))
            {
                CountLines(fi, info);
            }
            return info;
        }

        private static void CountLines(FileInfo fi, Info info)
        {
            var lines = File.ReadAllLines(fi.FullName);
            info.FilesCount += 1;
            info.LinesCount += lines.Length;
        }

        private static string? RemoveComments(string v)
        {
            // if (v.Contains("///") && !v.Contains("////") && !v.Contains(":///")) return "";
            if (v.StartsWith(@"//")) 
                return @"";

            return null;
        }

        private static string? FixShapeConstructor(string v)
        {
            var parts = v.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3) return null;
            if (parts[0] != "private") return null;
            if (!parts[1].EndsWith("DataBinding")) return null;
            if (!parts[2].StartsWith("_") || !parts[2].EndsWith(";")) return null;            
            int offset = v.TakeWhile(c => char.IsWhiteSpace(c)).Count();            
            return v.Substring(0, offset) + parts[0] + " " + parts[1] + " " + parts[2].Substring(0, parts[2].Length - 1) + " = null!;";
        }

        private static string? ReplaceVarDef(string v)
        {
            var parts = v.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4) return null;
            if (parts[0].EndsWith("?") || parts[0].EndsWith(")") || parts[0] == "var" || parts[0] == "else") return null;
            if (parts[2] != "=") return null;
            if (parts[3] != "null;") return null;
            int offset = v.TakeWhile(c => char.IsWhiteSpace(c)).Count();
            return v.Substring(0, offset) + parts[0] + "? " + parts[1] + " = null;";
        }

        private class Info
        {
            public int FilesCount;

            public int LinesCount;
        }
    }
}
