using Ssz.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Simcode.Utils.SolutionChanger
{
    public static class Renamer
    {
        public static void ProcessDirectory(DirectoryInfo directoryInfo, string f, string r, Regex? regex, Func<string, string?>? customLineFunc)
        {
            if (customLineFunc == null)
            {
                string newName = Replace(directoryInfo.Name, f, r, regex);
                var newFullName = Path.Combine(directoryInfo.Parent?.FullName ?? "", newName);
                //if (!StringHelper.CompareIgnoreCase(newFullName, directoryInfo.FullName)) directoryInfo.MoveTo(newFullName);
                try
                {
                    if (newFullName != directoryInfo.FullName) directoryInfo.MoveTo(newFullName);
                }
                catch
                {
                    return;
                }
            }

            //var masks = new[] { "*.sln", "*.csproj", "*.vcxproj", "*.vcxproj.filters", "*.cs", "*.json", "*.cpp", "*.h", "*.rc", "*.rgs", "*.idl", "*.def", "*.xaml", "*.resx", "*.proto", "*.txt",
            //    "*.bat", "*.htm", "*.ini", "*.config", "*.vbp", "*.vbw", "*.bas", "*.frm", "*.iss", "*.png", "*.jpg", "*.ico", "*.ps1", "*.cer", "*.db", "*.user", "*.razor", "*.cshtml", "*.tt", "*.pubxml" };
            var masks = new[] { "*.csproj", "*.vcxproj", "*.iss", "*.ps1", "*.bat", "*.pubxml" }; // NET Migration
            //var masks = new[] { "*.pubxml" }; // NET Migration
            var fileInfos = masks.SelectMany(directoryInfo.EnumerateFiles).ToArray(); // ToArray() - for correct handling moved files.
            foreach (var fi in fileInfos)
            {
                ProcessFile(fi, f, r, regex, customLineFunc);
            }

            foreach (var di in directoryInfo.EnumerateDirectories().Where(di => !di.Name.StartsWith('.') && !String.Equals(di.Name, "obj", StringComparison.InvariantCultureIgnoreCase)))
            {
                ProcessDirectory(di, f, r, regex, customLineFunc);
            }
        }        

        private static void ProcessFile(FileInfo fi, string f, string r, Regex? regex, Func<string, string?>? customLineFunc)
        {
            if (customLineFunc == null)
            {
                var newName = Replace(fi.Name, f, r, regex);
                var newFullName = Path.Combine(fi.Directory?.FullName ?? "", newName);
                if (!StringHelper.CompareIgnoreCase(newFullName, fi.FullName)) 
                    fi.MoveTo(newFullName);

                Encoding? fileEncoding = GetEncoding(fi.FullName);
                if (fileEncoding is null)
                    return;

                if (regex == null)
                {
                    string text;
                    using (var reader = new StreamReader(fi.FullName, fileEncoding)) //new StreamReader(fi.FullName, Encoding.GetEncoding("windows-1251"), true))
                    {
                        text = reader.ReadToEnd();
                    }
                    //var text = File.ReadAllText(fi.FullName, );
                    text = text.Replace(f, r);
                    //File.WriteAllText(fi.FullName, text);
                    try
                    {
                        File.WriteAllText(fi.FullName, text, fileEncoding);
                    }
                    catch
                    {                        
                    }                    
                }
                else
                {
                    string[] lines;
                    using (var reader = new StreamReader(fi.FullName, fileEncoding)) //new StreamReader(fi.FullName, Encoding.GetEncoding("windows-1251"), true))
                    {
                        lines = reader.ReadToEnd().Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    }
                    //= File.ReadAllLines(fi.FullName);
                    bool changed = false;
                    foreach (var i in Enumerable.Range(0, lines.Length))
                    {
                        var v = lines[i];
                        var newV = regex.Replace(v, r);
                        if (newV != v)
                        {
                            lines[i] = newV;
                            changed = true;
                        }
                    }
                    if (changed)
                        File.WriteAllLines(fi.FullName, lines, fileEncoding); //File.WriteAllLines(fi.FullName, lines, new UTF8Encoding(true));
                }
            }
            else
            {
                Encoding? fileEncoding = GetEncoding(fi.FullName);
                if (fileEncoding is null)
                    return;

                string[] lines;
                using (var reader = new StreamReader(fi.FullName, fileEncoding)) //new StreamReader(fi.FullName, Encoding.GetEncoding("windows-1251"), true))
                {
                    lines = reader.ReadToEnd().Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                }
                //string[] lines = File.ReadAllLines(fi.FullName);
                List<string> newLines = new (lines.Length);
                bool changed = false;
                foreach (var i in Enumerable.Range(0, lines.Length))
                {
                    var newV = customLineFunc(lines[i]);
                    if (newV == @"")
                    {
                        changed = true;
                    }
                    else if (newV != null)
                    {
                        newLines.Add(newV);
                        changed = true;
                    }
                    else
                    {
                        newLines.Add(lines[i]);
                    }
                }
                if (changed)
                    File.WriteAllLines(fi.FullName, newLines, fileEncoding); //File.WriteAllLines(fi.FullName, lines, new UTF8Encoding(true));
            }            
        }

        private static string Replace(string value, string f, string r, Regex? regex)
        {
            if (regex == null)
            {
                return value.Replace(f, r);
            }
            else
            {
                return regex.Replace(value, r);
            }
        }

        private static Encoding? GetEncoding(string filename)
        {
            if (filename.EndsWith(".png", StringComparison.InvariantCultureIgnoreCase) ||
                filename.EndsWith(".jpg", StringComparison.InvariantCultureIgnoreCase) ||
                filename.EndsWith(".ico", StringComparison.InvariantCultureIgnoreCase) ||
                filename.EndsWith(".cer", StringComparison.InvariantCultureIgnoreCase) ||
                filename.EndsWith(".db", StringComparison.InvariantCultureIgnoreCase))
                return null;

            // Read the BOM
            var bom = new byte[4];
            using (var file = new FileStream(filename, FileMode.Open, FileAccess.Read))
            {
                file.Read(bom, 0, 4);
            }

            // Analyze the BOM
            if (bom[0] == 0x2b && bom[1] == 0x2f && bom[2] == 0x76) return Encoding.UTF8; // TODO
            if (bom[0] == 0xef && bom[1] == 0xbb && bom[2] == 0xbf) return Encoding.UTF8;
            if (bom[0] == 0xff && bom[1] == 0xfe && bom[2] == 0 && bom[3] == 0) return Encoding.UTF32; //UTF-32LE
            if (bom[0] == 0xff && bom[1] == 0xfe) return Encoding.Unicode; //UTF-16LE
            if (bom[0] == 0xfe && bom[1] == 0xff) return Encoding.BigEndianUnicode; //UTF-16BE
            if (bom[0] == 0 && bom[1] == 0 && bom[2] == 0xfe && bom[3] == 0xff) return new UTF32Encoding(true, true);  //UTF-32BE

            // We actually have no idea what the encoding is if we reach this point, so
            // you may wish to return null instead of defaulting to ASCII
            return Encoding.GetEncoding("windows-1251");
        }
    }
}
