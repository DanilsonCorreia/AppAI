using AppAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppAI.Services
{
    public class ResultPresenter
    {
        private readonly Dictionary<uint, string> _destinationNames;

        public ResultPresenter(Dictionary<uint, string> destinationNames)
        {
            _destinationNames = destinationNames;
        }

        public void DisplayUserRecommendations(UserRecommendation userRecommendation,
                                             UserCountryPreference countryPreference,
                                             List<VisitedDestination> userHistory = null)
        {
            Console.WriteLine($"\n🎯 RECOMENDAÇÕES PARA USUÁRIO {userRecommendation.UserId}");
            Console.WriteLine($"👤 Preferência: {userRecommendation.UserPreference}");
            Console.WriteLine($"🌍 País preferido: {userRecommendation.PreferredCountry} " +
                            $"({countryPreference.PercentageInPreferredCountry:P0} das viagens)");
            Console.WriteLine($"📊 Estatísticas: {userRecommendation.VisitedDestinationsCount} destinos visitados | {userRecommendation.Recommendations.Count} novas recomendações");
            Console.WriteLine("=" + new string('=', 70));

            // ✅ MOSTRAR HISTÓRICO POR PAÍS
            if (userHistory != null && userHistory.Any())
            {
                DisplayUserCountryHistory(userHistory, countryPreference);
            }

            if (!userRecommendation.Recommendations.Any())
            {
                Console.WriteLine("\n❌ Não há destinos novos para recomendar.");
                return;
            }

            // ✅ SEPARAR RECOMENDAÇÕES POR PAÍS PREFERIDO vs INTERNACIONAIS
            var preferredCountryRecommendations = userRecommendation.Recommendations
                .Where(r => r.IsPreferredCountry)
                .ToList();

            var internationalRecommendations = userRecommendation.Recommendations
                .Where(r => !r.IsPreferredCountry)
                .ToList();

            // ✅ MOSTRAR PRIMEIRO OS DO PAÍS PREFERIDO
            if (preferredCountryRecommendations.Any())
            {
                Console.WriteLine($"\n🌟 DESTINOS EM {userRecommendation.PreferredCountry.ToUpper()} (PAÍS PREFERIDO):");
                foreach (var rec in preferredCountryRecommendations)
                {
                    string flag = GetCountryFlag(rec.Country);
                    Console.WriteLine($"   {flag} {rec.DestinationName,-35} → {rec.Score:F2} ({rec.Priority})");
                    Console.WriteLine($"      💡 {rec.Reason}");
                }
            }

            // ✅ DEPOIS MOSTRAR DESTINOS INTERNACIONAIS
            if (internationalRecommendations.Any())
            {
                Console.WriteLine($"\n🌍 DESTINOS INTERNACIONAIS (NOVAS EXPERIÊNCIAS):");
                foreach (var rec in internationalRecommendations)
                {
                    string flag = GetCountryFlag(rec.Country);
                    Console.WriteLine($"   {flag} {rec.DestinationName,-35} → {rec.Score:F2} ({rec.Priority})");
                    Console.WriteLine($"      💡 {rec.Reason}");
                }
            }

            // ✅ RESUMO ESTATÍSTICO
            DisplayRecommendationSummary(userRecommendation, preferredCountryRecommendations.Count);
        }

        private void DisplayUserCountryHistory(List<VisitedDestination> userHistory, UserCountryPreference countryPreference)
        {
            var countryGroups = userHistory
                .GroupBy(h => h.Country)
                .OrderByDescending(g => g.Count())
                .ToList();

            Console.WriteLine($"\n📅 SEU HISTÓRICO DE VIAGENS POR PAÍS:");

            foreach (var countryGroup in countryGroups.Take(5))
            {
                var country = countryGroup.Key;
                var count = countryGroup.Count();
                var avgRating = countryGroup.Average(g => g.Rating);
                var isPreferred = country.Equals(countryPreference.PreferredCountry, StringComparison.OrdinalIgnoreCase);

                string preferenceIndicator = isPreferred ? "⭐ PREFERIDO" : "";
                string flag = GetCountryFlag(country);

                Console.WriteLine($"   {flag} {country,-15} → {count} viagens | Rating: {avgRating:F1} {preferenceIndicator}");
            }

            if (countryGroups.Count > 5)
            {
                Console.WriteLine($"   ... e mais {countryGroups.Count - 5} países");
            }
        }

        private void DisplayRecommendationSummary(UserRecommendation userRecommendation, int preferredCountryCount)
        {
            var totalRecommendations = userRecommendation.Recommendations.Count;
            var internationalCount = totalRecommendations - preferredCountryCount;

            Console.WriteLine($"\n📈 RESUMO DAS RECOMENDAÇÕES:");
            Console.WriteLine($"   • Destinos no país preferido: {preferredCountryCount}");
            Console.WriteLine($"   • Destinos internacionais: {internationalCount}");
            Console.WriteLine($"   • Total de novas sugestões: {totalRecommendations}");

            if (preferredCountryCount > 0)
            {
                var percentage = (double)preferredCountryCount / totalRecommendations;
                Console.WriteLine($"   • Foco no país preferido: {percentage:P0} das recomendações");
            }
        }

        // ✅ EMOJIS DE BANDEIRAS PARA PAÍSES (simplificado)
        private string GetCountryFlag(string country)
        {
            return country?.ToLower() switch
            {
                "portugal" => "🇵🇹",
                "spain" => "🇪🇸",
                "france" => "🇫🇷",
                "italy" => "🇮🇹",
                "germany" => "🇩🇪",
                "uk" => "🇬🇧",
                "usa" => "🇺🇸",
                "brazil" => "🇧🇷",
                "japan" => "🇯🇵",
                "greece" => "🇬🇷",
                "netherlands" => "🇳🇱",
                "belgium" => "🇧🇪",
                "switzerland" => "🇨🇭",
                "austria" => "🇦🇹",
                "sweden" => "🇸🇪",
                "norway" => "🇳🇴",
                "denmark" => "🇩🇰",
                "finland" => "🇫🇮",
                "russia" => "🇷🇺",
                "china" => "🇨🇳",
                "india" => "🇮🇳",
                "australia" => "🇦🇺",
                "canada" => "🇨🇦",
                "mexico" => "🇲🇽",
                _ => "🌍"
            };
        }

        public void DisplayUserNotFound(uint userId)
        {
            Console.WriteLine($"\n❌ Usuário {userId} não encontrado no sistema.");
        }

        public void DisplayAvailableUsers(List<uint> userIds)
        {
            Console.WriteLine($"\n👥 USUÁRIOS DISPONÍVEIS NO SISTEMA:");
            Console.WriteLine(string.Join(", ", userIds.OrderBy(id => id)));
        }

        public void DisplayCountryPreferenceAnalysis(UserCountryPreference preference)
        {
            var strength = GetPreferenceStrength(preference.CountryPreferenceScore);

            Console.WriteLine($"\n🔍 ANÁLISE DE PREFERÊNCIA DE PAÍS - USUÁRIO {preference.UserId}");
            Console.WriteLine("=" + new string('=', 50));
            Console.WriteLine($"🌍 País preferido: {preference.PreferredCountry}");
            Console.WriteLine($"📊 Força da preferência: {strength} ({preference.CountryPreferenceScore:F2})");
            Console.WriteLine($"📈 Estatísticas:");
            Console.WriteLine($"   • Viagens no país preferido: {preference.VisitsInPreferredCountry}");
            Console.WriteLine($"   • Percentual no país preferido: {preference.PercentageInPreferredCountry:P0}");
            Console.WriteLine($"   • Score de preferência: {preference.CountryPreferenceScore:F2}");
        }

        private string GetPreferenceStrength(double score)
        {
            return score switch
            {
                >= 0.8 => "MUITO FORTE 🇵🇹⭐",
                >= 0.6 => "FORTE 🇵🇹",
                >= 0.4 => "MODERADA 🌍",
                >= 0.2 => "FRACA 🌍",
                _ => "NEUTRA 🌐"
            };
        }
    }
}

