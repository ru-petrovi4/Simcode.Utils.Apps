using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;

namespace Simcode.Utils.ImagesExtractor
{
    internal class Program
    {
        const string OutDir = @"D:\Dev\EPKS\Images";

        static void Main(string[] args)
        {
            string directoryPath = @"D:\Dev\EPKS\Experion PKS_430\Client"; // Укажите путь к папке с DLL/EXE
            var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories);

            foreach (var file in files.Where(fn => Path.GetExtension(fn).ToLowerInvariant() == ".dll" || Path.GetExtension(fn).ToLowerInvariant() == ".exe"))
            {
                try
                {
                    ExtractResources(file);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при извлечении ресурсов из {file}: {ex.Message}");
                }
            }

            Console.WriteLine("Done.");
            Console.ReadKey();
        }

        //// Импортируем необходимые функции Windows API для работы с ресурсами
        //[DllImport("kernel32.dll", SetLastError = true)]
        //static extern IntPtr LoadLibraryEx(string lpFileName, IntPtr hFile, uint dwFlags);

        //[DllImport("kernel32.dll", SetLastError = true)]
        //[return: MarshalAs(UnmanagedType.Bool)]
        //static extern bool FreeLibrary(IntPtr hModule);

        //[DllImport("kernel32.dll", SetLastError = true)]
        //static extern IntPtr FindResource(IntPtr hModule, IntPtr lpName, IntPtr lpType);

        //[DllImport("kernel32.dll", SetLastError = true)]
        //static extern IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);

        //[DllImport("kernel32.dll", SetLastError = true)]
        //static extern uint SizeofResource(IntPtr hModule, IntPtr hResInfo);

        //[DllImport("kernel32.dll", SetLastError = true)]
        //static extern IntPtr LockResource(IntPtr hResData);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr LoadLibraryEx(string lpFileName, IntPtr hFile, uint dwFlags);
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool FreeLibrary(IntPtr hModule);
        //[DllImport("kernel32.dll", SetLastError = true)]
        //static extern IntPtr FindResource(IntPtr hModule, string lpName, uint lpType);
        [DllImport("kernel32.dll")]
        static extern IntPtr FindResource(IntPtr hModule, int lpID, uint lpType);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint SizeofResource(IntPtr hModule, IntPtr hResInfo);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr LockResource(IntPtr hResData);


        const uint LOAD_LIBRARY_AS_IMAGE_RESOURCE = 0x00000020;
        const uint LOAD_LIBRARY_AS_DATAFILE = 0x00000002;
        const uint RT_BITMAP = 2;
        const uint RT_ICON = 3;
        const uint RT_GROUP_ICON = 14;        

        static void ExtractResources(string filePath)
        {            
            // .NET
            try
            {
                var assembly = Assembly.LoadFrom(filePath);
                foreach (var resourceName in assembly.GetManifestResourceNames())
                {
                    Console.WriteLine($"Ресурс: {resourceName}");                    
                    
                    if (resourceName.EndsWith(".resources", StringComparison.InvariantCultureIgnoreCase))
                    {
                        // Создаем менеджер ресурсов для доступа к ресурсам сборки
                        ResourceManager resourceManager = new ResourceManager(Path.GetFileNameWithoutExtension(resourceName), assembly);

                        // Перечисляем все ресурсы, хранящиеся в файле ресурсов
                        ResourceSet resourceSet = resourceManager.GetResourceSet(System.Globalization.CultureInfo.CurrentCulture, true, true);

                        // Перебираем все ресурсы
                        foreach (DictionaryEntry entry in resourceSet)
                        {
                            // Проверяем, является ли ресурс изображением
                            if (entry.Value is Image image)
                            {
                                var outputPath = Path.Combine(OutDir, $"{entry.Key}.png");

                                // Сохраняем изображение в формате PNG
                                image.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);

                                Console.WriteLine($".NET Изображение сохранено: {outputPath}");
                            }
                            else if (entry.Value is System.IO.UnmanagedMemoryStream unmanagedMemoryStream)
                            {
                                var outputPath = Path.Combine(OutDir, Path.GetFileName(entry.Key.ToString()));

                                using (var fileStream = File.Create(outputPath))
                                {
                                    unmanagedMemoryStream.CopyTo(fileStream);
                                    
                                    Console.WriteLine($".NET Файл сохранен: {outputPath}");
                                }
                            }
                        }
                    }
                    else
                    {
                        using (var resourceStream = assembly.GetManifestResourceStream(resourceName))
                        {
                            if (resourceStream != null)
                            {
                                var outputPath = Path.Combine(OutDir, Path.GetFileName(resourceName));
                                using (var fileStream = File.Create(outputPath))
                                {
                                    resourceStream.CopyTo(fileStream);                                    
                                    
                                    Console.WriteLine($".NET Файл сохранен: {outputPath}");
                                }
                            }
                        }
                    }
                }

                return;
            }
            catch
            {
            }

