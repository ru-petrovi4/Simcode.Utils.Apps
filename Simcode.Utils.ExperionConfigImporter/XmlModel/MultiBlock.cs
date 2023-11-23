using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace DeltaSim.Utils.ExperionConfigImporter.XmlModel
{
    [XmlRoot("MultiBlock", Namespace = "x-schema:ConfigFileSchema.xml")]
    public class MultiBlock
    {
        public Block? Block { get; set; }
    }

    public class Block
    {
        public BlockDef? BlockDef { get; set; }
        
        public List<Parameter>? Parameters { get; set; }

        public List<SymbolAttr>? SymbolAttrs { get; set; }

        public List<Block>? EmbBlocks { get; set; }
    }

    public class BlockDef
    {
        public string? BlockName { get; set; }

        public string? TemplateName { get; set; }

        public string? BaseTemplateName { get; set; }
    }

    public class SymbolAttr
    {
        public string? ParamName { get; set; }

        public string? AttrType { get; set; }

        public int AttrOrder { get; set; }
    }

    public class Parameter
    {
        public string? ParamName { get; set; }

        public string? ParamValue { get; set; }
    }
}
