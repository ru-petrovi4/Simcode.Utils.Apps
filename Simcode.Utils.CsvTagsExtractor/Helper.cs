using Ssz.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace Simcode.Utils.CsvTagsExtractor
{
    internal static class Helper
    {
        public static void ProcessFile(string fileFullName)
        {
            string sourceString;
            using (var reader = new StreamReader(fileFullName, true))
            {
                sourceString = reader.ReadToEnd();
            }
            var lines = CsvHelper.ParseCsvMultiline(@",", sourceString);

            List<List<string?>> outFileData = new();

            foreach (var line in lines) 
            {
                List<string?> outLine = new();
                foreach (string? value in line) 
                {
                    outLine.Add(ExtractTag(value));
                }
                outFileData.Add(outLine);
            }

            CsvHelper.SaveCsvFile(fileFullName + @".out.csv", outFileData);
        }

        private static string? ExtractTag(string? value)
        {
            if (String.IsNullOrEmpty(value)) 
                return value;

            return value.Split().FirstOrDefault(IsTag);
        }

        private static bool IsTag(string w)
        {
            return Regex.IsMatch(w, @"^[A-Z0-9_-]+$", RegexOptions.None);
        }
    }
}
