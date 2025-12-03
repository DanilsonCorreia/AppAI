using AppAI.Models;
using ExcelDataReader;
using System.Text;

namespace AppAI.Services
{
    public class TourismExcelReader
    {
        public (List<RatingData>, Dictionary<uint, string>, Dictionary<uint, string>, Dictionary<uint, string>) ReadExcelData(string filePath)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            var ratings = new List<RatingData>();
            var destinationNames = new Dictionary<uint, string>();
            var userPreferences = new Dictionary<uint, string>();
            var destinationCountries = new Dictionary<uint, string>();

            try
            {
                using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read))
                {
                    using (var reader = ExcelReaderFactory.CreateReader(stream))
                    {
                        // Pular cabeçalho
                        reader.Read();

                        int rowCount = 0;
                        while (reader.Read())
                        {
                            rowCount++;
                            try
                            {
                                string userIdStr = GetValueAsString(reader, 0);
                                string destinationIdStr = GetValueAsString(reader, 1);
                                string destinationName = GetValueAsString(reader, 2);
                                string ratingStr = GetValueAsString(reader, 3);
                                string userType = GetValueAsString(reader, 5);

                                // ✅ ASSUMINDO QUE O PAÍS ESTÁ NA COLUNA 6 (ajuste conforme seu dataset)
                                string country = GetValueAsString(reader, 6);

                                if (userIdStr.StartsWith("user_") &&
                                    uint.TryParse(userIdStr.Substring(5), out uint userId) &&
                                    uint.TryParse(destinationIdStr, out uint destinationId) &&
                                    float.TryParse(ratingStr, out float rating))
                                {
                                    ratings.Add(new RatingData
                                    {
                                        UserId = (int)userId,
                                        DestinationId = (int)destinationId,
                                        Rating = rating,
                                        Country = country, // ✅ USA O PAÍS DO DATASET
                                        UserType = userType // Opcional, se quiser armazenar o tipo de usuário
                                    });

                                    if (!destinationNames.ContainsKey(destinationId))
                                    {
                                        destinationNames[destinationId] = destinationName ?? $"Destino {destinationId}";
                                        destinationCountries[destinationId] = country ?? "Unknown";
                                    }

                                    if (!userPreferences.ContainsKey(userId))
                                    {
                                        userPreferences[userId] = userType ?? "Unknown";
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Erro na linha {rowCount}: {ex.Message}");
                                continue;
                            }

                            if (rowCount % 100 == 0)
                                Console.WriteLine($"Processadas {rowCount} linhas...");
                        }
                    }
                }

                Console.WriteLine($"✅ Dados carregados: {ratings.Count} avaliações, {destinationNames.Count} destinos, {userPreferences.Count} usuários");

                // ✅ ESTATÍSTICAS DE PAÍSES
                var uniqueCountries = destinationCountries.Values.Distinct().ToList();
                Console.WriteLine($"🌍 Países encontrados: {uniqueCountries.Count}");

                var countryStats = destinationCountries.Values
                    .GroupBy(c => c)
                    .OrderByDescending(g => g.Count())
                    .Take(10);

                Console.WriteLine("📊 Distribuição de países:");
                foreach (var country in countryStats)
                {
                    Console.WriteLine($"   • {country.Key}: {country.Count()} destinos");
                }

                return (ratings, destinationNames, userPreferences, destinationCountries);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erro ao ler arquivo Excel: {ex.Message}");
                throw;
            }
        }

        private string GetValueAsString(IExcelDataReader reader, int columnIndex)
        {
            if (reader.IsDBNull(columnIndex)) return string.Empty;

            try
            {
                var value = reader.GetValue(columnIndex);
                return value?.ToString() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
