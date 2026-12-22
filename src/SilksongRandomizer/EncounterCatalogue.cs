using System.IO;
using Newtonsoft.Json.Linq;

namespace SilksongRandomizer
{
    public static class EncounterCatalogue
    {
        public static JToken Read(string section)
        {
            string file = section == "boss_journal" ? "bosses" : section;
            using (var stream = typeof(EncounterCatalogue).Assembly.GetManifestResourceStream("SilksongRandomizer.Catalogue." + file + ".json"))
            using (var reader = new StreamReader(stream))
            {
                var data = JToken.Parse(reader.ReadToEnd());
                return section == "bosses" ? data["encounters"] : section == "boss_journal" ? data["journal"] : data;
            }
        }
    }
}
