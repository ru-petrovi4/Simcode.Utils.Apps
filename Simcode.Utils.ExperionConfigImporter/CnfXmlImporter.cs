using DeltaSim.Utils.ExperionConfigImporter.XmlModel;
using Ssz.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace DeltaSim.Utils.ExperionConfigImporter
{
    internal static class CnfXmlImporter
    {
        internal static void ProcessDirectory(DirectoryInfo directoryInfo)
        {     
            List<List<string?>> resultAnalog = new();
            List<List<string?>> resultDiscrete = new();

            resultAnalog.Add(new List<string?>
                            {
                                @"FULLTAG",
                                @"TAG",
                                @"DESC",
                                @"EUDESC",
                                @"PVEUHI",
                                @"PVEULO",
                                @"PVHHALM.TP",
                                @"PVHIALM.TP",
                                @"PVLOALM.TP",
                                @"PVLLALM.TP",
                                @"CTLACTN",
                                @"K",
                                @"NORMMODE",
                                @"OPHILM",
                                @"OPLOLM",
                                @"SAFEOP",
                                @"T1",
                                @"T2",
                            });

            resultDiscrete.Add(new List<string?>
                            {                                
                                @"TAG",
                                @"DESC"                                
                            });

            var masks = new[] { "*.cnf.xml" };
            var fileInfos = masks.SelectMany(directoryInfo.EnumerateFiles);
            foreach (var fi in fileInfos)
            {
                ProcessFile(fi, resultAnalog, resultDiscrete);
            }            

            CsvHelper.SaveCsvFile(Path.Combine(directoryInfo.FullName, "!ExportAnalog.csv"), resultAnalog);
            CsvHelper.SaveCsvFile(Path.Combine(directoryInfo.FullName, "!ExportDiscrete.csv"), resultDiscrete);
        }

        private static void ProcessFile(FileInfo fi, List<List<string?>> resultAnalog, List<List<string?>> resultDiscrete)
        {
            MultiBlock multiBlock;
            using (var fileStream = File.Open(fi.FullName, FileMode.Open))
            {                
                multiBlock = (MultiBlock)_xmlSerializer.Deserialize(fileStream)!;
            }

            if (multiBlock.Block is not null && multiBlock.Block.EmbBlocks is not null)
            {
                bool isAnalog = false;
                foreach (var block in multiBlock.Block.EmbBlocks)
                {
                    switch (block.BlockDef!.BaseTemplateName)
                    {
                        case @"DATAACQ:DATAACQ":
                            resultAnalog.Add(new List<string?>
                            {
                                block.BlockDef!.BlockName,
                                multiBlock.Block.BlockDef!.BlockName,
                                GetParamValue(block, @"DESC"),
                                GetParamValue(block, @"EUDESC"),
                                GetParamValue(block, @"PVEUHI"),
                                GetParamValue(block, @"PVEULO"),
                                GetParamValue(block, @"PVHHALM.TP"),
                                GetParamValue(block, @"PVHIALM.TP"),                                
                                GetParamValue(block, @"PVLOALM.TP"),
                                GetParamValue(block, @"PVLLALM.TP"),
                            });
                            isAnalog = true;
                            break;
                        case @"REGCTL:PID":
                            resultAnalog.Add(new List<string?>
                            {
                                block.BlockDef!.BlockName,
                                multiBlock.Block.BlockDef!.BlockName,
                                GetParamValue(block, @"DESC"),
                                GetParamValue(block, @"EUDESC"),
                                GetParamValue(block, @"PVEUHI"),
                                GetParamValue(block, @"PVEULO"),
                                GetParamValue(block, @"PVHHALM.TP"),
                                GetParamValue(block, @"PVHIALM.TP"),
                                GetParamValue(block, @"PVLOALM.TP"),
                                GetParamValue(block, @"PVLLALM.TP"),
                                GetParamValue(block, @"CTLACTN"),
                                GetParamValue(block, @"K"),
                                GetParamValue(block, @"NORMMODE"),
                                GetParamValue(block, @"OPHILM"),
                                GetParamValue(block, @"OPLOLM"),
                                GetParamValue(block, @"SAFEOP"),
                                GetParamValue(block, @"T1"),
                                GetParamValue(block, @"T2"),
                            });
                            isAnalog = true;
                            break;
                    }                        
                }
                if (!isAnalog)
                {
                    resultDiscrete.Add(new List<string?>
                            {                                
                                multiBlock.Block.BlockDef!.BlockName,
                                GetParamValue(multiBlock.Block, @"DESC"),                                
                            });
                }
            }
        }

        private static string? GetParamValue(Block block, string paramName)
        {
            var value = block.Parameters?.FirstOrDefault(p => String.Equals(p.ParamName, paramName, StringComparison.InvariantCultureIgnoreCase))
                ?.ParamValue;
            if (value is not null)
            {
                value = value.Trim();
                if (value.StartsWith("\"") && value.EndsWith("\""))
                {
                    value = value.Substring(1, value.Length - 2);
                }
            }
            return value;
        }

        private readonly static XmlSerializer _xmlSerializer = new XmlSerializer(typeof(MultiBlock));
    }
}
