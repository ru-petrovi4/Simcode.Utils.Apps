// See https://aka.ms/new-console-template for more information
using Simcode.Utils.CsvTagsExtractor;
using System.Xml.Serialization;

Helper.ProcessFile(@"C:\Dev\PazCheck.Server.ExampleFiles_Experion\Example_ExperionTagsImporter_Tags.csv");

Console.WriteLine("Done.");