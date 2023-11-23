

var directoryInfo = new DirectoryInfo(@"C:\Projects\Lukoil\Тренажер\SSK_ACN_NAK\SSK_NAK_C300_Export 16_03_2023");


DeltaSim.Utils.ExperionConfigImporter.Importer.ProcessDirectory(directoryInfo);

Console.WriteLine("Done.");