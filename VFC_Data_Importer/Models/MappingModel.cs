using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VFC_Data_Importer.Models
{
    public class MappingModel
    {
        public string excelColumnName { get; set; }
        public string modelPropertyName { get; set; }
        public string Startpos { get; set; }

        public string EndPos { get; set; }
        public string dataType { get; set; }
        public string hardcodedValue { get; set; }
        public bool isMandatory { get; set; }
        public string notes { get; set; }
    }
}