            // C++
            IntPtr hModule = LoadLibraryEx(filePath, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE);// LOAD_LIBRARY_AS_IMAGE_RESOURCE);
            if (hModule == IntPtr.Zero)
            {
                Console.WriteLine("Не удалось загрузить библиотеку.");
                return;
            }

            try
            {
                // Извлекаем битмапы
                ExtractBmp(hModule);                

                // Извлекаем иконки (ICO)
                ExtractIconsGroups(hModule);

                // Извлекаем кастомные изображения (PNG, JPG, GIF)
                ExtractCustomImageResource(hModule, "png");
                ExtractCustomImageResource(hModule, "jpg");
                ExtractCustomImageResource(hModule, "gif");
            }
            catch (Exception ex)
            {                
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                FreeLibrary(hModule);
            }
        }

        static void ExtractBmp(IntPtr hModule)
        {
            // Перебор всех возможных ресурсов
            for (int resourceId = 1; resourceId < 65536; resourceId++)
            {
                IntPtr hResInfo = FindResource(hModule, resourceId, RT_BITMAP);
                if (hResInfo != IntPtr.Zero)
                {
                    IntPtr hResData = LoadResource(hModule, hResInfo);
                    uint size = SizeofResource(hModule, hResInfo);
                    IntPtr data = LockResource(hResData);

                    // Сохраняем данные как файл
                    byte[] resourceData = new byte[size];
                    Marshal.Copy(data, resourceData, 0, (int)size);

                    string fileExtension = "bmp";
                    string outputPath = Path.Combine(OutDir, $"image_{resourceId}.{fileExtension}");

                    // Запись в файл с добавлением BMP заголовка, если он отсутствует
                    if (resourceData.Length > 0 && resourceData[0] != 'B' && resourceData[1] != 'M')
                    {
                        // Добавляем стандартный BMP заголовок (примерный, может требовать адаптации)
                        byte[] bmpHeader = new byte[14] { 0x42, 0x4D, 0, 0, 0, 0, 0, 0, 0, 0, 0x36, 0, 0, 0 };
                        uint fileSize = (uint)(resourceData.Length + bmpHeader.Length);
                        BitConverter.GetBytes(fileSize).CopyTo(bmpHeader, 2);

                        using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                        {
                            fs.Write(bmpHeader, 0, bmpHeader.Length);
                            fs.Write(resourceData, 0, resourceData.Length);
                        }
                    }
                    else
                    {
                        // Просто запись данных, если BMP заголовок уже присутствует
                        File.WriteAllBytes(outputPath, resourceData);
                    }

                    Console.WriteLine($"Файл сохранен: {outputPath}");
                }
            }
        }

        static void ExtractIconsGroups(IntPtr hModule)
        {
            // Перебираем ресурсы типа RT_GROUP_ICON
            for (int resourceId = 1; resourceId < 65536; resourceId++)
            {
                IntPtr hResInfo = FindResource(hModule, resourceId, RT_GROUP_ICON);
                if (hResInfo != IntPtr.Zero)
                {
                    IntPtr hResData = LoadResource(hModule, hResInfo);
                    uint size = SizeofResource(hModule, hResInfo);
                    IntPtr data = LockResource(hResData);

                    // Сохраняем данные иконок
                    byte[] resourceData = new byte[size];
                    Marshal.Copy(data, resourceData, 0, (int)size);

                    // Parse the GRPICONDIR structure
                    var iconDir = new IconDir(resourceData);
                    List<byte[]> iconImages = new List<byte[]>();
                    int offsetInIcoFile = 6 + iconDir.Entries.Count * 16;
                    foreach (var entry in iconDir.Entries)
                    {
                        IntPtr hIconInfo = FindResource(hModule, entry.nId, RT_ICON);
                        if (hIconInfo != IntPtr.Zero)
                        {
                            IntPtr hIconData = LoadResource(hModule, hIconInfo);
                            uint iconSize = SizeofResource(hModule, hIconInfo);
                            IntPtr iconData = LockResource(hIconData);

                            byte[] iconBytes = new byte[iconSize];
                            Marshal.Copy(iconData, iconBytes, 0, (int)iconSize);                            
                            iconImages.Add(iconBytes);

                            entry.ImageSize = iconBytes.Length;
                            entry.OffsetInIcoFile = offsetInIcoFile;                            
                            offsetInIcoFile += iconBytes.Length;
                        }
                    }

                    if (iconImages.Count > 0)
                    {
                        string outputPath = Path.Combine(OutDir, $"icon_{resourceId}.ico");
                        using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                        {
                            // Write the ICO header
                            fs.Write(IconDir.CreateIcoFileHeader(iconDir.Count), 0, 6);
                            foreach (var entry in iconDir.Entries)
                            {
                                var entryData = entry.CreateIconDirEntryInIcoFile();
                                fs.Write(entryData, 0, entryData.Length);
                            }
                            foreach (var img in iconImages)
                            {
                                fs.Write(img, 0, img.Length);
                            }
                        }
                        Console.WriteLine($"Icon saved: icon_{resourceId}.ico");
                    }
                }
            }
        }        

        static void ExtractCustomImageResource(IntPtr hModule, string imageType)
        {
            for (int resourceId = 1; resourceId < 65536; resourceId++)
            {
                IntPtr hResInfo = FindResource(hModule, resourceId, 10); // Custom Resource
                if (hResInfo != IntPtr.Zero)
                {
                    IntPtr hResData = LoadResource(hModule, hResInfo);
                    uint size = SizeofResource(hModule, hResInfo);
                    IntPtr data = LockResource(hResData);

                    // Считываем ресурс в массив байтов
                    byte[] resourceData = new byte[size];
                    Marshal.Copy(data, resourceData, 0, (int)size);

                    // Проверяем на наличие заголовка для определенного типа изображения
                    if (IsPng(resourceData) && imageType == "png")
                    {
                        SaveImage(resourceData, resourceId, "png");
                    }
                    else if (IsJpeg(resourceData) && imageType == "jpg")
                    {
                        SaveImage(resourceData, resourceId, "jpg");
                    }
                    else if (IsGif(resourceData) && imageType == "gif")
                    {
                        SaveImage(resourceData, resourceId, "gif");
                    }
                }
            }
        }

        static bool IsPng(byte[] data)
        {
            // PNG файл начинается с 8-байтового сигнатуры: 89 50 4E 47 0D 0A 1A 0A
            return data.Length > 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47;
        }

        static bool IsJpeg(byte[] data)
        {
            // JPEG файл начинается с FF D8 и заканчивается FF D9
            return data.Length > 2 && data[0] == 0xFF && data[1] == 0xD8;
        }

        static bool IsGif(byte[] data)
        {
            // GIF файл начинается с 'GIF89a' или 'GIF87a'
            return data.Length > 6 && (data[0] == 'G' && data[1] == 'I' && data[2] == 'F');
        }

        static void SaveImage(byte[] resourceData, int resourceId, string fileExtension)
        {
            string outputPath = Path.Combine(OutDir, $"image_{resourceId}.{fileExtension}");
            File.WriteAllBytes(outputPath, resourceData);
            Console.WriteLine($"Изображение сохранено: {outputPath}");
        }

        class IconDir
        {
            public short Reserved;
            public short Type;
            public short Count;
            public List<IconDirEntry> Entries;

            public IconDir(byte[] bytes)
            {
                Reserved = BitConverter.ToInt16(bytes, 0);
                Type = BitConverter.ToInt16(bytes, 2);
                Count = BitConverter.ToInt16(bytes, 4);
                Entries = new List<IconDirEntry>();

                for (int i = 0; i < Count; i++)
                {
                    int offset = 6 + i * 14;
                    Entries.Add(new IconDirEntry(bytes, offset));
                }
            }

            public static byte[] CreateIcoFileHeader(int count)
            {
                byte[] header = new byte[6];
                BitConverter.GetBytes((short)0).CopyTo(header, 0); // Reserved
                BitConverter.GetBytes((short)1).CopyTo(header, 2); // Type (1 for icons)
                BitConverter.GetBytes((short)count).CopyTo(header, 4); // Number of images
                return header;
            }
        }

        class IconDirEntry
        {
            public byte Width;
            public byte Height;
            public byte ColorCount;
            public byte Reserved;
            public short Planes;
            public short BitCount;
            public int BytesInRes;
            public short nId;

            public int ImageSize;
            public int OffsetInIcoFile;            

            public IconDirEntry(byte[] bytes, int offset)
            {
                Width = bytes[offset];
                Height = bytes[offset + 1];
                ColorCount = bytes[offset + 2];
                Reserved = bytes[offset + 3];
                Planes = BitConverter.ToInt16(bytes, offset + 4);
                BitCount = BitConverter.ToInt16(bytes, offset + 6);
                BytesInRes = BitConverter.ToInt32(bytes, offset + 8);
                nId = BitConverter.ToInt16(bytes, offset + 12);
            }

            public byte[] CreateIconDirEntryInIcoFile()
            {
                List<byte> entry = new List<byte>();
                entry.AddRange(new byte[] { Width, Height, ColorCount, Reserved });
                entry.AddRange(BitConverter.GetBytes(Planes));
                entry.AddRange(BitConverter.GetBytes(BitCount));
                entry.AddRange(BitConverter.GetBytes(ImageSize));
                entry.AddRange(BitConverter.GetBytes(OffsetInIcoFile));
                return entry.ToArray();
            }
        }
    }
}


//static void WriteIconHeader(Stream stream, int count)
//{
//    // Запись заголовка ICO
//    stream.Write(new byte[] { 0, 0, 1, 0, (byte)count, 0 }, 0, 6);
//}

//int b;
//while ((b = resourceStream.ReadByte()) != -1)
//{
//    fileStream.WriteByte((byte)b);
//}