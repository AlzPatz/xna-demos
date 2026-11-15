using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using System.IO;

namespace TOTR_SkillTreeCreator.XML
{
    public static class XML_ReaderWriter
    {
        public static T Read<T>(string fileName)
        {
            try
            {

                FileStream input_stream = new FileStream(fileName, FileMode.Open);
                XmlSerializer serializer = new XmlSerializer(typeof(T));
                return (T)serializer.Deserialize(input_stream);
            }
            catch (Exception emAll)
            {
                throw emAll;
            }
        }


        public static void Write<T>(T obj, string fileName)
        {
            XmlWriterSettings writerSettings =
                    new XmlWriterSettings
                    {
                        Indent = true,
                        IndentChars = "\t"
                    };
            try
            {
                FileStream input_stream = new FileStream(fileName, FileMode.Create);
                XmlSerializer serializer = new XmlSerializer(typeof(T));

                using (XmlWriter xmlWriter = XmlWriter.Create(input_stream, writerSettings))
                {
                    serializer.Serialize(xmlWriter, obj);
                }

                input_stream.Close();
            }
            catch (Exception emAll)
            {
                throw emAll;
            }
        }
    }
}
