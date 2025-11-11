

var directoryInfo = new DirectoryInfo(@"D:\Projects\Lukoil Хабаровск\Выгрузка Тэгов C300");

DeltaSim.Utils.ExperionConfigImporter.CnfXmlImporter.ProcessDirectory(directoryInfo);

//DeltaSim.Utils.ExperionConfigImporter.PntImporter.ProcessDirectory(directoryInfo);

Console.WriteLine("Done.");