namespace AppAI.Services
{
    public class MetadataManager
    {
        private readonly string _dataPath;

        public MetadataManager(string dataPath = "destinationData.bin")
        {
            _dataPath = dataPath;
        }

        public void SaveMetadata(Dictionary<uint, string> destinationNames, Dictionary<uint, string> userPreferences)
        {
            try
            {
                using var writer = new BinaryWriter(File.Open(_dataPath, FileMode.Create));

                writer.Write(destinationNames.Count);
                foreach (var item in destinationNames)
                {
                    writer.Write(item.Key);
                    writer.Write(item.Value);
                }

                writer.Write(userPreferences.Count);
                foreach (var item in userPreferences)
                {
                    writer.Write(item.Key);
                    writer.Write(item.Value);
                }

                Console.WriteLine($"💾 Metadados salvos em: {_dataPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Não foi possível salvar metadados: {ex.Message}");
            }
        }

        public (Dictionary<uint, string>, Dictionary<uint, string>) LoadMetadata()
        {
            var destinationNames = new Dictionary<uint, string>();
            var userPreferences = new Dictionary<uint, string>();

            if (!File.Exists(_dataPath))
                return (destinationNames, userPreferences);

            try
            {
                using var reader = new BinaryReader(File.Open(_dataPath, FileMode.Open));

                int destCount = reader.ReadInt32();
                for (int i = 0; i < destCount; i++)
                {
                    uint key = reader.ReadUInt32();
                    string value = reader.ReadString();
                    destinationNames[key] = value;
                }

                int userCount = reader.ReadInt32();
                for (int i = 0; i < userCount; i++)
                {
                    uint key = reader.ReadUInt32();
                    string value = reader.ReadString();
                    userPreferences[key] = value;
                }

                Console.WriteLine($"✅ Metadados carregados: {destinationNames.Count} destinos, {userPreferences.Count} usuários");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Erro ao carregar metadados: {ex.Message}");
            }

            return (destinationNames, userPreferences);
        }

        public bool MetadataExists()
        {
            return File.Exists(_dataPath);
        }
    }
}
