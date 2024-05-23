

var directoryInfo = new DirectoryInfo(@"C:\Projects\Volgograd U26 УСТАНОВКИ № 26\U26\U26_CM_EXPORT_18_01_2024");

DeltaSim.Utils.ExperionConfigImporter.CnfXmlImporter.ProcessDirectory(directoryInfo);

//DeltaSim.Utils.ExperionConfigImporter.PntImporter.ProcessDirectory(directoryInfo);

Console.WriteLine("Done.");